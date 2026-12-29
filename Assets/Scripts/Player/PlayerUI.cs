using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerUI : MonoBehaviour
{
    [SerializeField] Image _avatar;
    [SerializeField] Image _autoIcon;
    [SerializeField] TextMeshProUGUI _goldText;
    [SerializeField] List<SkillSlotUI> _activeSlots;
    [SerializeField] List<SkillSlotUI> _passiveSlots;
    [SerializeField] List<SkillSlotUI> _itemSlots;

    [SerializeField] Image _effectTemplate;
    [SerializeField] Sprite _pyroIcon, _frostIcon, _staticIcon, _webbedIcon, _entangledIcon;

    public Player Player { get; private set; }

    readonly List<ActorSkillSystem.CombatEffect> _effects = new();
    [SerializeField, Min(1f)] float _effectFadeSpeed = 16f;
    [SerializeField, Min(1f)] float _effectSlideSpeed = 18f;
    [SerializeField, Min(0f)] float _effectSlideDistance = 9f;

    sealed class EffectIcon
    {
        public Image Image;
        public ActorSkillSystem.CombatStatus Status;
        public Skill Source;
        public Vector2 Target;
        public Color Tint;
        public float Fill;
        public bool Present;
    }

    readonly List<EffectIcon> _effectIcons = new();
    GridLayoutGroup _effectGrid;

    void Awake()
    {
        // Keep the prefab's row metrics, but let the animation drive each position.
        _effectGrid = _effectTemplate.transform.parent.GetComponent<GridLayoutGroup>();
        _effectGrid.enabled = false;
    }

    void LateUpdate()
    {
        if (_autoIcon) _autoIcon.enabled = Player && Player.AutoMode;
        var actor = Player ? Player.Actor : null;
        if (actor && actor.SkillSystem && actor.SkillSystem.isActiveAndEnabled) actor.SkillSystem.GetCombatEffects(_effects);
        else _effects.Clear();

        foreach (var icon in _effectIcons) icon.Present = false;
        var size = _effectGrid.cellSize;
        var target = new Vector2(_effectGrid.padding.left, -_effectGrid.padding.top);

        foreach (var effect in _effects)
        {
            Sprite sprite;
            Color tint;
            if (effect.Source)
            {
                var skill = effect.Source;
                sprite = skill.Icon;
                tint = skill.SkillColor == Color.clear
                    ? GamePaletteManager.I.Palette.GetSkillColor(skill).SetValue(1f)
                    : skill.SkillColor;
            }
            else
            {
                sprite = effect.Status switch
                {
                    ActorSkillSystem.CombatStatus.Pyro => _pyroIcon,
                    ActorSkillSystem.CombatStatus.Frost => _frostIcon,
                    ActorSkillSystem.CombatStatus.Static => _staticIcon,
                    ActorSkillSystem.CombatStatus.Entangled => _entangledIcon,
                    _ => _webbedIcon
                };
                if (!sprite) sprite = StatusSprite((int)effect.Status);
                tint = StatusColors[(int)effect.Status];
            }
            if (!sprite) continue;
            var icon = GetEffectIcon(effect, target);
            icon.Present = true;
            icon.Target = target;
            icon.Image.rectTransform.sizeDelta = size;
            icon.Image.sprite = sprite;
            tint.a = effect.Source ? Mathf.Lerp(0.32f, 1f, effect.Intensity) : Mathf.Sqrt(effect.Intensity);
            icon.Tint = tint;
            icon.Fill = effect.Intensity;
            target.x += size.x + _effectGrid.spacing.x;
        }

        float fade = 1f - Mathf.Exp(-_effectFadeSpeed * Time.unscaledDeltaTime);
        float slide = 1f - Mathf.Exp(-_effectSlideSpeed * Time.unscaledDeltaTime);
        foreach (var icon in _effectIcons)
        {
            var image = icon.Image;
            if (!image.gameObject.activeSelf) continue;
            var destination = icon.Target;
            var color = icon.Tint;
            if (!icon.Present)
            {
                destination.y -= _effectSlideDistance;
                color.a = 0f;
            }
            color.a = Mathf.Lerp(image.color.a, color.a, fade);
            image.color = color;
            //image.fillAmount = Mathf.Lerp(image.fillAmount, icon.Present ? icon.Fill : 0f, fade);
            var rect = image.rectTransform;
            rect.anchoredPosition = Vector2.Lerp(rect.anchoredPosition, destination, slide);
            if (!icon.Present && color.a < 0.01f) ReleaseIcon(icon);
        }
    }

    EffectIcon GetEffectIcon(ActorSkillSystem.CombatEffect effect, Vector2 target)
    {
        // Match fading icons too so a refreshed effect can reverse its exit.
        EffectIcon free = null;
        foreach (var icon in _effectIcons)
        {
            if (!icon.Image.gameObject.activeSelf) free = icon;
            else if (icon.Status == effect.Status && icon.Source == effect.Source) return icon;
        }
        if (free == null)
        {
            var image = Instantiate(_effectTemplate, _effectGrid.transform, false);
            image.name = "Combat Effect";
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            free = new EffectIcon { Image = image };
            _effectIcons.Add(free);
        }
        free.Status = effect.Status;
        free.Source = effect.Source;
        free.Image.color = Color.clear;
        //free.Image.fillAmount = 0f;
        free.Image.rectTransform.anchoredPosition = target + Vector2.down * _effectSlideDistance;
        free.Image.gameObject.SetActive(true);
        return free;
    }

    static void ReleaseIcon(EffectIcon icon)
    {
        icon.Source = null;
        icon.Image.gameObject.SetActive(false);
    }

    void OnDisable()
    {
        foreach (var icon in _effectIcons)
            if (icon.Image) ReleaseIcon(icon);
        _effects.Clear();
    }

    // Nine-pixel rows, ordered by CombatStatus. Cache one sprite per status across all cards.
    static readonly int[][] StatusPixels = {
        new[] { 16, 24, 88, 124, 254, 238, 198, 108, 56 },
        new[] { 16, 84, 56, 146, 511, 146, 56, 84, 16 },
        new[] { 12, 24, 48, 96, 254, 12, 24, 48, 96 },
        new[] { 273, 186, 84, 186, 511, 186, 84, 186, 273 },
        new[] { 18, 51, 22, 24, 216, 112, 48, 24, 16 }
    };
    static readonly Color[] StatusColors = {
        new Color(1f, .36f, .13f), new Color(.38f, .9f, 1f),
        new Color(1f, .86f, .22f), new Color(.9f, .84f, 1f), new Color(.4f, 1f, .3f)
    };
    static readonly Sprite[] StatusSprites = new Sprite[StatusPixels.Length];

    static Sprite StatusSprite(int index)
    {
        if (StatusSprites[index]) return StatusSprites[index];
        var texture = new Texture2D(9, 9, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        for (int y = 0; y < 9; y++)
            for (int x = 0; x < 9; x++)
                texture.SetPixel(x, 8 - y, (StatusPixels[index][y] & (256 >> x)) != 0 ? Color.white : Color.clear);
        texture.Apply(false, true);
        return StatusSprites[index] = Sprite.Create(texture, new Rect(0, 0, 9, 9), Vector2.one * .5f,
            9f, 0, SpriteMeshType.FullRect);
    }


    private void Start()
    {
        LoadData();
        this.DelayedInvoke(-1, () =>
        {
            LoadData();
        });
    }

    public void SetPlayer(Player player)
    {
        var previous = Player ? Player.Actor : null;
        UnbindPlayer();
        Player = player;
        if (Player)
        {
            Player.Data.OnCoinChange += LoadCoins;
            Player.OnActorChanged += BindActor;
            Player.CampUpgradeData.OnCampDataChange += LoadData;
        }
        BindActor(previous, Player ? Player.Actor : null);
    }

    void UnbindPlayer()
    {
        if (Player)
        {
            Player.Data.OnCoinChange -= LoadCoins;
            Player.OnActorChanged -= BindActor;
        }
        Player.CampUpgradeData.OnCampDataChange -= LoadData;
    }

    void UnbindActor(Actor actor)
    {
        if (!actor) return;
        actor.OnUpgrade -= LoadData;
        if (actor.SkillSystem) actor.SkillSystem.OnSkillAdded -= SkillAdded;
    }

    void BindActor(Actor previous, Actor current)
    {
        UnbindActor(previous);
        if (previous != current)
            foreach (var icon in _effectIcons) ReleaseIcon(icon);
        if (current)
        {
            current.OnUpgrade += LoadData;
            current.SkillSystem.OnSkillAdded += SkillAdded;
        }
        LoadData();
    }

    void SkillAdded(Skill skill, Actor actor) => LoadData();

    void OnDestroy()
    {
        UnbindActor(Player ? Player.Actor : null);
        UnbindPlayer();
    }

    void LoadCoins()
    {
        _goldText.text = (Player?.Data.Gold ?? 0).ToString();
    }

    void LoadData()
    {
        // Avatar
        _avatar.sprite = Player?.Actor.Sprite;
        _avatar.color = Player?.Data.Color ?? Color.black;

        LoadCoins();

        // Skills
        var skillSystem = Player?.Actor?.SkillSystem;
        HandleSlots(_activeSlots, Player.CampUpgradeData.MainSlotCount, skillSystem?.ActiveSkillList);
        HandleSlots(_passiveSlots, Player.CampUpgradeData.PassiveSlotCount, skillSystem?.PassiveSkillList);
        //HandleSlots(_itemSlots, Player.CampUpgradeData.ItemSlotCount, skillSystem.ItemList);
    }

    void HandleSlots(List<SkillSlotUI> slotList, int slotCount = 1, List<Skill> skillList = null) 
    {
        for (int i = 0; i < slotList.Count; i++)
        {
            slotList[i].gameObject.SetActive(i < slotCount);
            if (i < slotCount)
            {
                if (skillList != null)
                {
                    slotList[i].SetSkill(i < skillList.Count ? skillList[i] : null);
                }
                else
                {
                    slotList[i].SetSkill(null);
                }
            }
        }
    }
}

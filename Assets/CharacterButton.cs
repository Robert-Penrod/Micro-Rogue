using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public sealed class CharacterButton : MonoBehaviour, IPointerMoveHandler
{
    [field: SerializeField] public Actor Character { get; private set; }
    [field: SerializeField] public bool UsesRelics { get; private set; }
    [field: SerializeField] public int GemCost { get; private set; }
    [field: SerializeField] public int RelicCost { get; private set; }

    [field: SerializeField] public bool IsUnlocked { get; private set; }

    [field: SerializeField] public bool IsShown { get; private set; }
    [field: SerializeField] public bool IsSelected { get; private set; }
    public string PlayerLabel { get; private set; }
    public SimpleButton Button { get; private set; }
    [Header("Character")]
    [SerializeField] Image _portrait;
    [SerializeField] Image _revealFill;
    [SerializeField] TMP_Text _label;
    [SerializeField, Range(0f, 1f)] float _backgroundBrightness = 0.35f;
    [SerializeField, Range(0f, 1f)] float _lockedPortraitBrightness = 0.5f;
    [SerializeField] GameObject _lockIcon;
    [SerializeField] GameObject _affordableGlow;
    [SerializeField, Range(0f, 1f)] float _hiddenButtonScale = 0.5f;
    [SerializeField, Range(0f, 1f)] float _lockedButtonScale = 0.75f;
    [SerializeField] float _portraitRise = 10f;

    [Header("Price")]
    [SerializeField] CanvasGroup _cost;
    [SerializeField] TMP_Text _price;
    [SerializeField] Image _gem;
    [SerializeField] Image _relic;
    [SerializeField] Image _costBackground;

    SB_BasicAnimator _buttonAnimator;
    Vector3 _badgeScale;
    Vector2 _portraitPosition;
    bool _isHero;
    bool _lastAffordable;

    public static (int gems, int relics) CalculateCost(int tier, float difficulty, float rarity, bool isBoss, bool isHero = false)
    {
        if (isHero) return (0, 0);
        if (isBoss) return (0, Mathf.RoundToInt(difficulty));
        if (rarity <= 0f) throw new System.ArgumentOutOfRangeException(nameof(rarity));
        return (Mathf.RoundToInt(16f * (tier + 1) * difficulty / rarity), 0);
    }

    public void Initialize(Actor actor, bool isBoss, bool isHero)
    {
        Character = actor;
        name = actor.GetName();
        Button = GetComponent<SimpleButton>();
        _buttonAnimator = GetComponent<SB_BasicAnimator>();
        _portraitPosition = _portrait.rectTransform.anchoredPosition;
        _portrait.sprite = actor.Sprite;
        _portrait.enabled = actor.Sprite != null;
        _isHero = isHero;
        UsesRelics = isBoss && !isHero;
        (GemCost, RelicCost) = CalculateCost(actor.Tier, actor.Difficulty, actor.RarityMult, isBoss, isHero);

        _badgeScale = _cost.transform.localScale;
        _cost.gameObject.SetActive(!isHero);
        _gem.gameObject.SetActive(!UsesRelics);
        _relic.gameObject.SetActive(UsesRelics);
        var tint = UsesRelics ? _relic.color : _gem.color;
        tint.a = _costBackground.color.a;
        _costBackground.color = tint;
        int amount = UsesRelics ? RelicCost : GemCost;
        _price.text = amount == 0 ? "0" : $"-{amount}";
    }

    internal static (bool shown, bool unlocked, bool selected) ResolveState(bool hero, bool shown, bool unlocked, bool selected)
    {
        unlocked |= hero;
        return (shown || unlocked, unlocked, unlocked && selected);
    }

    public void RefreshState(bool shown, bool unlocked, string playerLabel = null, float revealProgress = 0f)
    {
        (IsShown, IsUnlocked, IsSelected) = ResolveState(_isHero, shown, unlocked, !string.IsNullOrEmpty(playerLabel));
        PlayerLabel = IsSelected ? playerLabel : string.Empty;
        _revealFill.enabled = !IsShown;
        _revealFill.fillAmount = revealProgress <= 0f ? 0f :
            revealProgress >= 1f ? 1f : Mathf.Lerp(0.1f, 0.9f, revealProgress);
        Color portrait = IsShown ? Character.Color : Color.black;
        if (IsShown && !IsUnlocked)
            portrait = Color.Lerp(new Color(0f, 0f, 0f, portrait.a), portrait, _lockedPortraitBrightness);
        _portrait.color = portrait;
        float scale = IsUnlocked ? 1f : IsShown ? _lockedButtonScale : _hiddenButtonScale;
        if (_buttonAnimator) _buttonAnimator.RestScale = scale;
        transform.localScale = Vector3.one * scale;
        _lockIcon.SetActive(false);
        ShowPlayerLabel(PlayerLabel);
        UpdateGraphics(Player.PlayerData.Gems, Player.PlayerData.Relics, true);
    }

    // Cursor previews never change the confirmed selection or unlock state.
    public void ShowPlayerLabel(string text)
    {
        bool tagged = IsUnlocked && !string.IsNullOrEmpty(text);
        _portrait.rectTransform.anchoredPosition = _portraitPosition +
            (tagged ? Vector2.up * _portraitRise : Vector2.zero);
        _label.gameObject.SetActive(tagged || !_portrait.enabled);
        _label.text = tagged ? text : IsShown ? Character.GetName() : "???";
        _label.color = tagged ? Color.yellow : Color.white;
    }

    public void OnPointerMove(PointerEventData pointer)
    {
        if (pointer.delta != Vector2.zero && !Button.IsSelected && Button._button.IsInteractable())
            EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public bool TryUnlock()
    {
        if (!Application.isPlaying || !IsShown || IsUnlocked) return false;
        string name = Character.GetName();
        if (Player.PlayerData.GetUnlockedCharacterList().Exists(item => string.Equals(item, name, System.StringComparison.OrdinalIgnoreCase)))
        {
            RefreshState(true, true);
            return true;
        }
        if (UsesRelics)
        {
            if (Player.PlayerData.Relics < RelicCost) return false;
            Player.PlayerData.Relics -= RelicCost;
        }
        else
        {
            if (Player.PlayerData.Gems < GemCost) return false;
            Player.PlayerData.Gems -= GemCost;
        }

        Player.PlayerData.UnlockCharacter(name);
        PlayerPrefs.Save();
        RefreshState(true, true);
        return true;
    }

    public static float CostAlpha(bool unlocked, bool selected, bool hovered)
    {
        if (unlocked) return 0f;
        return selected ? 1f : hovered ? 0.75f : 0f;
    }

    public void UpdateGraphics(int gems, int relics, bool immediate = false)
    {
        bool affordable = UsesRelics ? relics >= RelicCost : gems >= GemCost;
        Color unavailable = Color.gray;
        // Leave hover and submit animation to SB_BasicAnimator between state changes.
        if (immediate || affordable != _lastAffordable)
        {
            _lastAffordable = affordable;
            _price.color = affordable || IsUnlocked ? Color.white :
                Color.red.SetSaturation(0.7f).Lerp(Color.white, 0.125f);
            _affordableGlow.SetActive(IsShown && !IsUnlocked && affordable);

            Color stateColor = !IsShown ? Color.gray : IsUnlocked ? Character.Color.Lerp(Color.white, 0.5f) :
                affordable ? Color.white : unavailable;

            Color background = Color.Lerp(stateColor, Character.Color, 0.2f) * _backgroundBrightness;
            background.a = Button.BG.color.a;
            Button.BG.color = background;
            if (!IsShown)
            {
                Color fill = _revealFill.color;
                Color.RGBToHSV(Character.Color, out float hue, out float saturation, out _);
                Color tint = Color.HSVToRGB(hue, saturation, fill.maxColorComponent);
                tint.a = fill.a;
                _revealFill.color = tint;
            }
        }
        float blend = immediate ? 1f : 12f * Time.unscaledDeltaTime;
        bool selected = Button.IsSelected;
        bool hovered = Button.IsHovered;
        if (!_cost) return;

        float alpha = CostAlpha(!IsShown || IsUnlocked, selected, hovered);
        float scale = selected ? 1f : hovered ? 0.75f : 0.5f;
        if (IsUnlocked) scale = 1.5f;
        _cost.alpha = Mathf.Lerp(_cost.alpha, alpha, blend * 1.5f);
        _cost.transform.localScale = Vector3.Lerp(_cost.transform.localScale,
            _badgeScale * scale, blend * 1.5f);
    }
}

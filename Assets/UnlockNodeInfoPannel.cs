using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UnlockNodeInfoPannel : MonoBehaviour
{
    [SerializeField] Image _icon;
    [SerializeField] Image _bg;
    [SerializeField] TextMeshProUGUI _title;
    [SerializeField] TextMeshProUGUI _description;
    [SerializeField] TextMeshProUGUI _typeText;

    [SerializeField] SimpleMenu _mapMenu;
    [SerializeField] SimpleMenu _upgradeMenu;
    [SerializeField] CharacterSelectMenu _characterMenu;

    Color _baseColor;
    bool _autoSize;
    float _fontSize, _minSize, _maxSize;
    TextMeshProUGUI _rightColumn;
    Vector2 _fullAnchorMax, _fullOffsetMax;


#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private void Update()
    {
        if (!_mapMenu || !_mapMenu.IsOpen || !Input.GetKeyDown(KeyCode.B)) return;

        var selected = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
        if (!selected || !selected.TryGetComponent<MapButton>(out var map)) return;
        if (!map.isActiveAndEnabled || !map.IsRevealed() || map.IsLocked() || map.IsBeaten()) return;

        PlayerPrefs.SetInt($"{map.BaseId}_beaten", 1);
        map.Initialize(isLocked: false, isRevealed: true);
        UpdateGFX();
    }
#endif

    private void Start()
    {
        _baseColor = _bg.color;
        _autoSize = _description.enableAutoSizing;
        _fontSize = _description.fontSize;
        _minSize = _description.fontSizeMin;
        _maxSize = _description.fontSizeMax;
        _fullAnchorMax = _description.rectTransform.anchorMax;
        _fullOffsetMax = _description.rectTransform.offsetMax;
        EventSystemSingleton.I.OnSelectionChange += UpdateGFX;
        _mapMenu.OnOpenChanged += OnMenuChanged;
        _upgradeMenu.OnOpenChanged += OnMenuChanged;
        _characterMenu.OnOpenChanged += OnMenuChanged;
        _characterMenu.InfoChanged += ShowCharacter;
        UpdateGFX();
    }

    private void OnDestroy()
    {
        if (_mapMenu) _mapMenu.OnOpenChanged -= OnMenuChanged;
        if (_upgradeMenu) _upgradeMenu.OnOpenChanged -= OnMenuChanged;
        if (_characterMenu)
        {
            _characterMenu.OnOpenChanged -= OnMenuChanged;
            _characterMenu.InfoChanged -= ShowCharacter;
        }
        if (EventSystemSingleton.I) EventSystemSingleton.I.OnSelectionChange -= UpdateGFX;
    }

    void OnMenuChanged(bool open) => UpdateGFX();

    void SetCharacterSizing(bool character)
    {
        if (_rightColumn && _rightColumn.gameObject.activeSelf)
        {
            _rightColumn.gameObject.SetActive(false);
            _description.rectTransform.anchorMax = _fullAnchorMax;
            _description.rectTransform.offsetMax = _fullOffsetMax;
        }
        _description.enableAutoSizing = character || _autoSize;
        if (!character) _description.fontSize = _fontSize;
        _description.fontSizeMin = character ? 10 : _minSize;
        _description.fontSizeMax = character ? 14 : _maxSize;
    }

    void ShowCharacter(CharacterButton entry, string message)
    {
        if (!_characterMenu.IsOpen || !entry) return;
        var actor = entry.Character;
        bool shown = entry.IsShown;
        transform.GetChild(0).gameObject.SetActive(true);
        SetCharacterSizing(true);
        _title.text = shown ? actor.GetName() : "???";
        SetCharacterDescription(shown ? message ?? _characterMenu.GetStatDifferences(actor) : "Hidden character");
        _typeText.text = !shown ? string.Empty : entry.UsesRelics ? $"Boss\nTier {actor.Tier}" : $"Tier {actor.Tier}";
        _icon.sprite = actor.Sprite;
        _icon.enabled = actor.Sprite != null;
        _icon.color = shown ? actor.Color : Color.black;
        _bg.color = shown ? _baseColor.Lerp(actor.Color, 0.05f).Alpha(_baseColor.a) : _baseColor;
    }

    void SetCharacterDescription(string text)
    {
        var lines = text.Split('\n');
        if (lines.Length <= 3)
        {
            _description.text = text;
            return;
        }

        var left = _description.rectTransform;
        if (!_rightColumn)
        {
            _rightColumn = Instantiate(_description, left.parent);
            _rightColumn.name = "Character Description Right";
            var right = _rightColumn.rectTransform;
            right.anchorMin = new Vector2(0.5f, right.anchorMin.y);
            right.offsetMin = new Vector2(4f, right.offsetMin.y);
        }
        left.anchorMax = new Vector2(0.5f, _fullAnchorMax.y);
        left.offsetMax = new Vector2(-4f, _fullOffsetMax.y);
        int split = (lines.Length + 1) / 2;
        _description.text = string.Join("\n", lines, 0, split);
        _rightColumn.text = string.Join("\n", lines, split, lines.Length - split);
        _rightColumn.gameObject.SetActive(true);
    }

    void ShowMap(MapButton button)
    {
        bool visible = button && button.isActiveAndEnabled && button.IsRevealed();
        transform.GetChild(0).gameObject.SetActive(visible);
        if (!visible) return;
        SetCharacterSizing(false);
        _title.text = button.Biome.ToString();
        _description.text = button.Description;
        _typeText.text = $"Tier {button.Tier}";
        _icon.sprite = button.Icon;
        _icon.enabled = button.Icon != null;
        _icon.color = button.IconColor;
        _bg.color = button.BackgroundColor.Lerp(button.IconColor, 0.05f).Alpha(_baseColor.a);
    }

    void UpdateGFX()
    {
        var selected = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
        if (_mapMenu.IsOpen)
        {
            ShowMap(selected ? selected.GetComponent<MapButton>() : null);
            return;
        }
        if (_characterMenu.IsOpen && selected && selected.TryGetComponent<CharacterButton>(out var entry))
        {
            ShowCharacter(entry, null);
            return;
        }
        if (!_upgradeMenu.IsOpen)
        {
            transform.GetChild(0).gameObject.SetActive(false);
            return;
        }

        var selectedUnlockNode = selected ? selected.GetComponent<UnlockNodeButton>() : null;
        transform.GetChild(0).gameObject.SetActive(selectedUnlockNode != null);
        if(selectedUnlockNode != null)
        {
            _icon.enabled = true;
            SetCharacterSizing(false);
            _bg.color = selectedUnlockNode._baseBgColor.Lerp(selectedUnlockNode._mainColor, 0.05f).Alpha(_bg.color.a);

            var nodeData = selectedUnlockNode.NodeData;
            if(nodeData.UnlockedStringInfo != null)
            {
                string unlockString = nodeData.UnlockedStringInfo.UnlockedString;
                _title.text = unlockString;
                _description.text = nodeData.UnlockedStringInfo.Description;
                _icon.sprite = nodeData.UnlockedStringInfo.Sprite;
                _icon.color = nodeData.UnlockedStringInfo.Color;

                // Type
                _typeText.text = string.Empty;
                unlockString = unlockString.ToLower();
                if (unlockString.Contains("slot") || _description.text.ToLower().Contains("slot")) _typeText.text = "Slot";
                else if (unlockString.Contains("cave") || unlockString.Contains("dungeon")) _typeText.text = "Stage";
                else if (unlockString.Contains("gem") || unlockString.Contains("gold") || unlockString.Contains("trove") || unlockString.Contains("loot")) _typeText.text = "Loot";
                else if (unlockString.Contains("portal")) _typeText.text = string.Empty;
                else _typeText.text = "Stat";
            }
            else if(nodeData.UnlockedSkill != null)
            {
                _title.text = nodeData.UnlockedSkill.Name;
                _description.text = (new NewSkillUpgrade(nodeData.UnlockedSkill, null)).GetDescription();
                _icon.sprite = nodeData.UnlockedSkill.Icon;
                _icon.color = nodeData.UnlockedSkill.GetColor().SetValue(1f);
                _typeText.text = "Skill";
            }
            else if (nodeData.UnlockedCharacter != null)
            {
                _title.text = nodeData.UnlockedCharacter.name;
                _description.text = string.Empty;
                _icon.sprite = nodeData.UnlockedCharacter.Sprite;
                _icon.color = nodeData.UnlockedCharacter.Color;
                _typeText.text = "Char";
            }
        }
    }
}

/// <summary>Uses the upgrade node panel's visual hierarchy without its selection listeners.</summary>
internal sealed class MenuInfoBox
{
    public readonly RectTransform Root;
    public readonly Image Icon;
    public readonly TMP_Text Description;
    readonly Image _background;
    readonly TMP_Text _title;
    readonly TMP_Text _type;
    readonly Color _baseColor;

    public MenuInfoBox(RectTransform template, Transform parent)
    {
        Root = Object.Instantiate(template, parent, false);
        Root.name = "Menu Info Box";
        foreach (var graphic in Root.GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;

        _background = Root.Find("BG").GetComponent<Image>();
        _baseColor = _background.color;
        var content = Root.Find("Content");
        Icon = content.Find("Icon BG/Icon").GetComponent<Image>();
        Icon.preserveAspect = true;
        _title = content.Find("Title").GetComponent<TMP_Text>();
        _type = content.Find("Lvl").GetComponent<TMP_Text>();
        Description = content.Find("Description").GetComponent<TMP_Text>();
        Description.enableAutoSizing = true;
        Description.fontSizeMin = 10;
        Description.fontSizeMax = 14;
        Root.gameObject.SetActive(false);
    }

    public void Show(string title, string details, string type, Sprite sprite, Color color, Color? background = null)
    {
        _title.text = title;
        Description.text = details;
        _type.text = type;
        Icon.sprite = sprite;
        Icon.enabled = sprite != null;
        Icon.color = color;
        var tint = Color.Lerp(background ?? _baseColor, color, 0.05f);
        tint.a = _baseColor.a;
        _background.color = tint;
        Root.gameObject.SetActive(true);
    }
}

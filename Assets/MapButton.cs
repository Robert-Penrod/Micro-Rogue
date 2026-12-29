using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(SimpleButton), typeof(NodeButton))]
public class MapButton : MonoBehaviour
{
    [Header("Data")]
    public DungeonManager.BiomeEnum Biome;
    public int Tier;
    [TextArea(2, 5)] public string Description;

    public Sprite Icon => _mapIcon.sprite;
    public Color IconColor => _mapIcon.color;
    public Color BackgroundColor => _mapBg.color;

    [Header("Reference")]
    [SerializeField] GameObject _lockGFX;
    [SerializeField] Image _mapIcon;
    [SerializeField] Image _mapBg;
    [SerializeField] GameObject _beatenGFX;

    SimpleButton _simpleButton;
    NodeButton _nodeButton;

    bool _isLocked = true;
    bool _isRevealed;
    bool _isBeaten;

    public event System.Action<MapButton> Selected;
    Outline _selectionOutline;

    public bool CanChoose => isActiveAndEnabled && _isRevealed && !_isLocked;
    public string BaseId => $"{Biome}_{Tier}";

    public bool IsBeaten() => _isBeaten;
    public bool IsLocked() => _isLocked;
    public bool IsRevealed() => _isRevealed;

    private void OnValidate()
    {
        gameObject.name = $"MapBtn_{Biome}_{Tier}";
    }

    private void Awake()
    {
        _nodeButton = GetComponent<NodeButton>();
        _simpleButton = GetComponent<SimpleButton>();

        _simpleButton.OnSubmit += () =>
        {
            if (CanChoose) Selected?.Invoke(this);
        };
    }

    public void ShowSelection(bool selected)
    {
        if (!_selectionOutline && selected)
        {
            _selectionOutline = _mapBg.gameObject.AddComponent<Outline>();
            _selectionOutline.effectColor = new Color(1f, 0.83f, 0.32f, 1f);
            _selectionOutline.effectDistance = new Vector2(4f, -4f);
        }
        if (_selectionOutline) _selectionOutline.enabled = selected;
    }

    private void Start()
    {
        if (_nodeButton.IsRoot)
            Initialize(false, true);
    }

    public void Initialize(bool isLocked, bool isRevealed)
    {
        _nodeButton = GetComponent<NodeButton>();
        _simpleButton = GetComponent<SimpleButton>();

        _isLocked &= isLocked;
        _isRevealed |= isRevealed;
        _isBeaten = PlayerPrefs.GetInt($"{BaseId}_beaten", 0) > 0;

        foreach (var child in _nodeButton.Children)
        {
            child.GetComponent<MapButton>().Initialize(
                isLocked: !_isBeaten,
                isRevealed: !_isLocked
            );
        }

        UpdateGFX();
    }

    void UpdateGFX()
    {
        _beatenGFX.SetActive(_isBeaten);

        _mapBg.color = Color.HSVToRGB(
            _mapBg.color.GetHue(),
            0.16f * Tier,
            0.8f - 0.1f * Tier
        );

        _simpleButton.SetActive(_isRevealed);
        _simpleButton.CanSubmit = _isRevealed && !_isLocked;

        _lockGFX.SetActive(_isLocked);

        gameObject.SetActive(_isRevealed);

        transform.GetChild(0).localScale =
            Vector3.one * (_isBeaten ? 1f : 0.675f);

        if (!_isBeaten)
            _mapBg.color = _mapBg.color.Lerp(Color.black, 0.1f);
    }
}
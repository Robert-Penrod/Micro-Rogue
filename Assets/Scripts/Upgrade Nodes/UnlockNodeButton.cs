using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(SimpleButton))]
public class UnlockNodeButton : MonoBehaviour
{
    #region Vars
    [Header("Link")]
    public bool IsRoot;
    [field: SerializeField] public UnlockNodeButton Parent { get; private set; }
    public List<UnlockNodeButton> Children = new();

    [Header("Data")]
    public UnlockNodeData NodeData;
    [System.Serializable]
    public class UnlockNodeData
    {
        #region vars
        [Header("Cost")]
        public int GemCost;
        public int RelicCost;

        [Header("Upgrade")]
        public int MaxUpgrades = 1;
        public Skill UnlockedSkill;
        public Actor UnlockedCharacter;
        public StringUnlock UnlockedStringInfo;
        #endregion

        public bool CanAfford()
        {
            if (RelicCost > 0) return Player.PlayerData.Relics >= RelicCost;
            return Player.PlayerData.Gems >= GemCost;
        }
    }

    [Header("Audio")]
    [SerializeField] AudioClip _unlockSound;
    [SerializeField] AudioClip _errorSound;
    void PlayAudio(AudioClip clip, float vol = 1f)
    {
        AudioSpawner.PlayAudioWithRandPitch(clip, 0.2f, 1f, vol);
    }

    [Header("Reference")]
    [SerializeField] Image _icon;
    [SerializeField] Image _frame;
    [SerializeField] Image _bg;
    [SerializeField] TextMeshProUGUI _costText;
    [SerializeField] CanvasGroup _costCGroup;
    [SerializeField] Image _gemIcon;
    [SerializeField] Image _relicIcon;
    SimpleButton _simpleButton;
    Transform _scalingTransform;
    Transform _iconTransform;
    Transform _frameTransform;
    Transform _costTransform;
    bool _stateLoaded;
    bool _isUnlocked;
    bool _isRevealed;
    string _unlockedKey;
    string _revealedKey;
    bool _costInitialized;
    int _lastCost;

    public Color _baseBgColor => Color.HSVToRGB(0f, 0f, 0.14f);
    public Color _mainColor => NodeData.UnlockedStringInfo != null ? NodeData.UnlockedStringInfo.Color : (NodeData.UnlockedSkill != null ? NodeData.UnlockedSkill.GetColor().SetValue(1f) : (NodeData.UnlockedCharacter != null ? NodeData.UnlockedCharacter.Color : Color.white));
    Color CantAffordColor = Color.red.SetSaturation(0.7f);
    Color UnlockedColor = Color.yellow;

    float _submitTick;
    float _submitPulseLerp;
    #endregion

    #region Unlock/Load/Save
    public static event System.Action NodeUnlocked;

    public bool UnlockNode()
    {
        if (!NodeData.CanAfford() || IsUnlocked()) return false;

        if (NodeData.UnlockedSkill != null)
        {
            Player.PlayerData.UnlockSkill(NodeData.UnlockedSkill.Name);
        }
        else if (NodeData.UnlockedStringInfo != null)
        {
            switch (NodeData.UnlockedStringInfo.UnlockedString)
            {
                case "Main":
                    Player.CampUpgradeData.MainSlotCount++;
                    break;
                case "Passive":
                    Player.CampUpgradeData.PassiveSlotCount++;
                    break;
                default:
                    Player.UnlockString(NodeData.UnlockedStringInfo.UnlockedString);
                    break;
            }
        }

        if (NodeData.RelicCost > 0)
        {
            Player.PlayerData.Relics -= NodeData.RelicCost;
        }
        else if (NodeData.GemCost > 0)
        {
            Player.PlayerData.Gems -= NodeData.GemCost;
        }

        SaveBool("Unlocked", true);
        Children.ForEach(child =>
        {
            child.SaveBool("Revealed", true);
        });

        UpdateGFX();
        UpdateLines();
        NodeUnlocked?.Invoke();

        return true;
    }
    public bool IsRevealed()
    {
        if (IsRoot) return true;
        if (!Application.isPlaying) return PlayerPrefs.GetInt(GetPlayerPrefsKey("Revealed"), 0) > 0;
        EnsureStateLoaded();
        return _isRevealed;
    }

    public bool IsUnlocked()
    {
        if (!Application.isPlaying) return PlayerPrefs.GetInt(GetPlayerPrefsKey("Unlocked"), 0) > 0;
        EnsureStateLoaded();
        return _isUnlocked;
    }

    void EnsureStateLoaded()
    {
        if (_stateLoaded) return;
        string prefix = $"Node_{GetNodeId()}_";
        _unlockedKey = prefix + "Unlocked";
        _revealedKey = prefix + "Revealed";
        _isUnlocked = PlayerPrefs.GetInt(_unlockedKey, 0) > 0;
        _isRevealed = PlayerPrefs.GetInt(_revealedKey, 0) > 0;
        _stateLoaded = true;
    }

    void SaveBool(string key, bool value)
    {
        if (Application.isPlaying)
        {
            EnsureStateLoaded();
            if (key == "Unlocked")
            {
                _isUnlocked = value;
                PlayerPrefs.SetInt(_unlockedKey, value ? 1 : 0);
                return;
            }
            if (key == "Revealed")
            {
                _isRevealed = value;
                PlayerPrefs.SetInt(_revealedKey, value ? 1 : 0);
                return;
            }
        }
        PlayerPrefs.SetInt(GetPlayerPrefsKey(key), value ? 1 : 0);
    }

    string GetPlayerPrefsKey(string key) => $"Node_{GetNodeId()}_{key}";
    public string GetShortID()
    {
        return $"{NodeData.UnlockedStringInfo?.UnlockedString ?? string.Empty}{NodeData.UnlockedSkill?.Name ?? string.Empty}{NodeData.UnlockedCharacter?.name ?? string.Empty}";
    }
    public string GetNodeId()
    {
        //return "";
        string idString = GetShortID();
        UnlockNodeButton current = Parent;
        for (int i = 0; i < 3 && current != null; i++)
        {
            idString += current.GetShortID();
            current = current.Parent;
        }
        /*
        Children.ForEach(child =>
        {
            idString += $"{child.name}{child.NodeData.GemCost}";
        });
        */
        return idString;
    }
    #endregion

    #region Init
    private void OnValidate()
    {
        Children.RemoveAll(x => x == this);

        GetReferences();
        _costInitialized = false;
        _stateLoaded = false;
        UpdateGFX();

        // Lines
        this.DelayedInvoke(-1, () =>
        {
            UpdateLines();
        });

        // Name
        var unlockedString = NodeData.UnlockedStringInfo;
        var unlockedSkill = NodeData.UnlockedSkill;
        var unlockedChar = NodeData.UnlockedCharacter;
        string name = $"N_{unlockedString?.UnlockedString ?? string.Empty}{unlockedSkill?.Name ?? string.Empty}{unlockedChar?.name ?? string.Empty}";
        this.gameObject.name = name;

        Children.ForEach(child =>
        {
            if (child == null) return;
            child.Parent = this;
        });
    }
    private void Awake()
    {
        GetReferences();
        UpdateGFX();

        _simpleButton.OnSubmit += () =>
        {
            _submitTick += 0.5f;
        };
    }

    private void Start()
    {
        _simpleButton.OnSubmit += () =>
        {
            bool unlocked = UnlockNode();
            PlayAudio(unlocked ? _unlockSound : _errorSound);
        };

        // Propogate Cost
        NodeData.GemCost = 2;
        if (IsRoot)
        {
            this.DelayedInvoke(-1, () =>
            {

                List<UnlockNodeButton> children = new();
                List<UnlockNodeButton> frontier = new(Children);
                int depth = 2;
                while (frontier.Count > 0)
                {
                    children.Clear();
                    int depthCost = (int)2f.Pow(depth);
                    foreach (UnlockNodeButton frontierNode in frontier)
                    {
                        if (frontierNode.NodeData.GemCost < depthCost) frontierNode.NodeData.GemCost = depthCost;
                        children.AddRange(frontierNode.Children);
                    }
                    frontier.Clear();
                    frontier.AddRange(children);
                    depth++;
                }
            });
        }

        Random.InitState(GetNodeId().GetHashCode());
        transform.localPosition += 15f * (Vector3)Random.insideUnitCircle; // 7.5
        transform.Rotate2D(2f * Random.Range(-1f, 1f));

        UpdateLines();
    }

    void GetReferences()
    {
        _simpleButton = GetComponent<SimpleButton>();
        _scalingTransform = transform.GetChild(0);
        _iconTransform = _icon.transform;
        _frameTransform = _frame.transform;
        _costTransform = _costText.transform.parent;
    }
    #endregion

    #region Update
    private void Update()
    {
        {
            if (_submitTick > 0f) _submitTick = (_submitTick - 8f * Time.deltaTime * _submitTick).ClampMin(0);

            // SubmitPulse
            float lerpSpeed = 500f;// targetPulseMag > _submitPulseLerp? 16f : 8f;
            _submitPulseLerp = _submitPulseLerp.Lerp(_submitTick, lerpSpeed * Time.deltaTime);
        }

        UpdateGFX();
    }



    void UpdateGFX()
    {
        // Params
        float lerpSpeed = 12f;
        float scaleMult = 1f;
        float hoverMult = 1f;
        scaleMult *= _submitPulseLerp.RemapPercent(1f, 1.5f, false).ClampMin(0);
        bool isUnlocked = IsUnlocked();
        _simpleButton.CanSubmit = !isUnlocked;

        // Enabled
        bool isRevealed = IsRevealed() || !Application.isPlaying;
        _simpleButton.SetActive(isRevealed);
        SetActiveIfChanged(_scalingTransform.gameObject, isRevealed);
        if (!isRevealed) return;

        bool canAfford = NodeData.CanAfford();
        Color mainColor = _mainColor;

        // Icon (preserve the original override priority)
        {
            bool hasIcon = false;
            Sprite sprite = null;
            if (NodeData.UnlockedCharacter != null)
            {
                hasIcon = true;
                sprite = NodeData.UnlockedCharacter._spriteRend.sprite;
            }
            else if (NodeData.UnlockedSkill != null)
            {
                hasIcon = true;
                sprite = NodeData.UnlockedSkill.Icon;
            }
            else if (NodeData.UnlockedStringInfo != null)
            {
                hasIcon = true;
                sprite = NodeData.UnlockedStringInfo.Sprite;
            }
            if (hasIcon && _icon.sprite != sprite) _icon.sprite = sprite;
            if (_icon.enabled != hasIcon) _icon.enabled = hasIcon;
            SetActiveIfChanged(_icon.gameObject, hasIcon);
            Color targetColor = mainColor;
            float damp = 1f;
            damp *= _simpleButton.IsSelected ? 1f : 0.75f;
            damp *= _simpleButton.IsHovered ? 1f + hoverMult * 0.125f : 1f;
            damp *= _submitPulseLerp.RemapPercent(1f, 1.125f, false);
            damp *= (canAfford || isUnlocked) ? 1f : 0.675f;
            damp.Clamp01();
            targetColor = targetColor.SetSV(targetColor.GetSaturation() * damp, targetColor.GetValue() * damp);
            _icon.color = _icon.color.Lerp(targetColor, lerpSpeed * Time.deltaTime);
            float targetScale = _simpleButton.IsSelected ? 1f : 0.9f;
            targetScale *= _simpleButton.IsHovered ? 1 + (0.1f * hoverMult) : 1f;
            targetScale *= scaleMult.Remap(1f, 2f, 1f, 1.5f);
            _iconTransform.localScale = _iconTransform.localScale.Lerp(Vector3.one * targetScale, lerpSpeed * Time.deltaTime);

            Vector3 targetP = _iconTransform.localPosition;
            targetP.y = 0f;
            float rise = 4f;
            targetP.y += _submitPulseLerp.RemapPercent(0f, 2f * rise, false);
            targetP.y += _simpleButton.IsSelected ? rise : 0f;
            targetP.y += _simpleButton.IsHovered ? hoverMult * rise : 0f;
            _iconTransform.localPosition = _iconTransform.localPosition.Lerp(targetP, lerpSpeed * Time.deltaTime);
        }

        // Scale
        {
            float targetScale = isUnlocked ? 0.75f : 1f;
            targetScale *= _simpleButton.IsSelected ? 1.25f : 0.9f;
            targetScale *= _simpleButton.IsHovered ? 1 + (0.125f * hoverMult) : 1f;
            targetScale *= scaleMult;
            var scalingTransform = _scalingTransform;
            scalingTransform.localScale = scalingTransform.localScale.Lerp(Vector3.one * targetScale, lerpSpeed * Time.deltaTime);
        }

        // Cost
        {
            bool usesRelics = NodeData.RelicCost > 0;
            int cost = usesRelics ? NodeData.RelicCost : NodeData.GemCost;
            SetActiveIfChanged(_relicIcon.gameObject, usesRelics);
            SetActiveIfChanged(_gemIcon.gameObject, !usesRelics);
            if (!_costInitialized || _lastCost != cost)
            {
                _costText.text = $"-{cost}";
                _lastCost = cost;
                _costInitialized = true;
            }

            float lerp = 1.5f * lerpSpeed;
            float targetAlpha = (_simpleButton.IsSelected ? 1f : (_simpleButton.IsHovered ? 0.75f : 0f));
            if (isUnlocked) targetAlpha = 0f;
            _costCGroup.alpha = _costCGroup.alpha.Lerp(targetAlpha, lerp * Time.deltaTime);
            float targetScale = _simpleButton.IsSelected ? 1f : (_simpleButton.IsHovered ? 0.75f : 0.5f);
            targetScale *= scaleMult;
            if (isUnlocked) targetScale = 1.5f;
            if (!canAfford) targetScale *= 0.75f;
            _costTransform.localScale = _costTransform.localScale.Lerp(Vector3.one * targetScale, lerp * Time.deltaTime);

            Color targetColor = (canAfford || isUnlocked) ? Color.white : CantAffordColor.Lerp(Color.white, 0.125f);
            _costText.color = _costText.color.Lerp(targetColor, lerpSpeed * Time.deltaTime);
        }

        // Frame
        {
            _frame.color = _frame.color.Lerp(GetFrameColor(isUnlocked, canAfford, mainColor), lerpSpeed * Time.deltaTime);

            float targetScale = _simpleButton.IsSelected ? 1.05f : 1f;
            targetScale *= _simpleButton.IsHovered ? 1 + (0.05f * hoverMult) : 1f;
            //targetScale *= scaleMult;
            targetScale = targetScale.Remap(1f, 2f, 1f, 1.25f);
            _frameTransform.localScale = _frameTransform.localScale.Lerp(Vector3.one * targetScale, lerpSpeed * Time.deltaTime);
        }

        // BG
        {
            Color targetColor = _baseBgColor;
            float lerp = 0;
            if (_simpleButton.IsSelected) lerp += 0.1f;
            if (_simpleButton.IsHovered) lerp += 0.1f * hoverMult;
            lerp += _submitPulseLerp.RemapPercent(0f, 0.05f);
            targetColor = targetColor.Lerp(Color.white, lerp);
            targetColor = targetColor.Lerp(mainColor, 0.125f);
            _bg.color = _bg.color.Lerp(targetColor, lerpSpeed * Time.deltaTime);
        }
    }

    Color GetFrameColor(bool isUnlocked, bool canAfford, Color mainColor)
    {
        return isUnlocked ? UnlockedColor :
            (canAfford ? Color.white.Lerp(mainColor, 0.25f) : CantAffordColor);
    }

    static void SetActiveIfChanged(GameObject obj, bool active)
    {
        if (obj.activeSelf != active) obj.SetActive(active);
    }

    readonly List<LineRenderer> _lineRends = new();

    private void LateUpdate()
    {
        for (int i = 0; i < _lineRends.Count && i < Children.Count; i++)
        {
            var lineRend = _lineRends[i];
            if (!lineRend || !lineRend.enabled || !lineRend.gameObject.activeInHierarchy || !Children[i]) continue;
            UpdateLinePositions(lineRend, Children[i]);
        }
    }

    void UpdateLinePositions(LineRenderer lineRend, UnlockNodeButton childNode)
    {
        Vector3 offset = Vector3.back * 50f;
        Vector3 start = transform.position + offset;
        Vector3 end = childNode.transform.position.SetZ(transform.position.z) + offset;

        // Keep editor previews attached when moving the tree outside Play Mode.
        if (!lineRend.useWorldSpace)
        {
            start = lineRend.transform.InverseTransformPoint(start);
            end = lineRend.transform.InverseTransformPoint(end);
        }

        lineRend.SetPosition(0, start);
        lineRend.SetPosition(1, end);
    }

    void UpdateLines()
    {
        GetComponentsInChildren(true, _lineRends);

        var childNodes = Children;
        childNodes.RemoveAll(x => x == null);

        for (int childIndex = 0; childIndex < childNodes.Count; childIndex++)
        {
            var childNode = childNodes[childIndex];
            LineRenderer lineRend = null;
            if (_lineRends.Count > childIndex)
            {
                lineRend = _lineRends[childIndex];
            }
            else
            {
                lineRend = new GameObject($"Line Rend {childIndex}").AddComponent<LineRenderer>();
                lineRend.gameObject.AddComponent<LineCanvasAlpha>();
                lineRend.transform.SetParent(transform);
                _lineRends.Add(lineRend);
            }

            lineRend.enabled = true;
            lineRend.sortingOrder = 2;
            lineRend.transform.localPosition = Vector3.zero;
            lineRend.widthMultiplier = 0.15f;
            lineRend.sharedMaterial = Canvas.GetDefaultCanvasMaterial();
            lineRend.positionCount = 2;
            lineRend.useWorldSpace = Application.isPlaying;
            UpdateLinePositions(lineRend, childNode);
            lineRend.startColor = Color.white.Lerp(_mainColor, 0.25f);// Color.white.Lerp(_mainColor, 0.25f);
            lineRend.endColor = Color.white.Lerp(childNode._mainColor, 0.25f); ;// Color.white.Lerp(childNode._mainColor, 0.25f);

            SetActiveIfChanged(lineRend.gameObject, (IsUnlocked() && childNode.IsRevealed()) || !Application.isPlaying);
        }

        // Remove excess lines
        while (_lineRends.Count > childNodes.Count)
        {
            int last = _lineRends.Count - 1;
            GameObject excess = _lineRends[last].gameObject;
            if (Application.isPlaying)
            {
                excess.SetActive(false);
                excess.transform.SetParent(null);
                Destroy(excess);
            }
            else DestroyImmediate(excess);
            _lineRends.RemoveAt(last);
        }
    }
    #endregion
}

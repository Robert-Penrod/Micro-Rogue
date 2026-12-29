using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
public class CharacterSelectMenu : SimpleMenu
{
    [SerializeField] SimpleMenu _mapMenu;
    [SerializeField] Actor _defaultHero;
    [SerializeField] CharacterButton _buttonPrefab;
    [SerializeField] StartButton _nextButton;
    public event System.Action<CharacterButton, string> InfoChanged;
    [SerializeField, Min(1)] int _columns = 7;

    public IReadOnlyList<Actor> Actors { get; private set; }
    public Actor SelectedActor { get; private set; }

    readonly Dictionary<Player, Actor> _choices = new();
    readonly HashSet<Player> _lockedIn = new();
    int _choiceFrame = -1;
    readonly List<Player> _roster = new();
    readonly List<CharacterButton> _buttons = new();
    const string SelectionKey = "SelectedCharacter";
    CharacterButton _openingChoice;
    CharacterButton _previewButton;
    int _openedFrame;

    protected override void Awake()
    {
        if (!Application.IsPlaying(gameObject)) return;
        base.Awake();
        HandleEscape = false; // StartButton routes Back for P1.
        OnOpenChanged += open =>
        {
            if (open) OpenGrid();
            else
            {
                if (PlayerManager.I) PlayerManager.I.SetUIOwner(null);
                _nextButton.SetCharacterMenu(null, true);
            }
        };
    }

    protected override void Start()
    {
        if (Application.IsPlaying(gameObject)) base.Start();
    }

    protected override void Update()
    {
        if (Application.IsPlaying(gameObject)) base.Update();
    }

#if UNITY_EDITOR
    GameObject _preview;

    void OnEnable()
    {
        if (Application.IsPlaying(gameObject)) return;
        EditorApplication.projectChanged += QueuePreview;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        QueuePreview();
    }

    void OnDisable()
    {
        EditorApplication.projectChanged -= QueuePreview;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.delayCall -= RefreshPreview;
        ClearPreview();
    }

    void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode) ClearPreview();
        if (state == PlayModeStateChange.EnteredEditMode) QueuePreview();
    }

    void OnValidate() => QueuePreview();

    void QueuePreview()
    {
        EditorApplication.delayCall -= RefreshPreview;
        EditorApplication.delayCall += RefreshPreview;
    }

    [ContextMenu("Refresh Character Preview")]
    void RefreshPreview()
    {
        if (!this || !isActiveAndEnabled || EditorApplication.isPlayingOrWillChangePlaymode ||
            !gameObject.scene.isLoaded) return;

        ClearPreview();
        if (!_buttonPrefab) return;

        _preview = new GameObject("Character Grid (Preview)", typeof(RectTransform));
        _preview.hideFlags = HideFlags.DontSave;
        _preview.transform.SetParent(transform, false);
        PopulateGrid(_preview.transform, true);
    }

    void ClearPreview()
    {
        if (_preview) DestroyImmediate(_preview);
    }
#endif

    void LateUpdate()
    {
        if (!Application.IsPlaying(gameObject) || !IsOpen) return;

        var events = EventSystem.current;
        if (!events) return;
        var selected = events.currentSelectedGameObject;
        if (_openingChoice && (!selected || !selected.activeInHierarchy ||
            (Time.frameCount == _openedFrame && !selected.transform.IsChildOf(transform))))
            events.SetSelectedGameObject(_openingChoice.gameObject);

        var players = PlayerManager.I ? PlayerManager.I.PlayerList : null;
        bool refresh = players != null && RosterChanged(players);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (PlayerManager.MenuDevice(UnityEngine.InputSystem.Keyboard.current)?.bKey.wasPressedThisFrame == true && events.currentSelectedGameObject &&
            events.currentSelectedGameObject.TryGetComponent<CharacterButton>(out var entryToReveal) &&
            entryToReveal.isActiveAndEnabled && _buttons.Contains(entryToReveal) && !entryToReveal.IsShown)
        {
            Player.PlayerData.RevealCharacter(entryToReveal.Character.GetName());
            PlayerPrefs.Save();
            refresh = true;
        }
#endif
        if (refresh)
        {
            RefreshStates(_buttons);
            if (_openingChoice && NextPlayer() && events.currentSelectedGameObject == _nextButton.gameObject)
                events.SetSelectedGameObject(_openingChoice.gameObject);
            var focus = events.currentSelectedGameObject;
            if (focus && focus.TryGetComponent<CharacterButton>(out var current))
                InfoChanged?.Invoke(current, null);
        }

        UpdatePlayerLabel(events.currentSelectedGameObject);
        int gems = Player.PlayerData.Gems;
        int relics = Player.PlayerData.Relics;
        foreach (var entry in _buttons)
            entry.UpdateGraphics(gems, relics);
    }

    void UpdatePlayerLabel(GameObject focus)
    {
        CharacterButton target = null;
        if (focus && focus.TryGetComponent<CharacterButton>(out var entry) && _buttons.Contains(entry))
            target = entry;
        if (target == _previewButton) return;
        if (_previewButton) _previewButton.ShowPlayerLabel(_previewButton.PlayerLabel);
        _previewButton = target;
        if (!target) return;

        var picking = NextPlayer();
        if (!picking) return;
        string labels = string.Empty;
        for (int i = 0; i < _roster.Count; i++)
        {
            var player = _roster[i];
            if (player != picking && !(_lockedIn.Contains(player) &&
                _choices.TryGetValue(player, out var choice) && choice == target.Character)) continue;
            if (labels.Length > 0) labels += " ";
            labels += $"P{i + 1}";
        }
        target.ShowPlayerLabel(labels);
    }

    void OpenGrid()
    {
        _openedFrame = Time.frameCount;
        _lockedIn.Clear();
        if (_buttons.Count == 0) PopulateGrid(transform, false);
        else RefreshStates(_buttons);
        var saved = PlayerPrefs.GetString(SelectionKey, string.Empty);
        _openingChoice = _buttons.Find(b => b.IsUnlocked && b.Character.GetName() == saved)
            ?? _buttons.Find(b => b.Character == _defaultHero && b.IsUnlocked)
            ?? _buttons.Find(b => b.IsUnlocked);
        if (_openingChoice && EventSystem.current)
            EventSystem.current.SetSelectedGameObject(_openingChoice.gameObject);
    }

    bool RosterChanged(List<Player> players)
    {
        if (players.Count != _roster.Count) return true;
        for (int i = 0; i < players.Count; i++)
            if (players[i] != _roster[i]) return true;
        return false;
    }

    Player NextPlayer()
    {
        if (!PlayerManager.I) return null;
        foreach (var player in PlayerManager.I.PlayerList)
            if (player && !_lockedIn.Contains(player)) return player;
        return null;
    }

    void RefreshStates(List<CharacterButton> buttons)
    {
        _previewButton = null;
        // The edit-mode preview and early menu opens can precede QuestManager.Awake.
        var questManager = QuestManager.I;
        if (!questManager) questManager = FindFirstObjectByType<QuestManager>(FindObjectsInactive.Include);
        var shown = new HashSet<string>(Player.PlayerData.GetRevealedCharacterList(), System.StringComparer.OrdinalIgnoreCase);
        var unlocked = new HashSet<string>(Player.PlayerData.GetUnlockedCharacterList(), System.StringComparer.OrdinalIgnoreCase);
        if (_prevMenu)
        {
            foreach (var node in _prevMenu.GetComponentsInChildren<UnlockNodeButton>(true))
            {
                var actor = node.NodeData?.UnlockedCharacter;
                if (actor && node.IsUnlocked()) unlocked.Add(actor.GetName());
            }
        }
        if (!SelectedActor || !unlocked.Contains(SelectedActor.GetName())) SelectedActor = _defaultHero;
        // Match the player numbering used in the HUD, including shared characters.
        var labels = new Dictionary<Actor, string>();
        if (Application.IsPlaying(gameObject) && PlayerManager.I)
        {
            var players = PlayerManager.I.PlayerList;
            foreach (var previous in _roster)
                if (!players.Contains(previous))
                {
                    _choices.Remove(previous);
                    _lockedIn.Remove(previous);
                }
            _roster.Clear();
            _roster.AddRange(players);
            for (int i = 0; i < players.Count; i++)
            {
                var player = players[i];
                if (!player || !_lockedIn.Contains(player)) continue;
                if (!_choices.TryGetValue(player, out var choice) || !choice ||
                    (choice != _defaultHero && !unlocked.Contains(choice.GetName())))
                {
                    _lockedIn.Remove(player);
                    continue;
                }
                string tag = $"P{i + 1}";
                labels[choice] = labels.TryGetValue(choice, out var existing) ? existing + " " + tag : tag;
            }
        }
        if (Application.IsPlaying(gameObject) && IsOpen)
        {
            var next = NextPlayer();
            if (PlayerManager.I) PlayerManager.I.SetUIOwner(next);
            _nextButton.SetCharacterMenu(this, !next && _roster.Count > 0);
        }
        foreach (var entry in buttons)
        {
            string name = entry.Character.GetName();
            labels.TryGetValue(entry.Character, out var playerLabel);
            float progress = questManager ? questManager.GetRevealProgress(name) : 0f;
            entry.RefreshState(shown.Contains(name), unlocked.Contains(name), playerLabel, progress);
        }
    }

    static int CharacterPriority(string name)
    {
        switch (name.ToLowerInvariant())
        {
            case "hero": return 0;
            case "knight": return 1;
            case "rogue": return 2;
            case "mage": return 3;
            default: return 4;
        }
    }

    void PopulateGrid(Transform parent, bool preview)
    {
        var buttons = preview ? new List<CharacterButton>() : _buttons;
        var actors = new List<Actor>(Resources.LoadAll<Actor>("Actor"));
        // Only the boss resource folder determines menu grouping and currency.
        var bosses = new HashSet<Actor>(Resources.LoadAll<Actor>("Actor/Boss"));
        bool IsBoss(Actor actor) => bosses.Contains(actor);

        actors.Sort((a, b) =>
        {
            int order = CharacterPriority(a.GetName()).CompareTo(CharacterPriority(b.GetName()));
            if (order == 0) order = IsBoss(a).CompareTo(IsBoss(b));
            if (order == 0) order = a.Tier.CompareTo(b.Tier);
            if (order == 0) order = a.Difficulty.CompareTo(b.Difficulty);
            if (order == 0) order = a.RarityMult.CompareTo(b.RarityMult);
            return order != 0 ? order : string.CompareOrdinal(a.GetName(), b.GetName());
        });
        if (_defaultHero)
        {
            actors.Remove(_defaultHero);
            actors.Insert(0, _defaultHero);
        }
        Actors = actors;
        if (actors.Count == 0)
        {
            Debug.LogWarning("No Actor prefabs found in Resources/Actor.", this);
            return;
        }

        int columns = Mathf.Clamp(_columns, 1, actors.Count);
        int rows = Mathf.CeilToInt(actors.Count / (float)columns);
        float pitch = Mathf.Min(((RectTransform)_buttonPrefab.transform).sizeDelta.x, 432f / rows, 960f / columns);
        for (int i = 0; i < actors.Count; i++)
        {
            Actor actor = actors[i];
            var entry = Instantiate(_buttonPrefab, parent);
            entry.Initialize(actor, IsBoss(actor), actor == _defaultHero);
            entry.Button.KeepSiblingIndex = true;
            var rect = (RectTransform)entry.transform;
            rect.sizeDelta = Vector2.one * pitch;
            rect.anchoredPosition = new Vector2(
                (i % columns - (columns - 1) * 0.5f) * pitch,
                ((rows - 1) * 0.5f - i / columns) * pitch + 24f);

            buttons.Add(entry);
            if (preview) continue;
            var button = entry.GetComponent<Button>();
            button.onClick.AddListener(() => Choose(entry));
        }
        RefreshStates(buttons);
    }

    public string GetStatDifferences(Actor actor)
    {
        var lines = new List<string>();
        if (_defaultHero)
        {
            string stats = StatDifferences(actor.Stats, _defaultHero.Stats);
            if (stats.Length > 0) lines.Add(stats);
        }

        // Actor.Body is initialized in Awake, so read the prefab directly.
        const float maxFlyingDamping = 3f;
        if (actor.TryGetComponent<Rigidbody2D>(out var body) && body.linearDamping <= maxFlyingDamping)
            lines.Add("Flying".Color(Constants.Colors.PositiveStatColor));

        var skills = new List<string>();
        // Attached skills are guaranteed. InnateSkillList holds possible upgrades.
        foreach (var skill in actor.GetComponentsInChildren<Skill>(true))
        {
            string name = skill.Name;
            if (name.EndsWith(" Variant", System.StringComparison.Ordinal))
                name = name.Substring(0, name.Length - " Variant".Length);
            if (!skills.Contains(name)) skills.Add(name);
        }
        if (skills.Count > 0) lines.Add(string.Join(", ", skills).Color("FFD700"));
        return string.Join("\n", lines);
    }

    static readonly ActorStats.ActorStatTypes[] StatTypes =
        (ActorStats.ActorStatTypes[])System.Enum.GetValues(typeof(ActorStats.ActorStatTypes));

    static string StatDifferences(ActorStats stats, ActorStats hero)
    {
        var lines = new List<string>();
        foreach (var type in StatTypes)
        {
            if (type == ActorStats.ActorStatTypes.None) continue;
            var stat = stats.GetStat(type);
            if (stat.BaseValue == 0f &&
                (type == ActorStats.ActorStatTypes.MoveSpeed || type == ActorStats.ActorStatTypes.DodgeRate))
            {
                string message = type == ActorStats.ActorStatTypes.MoveSpeed ? "Cannot Move" : "Cannot Dodge";
                lines.Add(message.Color(Constants.Colors.NegativeStatColor));
                continue;
            }

            float delta = stat.BaseValue - hero.GetStat(type).BaseValue;
            //if (type == ActorStats.ActorStatTypes.MaxHealth && stats != hero) delta += 6f;
            //if (type == ActorStats.ActorStatTypes.MoveSpeed && stats != hero) delta -= 0.2f;
            if (Mathf.Abs(delta) < 0.0005f) continue;

            string label = type == ActorStats.ActorStatTypes.MoveSpeed ? "Speed" : stat.Name;
            var color = delta > 0 ? Constants.Colors.PositiveStatColor : Constants.Colors.NegativeStatColor;
            lines.Add($"{label}: ".Color(Constants.Colors.LabelColorHex) + $"{delta:+ 0.###;- 0.###}".Color(color));
        }
        return string.Join("\n", lines);
    }

    void Choose(CharacterButton entry)
    {
        if (!IsOpen || Time.frameCount == _openedFrame) return;

        if (_choiceFrame == Time.frameCount || !entry.IsShown) return;
        var manager = PlayerManager.I;
        if (!manager || PauseMenu.IsPaused) return;
        if (manager.PlayerList.Count == 0) manager.JoinPlayerByLastInputDevice();
        var player = NextPlayer();
        if (!player || player != manager.CurrentUIOwner) return;
        if (!entry.IsUnlocked)
        {
            if (entry.TryUnlock())
            {
                _previewButton = null;
                InfoChanged?.Invoke(entry, null);
            }
            return;
        }

        _choiceFrame = Time.frameCount;

        var current = _choices.TryGetValue(player, out var choice) ? choice : _defaultHero;
        if (current != entry.Character && !player.SwapActor(entry.Character)) return;
        _choices[player] = entry.Character;
        _lockedIn.Add(player);
        SelectedActor = entry.Character;
        RefreshStates(_buttons);
        PlayerPrefs.SetString(SelectionKey, entry.Character.GetName());
        PlayerPrefs.Save();
    }

    public bool HandleDeselections(MenuDirection undo)
    {
        var manager = PlayerManager.I;
        if (!IsOpen || !manager || PauseMenu.IsPaused || Time.frameCount == _openedFrame ||
            Time.frameCount == _choiceFrame) return false;

        // Collect every undo before handing focus to the first unconfirmed player.
        var current = NextPlayer();
        bool changed = false;
        bool rightClick = Mouse.current?.rightButton.wasPressedThisFrame == true;
        foreach (var player in manager.PlayerList)
        {
            if (!player || !_lockedIn.Contains(player)) continue;
            var pad = PlayerManager.DeviceFor<Gamepad>(player);
            var keys = PlayerManager.DeviceFor<Keyboard>(player);
            if (pad?[undo.gamepad].wasPressedThisFrame == true ||
                (keys != null && (keys.backspaceKey.wasPressedThisFrame || rightClick)))
            {
                _lockedIn.Remove(player);
                changed = true;
            }
        }
        if (!changed) return false;

        _choiceFrame = Time.frameCount;
        RefreshStates(_buttons);
        var next = NextPlayer();
        // Preserve the current cursor if only later players dropped their picks.
        if (next && next != current && _choices.TryGetValue(next, out var actor))
        {
            var entry = _buttons.Find(button => button.Character == actor);
            if (entry && EventSystem.current)
                EventSystem.current.SetSelectedGameObject(entry.gameObject);
        }
        return true;
    }

    public void AdvanceToMap()
    {
        var manager = PlayerManager.I;
        if (!IsOpen || Time.frameCount == _openedFrame || Time.frameCount == _choiceFrame ||
            !manager || manager.PlayerList.Count == 0 || NextPlayer() ||
            manager.CurrentUIOwner != manager.PlayerList[0]) return;

        SetOpen(false);
        _mapMenu.SetOpen(true);
    }
}

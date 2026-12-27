using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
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
    public event System.Action<CharacterButton, string> InfoChanged;
    [SerializeField, Min(1)] int _columns = 7;

    public IReadOnlyList<Actor> Actors { get; private set; }
    public Actor SelectedActor { get; private set; }

    readonly Dictionary<Player, Actor> _choices = new();
    readonly List<Player> _roster = new();
    readonly List<CharacterButton> _buttons = new();
    SimpleButton _hovered;
    Button _focusedButton;
    int _openedFrame;

    protected override void Awake()
    {
        if (!Application.IsPlaying(gameObject)) return;
        base.Awake();
        OnOpen.AddListener(OpenGrid);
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

        var players = PlayerManager.I ? PlayerManager.I.PlayerList : null;
        if (players != null && RosterChanged(players))
        {
            RefreshStates(_buttons);
            var focus = EventSystem.current.currentSelectedGameObject;
            if (focus && focus.TryGetComponent<CharacterButton>(out var current))
                InfoChanged?.Invoke(current, null);
        }

        int gems = Player.PlayerData.Gems;
        int relics = Player.PlayerData.Relics;
        foreach (var entry in _buttons)
            entry.UpdateGraphics(gems, relics);

        // Transfer focus only on a new hover, so keyboard navigation can take over.
        foreach (var entry in _buttons)
        {
            var button = entry.Button;
            if (!button.IsHovered) continue;
            if (_hovered != button)
                EventSystem.current.SetSelectedGameObject(button.gameObject);
            _hovered = button;
            return;
        }
        _hovered = null;
    }

    void OpenGrid()
    {
        _openedFrame = Time.frameCount;
        if (!_focusedButton) PopulateGrid(transform, false);
        else RefreshStates(_buttons);
        EventSystem.current.SetSelectedGameObject(_focusedButton ? _focusedButton.gameObject : gameObject);
    }

    bool RosterChanged(List<Player> players)
    {
        if (players.Count != _roster.Count) return true;
        for (int i = 0; i < players.Count; i++)
            if (players[i] != _roster[i]) return true;
        return false;
    }

    static Player SubmittingPlayer()
    {
        var manager = PlayerManager.I;
        if (!manager || manager.PlayerList.Count == 0) return null;
        foreach (var player in manager.PlayerList)
            if (player && player.Submit != null && player.Submit.WasPressedThisFrame()) return player;
        if (manager.CurrentUIOwner) return manager.CurrentUIOwner;
        foreach (var player in manager.PlayerList)
        {
            if (!player || !player.PlayerInput) continue;
            foreach (var device in player.PlayerInput.devices)
                if (device == manager.LastInputDevice) return player;
        }
        return manager.PlayerList[0];
    }

    void RefreshStates(List<CharacterButton> buttons)
    {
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
                if (!players.Contains(previous)) _choices.Remove(previous);
            _roster.Clear();
            _roster.AddRange(players);
            for (int i = 0; i < players.Count; i++)
            {
                var player = players[i];
                if (!player) continue;
                if (!_choices.TryGetValue(player, out var choice) || !choice || !unlocked.Contains(choice.GetName()))
                    choice = _defaultHero;
                if (!choice) continue;
                string tag = $"P{i + 1}";
                labels[choice] = labels.TryGetValue(choice, out var existing) ? existing + " " + tag : tag;
            }
        }
        if (labels.Count == 0 && SelectedActor) labels[SelectedActor] = "P1";
        foreach (var entry in buttons)
        {
            string name = entry.Character.GetName();
            labels.TryGetValue(entry.Character, out var playerLabel);
            entry.RefreshState(shown.Contains(name), unlocked.Contains(name), playerLabel);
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
            button.onClick.AddListener(() => Choose(entry, button));
            if (i == 0) _focusedButton = button;
        }
        RefreshStates(buttons);
    }

    public string GetStatDifferences(Actor actor) =>
        _defaultHero ? StatDifferences(actor.Stats, _defaultHero.Stats) : string.Empty;

    static readonly ActorStats.ActorStatTypes[] StatTypes =
        (ActorStats.ActorStatTypes[])System.Enum.GetValues(typeof(ActorStats.ActorStatTypes));

    static string StatDifferences(ActorStats stats, ActorStats hero)
    {
        var lines = new List<string>();
        foreach (var type in StatTypes)
        {
            if (type == ActorStats.ActorStatTypes.None) continue;
            var stat = stats.GetStat(type);
            float delta = stat.BaseValue - hero.GetStat(type).BaseValue;
            //if (type == ActorStats.ActorStatTypes.MaxHealth && stats != hero) delta += 6f;
            //if (type == ActorStats.ActorStatTypes.MoveSpeed && stats != hero) delta -= 0.2f;
            if (Mathf.Abs(delta) < 0.0005f) continue;

            string label = type == ActorStats.ActorStatTypes.MoveSpeed ? "Speed" : stat.Name;
            lines.Add($"{label}: {delta:+ 0.###;- 0.###}");
        }
        return string.Join("\n", lines);
    }

    void Choose(CharacterButton entry, Button button)
    {
        if (!IsOpen || Time.frameCount == _openedFrame) return;

        if (!entry.IsShown) return;
        if (!entry.IsUnlocked)
        {
            bool unlocked = entry.TryUnlock();
            string message = unlocked ? null : entry.UsesRelics ? "Not enough relics" : "Not enough gems";
            InfoChanged?.Invoke(entry, message);
            return;
        }

        var player = SubmittingPlayer();
        if (!player && PlayerManager.I && PlayerManager.I.PlayerList.Count == 0)
        {
            PlayerManager.I.JoinPlayerByLastInputDevice();
            player = SubmittingPlayer();
        }
        if (!player) return;

        var current = _choices.TryGetValue(player, out var choice) ? choice : _defaultHero;
        if (current != entry.Character && !player.SwapActor(entry.Character)) return;
        _choices[player] = entry.Character;
        SelectedActor = entry.Character;
        RefreshStates(_buttons);
        _focusedButton = button;
        SetOpen(false);
        _mapMenu.SetOpen(true);
    }
}

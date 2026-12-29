using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public class UpgradeGridProgress : Singleton<UpgradeGridProgress>
{
    [SerializeField] UnlockNodeButton _root;
    public UnlockNodeButton Root => _root;

    public static event Action Ready;

    const string SelectionKey = "SelectedUpgradeNode";
    SimpleMenu _menu;
    bool _selectionChanged;

    protected override void Awake()
    {
        base.Awake();
        if (I != this) return;
        _menu = GetComponent<SimpleMenu>();
        _menu.OnOpenChanged += OnMenuChanged;
        Ready?.Invoke();
    }

    void Start()
    {
        EventSystemSingleton.I.OnSelectionChange += RememberSelection;
    }

    void OnDestroy()
    {
        if (_menu) _menu.OnOpenChanged -= OnMenuChanged;
        if (EventSystemSingleton.I)
            EventSystemSingleton.I.OnSelectionChange -= RememberSelection;
    }

    void OnMenuChanged(bool open)
    {
        if (!open)
        {
            // Flush once when leaving the grid instead of writing to disk on every move.
            if (_selectionChanged) PlayerPrefs.Save();
            _selectionChanged = false;
            return;
        }

        if (!EventSystem.current || !PlayerPrefs.HasKey(SelectionKey)) return;
        string savedId = PlayerPrefs.GetString(SelectionKey);
        var target = _root;
        foreach (var node in GetComponentsInChildren<UnlockNodeButton>())
        {
            if (!node.isActiveAndEnabled || !node.IsRevealed() || node.GetNodeId() != savedId) continue;
            target = node;
            break;
        }
        if (target) EventSystem.current.SetSelectedGameObject(target.gameObject);
    }

    void RememberSelection()
    {
        if (!_menu.IsOpen || !EventSystem.current) return;
        var selected = EventSystem.current.currentSelectedGameObject;
        if (!selected || !selected.transform.IsChildOf(transform) ||
            !selected.TryGetComponent<UnlockNodeButton>(out var node) || !node.IsRevealed()) return;

        string id = node.GetNodeId();
        if (PlayerPrefs.HasKey(SelectionKey) && PlayerPrefs.GetString(SelectionKey) == id) return;
        PlayerPrefs.SetString(SelectionKey, id);
        _selectionChanged = true;
    }

    public float GetPercentageUnlocked() => GetPercentageUnlocked(null);

    // Hybrid skills contribute to each of their positive stats.
    public float GetPercentageStrUnlocked() => GetPercentageUnlocked(node => Stats(node)?.Str > 0);
    public float GetPercentageDexUnlocked() => GetPercentageUnlocked(node => Stats(node)?.Dex > 0);
    public float GetPercentageIntUnlocked() => GetPercentageUnlocked(node => Stats(node)?.Int > 0);

    static SkillStats Stats(UnlockNodeButton node)
    {
        var skill = node.NodeData?.UnlockedSkill;
        return skill != null ? skill.Stats : null;
    }

    // Includes hidden nodes and the root. Returns 0f to 1f, or zero for an empty group.
    public float GetPercentageUnlocked(Predicate<UnlockNodeButton> include)
    {
        var visited = new HashSet<UnlockNodeButton>();
        var pending = new Stack<UnlockNodeButton>();
        pending.Push(_root);
        int total = 0, unlocked = 0;

        while (pending.Count > 0)
        {
            var node = pending.Pop();
            if (node == null || !visited.Add(node)) continue;

            if (node.Children != null)
                foreach (var child in node.Children)
                    pending.Push(child);

            if (include != null && !include(node)) continue;
            total++;
            if (node.IsUnlocked()) unlocked++;
        }

        return total == 0 ? 0f : (float)unlocked / total;
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class UpgradeGridProgress : Singleton<UpgradeGridProgress>
{
    [SerializeField] UnlockNodeButton _root;
    public UnlockNodeButton Root => _root;

    public static event Action Ready;

    protected override void Awake()
    {
        base.Awake();
        if (I == this) Ready?.Invoke();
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

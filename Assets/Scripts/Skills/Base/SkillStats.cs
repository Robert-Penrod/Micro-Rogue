using Kryz.Stats;
using Sirenix.OdinInspector;
using System;
using UnityEngine;
using Random = UnityEngine.Random;

[System.Serializable]
public class SkillStats
{
    public enum SkillStatTypes { None = 0, Damage = 10, Elemental = 9, Pyro = 11, Frost = 12, Static = 13, RandomDamage = 15, CritChance = 16, Rate = 20, Count = 30, Duration = 40, Speed = 50, Size = 60, Pierce = 70, Knockback = 80, Lunge = 90, Potency = 100, Looting = 110}

    [HorizontalGroup("Stats")]
    [VerticalGroup("Stats/Left")] public int Str;
    [VerticalGroup("Stats/Left")] public int Dex;
    [VerticalGroup("Stats/Left")] public int Int;

    [VerticalGroup("Stats/Right")] public Stat Damage = new("Damage");
    [VerticalGroup("Stats/Right")] public Stat Elemental = new("Elemental", 1f);
    [VerticalGroup("Stats/Right")] public Stat Pyro = new("Pyro");
    [VerticalGroup("Stats/Right")] public Stat Frost = new("Frost");
    [VerticalGroup("Stats/Right")] public Stat Static = new("Static");
    [VerticalGroup("Stats/Right")] public Stat RandomDamage = new("Random Damage");
    [VerticalGroup("Stats/Right")] public Stat CritChance = new("Crit Chance");
    [VerticalGroup("Stats/Right")] public Stat Rate = new("Rate", unit: "/s");
    [VerticalGroup("Stats/Right")] public Stat Count = new("Count", minVal: 0);
    [VerticalGroup("Stats/Right")] public Stat Duration = new("Duration");
    [VerticalGroup("Stats/Right")] public Stat Speed = new("Speed");
    [VerticalGroup("Stats/Right")] public Stat Size = new("Size", "%");
    [VerticalGroup("Stats/Right")] public Stat Pierce = new("Pierce");
    [VerticalGroup("Stats/Right")] public Stat Knockback = new("Knockback");
    [VerticalGroup("Stats/Right")] public Stat Lunge = new("Lunge");
    [VerticalGroup("Stats/Right")] public Stat Potency = new("Potency", "%");
    [VerticalGroup("Stats/Right")] public Stat Looting = new("Looting", 1f);
    public float HitboxDelay => Constants.SkillStats.HitboxDelay;

    public void Init()
    {
        Rate._minVal = Damage.BaseValue > 0 ? 0.03f : 0.01f;
    }

    public float CalculateDamageValue()
    {
        float damage = Damage.Value;
        if(RandomDamage.Value != 0) damage += Random.Range(0f, 0.9f + RandomDamage.Value);
        float fractionalDamage = damage - (int)damage;
        if (Random.value < fractionalDamage) damage++;
        return damage;
    }

    public bool RollForCrit()
    {
        Utils.RandomSeed();
        return Random.value < (CritChance.Value + 0.05f);
    }

    internal Stat GetSkillStat(SkillStatTypes statName)
    {
        switch (statName)
        {
            case SkillStatTypes.Damage:
                return Damage;
            case SkillStatTypes.RandomDamage:
                return RandomDamage;
            case SkillStatTypes.CritChance:
                return CritChance;
            case SkillStatTypes.Rate:
                return Rate;
            case SkillStatTypes.Count:
                return Count;
            case SkillStatTypes.Duration:
                return Duration;
            case SkillStatTypes.Speed:
                return Speed;
            case SkillStatTypes.Size:
                return Size;
            case SkillStatTypes.Pierce:
                return Pierce;
            case SkillStatTypes.Knockback:
                return Knockback;
            case SkillStatTypes.Lunge:
                return Lunge;
            case SkillStatTypes.Potency:
                return Potency;
            case SkillStatTypes.Looting:
                return Looting;
            case SkillStatTypes.Pyro:
                return Pyro;
            case SkillStatTypes.Frost:
                return Frost;
            case SkillStatTypes.Static:
                return Static;
            case SkillStatTypes.Elemental:
                return Elemental;
            default:
                return null;
        }
    }
}

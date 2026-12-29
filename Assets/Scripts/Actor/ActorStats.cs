using Kryz.Stats;
using System;
using UnityEngine;

[System.Serializable]
public class ActorStats
{
    public enum ActorStatTypes { None = 0, MaxHealth = 10, Shield = 11, Damage = 15, SkillRate = 17, StrRate = 18, DexRate = 19, IntRate = 21, MoveSpeed = 20, DodgeRate = 30, Defense = 40, Evasion = 50, PyroResist = 60, FrostResist = 61, StaticResist = 62 }

    [SerializeField] int _health;
    public int Health
    {
        get
        {
            return _health;
        }
        set => SetHealth(value);
    }

    public event Action<Skill> OnHealthDepleted;

    internal void SetHealth(int value, Skill sourceSkill = null)
    {
        if (value == _health) return;
        int oldHealth = _health;
        _health = value;
        if (_health <= 0) OnHealthDepleted?.Invoke(sourceSkill);
        OnHealthChanged?.Invoke(_health, _health - oldHealth);
    }

    public int Str;
    public int Dex;
    public int Int;

    public Stat HealthMax = new Stat("Max Health", 0, true, unit: "hp");
    public Stat ShieldMax = new Stat("Shield", 0, true);
    public float Shield { get; private set; }

    public int ShieldCapacity => Math.Max(0, (int)ShieldMax.Value);

    public void FillShield() => Shield = ShieldCapacity;

    public void RechargeShield(float deltaTime)
    {
        Shield = Math.Min(ShieldCapacity, Shield + deltaTime);
    }

    public int AbsorbDamage(int damage)
    {
        Shield = Math.Min(Shield, ShieldCapacity);
        // Keep partial recharge until it can absorb a whole hit point.
        int absorbed = Math.Min((int)Shield, Math.Max(0, damage));
        Shield -= absorbed;
        return absorbed;
    }

    public Stat MoveSpeed = new Stat("Move Speed", 0, unit: "m/s");
    public Stat DodgeRate = new Stat("Dodge Rate", 0, positiveDir: -1, unit: "s");
    public Stat Defense = new Stat("Defense", 0);
    public Stat Evasion = new Stat("Evasion", 0);
    public Stat PyroResist = new Stat("Pyro Resist", 0);
    public Stat FrostResist = new Stat("Frost Resist", 0);
    public Stat StaticResist = new Stat("Static Resist", 0);

    public Stat Damage = new Stat("Damage");
    public Stat SkillRate = new Stat("Skill Rate", 1f);
    public Stat strRate = new Stat("Str Rate", 1f);
    public Stat dexRate = new Stat("Dex Rate", 1f);
    public Stat intRate = new Stat("Int Rate", 1f);

    public static string GetUnits(ActorStatTypes type)
    {
        return type switch
        {
           ActorStatTypes.MaxHealth => "hp",
           ActorStatTypes.MoveSpeed => "m/s",
           ActorStatTypes.DodgeRate => "s",
           ActorStatTypes.SkillRate => "/s",
           ActorStatTypes.StrRate => "/s",
           ActorStatTypes.DexRate => "/s",
           ActorStatTypes.IntRate => "/s",
            _ => "",
        };
    }

    /// <summary>
    /// ?.Invoke(newHealth, delta)
    /// </summary>
    public Action<float, float> OnHealthChanged;

    public void SetHealthPercent(float newPercent) 
    {
        //Debug.Log($"SetHealthPercent({newPercent}) => Health = {HealthMax.Value} * {newPercent}");
        Health = (int)((int)HealthMax.Value * newPercent); 
    }
    public float HealthPercent => (float)Health / (int)HealthMax.Value;

    public void AddArchetypeStats(int str, int dex, int intel)
    {
        this.Str += str;
        this.Dex += dex;
        this.Int += intel;
    }

    public Stat GetStat(ActorStatTypes actorStatName)
    {
        switch (actorStatName)
        {
            case ActorStatTypes.MaxHealth:
                return HealthMax;
            case ActorStatTypes.Shield:
                return ShieldMax;
            case ActorStatTypes.Damage:
                return Damage;
            case ActorStatTypes.MoveSpeed:
                return MoveSpeed;
            case ActorStatTypes.DodgeRate:
                return DodgeRate;
            case ActorStatTypes.Defense:
                return Defense;
            case ActorStatTypes.Evasion:
                return Evasion;
            case ActorStatTypes.PyroResist:
                return PyroResist;
            case ActorStatTypes.FrostResist:
                return FrostResist;
            case ActorStatTypes.StaticResist:
                return StaticResist;
            case ActorStatTypes.SkillRate:
                return SkillRate;
            case ActorStatTypes.StrRate:
                return strRate;
            case ActorStatTypes.DexRate:
                return dexRate;
            case ActorStatTypes.IntRate:
                return intRate;
            default:
                return null;
        }
    }
}

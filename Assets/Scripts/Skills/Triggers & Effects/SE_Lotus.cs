using Kryz.Stats;
using UnityEngine;

[RequireComponent(typeof(Skill)), DisallowMultipleComponent]
public class SE_Lotus : MonoBehaviour
{
    [SerializeField, Min(0f), Tooltip("Speeds below this value in world units per second count as stationary.")]
    float _speedThreshold = 0.25f;

    Skill _skill;
    Actor _owner;
    StatModifier _bonus;
    Stat _appliedRate;
    ActorSkillSystem _effectOwner;

    public bool IsApplied => _appliedRate != null && _appliedRate.StatModifiers.Contains(_bonus);

    void Awake()
    {
        _skill = GetComponent<Skill>();
        _bonus = new StatModifier(0f, StatModType.PercentAdd, new string[] { "Lotus" }, this, false);
    }

    void OnEnable() => BindOwner();

    void OnTransformParentChanged()
    {
        if (isActiveAndEnabled) BindOwner();
    }

    void BindOwner()
    {
        ClearBonus();
        _owner = GetComponentInParent<Actor>();
    }

    void FixedUpdate()
    {
        if (!_owner || !_owner.Body || _owner.IsInUI || !_skill || !_skill.isActiveAndEnabled
            || _owner.Body.linearVelocity.magnitude >= _speedThreshold)
        {
            ClearBonus();
            return;
        }

        Stat rate = _owner.Stats.SkillRate;
        float amount = _skill.Stats.Potency.Value;
        if (_appliedRate == rate && Mathf.Approximately(_bonus.Value, amount)
            && rate.StatModifiers.Contains(_bonus)) return;

        // Re-add after a Potency upgrade to invalidate the stat's cached value.
        ClearBonus();
        _bonus.Value = amount;
        if (!rate.AddModifier(_bonus)) return;
        _appliedRate = rate;
        _effectOwner = _owner.SkillSystem;
        if (_effectOwner) _effectOwner.SetCombatEffect(this, _skill, 1f);
    }

    void OnDisable() => ClearBonus();

    void ClearBonus()
    {
        if (_effectOwner) _effectOwner.ClearCombatEffect(this);
        _effectOwner = null;
        _appliedRate?.RemoveModifier(_bonus);
        _appliedRate = null;
    }
}

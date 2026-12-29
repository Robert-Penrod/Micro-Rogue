using UnityEngine;

[RequireComponent(typeof(Skill))]
public class ST_Lifesteal : SkillTrigger
{
    Actor _owner;

    void OnEnable()
    {
        _owner = GetComponentInParent<Actor>();
        if (_owner) _owner.OnHit += OnSkillHit;
    }

    void OnDisable()
    {
        if (_owner) _owner.OnHit -= OnSkillHit;
    }

    void OnSkillHit(float damage, Actor target, Skill source)
    {
        if (damage <= 0f || !_owner || !_owner.IsAlive || target == _owner) return;
        if (!source || source.Actor != _owner || _owner.Stats.Health >= _owner.Stats.HealthMax.Value) return;

        float amount = damage * _skill.Stats.Potency.Value;
        if (amount <= 0f) return;

        int heal = Mathf.FloorToInt(amount);
        float fraction = amount - heal;
        if (fraction > 0f && Random.value < fraction) heal++;

        // Trigger the existing symbol effect only when health was restored.
        if (heal > 0 && _owner.Heal(heal, null, _owner) > 0)
            OnTrigger?.Invoke();
    }
}

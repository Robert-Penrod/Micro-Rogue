using Kryz.Stats;
using UnityEngine;

[RequireComponent(typeof(Skill))]
public class SE_FlowSash : MonoBehaviour
{
    [SerializeField] ParticleSystem _flowParticles;
    [SerializeField, Min(0f)] float ambientEmissionRate = 1.5f;
    [SerializeField, Min(0f)] float activeEmissionRate = 9f;

    SpriteRenderer _passiveSprite;
    Skill _skill;
    Actor _owner;
    StatModifier _bonus;
    int _stacks;
    float _emissionTarget, _emissionSpeed;
    float _lastHitTime;
    bool Expired => Time.time >= _lastHitTime + _skill.Stats.Duration.Value;

    void Awake()
    {
        _skill = GetComponent<Skill>();
        _passiveSprite = GetComponentInChildren<SpriteRenderer>(true);
        _bonus = new StatModifier(0f, StatModType.PercentAdd, this);
        if (_flowParticles) _flowParticles.gameObject.SetActive(true);
    }

    void OnEnable()
    {
        _owner = GetComponentInParent<Actor>();
        if (_owner) _owner.OnHit += OnSkillHit;
    }

    void OnSkillHit(float damage, Actor target, Skill source)
    {
        if (damage <= 0f || !source || source.Actor != _owner) return;

        // All stacks share one timer, including hits at the cap.
        int next = Expired ? 1 : _stacks + 1;
        _lastHitTime = Time.time;
        SetStacks(next);
    }

    void SetStacks(int count)
    {
        int cap = Mathf.Max(0, Mathf.FloorToInt(_skill.Stats.Count.Value));
        int stacks = Mathf.Min(count, cap);
        float amount = stacks * _skill.Stats.Potency.Value;
        if (stacks == _stacks && Mathf.Approximately(amount, _bonus.Value)) return;

        // Re-add the same modifier so the stat recalculates its cached value.
        var rate = _owner.Stats.SkillRate;
        if (_stacks > 0) rate.RemoveModifier(_bonus);
        _stacks = stacks;
        _bonus.Value = amount;
        if (_stacks > 0) rate.AddModifier(_bonus);
    }

    void Update()
    {
        // Preserve the icon in prefab and UI previews.
        bool inGame = _owner && !_owner.IsInUI;
        if (_passiveSprite) _passiveSprite.forceRenderingOff = inGame;
        if (!_flowParticles) return;
        if (!inGame)
        {
            if (!_flowParticles.isStopped) StopWind();
            return;
        }

        var emission = _flowParticles.emission;
        if (_flowParticles.isStopped)
        {
            var main = _flowParticles.main;
            main.startColor = GamePaletteManager.I.Palette.GetActorSkillColor(_skill).Alpha(0.75f);
            emission.rateOverTimeMultiplier = ambientEmissionRate;
            _emissionTarget = ambientEmissionRate;
            _flowParticles.Play(false);
        }
        // Active is the one-stack rate. Each extra stack adds the same amount.
        float perStack = activeEmissionRate - ambientEmissionRate;
        float target = Mathf.Max(0f, ambientEmissionRate + _stacks * perStack);
        float current = emission.rateOverTimeMultiplier;
        if (target != _emissionTarget)
        {
            _emissionTarget = target;
            float rampTime = _stacks > 0 ? 0.18f : 0.4f;
            _emissionSpeed = Mathf.Abs(target - current) / rampTime;
        }
        if (current != target)
            emission.rateOverTimeMultiplier = Mathf.MoveTowards(current, target, _emissionSpeed * Time.deltaTime);
    }

    void FixedUpdate()
    {
        if (_stacks == 0 || !_owner) return;
        if (Expired) ClearBonus();
        else SetStacks(_stacks); // Reflect upgrades while Flow is active.
    }

    void OnDisable()
    {
        if (_owner) _owner.OnHit -= OnSkillHit;
        ClearBonus();
        if (_passiveSprite) _passiveSprite.forceRenderingOff = false;
        if (_flowParticles) StopWind();
    }

    void StopWind()
    {
        _flowParticles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        var emission = _flowParticles.emission;
        emission.rateOverTimeMultiplier = ambientEmissionRate;
    }

    void ClearBonus()
    {
        if (_owner && _stacks > 0) _owner.Stats.SkillRate.RemoveModifier(_bonus);
        _stacks = 0;
        _bonus.Value = 0f;
    }
}

using UnityEngine;

// Subscribe after SIE_Projectile so its launch sets the body type and spin first.
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(SIE_Projectile))]
public class SIE_Boomerang : SIE
{
    [SerializeField, Min(0f)] float _sideKick = 2.1f;
    [SerializeField, Min(0f)] float _targetPull = 2.5f;
    [SerializeField, Min(0f)] float _targetDrag = 6f;
    [SerializeField, Min(0f)] float _casterPull = 5f;
    [SerializeField, Min(0f)] float _returnDrag = 1.5f;
    [SerializeField, Min(0f)] float _catchDrag = 16f;
    [SerializeField, Min(0f)] float _catchDragRange = 1.8f;
    [SerializeField, Min(0.01f)] float _catchRadius = 0.45f;

    Rigidbody2D _body;
    Actor _target;
    Vector2 _aimPoint;
    float _elapsed, _flightScale, _acceleration, _catchDragRate, _handoffRange, _returnStart;

    protected override void Awake()
    {
        base.Awake();
        _body = GetComponent<Rigidbody2D>();
        _skillInstance.OnActivated += Launch;
    }

    void Launch()
    {
        var skill = _skillInstance.Skill;
        float speed = Mathf.Max(0.01f, skill.Stats.Speed.Value);
        var enemies = skill.Actor.Senses.EnemyActors;
        _target = enemies.Count > 0 ? enemies[0] : null;
        Vector2 forward = transform.up;
        Vector2 origin = transform.position;
        _aimPoint = _target ? (Vector2)_target.transform.position : origin + forward * 7.128f;

        // Reserve time for the return even when the target is far away.
        float range = Mathf.Clamp(Vector2.Distance(origin, _aimPoint), 1f, 10.692f);
        _flightScale = Mathf.Max(Time.fixedDeltaTime, Mathf.Min(range / speed, 0.45f * skill.Stats.Duration.Value));
        _acceleration = range / (_flightScale * _flightScale);
        _catchDragRate = _catchDrag * speed / 2.75f;
        _handoffRange = Mathf.Max(0.65f, 0.15f * range);
        _elapsed = 0f;
        _returnStart = -1f;

        // The standard projectile supplies forward momentum and caster velocity.
        Vector2 side = -Mathf.Sign(_body.angularVelocity) * Vector2.Perpendicular(forward);
        _body.AddForce(_body.mass * speed * _sideKick * side, ForceMode2D.Impulse);
    }

    void FixedUpdate()
    {
        if (_skillInstance.State != SkillInstance.SkillInstanceState.Activated) return;
        var actor = _skillInstance.Skill.Actor;
        if (!actor || !actor.Body) return;

        float dt = Time.fixedDeltaTime;
        float phase = _elapsed / _flightScale;
        _elapsed += dt;
        if (_returnStart < 0f)
        {
            bool lostTarget = false;
            if (!ReferenceEquals(_target, null))
            {
                lostTarget = !_target || !_target.IsAlive || !_target.isActiveAndEnabled;
                if (!lostTarget) _aimPoint = _target.transform.position;
            }

            // Commit to the return once. A fleeing enemy can't extend the chase.
            if (lostTarget || phase >= 0.95f || Vector2.Distance(_aimPoint, _body.position) <= _handoffRange)
                _returnStart = phase;
        }

        float blend = _returnStart < 0f ? 0f : Mathf.SmoothStep(0f, 1f, (phase - _returnStart) / 0.2f);
        Vector2 home = actor.Body.position - _body.position;
        float distance = home.magnitude;
        if (blend >= 0.99f && distance <= _catchRadius)
        {
            _skillInstance.State = SkillInstance.SkillInstanceState.End;
            return;
        }

        // Gradually reduce sideways slip so the initial kick bends into the target.
        float aimDrag = _targetDrag * Mathf.Clamp01(phase * 2f) / _flightScale;
        Vector2 outbound = Attraction(_aimPoint - _body.position, _body.linearVelocity, _targetPull, aimDrag);

        float proximity = Mathf.InverseLerp(_catchRadius + _catchDragRange, _catchRadius, distance);
        float homeDrag = _returnDrag / _flightScale + Mathf.SmoothStep(0f, _catchDragRate, proximity);
        Vector2 inbound = Attraction(home, _body.linearVelocity - actor.Body.linearVelocity, _casterPull, homeDrag);
        _body.AddForce(_body.mass * Vector2.Lerp(outbound, inbound, blend));
    }

    Vector2 Attraction(Vector2 offset, Vector2 velocity, float pull, float drag)
    {
        Vector2 inward = offset.normalized;
        Vector2 tangent = Vector2.Perpendicular(inward);
        float slip = Vector2.Dot(velocity, tangent);
        return inward * (_acceleration * pull) - tangent * (slip * Mathf.Min(drag, 1f / Time.fixedDeltaTime));
    }
}

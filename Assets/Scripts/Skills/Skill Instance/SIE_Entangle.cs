using System.Collections.Generic;
using ManaSprite.EasyPooling;
using UnityEngine;

public class SIE_Entangle : SIE, IPoolable
{
    [SerializeField] SpriteRenderer _sprite = null;
    [SerializeField] Sprite _rootSprite = null;
    [SerializeField, Min(0)] float _flightTime = 1.5f;
    [SerializeField, Min(0)] float _speed = 7f;
    [SerializeField, Min(0)] float _launchSpeed = 10f;
    [SerializeField, Min(0)] float _launchDuration = 0.35f;
    [SerializeField, Min(0)] float _noiseSpeed = 5f;
    [SerializeField, Min(0)] float _noiseFrequency = 4f;

    // Shared across pooled roots, independent of the spawner's clock-based reseeding.
    static readonly System.Random Randomizer = new();
    static float Roll() => (float)Randomizer.NextDouble();

    readonly List<RaycastHit2D> _hits = new();
    BoxCollider2D _patch;
    Rigidbody2D _body;
    SIE_A_Duration _duration;
    Sprite _vines;
    Actor _target;
    Vector2 _direction;
    Vector3 _patchScale;
    float _remaining, _launchKick, _noiseSeed;
    bool _flying;

    protected override void Awake()
    {
        base.Awake();
        _body = GetComponent<Rigidbody2D>();
        _duration = GetComponent<SIE_A_Duration>();
        _vines = _sprite.sprite;
        _patch = _sprite.GetComponentInParent<BoxCollider2D>(true);
        _skillInstance.OnActivated += Launch;
    }

    public void Initialize()
    {
        _flying = false;
        _target = null;
        _duration.enabled = false;
        _sprite.sprite = _rootSprite;
        _sprite.transform.localRotation = Quaternion.identity;
        _sprite.flipX = false;
        gameObject.SetCollidersEnabled2D(false);
    }

    bool Valid(Actor actor, Actor caster)
    {
        return actor && actor.isActiveAndEnabled && actor.Stats.Health > 0 &&
               actor.IsEnemyOf(caster) && !actor.MoveController.IsDodging;
    }

    void Launch()
    {
        transform.SetParent(null, true);
        _patchScale = transform.localScale;
        transform.localScale *= 0.32f;
        _body.linearVelocity = Vector2.zero;
        _remaining = _flightTime;
        _launchKick = Mathf.Lerp(0.5f, 1f, Roll()) * _launchSpeed * (Roll() < 0.5f ? -1f : 1f);
        _noiseSeed = Roll() * 1000f;
        _flying = true;
        _direction = transform.up;
        var caster = _skillInstance.Skill.Actor;
        int candidates = 0;
        foreach (var enemy in caster.Senses.EnemyActors)
        {
            if (!Valid(enemy, caster)) continue;
            if (Randomizer.Next(++candidates) == 0) _target = enemy;
        }
    }

    void FixedUpdate()
    {
        if (!_flying || _skillInstance.State != SkillInstance.SkillInstanceState.Activated) return;
        var skill = _skillInstance.Skill;
        if (!skill || !skill.Actor)
        {
            Bloom(_body.position);
            return;
        }

        var start = _body.position;
        float step = Mathf.Min(_remaining, Time.fixedDeltaTime);
        float targetDistance = float.PositiveInfinity;
        if (Valid(_target, skill.Actor))
        {
            Vector2 delta = (Vector2)_target.transform.position - start;
            if (delta.sqrMagnitude < 0.0001f)
            {
                Bloom(start, true);
                return;
            }
            _direction = delta.normalized;
            targetDistance = delta.magnitude;
        }

        float elapsed = _flightTime - _remaining;
        float kick = elapsed < _launchDuration ? _launchKick * (1f - elapsed / _launchDuration) : 0f;
        float noise = Mathf.PerlinNoise(_noiseSeed, elapsed * _noiseFrequency) * 2f - 1f;
        // Keep forward speed steady and straighten out on approach.
        float lateral = (kick + noise * _noiseSpeed) * Mathf.Clamp01(targetDistance / 1.5f);
        if (targetDistance <= _speed * step) lateral = 0f;
        var velocity = _direction * _speed + Vector2.Perpendicular(_direction) * lateral;
        var heading = velocity.normalized;
        float distance = Mathf.Min(velocity.magnitude * step, targetDistance);

        // Sweep the entire step so an intervening enemy can intercept the root.
        _body.rotation = Vector2.SignedAngle(Vector2.up, heading);
        Physics2D.CircleCast(start, 0.16f, heading, new ContactFilter2D { useTriggers = true }, _hits, distance);
        foreach (var hit in _hits)
        {
            var actor = hit.collider.GetComponentInParent<Actor>();
            if (!Valid(actor, skill.Actor)) continue;
            Bloom(actor.transform.position, true);
            return;
        }

        var next = start + heading * distance;
        _remaining -= step;
        if (_remaining <= 0) Bloom(next);
        else _body.MovePosition(next);
    }

    void Bloom(Vector2 position, bool hitActor = false)
    {
        _flying = false;
        _target = null;
        transform.localScale = _patchScale;
        if (hitActor && _patch)
        {
            // Scatter inside the short axis so the actor stays covered at any rotation.
            Vector2 size = Vector2.Scale(_patch.size, _patch.transform.lossyScale);
            float radius = 0.4f * Mathf.Min(Mathf.Abs(size.x), Mathf.Abs(size.y));
            float angle = Roll() * 2f * Mathf.PI;
            position += new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (radius * Mathf.Sqrt(Roll()));
        }
        _body.position = position;
        _body.linearVelocity = Vector2.zero;
        _sprite.sprite = _vines;
        // Vary the artwork without rotating the patch hitbox.
        _sprite.transform.localRotation = Quaternion.Euler(0f, 0f, Roll() * 360f);
        _sprite.flipX = Roll() < 0.5f;
        gameObject.SetCollidersEnabled2D(true);
        // Start the full Web lifetime only after the vines open.
        _duration.enabled = true;
    }
}

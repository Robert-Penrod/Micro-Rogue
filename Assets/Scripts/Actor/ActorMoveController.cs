using System;
using UnityEngine;

public class ActorMoveController : MonoBehaviour
{
    public enum MoveTypeEnum { Walk = 0, Hop = 10}
    public MoveTypeEnum MoveType;

    // Move
    public Vector2 MoveDir;

    // Hop
    float _hopTick;

    // Knockback
    public float KnockbackState;

    // Dodge
    [SerializeField] AudioClip _dodgeSound;
    public bool IsDodging => _dodgeTimer > 0f;
    public bool HasIFrames => IsDodging || _extraIFrameTimer > 0f;
    public enum DodgeStyle { Normal, Burrow }
    [SerializeField] DodgeStyle _dodgeStyle;
    [SerializeField, Min(0.01f)] float _dodgeDuration = 0.325f;
    [SerializeField, Min(0f), Tooltip("Zero uses twice the current movement speed.")]
    float _dodgeSpeedOverride;
    [SerializeField, Min(0f)] float _postDodgeGrazeDuration = 0.325f;

    public bool UsesBurrow => _dodgeStyle == DodgeStyle.Burrow;
    public bool IsBurrowing => UsesBurrow && IsDodging;
    public float DodgeProgress => IsDodging ? Mathf.Clamp01(1f - _dodgeTimer / _activeDuration) : 1f;
    public const float BurrowTransition = 0.16f;
    public float BurrowDepth => IsBurrowing
        ? Mathf.SmoothStep(0f, 1f, Mathf.Min(DodgeProgress, 1f - DodgeProgress) / BurrowTransition)
        : 0f;

    float _activeDuration;
    float _dodgeTimer;
    float _extraIFrameTimer;
    public bool IsDodgeCooledDown => DodgeCooldownPercent >= 1f;
    public float DodgeCooldownPercent;
    float _cooldownAtSurface;

    // Show the full recovery effect over the cooldown remaining after a dig.
    public float DodgeVisualProgress => UsesBurrow && !IsDodging && DodgeCooldownPercent < 1f
        ? Mathf.InverseLerp(_cooldownAtSurface, 1f, DodgeCooldownPercent)
        : DodgeCooldownPercent;

    // Reference
    Actor _actor;
    Rigidbody2D _body => _actor.Body;

    float _initDrag;

    // Events
    public Action OnDodge;

    private void Awake()
    {
        _actor = GetComponent<Actor>();
        DodgeCooldownPercent = 1f;

        _initDrag = _body.linearDamping;
        MoveDir = Vector2.zero;
    }

    public void Ctrl_Move(Vector2 moveDir)
    {
        if (!_actor.IsActive)
        {
            moveDir = Vector2.zero;
            return;
        }

        if (IsDodging) return;

        if(moveDir.sqrMagnitude < 0.01f)
        {
            MoveDir = Vector2.zero;
        }
        MoveDir = moveDir;
    }

    public bool Ctrl_Dodge(Vector2 dodgeVector, float dodgeTimeMult = 1f)
    {
        if (!_actor.IsActive) return false;

        // Dodge not cooled down || no move input
        if (DodgeCooldownPercent < 1f) return false;
        if (UsesBurrow)
        {
            if (IsDodging || _actor.IsParalyzed || dodgeVector.sqrMagnitude < 0.01f) return false;
            // Finish an attack already in flight before going underground.
            foreach (var skill in _actor.SkillSystem.ActiveSkillList)
                if (skill != null && skill.SkillInstances.Count > 0) return false;
        }
        else if (MoveDir.sqrMagnitude < 0.01f) return false;

        // no dodge
        if (_actor.Stats.DodgeRate.Value <= 0)
        {
            DodgeCooldownPercent = 1f;
            return false;
        }

        // Dodge data
        _activeDuration = _dodgeDuration * dodgeTimeMult;
        _dodgeTimer = _activeDuration;
        _extraIFrameTimer = _postDodgeGrazeDuration * dodgeTimeMult;
        DodgeCooldownPercent = 0f;
        MoveDir = 2f * dodgeVector.normalized;

        // Camera Shake
        CamShaker.I.Shake(0.2f, 0.3f, MoveDir.normalized);

        // Skill speed dampen
        // todo

        AudioSpawner.PlayAudioWithRandPitch(_dodgeSound, 0.2f, 1f, 1f);

        if(_actor.Pyro > 0)
        {
            _actor.Pyro = (_actor.Pyro -= 0.5f).ClampMin(0f);
            
        }

        // End
        OnDodge?.Invoke();
        return true;
    }

    private void FixedUpdate()
    {
        if (!_actor.IsActive) return;

        if(_actor.IsParalyzed)
        {
            _body.linearVelocity -= 1f * _body.linearVelocity * Time.fixedDeltaTime;
            return;
        }

        // Param
        float hopFactor = 1.25f;

        // Knockback
        if (KnockbackState > 0)
        {
            KnockbackState -= 2f * Time.fixedDeltaTime;
            if (KnockbackState < 0f) KnockbackState = 0f;
        }
        _body.linearDamping = KnockbackState > 0 ? _initDrag * 0.25f : _initDrag;// _actor.KnockbackState.RemapPercent(_initDrag, _initDrag * 0.25f);

        // Dodge
        if (DodgeCooldownPercent < 1f) DodgeCooldownPercent += _actor.Stats.DodgeRate.Value * Time.fixedDeltaTime;
        if(IsDodging)
        {
            _dodgeTimer -= Time.fixedDeltaTime;
            if (UsesBurrow && !IsDodging) _cooldownAtSurface = DodgeCooldownPercent;
        }
        else if(_extraIFrameTimer > 0f)
        {
            _extraIFrameTimer -= Time.fixedDeltaTime;
        }

        // Move
        // MoveDir already includes the 2x dodge multiplier. Burrowers never walk,
        // even if a level bonus increases their movement stat.
        float moveSpeed = UsesBurrow && !IsDodging ? 0f : _actor.Stats.MoveSpeed.Value;
        if (IsDodging && _dodgeSpeedOverride > 0f) moveSpeed = _dodgeSpeedOverride * 0.5f;
        moveSpeed *= _actor.FrostSlowMult;
        if (MoveType == MoveTypeEnum.Walk || IsDodging)
        {
            _body.AddDampForce(moveSpeed * MoveDir * _body.mass);
        }        
        else if(MoveType == MoveTypeEnum.Hop)
        {
            if(_hopTick < 1f) _hopTick += 0.5f * moveSpeed * Time.deltaTime / hopFactor;
            if(_hopTick >= 1f && MoveDir.magnitude > 0.01f)
            {
                _hopTick -= 1f;
                _body.AddDecayForce(hopFactor * 0.25f * moveSpeed * MoveDir.normalized);
                //_body.AddDampForce(hopFactor * 1f * moveSpeed * MoveDir.normalized);
            }
        }
    }

    public void ApplyKnockback(float knockback)
    {
        knockback = knockback.Abs();
        knockback /= (1f + KnockbackState);
        KnockbackState += knockback;
        _body.linearDamping = KnockbackState > 0 ? _initDrag * 0.25f : _initDrag;
    }
}

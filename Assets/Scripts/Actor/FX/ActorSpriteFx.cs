using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class ActorSpriteFx : MonoBehaviour
{
    Actor _actor;
    SpriteRenderer _spriteRend;
    Color? _initColor = null;

    private void Awake()
    {
        _actor = GetComponentInParent<Actor>();
        _spriteRend = GetComponent<SpriteRenderer>();
        _surfacePosition = transform.localPosition;

        _actor.Stats.OnHealthChanged += (float newHp, float deltaHp) =>
        {
            if(deltaHp < 0)
            {
                BleedPulse();
            }
        };
    }

    private void Start()
    {
        if (_actor.MoveController.UsesBurrow && _actor.SkillSystem != null)
        {
            _skills = _actor.SkillSystem.transform;
            _skillPosition = _skills.localPosition;
            _skillScale = _skills.localScale;
        }

        if(_actor.IsPlayer())
        {
            _spriteRend.color = _actor.GetComponentInParent<Player>().Data.Color;
        }

        this.DelayedInvoke(-1, () =>
        {
            _initColor = _spriteRend.color;
        });
    }

    float _surfaceSize = 1f;
    Vector3 _surfacePosition;
    Transform _skills;
    Vector3 _skillPosition, _skillScale;
    float _bleedTimer;
    void BleedPulse(float mag = 0.75f)
    {
        _bleedTimer += mag;
    }

    
    float _lerpMag = 0f;

    private void Update()
    {
        if (_initColor == null) return;

        // Init
        Color c = _initColor.Value;

        // Dodge
        float cooldown = _actor.MoveController.DodgeVisualProgress;
        float lerpT = cooldown;
        float alpha = 1f;
        Color targetColor = Color.black;
        if(_actor.MoveController.IsDodging)
        {
            lerpT -= 0.25f;
            alpha *= 0.125f; // 0.5f
            targetColor = Color.gray;
        }
        if (cooldown < 0.99f)
        {
            lerpT -= 0.5f;
        }
        //dodgeLerp = dodgeLerp.Clamp01();
        if (_actor.MoveController.IsBurrowing) { alpha = 1f; lerpT = 1f; }
        Color dodgeColor = Color.Lerp(c, targetColor, lerpT.RemapPercent(0.75f, 0f));
        float lerpAlpha = _spriteRend.color.a.Lerp(_initColor.Value.a * alpha, 12f * Time.deltaTime);
        c = dodgeColor.Alpha(lerpAlpha);


        // Bleed
        _bleedTimer -= Time.deltaTime;
        _bleedTimer = Mathf.Clamp(_bleedTimer, 0f, 1f);
        float lerpMult = _lerpMag < _bleedTimer ? 3f : 1f;
        _lerpMag = Mathf.Lerp(_lerpMag, _bleedTimer, lerpMult * 6f * Time.deltaTime);
        c = c.Lerp(Color.red, _lerpMag.Remap(0f, 0.75f, 0f, 1f)); // 0.8f

        // Size Impact
        float targetSize = _bleedTimer.Remap(0f, 0.75f, 1f, 0.8f); // 0.85f
        if (!_actor.IsAlive) targetSize *= 0.75f;
        float lerpX = transform.localScale.x.Lerp(targetSize * transform.localScale.x.Sign(), 12f * Time.deltaTime);
        Vector3 s = transform.localScale;
        s.x = lerpX;
        s.y = lerpX.Abs();
        var move = _actor.MoveController;
        if (move.UsesBurrow)
        {
            // Keep impact smoothing independent of the shrinking sprite.
            _surfaceSize = Mathf.Lerp(_surfaceSize, targetSize, 12f * Time.deltaTime);
            float size = 1f - move.BurrowDepth;
            float rise = Mathf.InverseLerp(1f - ActorMoveController.BurrowTransition, 1f, move.DodgeProgress);
            if (rise > 0f)
            {
                // Pop slightly past full size, then settle at the end of the dodge.
                size = rise < 0.8f ? Mathf.SmoothStep(0f, 1.08f, rise / 0.8f)
                    : Mathf.SmoothStep(1.08f, 1f, (rise - 0.8f) / 0.2f);
            }
            if (_skills != null)
            {
                _skills.localPosition = _skillPosition * size;
                _skills.localScale = _skillScale * size;
            }
            transform.localPosition = _surfacePosition * size;
            s.y = _surfaceSize * size;
            s.x = Mathf.Sign(transform.localScale.x) * s.y;
        }
        transform.localScale = s;

        // Set color
        _spriteRend.color = c;
    }
}

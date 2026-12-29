using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class ActorDigParticles : MonoBehaviour
{
    [SerializeField, Min(0)] int _entryCount = 8;
    [SerializeField, Min(0)] int _exitCount = 14;

    ActorMoveController _move;
    ParticleSystem _dirt;
    bool _digging;
    bool _emerged;
    float _size;
    float _rate;

    void Awake()
    {
        _move = GetComponentInParent<ActorMoveController>();
        _dirt = GetComponent<ParticleSystem>();
        enabled = _move.UsesBurrow;
    }

    void LateUpdate()
    {
        if (!_move.IsBurrowing)
        {
            if (_digging) StopDigging();
            return;
        }

        if (!_digging)
        {
            _digging = true;
            _emerged = false;
            _size = _dirt.main.startSizeMultiplier;
            _rate = _dirt.emission.rateOverTimeMultiplier;
            _dirt.Play();
            Burst(_entryCount, 0.65f);
        }

        if (!_emerged && _move.DodgeProgress >= 1f - ActorMoveController.BurrowTransition)
        {
            _emerged = true;
            Burst(_exitCount, 1.25f);
        }

        // Scale new particles only. World-space dirt stays behind the worm.
        var main = _dirt.main;
        var emission = _dirt.emission;
        main.startSizeMultiplier = _size * _move.BurrowDepth;
        emission.rateOverTimeMultiplier = _rate * _move.BurrowDepth;
    }

    void Burst(int count, float scale)
    {
        var main = _dirt.main;
        main.startSizeMultiplier = _size * scale;
        if (count > 0) _dirt.Emit(count);
    }

    void StopDigging()
    {
        _digging = false;
        _dirt.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        var main = _dirt.main;
        var emission = _dirt.emission;
        main.startSizeMultiplier = _size;
        emission.rateOverTimeMultiplier = _rate;
    }

    void OnDisable()
    {
        if (_digging) StopDigging();
        if (_dirt != null) _dirt.Clear(false);
    }
}

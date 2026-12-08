using System.Collections.Generic;
using UnityEngine;

public class ActorSFX : MonoBehaviour
{
    [SerializeField] ParticleSystem _speakParticles;
    [SerializeField] List<AudioClip> _actorClip;
    Actor _actor;
    SimpleNPCBrain _npcBrain;

    private void Awake()
    {
        _actor = GetComponentInParent<Actor>();
        _npcBrain = GetComponentInParent<SimpleNPCBrain>();
    }

    private void OnEnable()
    {
        if (gameObject.tag.Equals("Player"))
        {
            PlayAudio(0.5f);
        }
    }

    private void Start()
    {
        this.DelayedInvoke(-1, () =>
        {
            var main = _speakParticles.main;
            main.startColor = _actor.Color;
        });

        if (_actor.IsPlayer()) return;

        if (_npcBrain != null)
        {
            _npcBrain.OnNotice += () =>
            {
                PlayAudio();
            };

            _npcBrain.OnLostTrail += () =>
            {
                PlayAudio(0.5f);
            };
        }

        _actor.OnDeath += () =>
        {
            PlayAudio(0.75f, 0.75f);
        };

        _actor.OnTakeDamage += (float damage) =>
        {
            float damageMult = (damage / _actor.Stats.HealthMax.Value).Remap(0f, 0.2f, 0.5f, 1f);
            if (Random.value < 0.5f)
            {
                PlayAudio(damageMult * (_actor.IsBoss ? 0.8f : 0.25f));
            }
        };
    }

    void Speak(AudioClip clip, float intensity = 1f, float pitchMult = 1f)
    {
        AudioSpawner.PlayAudioWithRandPitch(clip, 0.2f, pitchMult, intensity * 0.5f, transform.position);
        _speakParticles.Play();

        if(_actor.IsBoss)
        {
            CamShaker.I.Shake(0.75f * intensity, 1f * intensity * pitchMult);
        }
    }

    public void PlayAudio(float intensity = 1f, float pitchMult = 1f)
    {
        //Random.InitState(_actor.name.Substring(0, 3).GetHashCode());
        Random.InitState(_actor.GetInstanceID().GetHashCode() + 3);
        var clip = _actorClip.GetRandomElement();
        Utils.RandomSeed();
        if (_actor.IsBoss) pitchMult *= 0.75f;
        Speak(clip, intensity, pitchMult);
    }
}

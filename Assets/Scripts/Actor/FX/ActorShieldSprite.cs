using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class ActorShieldSprite : MonoBehaviour
{
    private Actor _actor;
    private SpriteRenderer _sprite;

    private void Awake()
    {
        _actor = GetComponentInParent<Actor>();
        _sprite = GetComponent<SpriteRenderer>();
        _sprite.enabled = true;
    }

    private void LateUpdate()
    {
        ActorStats stats = _actor.Stats;
        int capacity = stats.ShieldCapacity;
        float maxHealth = stats.HealthMax.Value;
        float maxAlpha = 5f * (maxHealth > 0f ? Mathf.Clamp01(capacity / maxHealth) : 0f);
        float shieldPercentage = capacity > 0 ? (float)stats.Shield / capacity : 0f;

        Color color = _sprite.color;
        color.a = Mathf.Lerp(0f, maxAlpha, shieldPercentage);
        _sprite.color = color;
    }
}

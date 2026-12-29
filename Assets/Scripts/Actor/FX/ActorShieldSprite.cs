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
        float shieldPercentage = capacity > 0 ? (float)stats.Shield / capacity : 0f;

        float targetAlpha = shieldPercentage * capacity.Remap(0f, maxHealth, 0f, 0.5f, false);

        Color color = _sprite.color;
        color.a = color.a.Lerp(targetAlpha, 6f * Time.deltaTime);
        _sprite.color = color;
    }
}

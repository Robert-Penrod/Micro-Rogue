using UnityEngine;

[RequireComponent(typeof(Actor))]
public class ActorPickupSystem : MonoBehaviour
{
    public float Range = 3f;
    public float PickupRange = 1f;
    public float Force = 5f;

    [HideInInspector] public Actor PickupActor;

    int _magnetUpgradeCount = 0;

    float _magnetMult => 1f + _magnetUpgradeCount * 0.5f;

    private void Awake()
    {
        PickupActor = GetComponent<Actor>();
    }

    private void Start()
    {
        PickupActor.OnUpgrade += () =>
        {
            _magnetUpgradeCount = Player.GetUnlockedStringsList().FindAll(x => x.Equals("Magnet")).Count;
        };
        _magnetUpgradeCount = Player.GetUnlockedStringsList().FindAll(x => x.Equals("Magnet")).Count;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, _magnetMult * Range);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, PickupRange);
    }

    private void FixedUpdate()
    {
        
        //Debug.Log("MagnetMult: " + _magnetMult);
        float range = _magnetMult * Range;
        Collider2D[] colArray = Physics2D.OverlapCircleAll(transform.position, range, LayerMask.GetMask("Pickup"));
        foreach (Collider2D col in colArray)
        {
            var pickup = col.GetComponent<Pickup>();
            if (pickup == null) continue;

            if (pickup.CanPickUp(this))
            {
                var body = pickup.GetComponent<Rigidbody2D>();
                if (body != null) Attract(body, pickup);

                TryCollection(pickup);
            }
        }
    }

    void Attract(Rigidbody2D body, Pickup pickup)
    {
        Vector2 dir = (Vector2)transform.position - body.position;
        Vector2 attractForce = Force * dir.normalized;
        body.AddDampForce(attractForce);
        pickup.IsGrabbing(Time.fixedDeltaTime);
    }

    void TryCollection(Pickup pickup)
    {
        float dist = Vector2.Distance(transform.position, pickup.transform.position);
        if(dist <= PickupRange)
        {
            pickup.DoPickup(this);
        }
    }
}

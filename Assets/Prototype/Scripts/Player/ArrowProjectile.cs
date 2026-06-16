using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(Collider))]
public class ArrowProjectile : MonoBehaviour
{
    [Header("Arrow Stats")]
    [SerializeField] private int baseArrowDamage = 10;
    
    // Add this reference!
    [Header("Visuals")]
    [SerializeField] private TrailRenderer trailRenderer;

    private int totalDamage;
    private CreatureIdentity attacker;
    private Rigidbody rb;
    private Collider col;
    private bool hasHit = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();
    }

    public void Initialize(int bowDamage, CreatureIdentity shooterIdentity, float speed)
    {
        totalDamage = bowDamage + baseArrowDamage;
        attacker = shooterIdentity;
        
        rb.AddForce(transform.forward * speed, ForceMode.VelocityChange);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (hasHit) return;
        hasHit = true;

        // 1. Stick into the object
        rb.isKinematic = true; 
        col.enabled = false;
        transform.SetParent(collision.transform);

        // Turn off the trail renderer so it stops emitting
        if (trailRenderer != null)
        {
            trailRenderer.emitting = false;
        }

        // 2. Deal Damage
        IDamageable target = collision.gameObject.GetComponentInParent<IDamageable>();
        if (target != null)
        {
            DamageInfo info = new DamageInfo(
                damage: totalDamage,
                attackerIdentity: attacker,
                hitPoint: collision.GetContact(0).point
            );
            
            target.TakeDamage(info);
        }

        // 3. Clean up
        Destroy(gameObject, 10f);
    }
}
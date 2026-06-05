using UnityEngine;

public class CreatureCombat : MonoBehaviour
{
    [SerializeField] private CreatureIdentity identity;
    [SerializeField] private CreatureAttackHitbox attackHitbox;
    [SerializeField] private CreatureAnimator creatureAnimator;

    public bool IsAttacking { get; private set; }

    private float lastAttackTime;
    private CreatureIdentity currentAttackTarget;

    private CreatureData Data => identity != null
        ? identity.CreatureData
        : null;

    private void Awake()
    {
        if (identity == null)
        {
            identity = GetComponent<CreatureIdentity>();
        }

        if (creatureAnimator == null)
        {
            creatureAnimator = GetComponent<CreatureAnimator>();
        }

        if (attackHitbox == null)
        {
            attackHitbox = GetComponentInChildren<CreatureAttackHitbox>();
        }
    }

    private void OnEnable()
    {
        ResetCombatState();

        if (attackHitbox != null)
        {
            attackHitbox.OnDamageableHit += HandleDamageableHit;
        }
    }

    private void OnDisable()
    {
        if (attackHitbox != null)
        {
            attackHitbox.OnDamageableHit -= HandleDamageableHit;
        }
    }

    public void ResetCombatState()
    {
        IsAttacking = false;
        currentAttackTarget = null;

        if (Data != null)
        {
            lastAttackTime = -Data.attackCooldown;
        }

        if (attackHitbox != null)
        {
            attackHitbox.DisableAttackHitbox();
        }
    }

    public bool CanAttack()
    {
        if (Data == null)
        {
            return false;
        }

        return !IsAttacking &&
               Time.time >= lastAttackTime + Data.attackCooldown;
    }

    public void TryAttack(CreatureIdentity target)
    {
        if (Data == null)
        {
            return;
        }

        if (target == null)
        {
            return;
        }

        if (!CanAttack())
        {
            return;
        }

        IsAttacking = true;
        currentAttackTarget = target;
        lastAttackTime = Time.time;

        if (creatureAnimator != null)
        {
            creatureAnimator.DoAttack();
        }
    }

    public void EndAttack()
    {
        IsAttacking = false;
        currentAttackTarget = null;

        if (attackHitbox != null)
        {
            attackHitbox.DisableAttackHitbox();
        }
    }

    public void EnableAttackHitbox()
    {
        if (attackHitbox != null)
        {
            attackHitbox.EnableAttackHitbox();
        }
    }

    public void DisableAttackHitbox()
    {
        if (attackHitbox != null)
        {
            attackHitbox.DisableAttackHitbox();
        }
    }

    private void HandleDamageableHit(
        IDamageable damageable,
        Collider hitCollider
    )
    {
        if (Data == null)
        {
            return;
        }

        if (damageable == null)
        {
            return;
        }

        CreatureIdentity hitIdentity =
            hitCollider.GetComponentInParent<CreatureIdentity>();

        if (!IsValidAttackHit(hitIdentity))
        {
            return;
        }

        DamageInfo damageInfo = new(
            Data.attackDamage,
            identity,
            hitCollider.ClosestPoint(transform.position)
        );

        damageable.TakeDamage(damageInfo);
        Debug.Log($"{name} hit {hitCollider.name}");
    }

    private bool IsValidAttackHit(CreatureIdentity hitIdentity)
    {
        if (currentAttackTarget == null)
        {
            return true;
        }

        if (hitIdentity == null)
        {
            return false;
        }

        return hitIdentity == currentAttackTarget;
    }
}
using System;
using UnityEngine;

//TODO: configure to allow multiple targets hit at once. why not?
// Faction based?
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
            attackHitbox.OnHitboxEntered += HandleHitboxEntered;
        }
    }

    private void OnDisable()
    {
        if (attackHitbox != null)
        {
            attackHitbox.OnHitboxEntered -= HandleHitboxEntered;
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
        if (Data == null) return false;

        return !IsAttacking &&
               Time.time >= lastAttackTime + Data.attackCooldown;
    }

    public void TryAttack(CreatureIdentity target)
    {
        if (Data == null) return;
        if (target == null) return;
        if (!CanAttack()) return;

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

    private void HandleHitboxEntered(Collider other)
    {
        if (Data == null) return;

        CreatureIdentity hitIdentity =
            other.GetComponentInParent<CreatureIdentity>();

        if (hitIdentity == null) return;

        if (currentAttackTarget != null && hitIdentity != currentAttackTarget)
        {
            return;
        }

        IDamageable damageable =
            other.GetComponentInParent<IDamageable>();

        if (damageable == null) return;

        DamageInfo damageInfo = new DamageInfo(
            Data.attackDamage,
            identity,
            other.ClosestPoint(transform.position)
        );

        damageable.TakeDamage(damageInfo);
    }
}
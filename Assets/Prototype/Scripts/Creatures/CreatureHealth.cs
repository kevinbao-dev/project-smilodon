using System;
using UnityEngine;

public class CreatureHealth : MonoBehaviour, IDamageable, IPrimaryActionTarget
{
    [Header("References")]
    [SerializeField] private CreatureIdentity identity;
    [SerializeField] private CreatureAnimator creatureAnimator;
    [SerializeField] private CreatureVFX creatureVFX;
    [SerializeField] private ItemDropper itemDropper;

    private int currentHealth;
    private bool isDead;

    public event Action<int, int> OnHealthChanged;
    public event Action<DamageInfo> OnDamaged;
    public event Action<CreatureIdentity> OnDied;

    public bool IsDead => isDead;

    public int CurrentHealth => currentHealth;

    public int MaxHealth => identity != null && identity.CreatureData != null
        ? identity.CreatureData.maxHealth
        : 1;

    public string DisplayName => identity != null
        ? identity.DisplayName
        : gameObject.name;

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

        if (creatureVFX == null)
        {
            creatureVFX = GetComponent<CreatureVFX>();
        }

        if (itemDropper == null)
        {
            itemDropper = GetComponent<ItemDropper>();
        }

        currentHealth = MaxHealth;
    }

    public void OnPrimaryAction(DamageInfo damageInfo, InventorySlot selectedSlot)
    {
        TakeDamage(damageInfo);
    }

    public void TakeDamage(DamageInfo damageInfo)
    {
        if (isDead)
        {
            return;
        }

        currentHealth -= damageInfo.damage;
        currentHealth = Mathf.Max(currentHealth, 0);

        OnHealthChanged?.Invoke(currentHealth, MaxHealth);

        PlayHitFeedback(damageInfo);

        OnDamaged?.Invoke(damageInfo);

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void PlayHitFeedback(DamageInfo damageInfo)
    {
        if (creatureAnimator != null)
        {
            creatureAnimator.DoHit();
        }

        Vector3 hitPosition = damageInfo.hitPoint == Vector3.zero
            ? transform.position
            : damageInfo.hitPoint;

        if (creatureVFX != null)
        {
            creatureVFX.PlayHitVFX(hitPosition);
        }

        DisplayDamage(damageInfo.damage.ToString());
    }

    private void Die()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;

        if (creatureAnimator != null)
        {
            creatureAnimator.DoDeath();
        }

        if (creatureVFX != null)
        {
            creatureVFX.PlayDeathVFX(transform.position);
        }

        Debug.Log("Dropping loot.");
        DropLoot();

        OnDied?.Invoke(identity);

        Destroy(gameObject);
    }

    private void DropLoot()
    {
        if (itemDropper == null)
        {
            return;
        }

        if (identity == null)
        {
            return;
        }

        CreatureData creatureData = identity.CreatureData;

        if (creatureData == null)
        {
            return;
        }

        if (creatureData.drops == null)
        {
            return;
        }

        itemDropper.DropLoot(creatureData.drops);
    }

    private void DisplayDamage(string damageText)
    {
        if (FeedbackManager.Instance == null)
        {
            return;
        }

        FeedbackManager.Instance.ShowDamage(
            transform.position,
            damageText
        );
    }
}
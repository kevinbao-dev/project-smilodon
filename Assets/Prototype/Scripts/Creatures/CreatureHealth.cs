using System;
using TMPro;
using UnityEngine;

public class CreatureHealth : MonoBehaviour, IDamageable, IPrimaryActionTarget
{
    [Header("References")]
    [SerializeField] private CreatureIdentity identity;
    [SerializeField] private CreatureAnimator creatureAnimator;
    [SerializeField] private CreatureVFX creatureVFX;
    [SerializeField] private ItemDropper itemDropper;

    [Header("Damage Display")]
    [SerializeField] private DamagePopup damagePopupPrefab;
    [SerializeField] private RectTransform damagePopupParent;
    [SerializeField] private Canvas damagePopupCanvas;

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
        if (isDead) return;
        TakeDamage(damageInfo);
    }

    public void TakeDamage(DamageInfo damageInfo)
    {
        if (isDead) return;

        currentHealth -= damageInfo.damage;
        currentHealth = Mathf.Max(currentHealth, 0);

        OnHealthChanged?.Invoke(currentHealth, MaxHealth);

        if (creatureAnimator != null)
        {
            creatureAnimator.DoHit();
        }

        if (creatureVFX != null)
        {
            Vector3 hitPosition = damageInfo.hitPoint == Vector3.zero
                ? transform.position
                : damageInfo.hitPoint;

            creatureVFX.PlayHitVFX(hitPosition);
        }

        DisplayDamage(damageInfo.damage.ToString());

        OnDamaged?.Invoke(damageInfo);

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        if (isDead) return;

        isDead = true;

        if (creatureAnimator != null)
        {
            creatureAnimator.DoDeath();
        }

        if (creatureVFX != null)
        {
            creatureVFX.PlayDeathVFX(transform.position);
        }

        if (itemDropper != null)
        {
            // TODO: Recommended long-term API:
            // itemDropper.DropItems();

            // If your current ItemDropper still requires a loot table,
            // we can adapt this line after checking that class.
        }

        OnDied?.Invoke(identity);

        Destroy(gameObject, 3f);
    }

    private void DisplayDamage(string damageText)
    {
        if (damagePopupPrefab == null || damagePopupParent == null) return;

        DamagePopup popup = Instantiate(
            damagePopupPrefab,
            damagePopupParent,
            false
        );

        RectTransform popupRect = popup.GetComponent<RectTransform>();

        Vector3 targetWorldPosition = transform.position;
        Vector2 screenPosition = Camera.main.WorldToScreenPoint(targetWorldPosition);

        Vector2 screenCenter = new Vector2(
            Screen.width / 2f,
            Screen.height / 2f
        );

        Vector2 blendedScreenPosition = Vector2.Lerp(
            screenCenter,
            screenPosition,
            0.6f
        );

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            damagePopupParent,
            blendedScreenPosition,
            null,
            out Vector2 localPoint
        );

        popupRect.anchoredPosition = localPoint;
        popup.Initialize(damageText);
    }
}
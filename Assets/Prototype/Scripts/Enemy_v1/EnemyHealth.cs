using UnityEngine;
using TMPro;
using System;

public class EnemyHealth : MonoBehaviour, IPrimaryActionTarget
{
    [SerializeField] private DamagePopup damagePopupPrefab;
    [SerializeField] private RectTransform damagePopupParent;
    [SerializeField] private Canvas damagePopupCanvas;

    [Header("Enemy Data")]
    [SerializeField] private EnemyData enemyData;

    [Header("VFX")]
    [SerializeField] private EnemyVFX enemyVFX;

    [Header("Loot")]
    [SerializeField] private ItemDropper itemDropper;

    private int currentHealth;
    private bool isDead;

    public event Action<int, int> OnHealthChanged;
    public event Action OnDied;

    public string EnemyName => enemyData.enemyName;
    public int CurrentHealth => currentHealth;
    public int MaxHealth => enemyData.maxHealth;

    private void Awake()
    {
        if (itemDropper == null)
        {
            itemDropper = GetComponent<ItemDropper>();
        }

        currentHealth = enemyData.maxHealth;
    }

    public void OnPrimaryAction(DamageInfo damageInfo, InventorySlot selectedSlot)
    {
        if (isDead) return;

        TakeDamage(damageInfo.damage);
    }

    private void TakeDamage(int damage)
    {
        currentHealth -= damage;
        currentHealth = Mathf.Max(currentHealth, 0);

        OnHealthChanged?.Invoke(currentHealth, MaxHealth);

        if (enemyVFX != null)
        {
            enemyVFX.PlayHitVFX(transform.position);
        }

        DisplayDamage(damage.ToString());

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        if (isDead) return;

        isDead = true;

        if (enemyVFX != null)
        {
            enemyVFX.PlayDeathVFX(transform.position);
        }

        if (itemDropper != null && enemyData != null && enemyData.drops != null)
        {
            itemDropper.DropLoot(enemyData.drops);
        }

        OnDied?.Invoke();

        Destroy(gameObject);
    }

    private void DisplayDamage(string damageText)
    {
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
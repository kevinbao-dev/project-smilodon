using UnityEngine;
using TMPro;
using System;

public class EnemyHealth : MonoBehaviour, IPrimaryActionTarget
{
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private DamagePopup damagePopupPrefab;
    [SerializeField] private RectTransform damagePopupParent;
    [SerializeField] private Canvas damagePopupCanvas;
    [SerializeField] private EnemyData enemyData;
    [SerializeField] private EnemyVFX enemyVFX;
    private int currentHealth;

    public event Action<int, int> OnHealthChanged;
    public event Action OnDied;

    public string EnemyName => enemyData.enemyName;
    public int CurrentHealth => currentHealth;
    public int MaxHealth => enemyData.maxHealth;

    public void Awake()
    {
        currentHealth = enemyData.maxHealth;
    }

    public void OnPrimaryAction(PlayerAction playerAction, InventorySlot selectedSlot)
    {
        //TODO: rework combat system here, perhaps playerACtion or PlayerCombatController etc. can handle damage calculations.
        // Also figure out what i want to do with hardcoded damage values for no item selected (punching)
        int playerDamage = 1;
        if (selectedSlot != null && !selectedSlot.IsEmpty && selectedSlot.itemData.weaponData != null)
        {
            playerDamage = selectedSlot.itemData.weaponData.damage;
        }
        
        TakeDamage(playerDamage);
    }

    private void TakeDamage(int damage)
    {
        currentHealth -= damage;
        currentHealth = Mathf.Max(currentHealth, 0);
        OnHealthChanged?.Invoke(currentHealth, MaxHealth);
        enemyVFX.PlayHitVFX(transform.position);

        DisplayDamage(damage.ToString());

        if (currentHealth <= 0)
        {
            Die();
            enemyVFX.PlayDeathVFX(transform.position);
        }
            
    }

    private void Die()
    {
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
        Vector2 blendedScreenPosition = Vector2.Lerp(screenCenter, screenPosition, 0.6f);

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

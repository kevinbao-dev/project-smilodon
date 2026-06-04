using UnityEngine;
using TMPro;
using System;

public class PlayerHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private PlayerCombatController combatController;
    [SerializeField] private PlayerVitalsController vitalsController;

    [Header("Damage Display")]
    [SerializeField] private DamagePopup damagePopupPrefab;
    [SerializeField] private RectTransform damagePopupParent;
    [SerializeField] private Canvas damagePopupCanvas;

    [Header("VFX Configuration")]
    //[SerializeField] private PlayerVFX enemyVFX;

    private int currentHealth;
    private bool initialized;

    public event Action<int, int> OnPlayerHealthChanged;
    public event Action OnDied;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => vitalsController != null ? vitalsController.MaxHealth : 50;

    public void Awake()
    {
        if (vitalsController == null)
        {
            vitalsController = GetComponent<PlayerVitalsController>();
        }

        if (combatController == null)
        { 
            combatController = GetComponent<PlayerCombatController>();
        }
    }

    public void OnEnable()
    {
        if (vitalsController != null)
        {
            vitalsController.OnMaxHealthChanged += HandleMaxHealthChanged;
        }
    }

    public void OnDisable()
    {
        if (vitalsController != null)
        {
            vitalsController.OnMaxHealthChanged -= HandleMaxHealthChanged;
        }
    }

    private void Start()
    {
        if (initialized)
        {
            NotifyHealthChanged();
            return;
        }

        initialized = true;
        currentHealth = MaxHealth;
        NotifyHealthChanged();
    }

    public void TakeDamage(DamageInfo damageInfo)
    {   
        int damageTaken = damageInfo.damage;

        if (combatController != null)
        {
            damageTaken = combatController.CalculateIncomingDamage(damageInfo.damage);
        }

        currentHealth -= damageTaken;
        currentHealth = Mathf.Max(currentHealth, 0);
        OnPlayerHealthChanged?.Invoke(currentHealth, MaxHealth);

        DisplayDamage(damageTaken.ToString());

        if (currentHealth <= 0)
        {
            Die();
            //TODO: Handle death
        }
            
    }

    public void Heal(int amount)
    {
        if (amount <= 0 ) return;

        currentHealth += amount;
        currentHealth = Mathf.Clamp(currentHealth, 0, MaxHealth);
        NotifyHealthChanged();
    }

    private void HandleMaxHealthChanged(int oldMaxHealth, int newMaxHealth)
    {
        int maxHealthDiff = newMaxHealth - oldMaxHealth;

        if (maxHealthDiff > 0)
        {
            currentHealth += maxHealthDiff;
        }

        currentHealth = Mathf.Clamp(currentHealth, 0, newMaxHealth);

        NotifyHealthChanged();
    }

    private void NotifyHealthChanged()
    {
        OnPlayerHealthChanged?.Invoke(CurrentHealth, MaxHealth);
    }

    private void Die()
    {
        Debug.Log("Player died. Decide what to do later.");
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
    
    public int GetSaveData()
    {
        return CurrentHealth;
    }

    public void LoadSaveData(int savedHealth)
    {   
        initialized = true;
        currentHealth = Mathf.Clamp(savedHealth, 0, MaxHealth);
        OnPlayerHealthChanged?.Invoke(currentHealth, MaxHealth);
        NotifyHealthChanged();
    }
}

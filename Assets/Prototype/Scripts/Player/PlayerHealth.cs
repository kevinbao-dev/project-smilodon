using UnityEngine;
using TMPro;
using System;

public class PlayerHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private PlayerCombatController combatController;
    [SerializeField] private PlayerVitalsController vitalsController;
    [SerializeField] private GameStateController gameStateController;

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

        if (gameStateController == null)
        {
            gameStateController = GetComponent<GameStateController>();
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
        
        if (gameStateController != null && gameStateController.IsDodging)
        {
            Debug.Log("Attack evaded! I-Frames active.");
            
            DisplayDamage("Dodged");
            //TODO: Add dodge vfx or something
            return; 
        }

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


    private void DisplayDamage(string damageText = "0")
    {
        if (FeedbackManager.Instance == null) return;

        FeedbackManager.Instance.ShowDamage(
            transform.position,
            damageText
        );
    }

    public void LoadSaveData(int savedHealth)
    {   
        initialized = true;
        currentHealth = Mathf.Clamp(savedHealth, 0, MaxHealth);
        OnPlayerHealthChanged?.Invoke(currentHealth, MaxHealth);
        NotifyHealthChanged();
    }
}

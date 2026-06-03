using UnityEngine;
using System;

public class PlayerVitalsController : MonoBehaviour
{
    [SerializeField] private int baseMaxHealth = 50;
    [SerializeField] private int baseMaxStamina = 100;
    [SerializeField] private FoodController foodController;

    private int bonusMaxHealth;
    private int bonusMaxStamina;

    public int BaseMaxHealth => baseMaxHealth;
    public int BaseMaxStamina => baseMaxStamina;

    public int FoodBonusHealth => foodController != null ? foodController.BonusHealth : 0;
    public int FoodBonusStamina => foodController != null ? foodController.BonusStamina : 0;

    public int BonusMaxHealth => bonusMaxHealth;
    public int BonusMaxStamina => bonusMaxStamina;

    public int MaxHealth => baseMaxHealth + bonusMaxHealth + FoodBonusHealth;
    public int MaxStamina => baseMaxStamina + bonusMaxStamina + FoodBonusStamina;

    public event Action OnVitalsChanged;
    public event Action<int, int> OnMaxHealthChanged;
    public event Action<int, int> OnMaxStaminaChanged;

    private int previousMaxHealth;
    private int previousMaxStamina;

    private void Awake()
    {
        previousMaxHealth = MaxHealth;
        previousMaxStamina = MaxStamina;
    }

    private void OnEnable()
    {
        if (foodController != null)
        {
            foodController.OnFoodBonusesChanged += HandleFoodBonusesChanged;
        }
    }

    private void OnDisable()
    {
        if (foodController != null)
        {
            foodController.OnFoodBonusesChanged -= HandleFoodBonusesChanged;
        }
    }

    private void HandleFoodBonusesChanged(int bonusHealth, int bonusStamina)
    {
        CheckForVitalsChanged();
    }

    public void RefreshVitals()
    {
        CheckForVitalsChanged();
    }

    private void CheckForVitalsChanged()
    {
        int currentMaxHealth = MaxHealth;
        int currentMaxStamina = MaxStamina;

        bool changed = false;

        if (currentMaxHealth != previousMaxHealth)
        {
            int oldMaxHealth = previousMaxHealth;
            previousMaxHealth = currentMaxHealth;
            OnMaxHealthChanged?.Invoke(oldMaxHealth, currentMaxHealth);
            changed = true;
        }

        if (currentMaxStamina != previousMaxStamina)
        {
            int oldMaxStamina = previousMaxStamina;
            previousMaxStamina = currentMaxStamina;
            OnMaxStaminaChanged?.Invoke(oldMaxStamina, currentMaxStamina);
            changed = true;
        }

        if (changed)
        {
            OnVitalsChanged?.Invoke();
        }
    }
}

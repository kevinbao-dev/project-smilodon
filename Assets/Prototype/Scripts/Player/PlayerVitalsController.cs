using UnityEngine;
using System;

public class PlayerVitalsController : MonoBehaviour
{
    [SerializeField] private int baseMaxHealth = 50;
    [SerializeField] private float baseMaxStamina = 100f;

    private int bonusMaxHealth;
    private float bonusMaxStamina;

    public int BaseMaxHealth => baseMaxHealth;
    public float BaseMaxStamina => baseMaxStamina;

    public int BonusMaxHealth => bonusMaxHealth;
    public float BonusMaxStamina => bonusMaxStamina;

    public int MaxHealth => baseMaxHealth + bonusMaxHealth;
    public float MaxStamina => baseMaxStamina + bonusMaxStamina;

    public event Action OnVitalsChanged;
    public event Action<int, int> OnMaxHealthChanged;
    public event Action<float, float> OnMaxStaminaChanged;

    private void Start()
    {
        NotifyVitalsChanged();
    }

    public void SetBonusMaxHealth(int newBonusMaxHealth)
    {
        int oldMaxHealth = MaxHealth;
        bonusMaxHealth = Mathf.Max(0, newBonusMaxHealth);

        int newMaxHealth = MaxHealth;

        if (newMaxHealth != oldMaxHealth)
        {
            OnMaxHealthChanged?.Invoke(oldMaxHealth, newMaxHealth);
            NotifyVitalsChanged();
        }
    }

    public void SetBonusMaxStamina(float newBonusMaxStamina)
    {
        float oldMaxStamina = MaxStamina;
        bonusMaxStamina = Mathf.Max(0, newBonusMaxStamina);

        float newMaxStamina = MaxStamina;

        if (newMaxStamina != oldMaxStamina)
        {
            OnMaxStaminaChanged?.Invoke(oldMaxStamina, newMaxStamina);
            NotifyVitalsChanged();
        }
    }

    public void AddBonusMaxHealth(int amount)
    {
        SetBonusMaxHealth(bonusMaxHealth + amount);
    }

    public void AddBonusMaxStamina(int amount)
    {
        SetBonusMaxStamina(bonusMaxStamina + amount);
    }

    public void ClearVitalBonuses()
    {
        int oldMaxHealth = MaxHealth;
        float oldMaxStamina = MaxStamina;

        bonusMaxHealth = 0;
        bonusMaxStamina = 0f;

        if (MaxHealth != oldMaxHealth)
        {
            OnMaxHealthChanged?.Invoke(oldMaxHealth, MaxHealth);
        }

        if (MaxStamina != oldMaxStamina)
        {
            OnMaxStaminaChanged?.Invoke(oldMaxStamina, MaxStamina);
        }

        NotifyVitalsChanged();
    }

    private void NotifyVitalsChanged()
    {
        OnVitalsChanged?.Invoke();
    }
}

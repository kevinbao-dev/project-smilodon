using UnityEngine;
using TMPro;
using System;

public class PlayerStamina : MonoBehaviour
{
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float staminaDrainRate = 5f;
    [SerializeField] private float staminaRegenRate = 10f;
    [SerializeField] private float staminaRegenDelay = 1.5f;
    private float currentStamina;
    private float lastStaminaUseTime;


    public event Action<float, float> OnPlayerStaminaChanged;

    public float CurrentStamina => currentStamina;
    public float MaxStamina => maxStamina;
    public bool CanSprint => currentStamina > 0f;

    private void Awake()
    {
        currentStamina = maxStamina;
        NotifyChanged();
    }

    private void Update()
    {
        TryRegenStamina(Time.deltaTime);
    }

    public bool TryUseStamina(float amount)
    {
        if (amount <= 0f) return true;
        if (currentStamina < amount) return false;

        currentStamina -= amount;
        lastStaminaUseTime = Time.time;

        NotifyChanged();
        return true;
    }

    public void DrainSprint(float deltaTime)
    {
        if (currentStamina <= 0f) return;

        currentStamina -= staminaDrainRate * deltaTime;
        currentStamina = Mathf.Max(currentStamina, 0f);

        lastStaminaUseTime = Time.time;

        NotifyChanged();
    }

    public void TryRegenStamina(float deltaTime)
    {
        if (currentStamina >= maxStamina) return;
        if (Time.time < lastStaminaUseTime + staminaRegenDelay) return;

        currentStamina += staminaRegenRate * deltaTime;
        currentStamina = Mathf.Min(currentStamina, maxStamina);

        NotifyChanged();
    }

    private void NotifyChanged()
    {
        OnPlayerStaminaChanged?.Invoke(currentStamina, maxStamina);
    }

}

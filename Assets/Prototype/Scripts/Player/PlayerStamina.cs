using UnityEngine;
using TMPro;
using System;

public class PlayerStamina : MonoBehaviour
{
    [SerializeField] private PlayerVitalsController vitalsController;
    [SerializeField] private float staminaDrainRate = 5f;
    [SerializeField] private float staminaRegenRate = 10f;
    [SerializeField] private float staminaRegenDelay = 1.5f;
    private float currentStamina;
    private float lastStaminaUseTime;


    public event Action<float, float> OnPlayerStaminaChanged;

    public float CurrentStamina => currentStamina;
    public float MaxStamina => vitalsController != null ? vitalsController.MaxStamina : 0;
    public bool CanSprint => currentStamina > 0f;

    public void Awake()
    {
        if (vitalsController == null)
        {
            vitalsController = GetComponent<PlayerVitalsController>();
        }
    }

    public void OnEnable()
    {
        if (vitalsController != null)
        {
            vitalsController.OnMaxStaminaChanged += HandleMaxStaminaChanged;
        }
    }

    public void OnDisable()
    {
        if (vitalsController != null)
        {
            vitalsController.OnMaxStaminaChanged -= HandleMaxStaminaChanged;
        }
    }

    private void Start()
    {
        currentStamina = MaxStamina;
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
        if (currentStamina >= MaxStamina) return;
        if (Time.time < lastStaminaUseTime + staminaRegenDelay) return;

        currentStamina += staminaRegenRate * deltaTime;
        currentStamina = Mathf.Min(currentStamina, MaxStamina);

        NotifyChanged();
    }

    private void HandleMaxStaminaChanged(float oldMaxStam, float newMaxStam)
    {
        float maxStamDiff = newMaxStam - oldMaxStam;

        if (maxStamDiff > 0)
        {
            currentStamina += maxStamDiff;
        }

        currentStamina = Mathf.Clamp(currentStamina, 0, newMaxStam);

        NotifyChanged();
    }

    private void NotifyChanged()
    {
        OnPlayerStaminaChanged?.Invoke(currentStamina, MaxStamina);
    }

}

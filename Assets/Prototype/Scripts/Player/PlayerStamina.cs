using UnityEngine;
using System;

public class PlayerStamina : MonoBehaviour
{
    [SerializeField] private PlayerVitalsController vitalsController;

    [Header("Stamina Settings")]
    [SerializeField] private float staminaDrainRate = 5f;
    [SerializeField] private float staminaRegenRate = 10f;
    [SerializeField] private float staminaRegenDelay = 1.5f;

    private float currentStamina;
    private float lastStaminaUseTime;
    private bool initialized;

    public event Action<int, int> OnPlayerStaminaChanged;

    public int CurrentStamina => Mathf.FloorToInt(currentStamina);

    public int MaxStamina
    {
        get
        {
            if (vitalsController != null)
            {
                return vitalsController.MaxStamina;
            }

            return 100;
        }
    }

    public bool CanSprint => currentStamina > 0f;

    private void Awake()
    {
        if (vitalsController == null)
        {
            vitalsController = GetComponent<PlayerVitalsController>();
        }
    }

    private void OnEnable()
    {
        if (vitalsController != null)
        {
            vitalsController.OnMaxStaminaChanged += HandleMaxStaminaChanged;
        }
    }

    private void OnDisable()
    {
        if (vitalsController != null)
        {
            vitalsController.OnMaxStaminaChanged -= HandleMaxStaminaChanged;
        }
    }

    private void Start()
    {
        if (initialized)
        {
            NotifyStaminaChanged();
            return;
        }

        initialized = true;
        currentStamina = MaxStamina;
        NotifyStaminaChanged();
    }

    private void Update()
    {
        TryRegenStamina(Time.deltaTime);
    }

    public bool TryUseStamina(int amount)
    {
        if (amount <= 0)
        {
            return true;
        }

        if (currentStamina < amount)
        {
            return false;
        }

        currentStamina -= amount;
        currentStamina = Mathf.Clamp(currentStamina, 0f, MaxStamina);

        lastStaminaUseTime = Time.time;

        NotifyStaminaChanged();
        return true;
    }

    public void DrainSprint(float deltaTime)
    {
        if (currentStamina <= 0f)
        {
            return;
        }

        currentStamina -= staminaDrainRate * deltaTime;
        currentStamina = Mathf.Clamp(currentStamina, 0f, MaxStamina);

        lastStaminaUseTime = Time.time;

        NotifyStaminaChanged();
    }

    private void TryRegenStamina(float deltaTime)
    {
        if (currentStamina >= MaxStamina)
        {
            return;
        }

        if (Time.time < lastStaminaUseTime + staminaRegenDelay)
        {
            return;
        }

        currentStamina += staminaRegenRate * deltaTime;
        currentStamina = Mathf.Clamp(currentStamina, 0f, MaxStamina);

        NotifyStaminaChanged();
    }

    private void HandleMaxStaminaChanged(int oldMaxStamina, int newMaxStamina)
    {
        int maxStaminaDifference = newMaxStamina - oldMaxStamina;

        if (maxStaminaDifference > 0)
        {
            currentStamina += maxStaminaDifference;
        }

        currentStamina = Mathf.Clamp(currentStamina, 0f, newMaxStamina);

        NotifyStaminaChanged();
    }

    private void NotifyStaminaChanged()
    {
        OnPlayerStaminaChanged?.Invoke(CurrentStamina, MaxStamina);
    }

    public int GetSaveData()
    {
        return CurrentStamina;
    }

    public void LoadSaveData(int savedStamina)
    {   
        initialized = true;
        currentStamina = Mathf.Clamp(savedStamina, 0, MaxStamina);
        NotifyStaminaChanged();
    }
}
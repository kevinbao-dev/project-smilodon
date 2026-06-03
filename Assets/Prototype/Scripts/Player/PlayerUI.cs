using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerUI : MonoBehaviour
{
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerStamina playerStamina;
    [SerializeField] private GameObject visualRoot;

    [Header("Health")]
    [SerializeField] private TMP_Text healthTextStatic;
    [SerializeField] private TMP_Text healthTextDynamic;
    [SerializeField] private Slider healthSlider;

    [Header("Stamina")]
    [SerializeField] private TMP_Text staminaTitle;
    [SerializeField] private TMP_Text staminaValue;
    [SerializeField] private Slider staminaSlider;

    private void Awake()
    {   
        if (playerHealth == null)
        {
            playerHealth = GetComponentInParent<PlayerHealth>();
        }

        if (playerStamina == null)
        {
            playerStamina = GetComponentInParent<PlayerStamina>();
        }
    }

    private void Start()
    {
        if (visualRoot != null)
        {
            visualRoot.SetActive(true);
        }

        if (playerHealth != null)
        {
            playerHealth.OnPlayerHealthChanged += HandlePlayerHealthChanged;
            HandlePlayerHealthChanged(playerHealth.CurrentHealth, playerHealth.MaxHealth);
        }

        if (playerStamina != null)
        {
            playerStamina.OnPlayerStaminaChanged += HandlePlayerStaminaChanged;
            HandlePlayerStaminaChanged(playerStamina.CurrentStamina, playerStamina.MaxStamina);
        }
    }

    private void OnDestroy()
    {
        if (playerHealth != null)
        {
            playerHealth.OnPlayerHealthChanged -= HandlePlayerHealthChanged;
        }

        if (playerStamina != null)
        {
            playerStamina.OnPlayerStaminaChanged -= HandlePlayerStaminaChanged;
        }
    }

    private void HandlePlayerHealthChanged(int current, int max)
    {
        if (healthTextDynamic != null)
        {
            healthTextDynamic.text = $"{current}/{max}";
        }

        if (healthSlider != null)
        {
            healthSlider.maxValue = max;
            healthSlider.value = current;
        }
    }

    private void HandlePlayerStaminaChanged(int current, int max)
    {
        if (staminaValue != null)
        {
            staminaValue.text = $"{current}/{max}";
        }

        if (staminaSlider != null)
        {
            staminaSlider.maxValue = max;
            staminaSlider.value = current;
        }
    }
}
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
            playerHealth = GetComponentInParent<PlayerHealth>();
    }

    private void OnDestroy()
    {
        if (playerHealth != null)
        {
            playerHealth.OnPlayerHealthChanged -= HandlePlayerHealthChanged;
            playerStamina.OnPlayerStaminaChanged -= HandlePlayerStaminaChanged;
        }
    }
    private void Start()
    {
        healthTextDynamic.text = $"{playerHealth.CurrentHealth}/{playerHealth.MaxHealth}";
        healthSlider.maxValue = playerHealth.MaxHealth;
        healthSlider.value = playerHealth.CurrentHealth;

        staminaValue.text = $"{playerStamina.CurrentStamina}/{playerStamina.MaxStamina}";
        staminaSlider.maxValue = playerStamina.MaxStamina;
        staminaSlider.value = playerStamina.CurrentStamina;

        

        visualRoot.SetActive(true);
        playerHealth.OnPlayerHealthChanged += HandlePlayerHealthChanged;
        playerStamina.OnPlayerStaminaChanged += HandlePlayerStaminaChanged;
    }

    private void HandlePlayerHealthChanged(int current, int max)
    {
        healthTextDynamic.text = $"{current.ToString()}/{max.ToString()}";
        healthSlider.maxValue = max;
        healthSlider.value = current;
    }

    private void HandlePlayerStaminaChanged(float current, float max)
    {
        int currStam = Mathf.CeilToInt(current);
        int maxStam = Mathf.CeilToInt(max);
        staminaValue.text = $"{currStam.ToString()}/{maxStam.ToString()}";
        staminaSlider.maxValue = maxStam;
        staminaSlider.value = currStam;

    }
}
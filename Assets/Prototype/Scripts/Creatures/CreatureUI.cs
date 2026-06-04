using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CreatureUI : MonoBehaviour
{
    [SerializeField] private CreatureHealth creatureHealth;
    [SerializeField] private Transform player;
    [SerializeField] private GameObject visualRoot;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private float displayRange = 8f;

    private Camera mainCamera;

    private void Awake()
    {
        mainCamera = Camera.main;

        if (creatureHealth == null)
        {
            creatureHealth = GetComponentInParent<CreatureHealth>();
        }
    }

    private void Start()
    {
        if (creatureHealth == null) return;

        if (nameText != null)
        {
            nameText.text = creatureHealth.DisplayName;
        }

        if (healthSlider != null)
        {
            healthSlider.maxValue = creatureHealth.MaxHealth;
            healthSlider.value = creatureHealth.CurrentHealth;
        }

        creatureHealth.OnHealthChanged += HandleHealthChanged;
    }

    private void OnDestroy()
    {
        if (creatureHealth != null)
        {
            creatureHealth.OnHealthChanged -= HandleHealthChanged;
        }
    }

    private void Update()
    {
        if (player == null || creatureHealth == null || visualRoot == null) return;

        float distance = Vector3.Distance(
            creatureHealth.transform.position,
            player.position
        );

        visualRoot.SetActive(distance <= displayRange);
    }

    private void LateUpdate()
    {
        if (mainCamera == null) return;

        transform.forward = mainCamera.transform.forward;
    }

    private void HandleHealthChanged(int current, int max)
    {
        if (healthSlider == null) return;

        healthSlider.maxValue = max;
        healthSlider.value = current;
    }
}
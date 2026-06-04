using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CreatureUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CreatureHealth creatureHealth;
    [SerializeField] private Transform player;
    [SerializeField] private Transform uiAnchor;
    [SerializeField] private GameObject visualRoot;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private Slider healthSlider;

    [Header("Settings")]
    [SerializeField] private float displayRange = 8f;
    [Tooltip("Offsets the UI relative to the anchor. Use this to push it above the creature's head.")]
    [SerializeField] private Vector3 positionOffset = new Vector3(0f, 2f, 0f); 

    private Camera mainCamera;

    private void Awake()
    {
        mainCamera = Camera.main;

        if (creatureHealth == null)
        {
            creatureHealth = GetComponentInParent<CreatureHealth>();
        }

        if (uiAnchor == null && creatureHealth != null)
        {
            uiAnchor = creatureHealth.transform;
        }

        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
            {
                player = playerObject.transform;
            }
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
        if (mainCamera == null || uiAnchor == null) return;

        // Snap to anchor position and apply the height offset
        transform.position = uiAnchor.position + positionOffset;

        // FIX: Match the camera's Y rotation exactly. 
        // This ensures the canvas never tilts up/down or mirrors the text.
        transform.rotation = Quaternion.Euler(0f, mainCamera.transform.rotation.eulerAngles.y, 0f);
    }

    private void HandleHealthChanged(int current, int max)
    {
        if (healthSlider == null) return;

        healthSlider.maxValue = max;
        healthSlider.value = current;
    }
}
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EnemyUI : MonoBehaviour
{
    [SerializeField] private EnemyHealth enemyHealth;
    [SerializeField] private Transform player;
    [SerializeField] private GameObject visualRoot;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private float displayRange = 8f;
    private Camera mainCamera;

    private void Awake()
    {   
        mainCamera = Camera.main;
        if (enemyHealth == null)
            enemyHealth = GetComponentInParent<EnemyHealth>();
    }

    private void LateUpdate()
    {
        transform.forward = mainCamera.transform.forward;
    }

    private void Start()
    {
        nameText.text = enemyHealth.EnemyName;
        healthSlider.maxValue = enemyHealth.MaxHealth;
        healthSlider.value = enemyHealth.CurrentHealth;

        enemyHealth.OnHealthChanged += HandleHealthChanged;
    }

    private void OnDestroy()
    {
        if (enemyHealth != null)
            enemyHealth.OnHealthChanged -= HandleHealthChanged;
    }

    private void Update()
    {
        if (player == null || enemyHealth == null || visualRoot == null) return;

        float distance = Vector3.Distance(enemyHealth.transform.position, player.position);
        visualRoot.SetActive(distance <= displayRange);
    }

    private void HandleHealthChanged(int current, int max)
    {
        healthSlider.maxValue = max;
        healthSlider.value = current;
    }
}
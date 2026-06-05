using UnityEngine;
using System;

public class PlacedBuildable : MonoBehaviour, IDamageable, IPrimaryActionTarget
{
    [Header("Buildable")]
    public BuildableData buildableData;

    [Header("References")]
    [SerializeField] private BuildableDestructionController buildableDestructionController;

    private int currentHealth;
    private bool isDestroyed;

    public int CurrentHealth => currentHealth;

    public int MaxHealth =>
        buildableData != null
            ? buildableData.maxHealth
            : 0;

    public bool IsDestroyed => isDestroyed;

    public event Action<int, int> OnHealthChanged;
    public event Action OnDestroyed;

    private void Awake()
    {
        if (buildableDestructionController == null)
        {
            buildableDestructionController =
                FindAnyObjectByType<BuildableDestructionController>();
        }

        InitializeHealth();
    }

    public void Initialize(BuildableData data)
    {
        buildableData = data;
        InitializeHealth();

        OnHealthChanged?.Invoke(currentHealth, MaxHealth);
    }

    private void InitializeHealth()
    {
        if (buildableData == null)
        {
            currentHealth = 1;
            return;
        }

        currentHealth = Mathf.Max(1, buildableData.maxHealth);
    }

    public void LoadHealth(int savedHealth)
    {
        if (buildableData == null)
        {
            currentHealth = Mathf.Max(1, savedHealth);
            return;
        }

        currentHealth = Mathf.Clamp(
            savedHealth,
            0,
            buildableData.maxHealth
        );

        OnHealthChanged?.Invoke(currentHealth, MaxHealth);

        if (currentHealth <= 0)
        {
            DestroyBuildable();
        }
    }

    public void TakeDamage(DamageInfo damageInfo)
    {
        if (isDestroyed) return;
        if (buildableData == null) return;

        int damage = Mathf.Max(0, damageInfo.damage);
        if (damage <= 0) return;

        currentHealth -= damage;
        currentHealth = Mathf.Max(currentHealth, 0);

        FeedbackManager.Instance?.ShowDamage(
            transform.position,
            damage.ToString()
        );

        OnHealthChanged?.Invoke(currentHealth, MaxHealth);

        if (currentHealth <= 0)
        {
            DestroyBuildable();
        }
    }

    public void OnPrimaryAction(DamageInfo damageInfo, InventorySlot selectedSlot)
    {
        TakeDamage(damageInfo);
    }

    public void MarkDestroyed()
    {
        if (isDestroyed) return;

        isDestroyed = true;
        OnDestroyed?.Invoke();
    }

    private void DestroyBuildable()
    {
        if (isDestroyed) return;

        if (buildableDestructionController == null)
        {
            buildableDestructionController =
                FindAnyObjectByType<BuildableDestructionController>();
        }

        if (buildableDestructionController != null)
        {
            buildableDestructionController.DestroyBuildable(this);
            return;
        }

        MarkDestroyed();
        Destroy(gameObject);
    }
}
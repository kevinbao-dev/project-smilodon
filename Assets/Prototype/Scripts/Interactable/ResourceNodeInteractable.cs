using UnityEngine;
using TMPro;
using System;

public class ResourceNodeInteractable : Interactable, IPrimaryActionTarget
{
    [SerializeField] private string nodeId;

    [Header("Resource Data")]
    [SerializeField] private ResourceNodeData resourceNodeData;

    [Header("Loot")]
    [SerializeField] private ItemDropper itemDropper;

    [Header("Damage Display")]
    [SerializeField] private DamagePopup damagePopupPrefab;
    [SerializeField] private RectTransform damagePopupParent;
    [SerializeField] private Canvas damagePopupCanvas;

    [Header("World State")]
    [SerializeField] private WorldResourceNodeManager worldResourceNodeManager;

    private int currentDurability;
    private bool isDestroyed;
    private string damageText;

    public string NodeId => nodeId;
    public int CurrentDurability => currentDurability;

    private void Awake()
    {
        if (itemDropper == null)
        {
            itemDropper = GetComponent<ItemDropper>();
        }

        if (worldResourceNodeManager == null)
        {
            worldResourceNodeManager = FindAnyObjectByType<WorldResourceNodeManager>();
        }

        if (resourceNodeData != null)
        {
            currentDurability = resourceNodeData.durability;
        }
    }

    private void Start()
    {
        RegisterWithWorldManager();
    }

    private void OnDestroy()
    {
        if (worldResourceNodeManager != null)
        {
            worldResourceNodeManager.UnregisterNode(this);
        }
    }

    public void InitializeRuntimeNode(string generatedNodeId)
    {
        if (!string.IsNullOrWhiteSpace(generatedNodeId))
        {
            nodeId = generatedNodeId;
        }

        if (resourceNodeData != null)
        {
            currentDurability = resourceNodeData.durability;
        }

        isDestroyed = false;
    }

    private void RegisterWithWorldManager()
    {
        if (worldResourceNodeManager == null)
        {
            worldResourceNodeManager = FindAnyObjectByType<WorldResourceNodeManager>();
        }

        if (worldResourceNodeManager != null)
        {
            worldResourceNodeManager.RegisterNode(this);
        }
    }

    public override void Interact(PlayerInteractor playerInteractor)
    {
        return;
    }

    public override string GetPromptText(bool canInteract)
    {
        if (resourceNodeData == null)
        {
            return "Resource";
        }

        return resourceNodeData.resourceName;
    }

    public void TakeDamage(DamageInfo damageInfo)
    {
        if (isDestroyed) return;

        if (resourceNodeData == null)
        {
            DisplayWorldMessage("Missing resource data");
            return;
        }

        int damage = Mathf.Max(0, damageInfo.damage);
        if (damage <= 0) return;

        currentDurability -= damage;
        currentDurability = Mathf.Max(currentDurability, 0);

        DisplayDamage(damage.ToString());

        if (currentDurability <= 0)
        {
            DestroyNode();
        }
    }

    public void OnPrimaryAction(DamageInfo damageInfo, InventorySlot selectedSlot)
    {
        if (isDestroyed) return;

        if (resourceNodeData == null)
        {
            DisplayWorldMessage("Missing resource data");
            return;
        }

        if (selectedSlot == null || selectedSlot.IsEmpty)
        {
            DisplayWorldMessage($"Requires {resourceNodeData.requiredType}");
            return;
        }

        ItemData selectedItem = selectedSlot.itemData;

        if (selectedItem.itemType != resourceNodeData.requiredType)
        {
            DisplayWorldMessage($"Requires {resourceNodeData.requiredType}");
            return;
        }

        if (selectedItem.weaponData == null)
        {
            DisplayWorldMessage($"Requires {resourceNodeData.requiredType}");
            return;
        }

        TakeDamage(damageInfo);
    }

    private void DestroyNode()
    {
        if (isDestroyed) return;

        isDestroyed = true;

        if (itemDropper != null && resourceNodeData != null && resourceNodeData.drops != null)
        {
            itemDropper.DropLoot(resourceNodeData.drops);
        }

        if (worldResourceNodeManager != null)
        {
            worldResourceNodeManager.MarkDestroyed(this);
        }

        Destroy(gameObject);
    }

    private void DisplayDamage(string damage = "0")
    {
        FeedbackManager.Instance?.ShowDamage(
            transform.position,
            damage
        );
    }

    private void DisplayWorldMessage(string message)
    {
        FeedbackManager.Instance?.ShowWorldMessage(
            transform.position,
            message
        );
    }
}
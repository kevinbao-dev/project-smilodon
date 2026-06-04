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

        if (worldResourceNodeManager != null)
        {
            worldResourceNodeManager.RegisterNode(this);
        }

        if (resourceNodeData != null)
        {
            currentDurability = resourceNodeData.durability;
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

    public void OnPrimaryAction(int damage, InventorySlot selectedSlot)
    {
        if (isDestroyed) return;

        if (resourceNodeData == null)
        {
            damageText = "Missing resource data";
            DisplayDamage(damageText);
            return;
        }

        if (selectedSlot == null || selectedSlot.IsEmpty)
        {
            damageText = $"Requires {resourceNodeData.requiredType}";
            DisplayDamage(damageText);
            return;
        }

        ItemData selectedItem = selectedSlot.itemData;

        if (selectedItem.itemType != resourceNodeData.requiredType)
        {
            damageText = $"Requires {resourceNodeData.requiredType}";
            DisplayDamage(damageText);
            return;
        }

        if (selectedItem.weaponData == null)
        {
            damageText = $"Requires {resourceNodeData.requiredType}";
            DisplayDamage(damageText);
            return;
        }

        int toolDamage = selectedItem.weaponData.damage;

        currentDurability -= toolDamage;
        damageText = toolDamage.ToString();

        DisplayDamage(damageText);

        if (currentDurability <= 0)
        {
            DestroyNode();
        }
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
        DamagePopup popup = Instantiate(
            damagePopupPrefab,
            damagePopupParent,
            false
        );

        RectTransform popupRect = popup.GetComponent<RectTransform>();

        Vector3 targetWorldPosition = transform.position;
        Vector2 screenPosition = Camera.main.WorldToScreenPoint(targetWorldPosition);

        Vector2 screenCenter = new Vector2(
            Screen.width / 2f,
            Screen.height / 2f
        );

        Vector2 blendedScreenPosition = Vector2.Lerp(
            screenCenter,
            screenPosition,
            0.6f
        );

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            damagePopupParent,
            blendedScreenPosition,
            null,
            out Vector2 localPoint
        );

        popupRect.anchoredPosition = localPoint;
        popup.Initialize(damage);
    }
}
using UnityEngine;
using TMPro;
using System;

public class ResourceNodeInteractable : Interactable, IPrimaryActionTarget
{
    [SerializeField] private string nodeId;
    [SerializeField] private ItemType requiredType;
    [SerializeField] private int durability = 100;
    [SerializeField] private ItemData droppedItem;
    [SerializeField] private int droppedItemQuantity = 1;
    [SerializeField] private string resourceName;
    [SerializeField] private DamagePopup damagePopupPrefab;
    [SerializeField] private RectTransform damagePopupParent;
    [SerializeField] private Canvas damagePopupCanvas;
    [SerializeField] private float dropRadius = 1.0f;
    [SerializeField] private int maxStackPerDrop = 1;
    [SerializeField] private WorldResourceNodeManager worldResourceNodeManager;
    private bool isDestroyed;

    public string NodeId => nodeId;
    
    private string damageText;

    private void Awake()
    {
        if (worldResourceNodeManager == null)
        {
            worldResourceNodeManager =
                FindAnyObjectByType<WorldResourceNodeManager>();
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
        return $"{resourceName}";
    }

    public void OnPrimaryAction(PlayerAction playerAction, InventorySlot selectedSlot)
    {
        if (selectedSlot == null || selectedSlot.IsEmpty || selectedSlot.itemData.itemType != requiredType)
        {
            damageText = $"Requires {requiredType.ToString()}";
        } 
        else if (requiredType == selectedSlot.itemData.itemType && selectedSlot.itemData.weaponData != null)
        {
            durability -= selectedSlot.itemData.weaponData.damage;
            damageText = selectedSlot.itemData.weaponData.damage.ToString();
            if (durability <= 0 && !isDestroyed)
            {
                isDestroyed = true;
                DropItems(droppedItem, droppedItemQuantity);
                worldResourceNodeManager.MarkDestroyed(this);
                Destroy(gameObject);
            }
        }        

        DisplayDamage(damageText);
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
        Vector2 blendedScreenPosition = Vector2.Lerp(screenCenter, screenPosition, 0.6f);

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            damagePopupParent,
            blendedScreenPosition,
            null,
            out Vector2 localPoint
        );

        popupRect.anchoredPosition = localPoint;
        popup.Initialize(damage);
    }

    private void DropItems(ItemData itemToDrop, int quantity)
    {
        int remainingItems = quantity;
        while (remainingItems > 0)
        {
            int stackAmount = Mathf.Min(maxStackPerDrop, remainingItems);

            Vector3 randomOffset = new Vector3(
                UnityEngine.Random.Range(-dropRadius, dropRadius),
                0f,
                UnityEngine.Random.Range(-dropRadius, dropRadius)
            );

            Vector3 spawnPosition = transform.position + randomOffset;
            GameObject droppedObject = Instantiate(
                itemToDrop.droppedPrefab,
                spawnPosition,
                Quaternion.identity
            );

            DroppedInteractable droppedItem = droppedObject.GetComponent<DroppedInteractable>();

            if (droppedItem != null)
            {
                droppedItem.SetItem(itemToDrop, stackAmount);
            }

            remainingItems -= stackAmount;
        }
    }


}

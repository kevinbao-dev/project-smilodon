using UnityEngine;
using System;
using System.Collections.Generic;

public class InventoryContainer : MonoBehaviour
{
    [SerializeField] protected int inventorySize = 32;
    [SerializeField] protected List<InventorySlot> slots = new();
    public event Action<List<InventorySlot>> OnInventoryChanged;

    protected virtual void Awake()
    {
        for (int i = 0; i < inventorySize; i++)
        {
            slots.Add(new InventorySlot());
        }
    }

    public List<InventorySlot> GetSlots() => slots;

    public void NotifyChanged()
    {
        OnInventoryChanged?.Invoke(slots);
    }

    public int AddObject(ItemData itemData, int quantity)
    {
        int remainingQuantity = quantity;

        foreach (InventorySlot slot in slots)
        {
            if (!slot.IsEmpty && slot.itemData == itemData && !slot.IsFull())
            {
                remainingQuantity = AddObjectToSlot(itemData, remainingQuantity, slot);
                if (remainingQuantity == 0) break;
            }
        }

        foreach (InventorySlot slot in slots)
        {  
            if (remainingQuantity <= 0) break;

            if (slot.IsEmpty)
            {
                remainingQuantity = AddObjectToSlot(itemData, remainingQuantity, slot);
            }
        }

        NotifyChanged();
        return remainingQuantity;
    }

    public int AddObjectToSlot(ItemData itemData, int quantity, InventorySlot slot)
    {
        slot.itemData = itemData;

        int spaceAvailable = itemData.stackSize - slot.quantity;
        int amountToAdd = Mathf.Min(spaceAvailable, quantity);

        slot.quantity += amountToAdd;
        
        return quantity - amountToAdd;
    }

    public void DropItemFromSlot(InventorySlot slotToDrop, int quantity)
    {
        if (slotToDrop == null || slotToDrop.IsEmpty) return;
        int amountToDrop = Mathf.Min(quantity, slotToDrop.quantity);
        ItemData itemData = slotToDrop.itemData;

        Vector3 dropItemPosition = transform.position + transform.forward * 1.5f + Vector3.up * 0.5f;
        GameObject droppedItem = Instantiate(
            itemData.droppedPrefab,
            dropItemPosition,
            Quaternion.identity
        );

        DroppedInteractable droppedInteractable = droppedItem.GetComponent<DroppedInteractable>();
        if (droppedInteractable != null)
        {
            droppedInteractable.SetItem(itemData, amountToDrop);
        }

        slotToDrop.quantity -= amountToDrop;
        
        if (slotToDrop.quantity <= 0) {
            slotToDrop.Clear();
        }
        NotifyChanged();
    }

    public bool IsFull()
    {
        foreach (InventorySlot slot in slots)
        {
            if (slot.IsEmpty) return false;
        }
        return true;
    }

    public bool CanAdd(ItemData itemData, int quantity)
    {
        int remainingQuantity = quantity;
        foreach (InventorySlot slot in slots)
        {
            if (slot.IsEmpty) remainingQuantity -= itemData.stackSize;
            else
            {
                if (slot.itemData == itemData)
                {
                    int availableSpace = itemData.stackSize - slot.quantity;
                    remainingQuantity -= availableSpace;
                }
            }

            if (remainingQuantity <= 0)
            {
                return true;
            }
        }
        return false;
    }

}
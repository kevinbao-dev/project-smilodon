using UnityEngine;
using System;
using System.Collections.Generic;

public class InventoryContainer : MonoBehaviour
{
    [SerializeField] protected int inventorySize = 32;
    [SerializeField] protected List<InventorySlot> slots = new();

    [Header("Drop Settings")]
    [SerializeField] private float xStartOffset = 0f;
    [SerializeField] private float yStartOffset = 0f;
    [SerializeField] private float zStartOffset = 0f;
    [SerializeField] private float yThrowTrajectoryOffset = 0f;
    [SerializeField] private float xDropOffset = 0f;
    [SerializeField] private float yDropOffset = 0f;
    [SerializeField] private float zDropOffset = 0f;
    [SerializeField] private float dropForce = 4f;

    public event Action<List<InventorySlot>> OnInventoryChanged;
    public event Action OnInventoryUpdated;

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
        OnInventoryUpdated?.Invoke();
    }

    public virtual int AddObject(ItemData itemData, int quantity)
    {
        if (itemData == null || quantity <= 0)
        {
            return quantity;
        }

        int remainingQuantity = quantity;

        foreach (InventorySlot slot in slots)
        {
            if (!slot.IsEmpty && slot.itemData == itemData && !slot.IsFull())
            {
                remainingQuantity = AddObjectToSlot(itemData, remainingQuantity, slot);

                if (remainingQuantity == 0)
                {
                    break;
                }
            }
        }

        foreach (InventorySlot slot in slots)
        {
            if (remainingQuantity <= 0)
            {
                break;
            }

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
        if (itemData == null || slot == null || quantity <= 0)
        {
            return quantity;
        }

        slot.itemData = itemData;

        int spaceAvailable = itemData.stackSize - slot.quantity;
        int amountToAdd = Mathf.Min(spaceAvailable, quantity);

        slot.quantity += amountToAdd;

        return quantity - amountToAdd;
    }

    public void DropItemFromSlot(InventorySlot slotToDrop, int quantity)
    {
        if (slotToDrop == null || slotToDrop.IsEmpty) return;
        if (quantity <= 0) return;

        int amountToDrop = Mathf.Min(quantity, slotToDrop.quantity);
        ItemData itemData = slotToDrop.itemData;

        if (itemData == null || itemData.droppedPrefab == null) return;

        Vector3 dropItemStartPosition =
            transform.position
            + Vector3.up * yStartOffset
            + Vector3.forward * xStartOffset
            + Vector3.right * zStartOffset;

        GameObject droppedItem = Instantiate(
            itemData.droppedPrefab,
            dropItemStartPosition,
            Quaternion.identity
        );

        Rigidbody rb = droppedItem.GetComponent<Rigidbody>();

        if (rb != null)
        {
            Vector3 droppedItemOffset = new Vector3(
                UnityEngine.Random.Range(-xDropOffset, xDropOffset),
                UnityEngine.Random.Range(-yDropOffset, yDropOffset),
                UnityEngine.Random.Range(-zDropOffset, zDropOffset)
            );

            Vector3 throwDirection =
                (transform.forward + Vector3.up * yThrowTrajectoryOffset + droppedItemOffset).normalized;

            rb.AddForce(throwDirection * dropForce, ForceMode.Impulse);
        }

        DroppedInteractable droppedInteractable = droppedItem.GetComponent<DroppedInteractable>();

        if (droppedInteractable != null)
        {
            droppedInteractable.SetItem(itemData, amountToDrop);
        }

        slotToDrop.quantity -= amountToDrop;

        if (slotToDrop.quantity <= 0)
        {
            slotToDrop.Clear();
        }

        NotifyChanged();
    }

    public bool IsFull()
    {
        foreach (InventorySlot slot in slots)
        {
            if (slot.IsEmpty)
            {
                return false;
            }
        }

        return true;
    }

    public bool CanAdd(ItemData itemData, int quantity)
    {
        if (itemData == null) return false;
        if (quantity <= 0) return true;

        int remainingQuantity = quantity;

        foreach (InventorySlot slot in slots)
        {
            if (slot.IsEmpty)
            {
                remainingQuantity -= itemData.stackSize;
            }
            else if (slot.itemData == itemData)
            {
                int availableSpace = itemData.stackSize - slot.quantity;
                remainingQuantity -= availableSpace;
            }

            if (remainingQuantity <= 0)
            {
                return true;
            }
        }

        return false;
    }

    public bool HasItem(ItemCost cost)
    {
        if (cost == null || cost.itemData == null)
        {
            return false;
        }

        return CountItem(cost.itemData) >= cost.quantity;
    }

    public bool HasItems(List<ItemCost> costs)
    {
        if (costs == null)
        {
            return false;
        }

        foreach (ItemCost cost in costs)
        {
            if (!HasItem(cost))
            {
                return false;
            }
        }

        return true;
    }

    public bool ConsumeItems(List<ItemCost> costs)
    {
        if (costs == null)
        {
            return false;
        }

        if (!HasItems(costs))
        {
            return false;
        }

        foreach (ItemCost cost in costs)
        {
            RemoveItemWithoutNotify(cost.itemData, cost.quantity);
        }

        NotifyChanged();
        return true;
    }

    public bool RemoveItem(ItemData itemToRemove, int quantityToRemove)
    {
        if (itemToRemove == null)
        {
            return false;
        }

        if (quantityToRemove <= 0)
        {
            return true;
        }

        if (CountItem(itemToRemove) < quantityToRemove)
        {
            return false;
        }

        RemoveItemWithoutNotify(itemToRemove, quantityToRemove);
        NotifyChanged();

        return true;
    }

    private void RemoveItemWithoutNotify(ItemData itemToRemove, int quantityToRemove)
    {
        int remainingQuantity = quantityToRemove;

        foreach (InventorySlot slot in GetSlots())
        {
            if (slot.IsEmpty || slot.itemData != itemToRemove)
            {
                continue;
            }

            int toRemove = Mathf.Min(slot.quantity, remainingQuantity);

            slot.quantity -= toRemove;
            remainingQuantity -= toRemove;

            if (slot.quantity <= 0)
            {
                slot.Clear();
            }

            if (remainingQuantity <= 0)
            {
                return;
            }
        }
    }

    public int CountItem(ItemData itemData)
    {
        if (itemData == null)
        {
            return 0;
        }

        int totalCount = 0;

        foreach (InventorySlot slot in GetSlots())
        {
            if (!slot.IsEmpty && slot.itemData == itemData)
            {
                totalCount += slot.quantity;
            }
        }

        return totalCount;
    }

    public virtual List<InventorySaveData> GetSaveData()
    {
        List<InventorySaveData> saveData = new();
        List<InventorySlot> slots = GetSlots();

        for (int i = 0; i < slots.Count; i++)
        {
            InventorySlot slot = slots[i];

            if (slot.IsEmpty)
            {
                continue;
            }

            saveData.Add(new InventorySaveData
            {
                itemId = slot.itemData.itemId,
                index = i,
                quantity = slot.quantity
            });
        }

        return saveData;
    }

    public virtual void LoadSaveData(List<InventorySaveData> saveData, GameDataDatabase gameDatabase)
    {
        if (saveData == null || gameDatabase == null)
        {
            return;
        }

        List<InventorySlot> slots = GetSlots();

        foreach (InventorySlot slot in slots)
        {
            slot.Clear();
        }

        foreach (InventorySaveData savedItem in saveData)
        {
            ItemData itemData = gameDatabase.GetItemById(savedItem.itemId);

            if (itemData == null)
            {
                continue;
            }

            if (savedItem.index < 0 || savedItem.index >= slots.Count)
            {
                continue;
            }

            slots[savedItem.index].SetItem(itemData, savedItem.quantity);
        }

        NotifyChanged();
    }

    public void ClearInventory()
    {
        foreach (InventorySlot slot in slots)
        {
            slot.Clear();
        }

        NotifyChanged();
    }
}
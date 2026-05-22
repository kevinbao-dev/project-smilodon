using UnityEngine;
using System.Collections.Generic;
using System;


public class PlayerInventory : MonoBehaviour
{
    [SerializeField] private int inventorySize = 32;
    [SerializeField] private int hotbarSize = 8;
    private int prevCount;
    private bool itemFound;
    private List<InventorySlot> slots = new();
    public event Action<List<InventorySlot>> OnInventoryChanged;
    
    
    private void Awake()
    {
        for (int i = 0; i < inventorySize; i++)
        {
            slots.Add(new InventorySlot());
        }
    }

    public void AddObject(ItemData itemData, int quantity)
    {
        int remainingQuantity = quantity;

        foreach (var slot in slots)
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
        if (remainingQuantity > 0)
        {
            foreach (var slot in slots)
            {
                if (slot.IsEmpty)
                {
                    remainingQuantity = AddObjectToSlot(itemData, remainingQuantity, slot);
                    if (remainingQuantity == 0)
                    {
                        break;
                    }
                }
            }
        }
        OnInventoryChanged?.Invoke(slots);
    }

    private int AddObjectToSlot(ItemData itemData, int quantity, InventorySlot slot)
    {
        slot.itemData = itemData;
        int spaceAvailable = itemData.stackSize - slot.quantity;
        int toAdd = Mathf.Min(quantity, spaceAvailable);
        slot.quantity += toAdd;
        return quantity - toAdd;
    }

    public List<InventorySlot> GetInventorySlots() => slots;
}

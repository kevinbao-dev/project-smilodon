using UnityEngine;
using System;
using System.Collections.Generic;
using TMPro;
public class ItemTransactionSystem : MonoBehaviour
{
    [SerializeField] private List<ItemTransactionData> availableTransactions;
    [SerializeField] private TMP_Text transactionResultText;
    public static event Action<string> OnFeedbackMessageRequested;

    public List<ItemTransactionData> GetAvailableTransactions() => availableTransactions;

    public bool CanAffordTransaction(InventoryContainer inventory, ItemTransactionData transaction)
    {
        foreach (ItemCost cost in transaction.costs)
        {
            int ownedQuantity = CountItem(inventory, cost.itemData);
            if (ownedQuantity < cost.quantity)
            {
                return false;
            }
        }
        return true;
    }   

    //TODO refactor to reference count / consume methods from inventory container directly

    public bool TryTransaction(InventoryContainer inventory, ItemTransactionData transaction)
    {
        if (!CanAffordTransaction(inventory, transaction))
        {
            return false;
        }

        if (!inventory.CanAdd(transaction.outputItem, transaction.outputQuantity))
        {   
            OnFeedbackMessageRequested?.Invoke("No room in inventory");
            return false;
        }

        ConsumeTransactionCost(inventory, transaction);
        inventory.AddObject(transaction.outputItem, transaction.outputQuantity);
        inventory.NotifyChanged();
        
        string displayResult = transaction.outputQuantity > 1
            ? $"Crafted {transaction.outputItem.itemName} x{transaction.outputQuantity.ToString()}"
            : $"Crafted {transaction.outputItem.itemName}";
        OnFeedbackMessageRequested?.Invoke(displayResult);
        return true;
    }

    private int CountItem(InventoryContainer inventory, ItemData itemData)
    {
        int total = 0;
        foreach (InventorySlot slot in inventory.GetSlots())
        {
            if (slot.itemData == itemData)
            {
                total += slot.quantity;
            }
        }
        return total;
    }

    private void ConsumeTransactionCost(InventoryContainer inventory, ItemTransactionData transaction)
    {
        foreach (ItemCost cost in transaction.costs)
        {
            int remainingCost = cost.quantity;
            foreach (InventorySlot slot in inventory.GetSlots())
            {
                if (slot.itemData == cost.itemData)
                {
                    int toRemove = Mathf.Min(slot.quantity, cost.quantity);
                    slot.quantity -= toRemove;
                    remainingCost -= toRemove;
                    if (slot.quantity <= 0)
                    {
                        slot.Clear();
                    }

                    if (remainingCost <= 0)
                    {
                        break;
                    }
                }
            }
        }
    }

    private void RemoveItemQuantity(InventoryContainer inventory, ItemData itemData, int quantity)
    {
        int remainingCost = quantity;
        foreach (InventorySlot slot in inventory.GetSlots())
        {
            if (slot.IsEmpty || slot.itemData != itemData) continue;

            int amountToRemove = Mathf.Min(slot.quantity, remainingCost);

            slot.quantity -= amountToRemove;
            remainingCost -= amountToRemove;

            if (slot.quantity <= 0)
            {
                slot.Clear();
            }

            if (remainingCost <= 0)
            {
                break;
            }
            
        }
    }
}


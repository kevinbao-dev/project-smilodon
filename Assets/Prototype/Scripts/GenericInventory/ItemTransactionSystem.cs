using UnityEngine;
using System;
using System.Collections.Generic;

public class ItemTransactionSystem : MonoBehaviour
{
    [SerializeField] private List<ItemTransactionData> availableTransactions;

    public static event Action<string> OnFeedbackMessageRequested;

    public List<ItemTransactionData> GetAvailableTransactions()
    {
        return availableTransactions;
    }

    public bool CanAffordTransaction(InventoryContainer inventory, ItemTransactionData transaction)
    {
        if (inventory == null || transaction == null)
        {
            return false;
        }

        return inventory.HasItems(transaction.costs);
    }

    public bool TryTransaction(InventoryContainer inventory, ItemTransactionData transaction)
    {
        if (inventory == null || transaction == null)
        {
            return false;
        }

        if (!CanAffordTransaction(inventory, transaction))
        {
            return false;
        }

        if (transaction.outputItem == null || transaction.outputQuantity <= 0)
        {
            return false;
        }

        if (!inventory.CanAdd(transaction.outputItem, transaction.outputQuantity))
        {
            OnFeedbackMessageRequested?.Invoke("No room in inventory");
            return false;
        }

        bool consumedCosts = inventory.ConsumeItems(transaction.costs);

        if (!consumedCosts)
        {
            return false;
        }

        inventory.AddObject(transaction.outputItem, transaction.outputQuantity);

        string displayResult = transaction.outputQuantity > 1
            ? $"Crafted {transaction.outputItem.itemName} x{transaction.outputQuantity}"
            : $"Crafted {transaction.outputItem.itemName}";

        OnFeedbackMessageRequested?.Invoke(displayResult);

        return true;
    }
}
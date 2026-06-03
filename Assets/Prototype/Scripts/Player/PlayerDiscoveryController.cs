using UnityEngine;
using System;
using System.Collections.Generic;

public class PlayerDiscoveryController : MonoBehaviour
{
    [Header("Recipe Unlocking")]
    [SerializeField] private List<ItemTransactionData> transactionsToCheck = new();

    [Header("Starting Discoveries")]
    [SerializeField] private List<ItemData> startingDiscoveredItems = new();

    private readonly HashSet<ItemData> discoveredItems = new();
    private readonly HashSet<ItemTransactionData> unlockedTransactions = new();

    public event Action<ItemData> OnItemDiscovered;
    public event Action<ItemTransactionData> OnTransactionUnlocked;
    public event Action OnDiscoveryChanged;

    public static event Action<string> OnFeedbackMessageRequested;

    private void Awake()
    {
        InitializeStartingDiscoveries();
        RebuildUnlockedTransactions();
    }

    private void InitializeStartingDiscoveries()
    {
        foreach (ItemData itemData in startingDiscoveredItems)
        {
            if (itemData == null) continue;

            discoveredItems.Add(itemData);
        }
    }

    public bool TryDiscoverItem(ItemData itemData)
    {
        if (itemData == null)
        {
            return false;
        }

        if (discoveredItems.Contains(itemData))
        {
            return false;
        }

        discoveredItems.Add(itemData);

        OnItemDiscovered?.Invoke(itemData);
        OnDiscoveryChanged?.Invoke();

        OnFeedbackMessageRequested?.Invoke($"New Material Discovered: {itemData.itemName}");

        CheckForNewlyUnlockedTransactions();

        return true;
    }

    public bool HasDiscoveredItem(ItemData itemData)
    {
        if (itemData == null)
        {
            return false;
        }

        return discoveredItems.Contains(itemData);
    }

    public bool IsTransactionUnlocked(ItemTransactionData transaction)
    {
        if (transaction == null)
        {
            return false;
        }

        return unlockedTransactions.Contains(transaction);
    }

    public List<ItemTransactionData> GetUnlockedTransactions(List<ItemTransactionData> sourceTransactions)
    {
        List<ItemTransactionData> filteredTransactions = new();

        if (sourceTransactions == null)
        {
            return filteredTransactions;
        }

        foreach (ItemTransactionData transaction in sourceTransactions)
        {
            if (transaction == null) continue;

            if (IsTransactionUnlocked(transaction))
            {
                filteredTransactions.Add(transaction);
            }
        }

        return filteredTransactions;
    }

    private void CheckForNewlyUnlockedTransactions()
    {
        foreach (ItemTransactionData transaction in transactionsToCheck)
        {
            if (transaction == null) continue;
            if (unlockedTransactions.Contains(transaction)) continue;

            if (CanUnlockTransaction(transaction))
            {
                unlockedTransactions.Add(transaction);

                OnTransactionUnlocked?.Invoke(transaction);
                OnDiscoveryChanged?.Invoke();

                string transactionName = GetTransactionDisplayName(transaction);
                OnFeedbackMessageRequested?.Invoke($"New Recipe Unlocked: {transactionName}");
            }
        }
    }

    private void RebuildUnlockedTransactions()
    {
        unlockedTransactions.Clear();

        foreach (ItemTransactionData transaction in transactionsToCheck)
        {
            if (transaction == null) continue;

            if (CanUnlockTransaction(transaction))
            {
                unlockedTransactions.Add(transaction);
            }
        }

        OnDiscoveryChanged?.Invoke();
    }

    private bool CanUnlockTransaction(ItemTransactionData transaction)
    {
        if (transaction == null)
        {
            return false;
        }

        if (transaction.costs == null || transaction.costs.Count == 0)
        {
            return true;
        }

        foreach (ItemCost cost in transaction.costs)
        {
            if (cost == null || cost.itemData == null)
            {
                return false;
            }

            if (!HasDiscoveredItem(cost.itemData))
            {
                return false;
            }
        }

        return true;
    }

    private string GetTransactionDisplayName(ItemTransactionData transaction)
    {
        if (transaction == null)
        {
            return "";
        }

        if (!string.IsNullOrWhiteSpace(transaction.displayName))
        {
            return transaction.displayName;
        }

        if (transaction.outputItem != null)
        {
            return transaction.outputItem.itemName;
        }

        return "Unknown Recipe";
    }

    public DiscoverySaveData GetSaveData()
    {
        DiscoverySaveData saveData = new();

        foreach (ItemData itemData in discoveredItems)
        {
            if (itemData == null) continue;
            if (string.IsNullOrWhiteSpace(itemData.itemId)) continue;

            saveData.discoveredItemIds.Add(itemData.itemId);
        }

        return saveData;
    }

    public void LoadSaveData(DiscoverySaveData saveData, GameDataDatabase gameDatabase)
    {
        discoveredItems.Clear();
        unlockedTransactions.Clear();

        InitializeStartingDiscoveries();

        if (saveData != null && gameDatabase != null)
        {
            foreach (string itemId in saveData.discoveredItemIds)
            {
                if (string.IsNullOrWhiteSpace(itemId)) continue;

                ItemData itemData = gameDatabase.GetItemById(itemId);

                if (itemData == null) continue;

                discoveredItems.Add(itemData);
            }
        }

        RebuildUnlockedTransactions();
    }
}
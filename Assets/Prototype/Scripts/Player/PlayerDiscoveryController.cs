using UnityEngine;
using System;
using System.Collections.Generic;

public class PlayerDiscoveryController : MonoBehaviour
{
    [Header("Recipe Unlocking")]
    [SerializeField] private List<ItemTransactionData> transactionsToCheck = new();

    [Header("Buildable Unlocking")]
    [SerializeField] private List<BuildableData> buildablesToCheck = new();

    [Header("Starting Discoveries")]
    [SerializeField] private List<ItemData> startingDiscoveredItems = new();
    [SerializeField] private List<BiomeData> startingDiscoveredBiomes = new();

    private readonly HashSet<ItemData> discoveredItems = new();
    private readonly HashSet<BiomeData> discoveredBiomes = new();

    private readonly HashSet<ItemTransactionData> unlockedTransactions = new();
    private readonly HashSet<BuildableData> unlockedBuildables = new();

    public event Action<ItemData> OnItemDiscovered;
    public event Action<BiomeData> OnBiomeDiscovered;

    public event Action<ItemTransactionData> OnTransactionUnlocked;
    public event Action<BuildableData> OnBuildableUnlocked;

    public event Action OnDiscoveryChanged;

    private void Awake()
    {
        InitializeStartingDiscoveries();
        RebuildUnlockedTransactions();
        RebuildUnlockedBuildables();
    }

    private void InitializeStartingDiscoveries()
    {
        foreach (ItemData itemData in startingDiscoveredItems)
        {
            if (itemData == null) continue;

            discoveredItems.Add(itemData);
        }

        foreach (BiomeData biomeData in startingDiscoveredBiomes)
        {
            if (biomeData == null) continue;

            discoveredBiomes.Add(biomeData);
        }
    }

    public bool TryDiscoverItem(ItemData itemData)
    {
        if (itemData == null)
        {
            return false;
        }

        Debug.Log("Trying to discover item: " + itemData.itemName);

        if (discoveredItems.Contains(itemData))
        {
            return false;
        }

        discoveredItems.Add(itemData);

        OnItemDiscovered?.Invoke(itemData);
        OnDiscoveryChanged?.Invoke();

        FeedbackManager.Instance.ShowDiscoveryMessage($"New Material Discovered: {itemData.itemName}");

        CheckForNewlyUnlockedTransactions();
        CheckForNewlyUnlockedBuildables();

        return true;
    }

    public bool TryDiscoverBiome(BiomeData biomeData)
    {
        if (biomeData == null)
        {
            return false;
        }

        Debug.Log("Trying to discover biome: " + biomeData.displayName);

        if (discoveredBiomes.Contains(biomeData))
        {
            return false;
        }

        discoveredBiomes.Add(biomeData);

        OnBiomeDiscovered?.Invoke(biomeData);
        OnDiscoveryChanged?.Invoke();

        string message = GetBiomeDiscoveryMessage(biomeData);
        FeedbackManager.Instance.ShowDiscoveryMessage(message);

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

    public bool HasDiscoveredBiome(BiomeData biomeData)
    {
        if (biomeData == null)
        {
            return false;
        }

        return discoveredBiomes.Contains(biomeData);
    }

    public bool IsTransactionUnlocked(ItemTransactionData transaction)
    {
        if (transaction == null)
        {
            return false;
        }

        return unlockedTransactions.Contains(transaction);
    }

    public bool IsBuildableUnlocked(BuildableData buildable)
    {
        if (buildable == null)
        {
            return false;
        }

        return unlockedBuildables.Contains(buildable);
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

    public List<BuildableData> GetUnlockedBuildables(List<BuildableData> sourceBuildables)
    {
        List<BuildableData> filteredBuildables = new();

        if (sourceBuildables == null)
        {
            return filteredBuildables;
        }

        foreach (BuildableData buildable in sourceBuildables)
        {
            if (buildable == null) continue;

            if (IsBuildableUnlocked(buildable))
            {
                filteredBuildables.Add(buildable);
            }
        }

        return filteredBuildables;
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

                FeedbackManager.Instance.ShowDiscoveryMessage($"New Recipe Unlocked: {transactionName}");
            }
        }
    }

    private void CheckForNewlyUnlockedBuildables()
    {
        foreach (BuildableData buildable in buildablesToCheck)
        {
            if (buildable == null) continue;
            if (unlockedBuildables.Contains(buildable)) continue;

            if (CanUnlockBuildable(buildable))
            {
                unlockedBuildables.Add(buildable);

                OnBuildableUnlocked?.Invoke(buildable);
                OnDiscoveryChanged?.Invoke();

                string buildableName = GetBuildableDisplayName(buildable);

                FeedbackManager.Instance.ShowDiscoveryMessage($"New Buildable Unlocked: {buildableName}");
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

    private void RebuildUnlockedBuildables()
    {
        unlockedBuildables.Clear();

        foreach (BuildableData buildable in buildablesToCheck)
        {
            if (buildable == null) continue;

            if (CanUnlockBuildable(buildable))
            {
                unlockedBuildables.Add(buildable);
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

    private bool CanUnlockBuildable(BuildableData buildable)
    {
        if (buildable == null)
        {
            return false;
        }

        if (buildable.costs == null || buildable.costs.Count == 0)
        {
            return true;
        }

        foreach (ItemCost cost in buildable.costs)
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

    private string GetBuildableDisplayName(BuildableData buildable)
    {
        if (buildable == null)
        {
            return "";
        }

        if (!string.IsNullOrWhiteSpace(buildable.displayName))
        {
            return buildable.displayName;
        }

        return "Unknown Buildable";
    }

    private string GetBiomeDiscoveryMessage(BiomeData biomeData)
    {
        if (biomeData == null)
        {
            return "";
        }

        if (!string.IsNullOrWhiteSpace(biomeData.discoveryMessage))
        {
            return biomeData.discoveryMessage;
        }

        if (!string.IsNullOrWhiteSpace(biomeData.displayName))
        {
            return $"New Biome Discovered: {biomeData.displayName}";
        }

        return "New Biome Discovered";
    }

    public DiscoverySaveData GetSaveData()
    {
        DiscoverySaveData saveData = new();

        if (saveData.discoveredItemIds == null)
        {
            saveData.discoveredItemIds = new List<string>();
        }

        if (saveData.discoveredBiomeIds == null)
        {
            saveData.discoveredBiomeIds = new List<string>();
        }

        foreach (ItemData itemData in discoveredItems)
        {
            if (itemData == null) continue;
            if (string.IsNullOrWhiteSpace(itemData.itemId)) continue;

            saveData.discoveredItemIds.Add(itemData.itemId);
        }

        foreach (BiomeData biomeData in discoveredBiomes)
        {
            if (biomeData == null) continue;
            if (string.IsNullOrWhiteSpace(biomeData.biomeId)) continue;

            saveData.discoveredBiomeIds.Add(biomeData.biomeId);
        }

        return saveData;
    }

    public void LoadSaveData(DiscoverySaveData saveData, GameDataDatabase gameDatabase)
    {
        discoveredItems.Clear();
        discoveredBiomes.Clear();
        unlockedTransactions.Clear();
        unlockedBuildables.Clear();

        InitializeStartingDiscoveries();

        if (saveData != null && gameDatabase != null)
        {
            LoadDiscoveredItems(saveData, gameDatabase);
            LoadDiscoveredBiomes(saveData, gameDatabase);
        }

        RebuildUnlockedTransactions();
        RebuildUnlockedBuildables();
    }

    private void LoadDiscoveredItems(DiscoverySaveData saveData, GameDataDatabase gameDatabase)
    {
        if (saveData.discoveredItemIds == null)
        {
            return;
        }

        foreach (string itemId in saveData.discoveredItemIds)
        {
            if (string.IsNullOrWhiteSpace(itemId)) continue;

            ItemData itemData = gameDatabase.GetItemById(itemId);

            if (itemData == null) continue;

            discoveredItems.Add(itemData);
        }
    }

    private void LoadDiscoveredBiomes(DiscoverySaveData saveData, GameDataDatabase gameDatabase)
    {
        if (saveData.discoveredBiomeIds == null)
        {
            return;
        }

        foreach (string biomeId in saveData.discoveredBiomeIds)
        {
            if (string.IsNullOrWhiteSpace(biomeId)) continue;

            BiomeData biomeData = gameDatabase.GetBiomeById(biomeId);

            if (biomeData == null) continue;

            discoveredBiomes.Add(biomeData);
        }
    }
}
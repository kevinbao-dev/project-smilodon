using System.Collections.Generic;
using UnityEngine;

public class BuildableDestructionController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WorldBuildableManager worldBuildableManager;
    [SerializeField] private GameDataDatabase gameDataDatabase;

    [Header("VFX")]
    [SerializeField] private GameObject destroyEffectPrefab;

    [Header("Drops")]
    [SerializeField] private float dropRadius = 1.0f;
    [SerializeField] private int maxStackPerDrop = 1;

    private void Awake()
    {
        if (worldBuildableManager == null)
        {
            worldBuildableManager = FindAnyObjectByType<WorldBuildableManager>();
        }
    }

    public void DestroyBuildable(PlacedBuildable placedBuildable)
    {
        if (placedBuildable == null) return;
        if (placedBuildable.IsDestroyed) return;

        placedBuildable.MarkDestroyed();

        DropBuildableCosts(placedBuildable);
        DropStorageContainerItems(placedBuildable);
        PlayDestroyEffect(placedBuildable.transform.position);

        if (worldBuildableManager != null)
        {
            worldBuildableManager.UnregisterBuildable(placedBuildable);
        }

        Destroy(placedBuildable.gameObject);
    }

    private void DropBuildableCosts(PlacedBuildable placedBuildable)
    {
        if (placedBuildable == null) return;
        if (placedBuildable.buildableData == null) return;
        if (placedBuildable.buildableData.costs == null) return;

        foreach (ItemCost cost in placedBuildable.buildableData.costs)
        {
            if (cost == null) continue;
            if (cost.itemData == null) continue;
            if (cost.quantity <= 0) continue;

            DropItems(
                cost.itemData,
                cost.quantity,
                placedBuildable.transform.position
            );
        }
    }

    private void DropStorageContainerItems(PlacedBuildable placedBuildable)
    {
        if (placedBuildable == null) return;
        if (gameDataDatabase == null) return;

        InventoryContainer container =
            placedBuildable.GetComponent<InventoryContainer>();

        if (container == null) return;

        List<InventorySaveData> inventoryItems = container.GetSaveData();

        if (inventoryItems == null || inventoryItems.Count == 0) return;

        foreach (InventorySaveData itemSaveData in inventoryItems)
        {
            if (itemSaveData == null) continue;
            if (string.IsNullOrWhiteSpace(itemSaveData.itemId)) continue;
            if (itemSaveData.quantity <= 0) continue;

            ItemData itemData = gameDataDatabase.GetItemById(itemSaveData.itemId);

            if (itemData == null) continue;

            DropItems(
                itemData,
                itemSaveData.quantity,
                placedBuildable.transform.position
            );
        }
    }

    private void DropItems(ItemData itemToDrop, int quantity, Vector3 centerPosition)
    {
        if (itemToDrop == null) return;
        if (itemToDrop.droppedPrefab == null) return;
        if (quantity <= 0) return;

        int remainingItems = quantity;

        while (remainingItems > 0)
        {
            int stackAmount = Mathf.Min(maxStackPerDrop, remainingItems);

            Vector3 randomOffset = new Vector3(
                Random.Range(-dropRadius, dropRadius),
                0f,
                Random.Range(-dropRadius, dropRadius)
            );

            Vector3 spawnPosition = centerPosition + randomOffset;

            GameObject droppedObject = Instantiate(
                itemToDrop.droppedPrefab,
                spawnPosition,
                Quaternion.identity
            );

            DroppedInteractable droppedItem =
                droppedObject.GetComponent<DroppedInteractable>();

            if (droppedItem != null)
            {
                droppedItem.SetItem(itemToDrop, stackAmount);
            }

            remainingItems -= stackAmount;
        }
    }

    private void PlayDestroyEffect(Vector3 position)
    {
        if (destroyEffectPrefab == null) return;

        GameObject effect = Instantiate(
            destroyEffectPrefab,
            position,
            Quaternion.identity
        );

        Destroy(effect, 1.5f);
    }
}
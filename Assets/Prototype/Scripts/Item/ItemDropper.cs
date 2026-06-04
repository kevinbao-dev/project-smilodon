using System.Collections.Generic;
using UnityEngine;

public class ItemDropper : MonoBehaviour
{
    [Header("Drop Settings")]
    [SerializeField] private float dropRadius = 1.0f;
    [SerializeField] private int maxStackPerDrop = 1;
    [SerializeField] private float spawnHeightOffset = 0f;

    public void DropLoot(IEnumerable<ItemDrop> lootTable)
    {
        if (lootTable == null) return;

        foreach (ItemDrop drop in lootTable)
        {
            TryDropItem(drop);
        }
    }

    private void TryDropItem(ItemDrop drop)
    {
        if (drop == null) return;
        if (drop.itemData == null) return;
        if (drop.itemData.droppedPrefab == null) return;
        if (drop.maxQuantity <= 0) return;
        if (drop.minQuantity > drop.maxQuantity) return;

        if (Random.value > drop.dropChance) return;

        int quantity = Random.Range(drop.minQuantity, drop.maxQuantity + 1);

        SpawnItemStacks(drop.itemData, quantity);
    }

    private void SpawnItemStacks(ItemData itemToDrop, int quantity)
    {
        int remainingItems = quantity;

        while (remainingItems > 0)
        {
            int stackAmount = Mathf.Min(maxStackPerDrop, remainingItems);

            Vector3 randomOffset = new Vector3(
                Random.Range(-dropRadius, dropRadius),
                spawnHeightOffset,
                Random.Range(-dropRadius, dropRadius)
            );

            Vector3 spawnPosition = transform.position + randomOffset;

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
}
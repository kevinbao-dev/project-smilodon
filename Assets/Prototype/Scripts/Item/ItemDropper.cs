using System.Collections.Generic;
using UnityEngine;

public class ItemDropper : MonoBehaviour
{
    [Header("Drop Settings")]
    [SerializeField] private float dropRadius = 1.0f;
    [SerializeField] private int maxStackPerDrop = 1;
    
    [Tooltip("How far above the node to start the ground check raycast.")]
    [SerializeField] private float raycastStartHeight = 5f;
    
    [Tooltip("Layers the loot can safely land on (e.g., Terrain, Default).")]
    [SerializeField] private LayerMask groundLayerMask;

    [Tooltip("Small offset to prevent the item's pivot from clipping perfectly into the floor.")]
    [SerializeField] private float surfacePadding = 0.25f;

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
        if (drop == null || drop.itemData == null || drop.itemData.droppedPrefab == null) return;
        if (drop.maxQuantity <= 0 || drop.minQuantity > drop.maxQuantity) return;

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

            // 1. Calculate random X and Z around the node
            float randomX = Random.Range(-dropRadius, dropRadius);
            float randomZ = Random.Range(-dropRadius, dropRadius);

            // 2. Start the raycast high above the node's origin
            Vector3 rayStart = new Vector3(
                transform.position.x + randomX, 
                transform.position.y + raycastStartHeight, 
                transform.position.z + randomZ
            );

            Vector3 finalSpawnPosition = rayStart;

            // 3. Shoot a ray straight down to find the exact floor height
            // We cast down by the start height + a buffer to ensure we hit the ground below
            if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, raycastStartHeight + 10f, groundLayerMask))
            {
                // Set the spawn exactly on the surface, plus a tiny bit of padding
                finalSpawnPosition = hit.point + (Vector3.up * surfacePadding);
            }
            else
            {
                // Fallback just in case the raycast somehow misses the world entirely
                finalSpawnPosition = transform.position + new Vector3(randomX, surfacePadding, randomZ);
                Debug.LogWarning($"[ItemDropper] Ground raycast missed for {itemToDrop.name}. Using fallback position.");
            }

            // 4. Spawn the item
            GameObject droppedObject = Instantiate(
                itemToDrop.droppedPrefab,
                finalSpawnPosition,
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
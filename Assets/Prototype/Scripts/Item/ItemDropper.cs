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

    // ADDED: Physics Scatter settings to control the "burst"
    [Header("Physics Scatter")]
    [SerializeField] private float scatterForce = 3f;
    [SerializeField] private float upwardPop = 4f;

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
            if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, raycastStartHeight + 10f, groundLayerMask))
            {
                // CHANGE: Spawn them slightly up in the air above the hit point with some random vertical variance
                // This prevents perfect overlap on the Y axis that causes the explosion!
                float airHangTimeOffset = Random.Range(0.5f, 1.5f);
                finalSpawnPosition = hit.point + (Vector3.up * (surfacePadding + airHangTimeOffset));
            }
            else
            {
                finalSpawnPosition = transform.position + new Vector3(randomX, surfacePadding + 1f, randomZ);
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

            // 5. Apply the controlled physical pop!
            if (droppedObject.TryGetComponent(out Rigidbody rb))
            {   
                rb.maxDepenetrationVelocity = 2f;
                // Determine the outward direction from the center
                Vector3 popDirection = new Vector3(randomX, upwardPop, randomZ).normalized;
                
                // Add an impulse force to toss it outward
                rb.AddForce(popDirection * scatterForce, ForceMode.Impulse);
                
                // Add random rotation so it tumbles nicely through the air
                rb.AddTorque(Random.insideUnitSphere * scatterForce, ForceMode.Impulse);
            }

            remainingItems -= stackAmount;
        }
    }
}
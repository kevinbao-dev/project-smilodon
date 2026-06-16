using UnityEngine;

public class PlayerEquipment : MonoBehaviour
{
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private Transform equippedItemHolder; // Right Hand
    [SerializeField] private Transform leftEquippedItemHolder; // Left Hand
    [SerializeField] private GameObject buildToolPrefab;
    
    private GameObject currentEquippedObject;
    private GameObject currentEquippedPrefab;
    
    // Caching for Build Mode
    private GameObject cachedEquippedPrefab;
    private Transform cachedEquippedHolder; 

    private void Awake()
    {
        if (inventory == null)
        {
            inventory = GetComponent<PlayerInventory>();
        }
    }

    private void OnEnable()
    {
        inventory.OnHotbarSelectionChanged += HandleEquipmentChanged;
    }

    private void OnDisable()
    {
        inventory.OnHotbarSelectionChanged -= HandleEquipmentChanged;
    }

    private void HandleEquipmentChanged(int index)
    {
        ClearEquippedObject();
        if (index < 0)
        {
            return;
        }
        
        InventorySlot slot = inventory.GetInventorySlots()[index];
        if (slot == null || slot.IsEmpty || slot.itemData.equippedPrefab == null || slot.itemData.weaponData == null)
        {
            return;
        }

        // 1. Determine which hand to use based on the WeaponData
        Transform targetHolder = equippedItemHolder; // Default to Right Hand
        
        if (slot.itemData.weaponData.equipHand == EquipHand.LeftHand)
        {
            targetHolder = leftEquippedItemHolder;
        }

        // 2. Equip to the correct hand
        EquipPrefab(slot.itemData.equippedPrefab, targetHolder);
    }

    private void ClearEquippedObject()
    {
        if (currentEquippedObject != null)
        {
            Destroy(currentEquippedObject);
            currentEquippedObject = null;
            currentEquippedPrefab = null;
        }
    }

    public void SetBuildToolEnabled(bool buildModeEnabled)
    {
        if (buildModeEnabled)
        {   
            // 1. Cache the current item AND which hand it was in
            cachedEquippedPrefab = currentEquippedPrefab;
            cachedEquippedHolder = currentEquippedObject != null ? currentEquippedObject.transform.parent : equippedItemHolder;
            
            // 2. Equip the build tool (Assuming it always goes in the right hand)
            EquipPrefab(buildToolPrefab, equippedItemHolder);
        }
        else
        {   
            // 3. Restore the old item to its original hand
            EquipPrefab(cachedEquippedPrefab, cachedEquippedHolder != null ? cachedEquippedHolder : equippedItemHolder);
            
            cachedEquippedPrefab = null;
            cachedEquippedHolder = null;
        }
    }

    // Unified method that accepts the target Transform
    private void EquipPrefab(GameObject prefab, Transform targetHolder)
    {
        ClearEquippedObject();

        if (prefab == null || targetHolder == null) return;

        currentEquippedPrefab = prefab;
        currentEquippedObject = Instantiate(prefab, targetHolder);
        currentEquippedObject.transform.localPosition = Vector3.zero;
        currentEquippedObject.transform.localRotation = Quaternion.identity;
    }
}
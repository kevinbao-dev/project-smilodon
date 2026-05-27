using UnityEngine;

public class PlayerEquipment : MonoBehaviour
{
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private Transform equippedItemHolder;
    [SerializeField] private GameObject buildToolPrefab;
    private GameObject currentEquippedObject;
    private GameObject currentEquippedPrefab;
    private GameObject cachedEquippedPrefab;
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
        if (slot == null || slot.IsEmpty || slot.itemData.equippedPrefab == null)
        {
            return;
        }
        EquipPrefab(slot.itemData.equippedPrefab);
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
            cachedEquippedPrefab = currentEquippedPrefab;
            EquipPrefab(buildToolPrefab);
        }
        else
        {   
            EquipPrefab(cachedEquippedPrefab);
            cachedEquippedPrefab = null;
        }
    }

    private void EquipPrefab(GameObject prefab)
    {
        ClearEquippedObject();

        if (prefab == null) return;

        currentEquippedPrefab = prefab;
        currentEquippedObject = Instantiate(prefab, equippedItemHolder);
        currentEquippedObject.transform.localPosition = Vector3.zero;
        currentEquippedObject.transform.localRotation = Quaternion.identity;
    }
}

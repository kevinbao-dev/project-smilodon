using UnityEngine;

public class PlayerEquipment : MonoBehaviour
{
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private Transform equippedItemHolder;
    private GameObject currentEquippedObject;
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

        currentEquippedObject = Instantiate(
            slot.itemData.equippedPrefab,
            equippedItemHolder
        );

        currentEquippedObject.transform.localPosition = Vector3.zero;
        currentEquippedObject.transform.localRotation = Quaternion.identity;
    }

    private void ClearEquippedObject()
    {
        if (currentEquippedObject != null)
        {
            Destroy(currentEquippedObject);
            currentEquippedObject = null;
        }
    }
}

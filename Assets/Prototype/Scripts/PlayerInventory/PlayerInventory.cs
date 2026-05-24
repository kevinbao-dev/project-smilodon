using UnityEngine;
using System.Collections.Generic;
using System;
using UnityEngine.InputSystem;


public class PlayerInventory : MonoBehaviour
{
    [SerializeField] private int inventorySize = 32;
    [SerializeField] private int hotbarSize = 8;
    private PlayerInputActions playerInputActions;
    private bool itemFound;
    private List<InventorySlot> slots = new();
    public event Action<List<InventorySlot>> OnInventoryChanged;
    public event Action<int> OnHotbarSelectionChanged;
    private int selectedHotbarIndex = -1;
    
    
    private void Awake()
    {
        for (int i = 0; i < inventorySize; i++)
        {
            slots.Add(new InventorySlot());
        }
        playerInputActions = new PlayerInputActions();
        playerInputActions.Player.HotbarSelect.performed += ctx =>
        {
            string keyPressed = ctx.control.displayName;
            int indexPressed = int.Parse(keyPressed) - 1;
            HandleHotbarSelect(indexPressed);
        };

        playerInputActions.Player.DropItem.performed += ctx =>
        {   
            HandleHotbarDrop();
        };
    }

    private void OnEnable()
    {
        playerInputActions.Enable();
    }

    private void OnDisable()
    {
        playerInputActions.Disable();
    }

    private void HandleHotbarDrop()
    {
        if (selectedHotbarIndex == -1) return;

        DropItemFromSlot(slots[selectedHotbarIndex], 1);

        if (slots[selectedHotbarIndex].IsEmpty)
        {
            HandleHotbarSelect(selectedHotbarIndex);
        }

    }

    public void DropItemFromSlot(InventorySlot slotToDrop, int quantity)
    {
        if (slotToDrop == null || slotToDrop.IsEmpty) return;
        int amountToDrop = Mathf.Min(quantity, slotToDrop.quantity);
        ItemData itemData = slotToDrop.itemData;

        Vector3 dropItemPosition = transform.position + transform.forward * 1.5f + Vector3.up * 0.5f;
        GameObject droppedItem = Instantiate(
            itemData.droppedPrefab,
            dropItemPosition,
            Quaternion.identity
        );

        DroppedInteractable droppedInteractable = droppedItem.GetComponent<DroppedInteractable>();
        if (droppedInteractable != null)
        {
            droppedInteractable.SetItem(itemData, amountToDrop);
        }

        slotToDrop.quantity -= amountToDrop;
        
        if (slotToDrop.quantity <= 0) {
            slotToDrop.Clear();
        }
        OnInventoryChanged?.Invoke(slots);
    }
    public void HandleHotbarSelect(int index)
    {
        InventorySlot slot = slots[index];
        if (selectedHotbarIndex == index || slot.IsEmpty)
        {
            selectedHotbarIndex = -1;
        }
        else
        {
            selectedHotbarIndex = index;
        }
        OnHotbarSelectionChanged?.Invoke(selectedHotbarIndex);
    }

    public int AddObject(ItemData itemData, int quantity)
    {
        int remainingQuantity = quantity;

        foreach (var slot in slots)
        {
            if (!slot.IsEmpty && slot.itemData == itemData && !slot.IsFull())
            {
                remainingQuantity = AddObjectToSlot(itemData, remainingQuantity, slot);
                if (remainingQuantity == 0)
                {
                    break;
                }
            }
        }
        if (remainingQuantity > 0)
        {
            foreach (var slot in slots)
            {
                if (slot.IsEmpty)
                {
                    remainingQuantity = AddObjectToSlot(itemData, remainingQuantity, slot);
                    if (remainingQuantity == 0)
                    {
                        break;
                    }
                }
            }
        }
        OnInventoryChanged?.Invoke(slots);
        return remainingQuantity;
    }

    public int AddObjectToSlot(ItemData itemData, int quantity, InventorySlot slot)
    {
        slot.itemData = itemData;
        int spaceAvailable = itemData.stackSize - slot.quantity;
        int toAdd = Mathf.Min(quantity, spaceAvailable);
        slot.quantity += toAdd;
        return quantity - toAdd;
    }

    public InventorySlot GetSelectedHotbarSlot()
    {
        if (selectedHotbarIndex < 0)
        {
            return null;
        }
        return slots[selectedHotbarIndex];
    }

    public List<InventorySlot> GetInventorySlots() => slots;
    public int GetSelectedHotbarIndex() => selectedHotbarIndex;

}

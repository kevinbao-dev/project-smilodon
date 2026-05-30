using UnityEngine;
using System.Collections.Generic;
using System;
using UnityEngine.InputSystem;


public class PlayerInventory : InventoryContainer
{
    [SerializeField] private int hotbarSize = 8;
    private PlayerInputActions playerInputActions;
    private bool itemFound;
    public event Action<int> OnHotbarSelectionChanged;
    private int selectedHotbarIndex = -1;
    
    
    protected override void Awake()
    {
        base.Awake();
        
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
    public void RefreshSelectedHotbarItem()
    {
        OnHotbarSelectionChanged?.Invoke(selectedHotbarIndex);
    }
    
    
    //TODO: Refactor input logic to use gamestatecontroller.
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
    public InventorySlot GetSelectedHotbarSlot()
    {
        if (selectedHotbarIndex < 0)
        {
            return null;
        }
        return slots[selectedHotbarIndex];
    }

    public List<InventorySaveData> GetSaveData()
    {
        List<InventorySaveData> inventorySaveData = new();

        for (int i = 0; i < slots.Count; i++)
        {
            InventorySlot slot = slots[i];
            if (slot.IsEmpty || slot.itemData == null) continue;

            inventorySaveData.Add(
                new InventorySaveData
                {
                    itemId = slot.itemData.itemId,
                    index = i,
                    quantity = slot.quantity
                }
            );
        }

        return inventorySaveData;
    }

    public void LoadSaveData(List<InventorySaveData> saveData, GameDataDatabase database)
    {
        ClearInventory();

        foreach (InventorySaveData savedItem in saveData)
        {
            ItemData itemData = database.GetItemById(savedItem.itemId);
            if (itemData == null) continue;
            if (savedItem.index < 0 || savedItem.index >= slots.Count) continue;

            slots[savedItem.index].SetItem(itemData, savedItem.quantity);
        }

        NotifyChanged();
    }

    public List<InventorySlot> GetInventorySlots() => GetSlots();
    public int GetSelectedHotbarIndex() => selectedHotbarIndex;
    public int GetHotbarSize() => hotbarSize;

}

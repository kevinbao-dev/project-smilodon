using UnityEngine;
using System.Collections.Generic;
using System;
using UnityEngine.InputSystem;


public class PlayerInventory : InventoryContainer
{
    [SerializeField] private int hotbarSize = 8;
    [SerializeField] private PlayerDiscoveryController discoveryController;
    [SerializeField] private GameStateController gameStateController;
    [SerializeField] private Animator playerAnimator;

    [SerializeField] private List<EquipmentSlot> equipmentSlots = new()
        {
            new EquipmentSlot { armorType = ArmorType.Head },
            new EquipmentSlot { armorType = ArmorType.Gloves },
            new EquipmentSlot { armorType = ArmorType.Chest },
            new EquipmentSlot { armorType = ArmorType.Legs },
            new EquipmentSlot { armorType = ArmorType.Shoes },
            new EquipmentSlot { armorType = ArmorType.Jewelry },
        };
    
    private PlayerInputActions playerInputActions;
    private bool itemFound;

    public event Action<int> OnHotbarSelectionChanged;
    public event Action OnEquipmentChanged;

    private int selectedHotbarIndex = -1;
    
    
    protected override void Awake()
    {
        base.Awake();
        
        playerInputActions = new PlayerInputActions();
        playerInputActions.Player.HotbarSelect.performed += ctx =>
        {   
            if (gameStateController != null && !gameStateController.CanUseHotbar)
            {
                return;
            }
            string keyPressed = ctx.control.displayName;

            if (int.TryParse(keyPressed, out int rawIndex))
            {
                int indexPressed = rawIndex - 1;
                if (indexPressed >= 0 && indexPressed < hotbarSize)
                {
                    HandleHotbarSelect(indexPressed);
                }
            }
        };

        playerInputActions.Player.DropItem.performed += ctx =>
        {   
            if (gameStateController != null && !gameStateController.CanUseHotbar)
            {
                return;
            }
            HandleHotbarDrop();
        };
    }

    private void OnEnable() => playerInputActions.Enable();
    private void OnDisable() => playerInputActions.Disable();

    public List<EquipmentSlot> GetEquipmentSlots() => equipmentSlots;

    public override int AddObject(ItemData itemData, int quantity)
    {
        int remainingQuantity = base.AddObject(itemData, quantity);
        int amountAdded = quantity - remainingQuantity;

        if (amountAdded > 0 && discoveryController != null)
        {
            discoveryController.TryDiscoverItem(itemData);
        }

        return remainingQuantity;
    }

    public void NotifyEquipmentChanged()
    {
        OnEquipmentChanged?.Invoke();
        //TODO: // Hook up stat recalculations here later (e.g., playerStats.UpdateArmor(CalculateTotalArmor()))
    }

    private void HandleHotbarDrop()
    {
        if (gameStateController != null && !gameStateController.CanUseHotbar)
        {
            return;
        }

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
        if (gameStateController != null && !gameStateController.CanUseHotbar)
        {
            return;
        }
        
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

        // int currentWeaponStyle = 0;
        // if (slots[selectedHotbarIndex] != null && !slots[selectedHotbarIndex].IsEmpty && slots[selectedHotbarIndex].itemData.weaponData != null)
        // {
        //     currentWeaponStyle = (int)slots[selectedHotbarIndex].itemData.weaponData.animStyle;
        // }

        // playerAnimator.SetInteger("WeaponStyle", currentWeaponStyle);
        return slots[selectedHotbarIndex];
    }

    public override List<InventorySaveData> GetSaveData()
    {
        // 1. Get standard items (0 to slots.Count - 1) from the base container class
        List<InventorySaveData> baseData = base.GetSaveData();

        // 2. Append the unique player armor data using the custom offset limit
        for (int i = 0; i < equipmentSlots.Count; i++)
        {
            EquipmentSlot eqSlot = equipmentSlots[i];
            if (eqSlot.IsEmpty) continue;

            baseData.Add(new InventorySaveData
            {
                itemId = eqSlot.itemData.itemId,
                index = 1000 + i, // Unique player equipment marker
                quantity = 1
            });
        }

        return baseData;
    }

    public override void LoadSaveData(List<InventorySaveData> saveData, GameDataDatabase gameDatabase)
    {
        if (saveData == null) return;
        
        // Clear equipment slots locally before processing
        foreach (var eqSlot in equipmentSlots)
        {
            eqSlot.Clear();
        }

        // Filter out the equipment data FIRST so it doesn't pass to the base container loop
        List<InventorySaveData> normalItems = new List<InventorySaveData>();

        foreach (InventorySaveData savedItem in saveData)
        {
            if (savedItem.index >= 1000)
            {
                int eqIndex = savedItem.index - 1000;
                ItemData itemData = gameDatabase.GetItemById(savedItem.itemId);
                
                if (itemData != null && eqIndex >= 0 && eqIndex < equipmentSlots.Count)
                {
                    equipmentSlots[eqIndex].SetItem(itemData);
                }
            }
            else
            {
                // Gather standard slots to give to the base class
                normalItems.Add(savedItem);
            }
        }

        // Pass the filtered data back to the base script to safely populate regular slots
        base.LoadSaveData(normalItems, gameDatabase);
        
        // Fire your player UI updates
        NotifyEquipmentChanged();
    }

    public List<InventorySlot> GetInventorySlots() => GetSlots();
    public int GetSelectedHotbarIndex() => selectedHotbarIndex;
    public int GetHotbarSize() => hotbarSize;

}

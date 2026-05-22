using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;


public class PlayerInventoryUI : MonoBehaviour
{
    [SerializeField] private PlayerInventory playerInventory;
    [SerializeField] private List<InventorySlotUI> hotbarSlotUis;
    [SerializeField] private List<InventorySlotUI> inventorySlotUis;
    [SerializeField] private GameObject hotbarPanel;
    [SerializeField] private GameObject inventoryPanel;
    private PlayerInputActions playerInputActions;
    private bool isInventoryOpen;

    private void Awake()
    {
        if (playerInventory == null)
        {
            playerInventory = GetComponent<PlayerInventory>();
        }
        playerInputActions = new PlayerInputActions();

        hotbarSlotUis = new List<InventorySlotUI>(
            hotbarPanel.GetComponentsInChildren<InventorySlotUI>(true)
        );
        
        inventorySlotUis = new List<InventorySlotUI>(
            inventoryPanel.GetComponentsInChildren<InventorySlotUI>(true)
        );
    }
    private void Start()
    {
        isInventoryOpen = false;
        inventoryPanel.SetActive(false);
        hotbarPanel.SetActive(true);
        UpdateHotbarPanelUI(playerInventory.GetInventorySlots());
        
    }
    private void OnEnable()
    {
        playerInputActions.Enable();
        playerInventory.OnInventoryChanged += HandleInventoryChanged;
    }
    private void OnDisable()
    {
        playerInputActions.Disable();
        playerInventory.OnInventoryChanged -= HandleInventoryChanged;
    }
    
    private void HandleInventoryChanged(List<InventorySlot> slots)
    {
        UpdateHotbarPanelUI(slots);
        if (isInventoryOpen)
        {
            UpdateInventoryPanelUI(slots);
        }

    }

    private void Update()
    {
        if (playerInputActions.Player.Menu.triggered)
        {
            if (isInventoryOpen)
            {
                CloseInventory();
            }
            else
            {
                OpenInventory();
            }
        }
        if (playerInputActions.Player.MenuExit.triggered)
        {
            if (isInventoryOpen)
            {
                CloseInventory();
            }
        }
    }
    private void OpenInventory()
    {
        isInventoryOpen = true;
        inventoryPanel.SetActive(true);
        hotbarPanel.SetActive(false);
        UpdateInventoryPanelUI(playerInventory.GetInventorySlots());
    }

    private void CloseInventory()
    {
        isInventoryOpen = false;
        inventoryPanel.SetActive(false);
        hotbarPanel.SetActive(true);
        UpdateHotbarPanelUI(playerInventory.GetInventorySlots());
    }

    private void UpdateHotbarPanelUI(List<InventorySlot> slots)
    {
        for (int i = 0; i < hotbarSlotUis.Count; i++)
        {
            hotbarSlotUis[i].SetSlot(slots[i]);
        }
    }

    private void UpdateInventoryPanelUI(List<InventorySlot> slots)
    {
        for (int i = 0; i < inventorySlotUis.Count; i++)
        {
            inventorySlotUis[i].SetSlot(slots[i]);
        }
    }

}

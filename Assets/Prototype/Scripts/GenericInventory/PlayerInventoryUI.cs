using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.UI;


public class PlayerInventoryUI : MonoBehaviour
{
    [SerializeField] private PlayerInventory playerInventory;
    [SerializeField] private InventoryPanelUI playerInventoryPanel;
    [SerializeField] private InventoryPanelUI hotbarPanelUI;
    [SerializeField] private InventoryPanelUI storagePanelUI;
    [SerializeField] private GameObject transactionPanelRoot;
    [SerializeField] private GameObject storagePanelRoot;
    [SerializeField] private ItemTransactionPanelUI transactionPanelUI;
    [SerializeField] private GameObject hotbarPanel;
    [SerializeField] private GameObject inventoryPanel;
    [SerializeField] private Image cursorItemIcon;
    [SerializeField] private TMP_Text cursorQuantityText;
    [SerializeField] private RectTransform cursorItemHolderVisual;
    [SerializeField] private RectTransform inventoryPanelRect;
    [SerializeField] private RectTransform storagePanelRect;
    [SerializeField] private RectTransform transactionPanelRect;
    [SerializeField] private Texture2D cursorTexture;
    [SerializeField] private Vector2 cursorHotspot;
    [SerializeField] private GameStateController gameStateController;

    private PlayerInputActions playerInputActions;
    private bool isInventoryOpen;
    public event Action<bool> OnInventoryOpenChanged;
    private InventoryContainer activeStorageContainer;
    private ItemTransactionSystem activeTransactionSystem;

    private InventorySlot cursorInventory;
    private InventoryContainer cursorOriginalContainer;
    private int cursorOriginalSlotIndex = -1;

    private void Awake()
    {
        if (playerInventory == null)
        {
            playerInventory = GetComponent<PlayerInventory>();
        }
        playerInputActions = new PlayerInputActions();
        
    }
    private void Start()
    {   
        playerInventoryPanel.Bind(playerInventory);
        hotbarPanelUI.Bind(playerInventory);

        playerInventoryPanel.OnPanelSlotClicked += HandlePanelSlotClicked;
        playerInventoryPanel.OnPanelSlotHoveredChanged += HandlePanelSlotHoveredChanged;

        hotbarPanelUI.OnPanelSlotClicked += HandlePanelSlotClicked;
        hotbarPanelUI.OnPanelSlotHoveredChanged += HandlePanelSlotHoveredChanged;

        isInventoryOpen = false;
        inventoryPanel.SetActive(false);
        storagePanelRoot.SetActive(false);
        storagePanelUI.gameObject.SetActive(false);
        transactionPanelRoot.SetActive(false);
        transactionPanelUI.gameObject.SetActive(false);
        hotbarPanel.SetActive(true);
        cursorInventory = new InventorySlot();
        UpdateCursorVisual();
        hotbarPanelUI.Refresh();
        
    }
    private void OnEnable()
    {
        playerInputActions.Enable();
        playerInventory.OnInventoryChanged += HandleInventoryChanged;
        playerInventory.OnHotbarSelectionChanged += HandleHotbarSelectionChanged;
    }
    private void OnDisable()
    {
        playerInputActions.Disable();
        playerInventory.OnInventoryChanged -= HandleInventoryChanged;
        playerInventory.OnHotbarSelectionChanged -= HandleHotbarSelectionChanged;
    }
    
    private void RefreshUI()
    {
        UpdateCursorVisual();
        playerInventoryPanel.Refresh();
        hotbarPanelUI.Refresh();

        if (storagePanelUI.gameObject.activeSelf)
        {
            storagePanelUI.Refresh();
        }

        if (transactionPanelUI.gameObject.activeSelf)
        {
            transactionPanelUI.Refresh();
        }
    }
    private void SetInventoryCursor()
    {
        cursorHotspot = new Vector2(cursorTexture.width / 2f, cursorTexture.height / 2f);
        Cursor.SetCursor(cursorTexture, cursorHotspot, CursorMode.Auto);
    }

    private void HandleInventoryChanged(List<InventorySlot> slots)
    {
        hotbarPanelUI.Refresh();
        if (isInventoryOpen)
        {
            playerInventoryPanel.Refresh();
        }

    }

    private void Update()
    {
        if (!cursorInventory.IsEmpty)
        {
            cursorItemHolderVisual.position = Mouse.current.position.ReadValue();
        }
        
        //TODO: Refactor input logic to use gamestatecontroller.
        if (isInventoryOpen && !cursorInventory.IsEmpty && playerInputActions.Player.DropItem.triggered)
        {
            cursorOriginalContainer.DropItemFromSlot(cursorInventory, cursorInventory.quantity);
            cursorOriginalSlotIndex = -1;
            cursorOriginalContainer = null;
            UpdateCursorVisual();
        }
        
    //TODO: Refactor input logic to use gamestatecontroller.
        if (isInventoryOpen && !cursorInventory.IsEmpty && playerInputActions.Player.LeftClick.triggered)
        {   
            bool mouseInsideStorage = false;
            bool mouseInsideTransaction = false;
            bool mouseInsideInventory = RectTransformUtility.RectangleContainsScreenPoint(
                inventoryPanelRect,
                Mouse.current.position.ReadValue()
            );

            if (storagePanelUI != null && storagePanelUI.gameObject.activeSelf)
            {
                mouseInsideStorage = RectTransformUtility.RectangleContainsScreenPoint(
                    storagePanelRect,
                    Mouse.current.position.ReadValue()
                );
            }

            if (transactionPanelUI != null && transactionPanelUI.gameObject.activeSelf)
            {
                mouseInsideTransaction = RectTransformUtility.RectangleContainsScreenPoint(
                    transactionPanelRect,
                    Mouse.current.position.ReadValue()
                );
            }
            
            if (!mouseInsideInventory && !mouseInsideStorage && !mouseInsideTransaction)
            {
                cursorOriginalContainer.DropItemFromSlot(cursorInventory, cursorInventory.quantity);
                cursorOriginalSlotIndex = -1;
                cursorOriginalContainer = null;
                UpdateCursorVisual();
            }
        }
    }

    private void UpdateCursorVisual()
    {
        bool hasItem = !cursorInventory.IsEmpty;

        if (!hasItem)
        {
            cursorItemIcon.enabled = false;
            cursorQuantityText.text = "";
            return;
        }

        ItemData cursorItem = cursorInventory.itemData;
        cursorItemIcon.enabled = true;

        cursorItemIcon.sprite = cursorItem.icon;
        cursorQuantityText.text = cursorInventory.quantity > 1 ? cursorInventory.quantity.ToString() : "";
    }
    public void OpenInventory()
    {
        isInventoryOpen = true;
        inventoryPanel.SetActive(true);
        hotbarPanel.SetActive(false);
        
        playerInventoryPanel.Refresh();
        hotbarPanelUI.Refresh();

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SetInventoryCursor();

        OnInventoryOpenChanged?.Invoke(isInventoryOpen);
    }

    public void CloseInventory()
    {
        List<InventorySlot> slots = playerInventory.GetSlots();
        if (!cursorInventory.IsEmpty && cursorOriginalSlotIndex >= 0 && cursorOriginalContainer != null)
        {
            InventorySlot originalSlot = cursorOriginalContainer.GetSlots()[cursorOriginalSlotIndex];
            originalSlot.itemData = cursorInventory.itemData;
            originalSlot.quantity += cursorInventory.quantity;
        }

        cursorInventory.Clear();
        cursorOriginalSlotIndex = -1;
        cursorOriginalContainer = null;
        ClearHoveredSlots();
        UpdateCursorVisual();
        CloseStorage();
        CloseItemTransactionSystem();

        isInventoryOpen = false;
        inventoryPanel.SetActive(false);
        hotbarPanel.SetActive(true);

        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        OnInventoryOpenChanged?.Invoke(isInventoryOpen);
    }

    private void ClearHoveredSlots()
    {
        playerInventoryPanel.SetHovered(-1);
        hotbarPanelUI.SetHovered(-1);
        if (storagePanelUI != null)
        {
            storagePanelUI.SetHovered(-1);
        }
        
        if (transactionPanelUI != null)
        {
            transactionPanelUI.SetHovered(-1);
        }
    }

    private void HandlePanelSlotClicked(InventoryContainer container, int index, PointerEventData.InputButton button)
    {
        bool shiftHeld = Keyboard.current.leftShiftKey.isPressed;
        bool ctrlHeld = Keyboard.current.leftCtrlKey.isPressed;

        if (button == PointerEventData.InputButton.Left)
        {
            HandleSlotLeftClicked(container, index, shiftHeld, ctrlHeld);
            return;
        }
        if (button == PointerEventData.InputButton.Right)
        {
            HandleSlotRightClicked(container, index, shiftHeld, ctrlHeld);
            return;
        }
    }

    #region HandleSlotRightClickedMethods
    private void HandleSlotRightClicked(InventoryContainer container, int index, bool shiftHeld, bool ctrlHeld)
    {
        List<InventorySlot> slots = container.GetSlots();
        InventorySlot clickedSlot = slots[index];
        
        if (shiftHeld && !ctrlHeld && cursorInventory.IsEmpty && !clickedSlot.IsEmpty && clickedSlot.quantity >= 1) PickUpHalfSlot(container, index, clickedSlot);

        if (!shiftHeld && !ctrlHeld)
        {
            if (cursorInventory.IsEmpty)
            {
                if (clickedSlot.IsEmpty) return;
                PickUpOneSlot(container, index, clickedSlot);
            }
            else
            {
                if (clickedSlot.IsEmpty)
                {
                    PlaceOneFromCursor(container, index, clickedSlot);
                }
                else
                {
                    if (clickedSlot.itemData == cursorInventory.itemData && !clickedSlot.IsFull())
                    {
                        PlaceOneFromCursor(container, index, clickedSlot);
                    }
                }   
            }
        }
        RefreshUI();

    }
    
    private void PickUpHalfSlot(InventoryContainer container, int index, InventorySlot targetSlot)
    {
        int halfQuantity = (int) Math.Ceiling(targetSlot.quantity / 2.0f);
        cursorOriginalContainer = container;
        cursorOriginalSlotIndex = index;
        cursorInventory.itemData = targetSlot.itemData;
        cursorInventory.quantity = halfQuantity;
        targetSlot.quantity -= halfQuantity;

        if (targetSlot.quantity <= 0)
        {
            targetSlot.Clear();
        }
    }
    private void PickUpOneSlot(InventoryContainer container, int index, InventorySlot targetSlot)
    {
        cursorOriginalContainer = container;
        cursorOriginalSlotIndex = index;
        cursorInventory.itemData = targetSlot.itemData;
        cursorInventory.quantity = 1;
        targetSlot.quantity -= 1;

        if (targetSlot.quantity <= 0)
        {
            targetSlot.Clear();
        }
    }
    private void PlaceOneFromCursor(InventoryContainer container, int index, InventorySlot targetSlot)
    {
        targetSlot.itemData = cursorInventory.itemData;
        targetSlot.quantity += 1;
        cursorInventory.quantity -= 1;

        if (cursorInventory.IsEmpty)
        {   
            cursorOriginalContainer = null;
            cursorOriginalSlotIndex = -1;
            cursorInventory.Clear();
        }
    }
    #endregion HandleSlotRightClickedMethods

    #region HandleSlotLeftClickedMethods
    private void HandleSlotLeftClicked(InventoryContainer container, int index, bool shiftHeld, bool ctrlHeld)
    {   
        List<InventorySlot> slots = container.GetSlots();
        InventorySlot clickedSlot = slots[index];

        if (!shiftHeld && !ctrlHeld)
        {
            if (cursorInventory.IsEmpty && !clickedSlot.IsEmpty) PickUpWholeSlot(container, index, clickedSlot);
            else
            {
                if (clickedSlot.IsEmpty) PlaceWholeCursorSlot(container, index, clickedSlot);
                else
                {
                    if (clickedSlot.itemData == cursorInventory.itemData) MergeWholeCursorSlot(container, index, clickedSlot);
                    else SwapCursorWithSlot(container, index, clickedSlot);
                }
            } 
        }

        if (!shiftHeld && ctrlHeld)
        {
            if (container == playerInventory && (storagePanelUI == null || !storagePanelUI.gameObject.activeSelf))
            {
                DropSlot(container, clickedSlot);
            }
        }

        if (shiftHeld && !ctrlHeld && cursorInventory.IsEmpty)
        {
            if (container == playerInventory)
            {
                if (storagePanelUI != null && storagePanelUI.gameObject.activeSelf)
                {
                    MoveSlotBetweenContainers(playerInventory, index, activeStorageContainer);
                }
            }
            else
            {
                MoveSlotBetweenContainers(container, index, playerInventory);
            }
        }
        RefreshHotbarEquipment(playerInventory, index);
        RefreshUI();
    }
    
    private void MoveSlotBetweenContainers(InventoryContainer source, int index, InventoryContainer target)
    {
        InventorySlot sourceSlot = source.GetSlots()[index];

        if (sourceSlot.IsEmpty) return;

        ItemData itemData = sourceSlot.itemData;
        int sourceQuantity = sourceSlot.quantity;

        int remainingQuantity = target.AddObject(itemData, sourceQuantity);
        int movedQuantity = sourceQuantity - remainingQuantity;

        sourceSlot.quantity -= movedQuantity;

        if (sourceSlot.quantity <= 0)
        {
            sourceSlot.Clear();
        }

        source.NotifyChanged();
        target.NotifyChanged();
        
    }
    private void PickUpWholeSlot(InventoryContainer container, int index, InventorySlot targetSlot)
    {
        cursorOriginalContainer = container;
        cursorOriginalSlotIndex = index;
        cursorInventory.itemData = targetSlot.itemData;
        cursorInventory.quantity = targetSlot.quantity;
        targetSlot.Clear();
        if (container == playerInventory && playerInventory.GetSelectedHotbarIndex() == index) playerInventory.HandleHotbarSelect(index);  
    }
    private void PlaceWholeCursorSlot(InventoryContainer container, int index, InventorySlot targetSlot)
    {
        targetSlot.itemData = cursorInventory.itemData;
        targetSlot.quantity = cursorInventory.quantity;
        cursorInventory.Clear();
        cursorOriginalSlotIndex = -1;
        cursorOriginalContainer = null;
    }
    private void MergeWholeCursorSlot(InventoryContainer container, int index, InventorySlot targetSlot)
    {   
        int spaceAvailable = targetSlot.itemData.stackSize - targetSlot.quantity;
        int amountToMove = Mathf.Min(spaceAvailable, cursorInventory.quantity);
        
        targetSlot.quantity += amountToMove;
        cursorInventory.quantity -= amountToMove;

        if (cursorInventory.quantity <= 0)
        {
            cursorInventory.Clear();
            cursorOriginalSlotIndex = -1;
            cursorOriginalContainer = null;
        }
    }
    private void DropSlot(InventoryContainer container, InventorySlot targetSlot)
    {
        container.DropItemFromSlot(targetSlot, targetSlot.quantity);
    }

    // Expand later to support cross-container switch
    private void SwapCursorWithSlot(InventoryContainer container, int index, InventorySlot targetSlot)
    {
        if (cursorOriginalSlotIndex >= 0 && cursorOriginalContainer != null)
        { 
            InventorySlot originalSlot = cursorOriginalContainer.GetSlots()[cursorOriginalSlotIndex];
            if (originalSlot.IsEmpty || originalSlot.quantity <= 0)
            {
                originalSlot.itemData = targetSlot.itemData;
                originalSlot.quantity = targetSlot.quantity;
                targetSlot.itemData = cursorInventory.itemData;
                targetSlot.quantity = cursorInventory.quantity;
                cursorInventory.Clear();
                cursorOriginalContainer = null;
                cursorOriginalSlotIndex = -1;    
            }
        }
    }
    #endregion HandleSlotLeftClickedMethods

    private void HandlePanelSlotHoveredChanged(InventoryContainer container, int index, bool IsHovered)
    {
        int hoveredIndex = IsHovered ? index : -1;
        if (container == playerInventory)
        {
            playerInventoryPanel.SetHovered(hoveredIndex);
            hotbarPanelUI.SetHovered(hoveredIndex);
        }
        else
        {
            if (storagePanelUI != null && storagePanelUI.gameObject.activeSelf)
            {
                storagePanelUI.SetHovered(hoveredIndex);
            }
        }
        
    }
    private void HandleHotbarSelectionChanged(int index)
    {
        hotbarPanelUI.SetSelected(index);
        playerInventoryPanel.SetSelected(index);
    }

    private void RefreshHotbarEquipment(InventoryContainer container, int index)
    {
        if (container != playerInventory) return;
        if (index < 0 || index >= playerInventory.GetHotbarSize()) return;

        playerInventory.RefreshSelectedHotbarItem();
    }

    private void HandleTransactionSelected(ItemTransactionData transaction)
    {
        if (activeTransactionSystem == null) return;

        bool transactionResult = activeTransactionSystem.TryTransaction(playerInventory, transaction);
        if (!transactionResult)

        RefreshUI();
    }

    public void OpenStorage(InventoryContainer storage)
    {
        gameStateController.HandleInventoryPressed();
        
        storagePanelRoot.SetActive(true);
        storagePanelUI.gameObject.SetActive(true);
        storagePanelUI.Bind(storage);

        storagePanelUI.OnPanelSlotClicked -= HandlePanelSlotClicked;
        storagePanelUI.OnPanelSlotHoveredChanged -= HandlePanelSlotHoveredChanged;

        storagePanelUI.OnPanelSlotClicked += HandlePanelSlotClicked;
        storagePanelUI.OnPanelSlotHoveredChanged += HandlePanelSlotHoveredChanged;

        activeStorageContainer = storage;

        RefreshUI();
    }

    public void CloseItemTransactionSystem()
    {
        ClearHoveredSlots();
        if (transactionPanelUI != null)
        {
            transactionPanelUI.gameObject.SetActive(false);
            activeTransactionSystem = null;
        }
    }

    public void OpenItemTransactionSystem(ItemTransactionSystem itemTransactionSystem)
    {   
        gameStateController.HandleInventoryPressed();
        transactionPanelRoot.SetActive(true);
        transactionPanelUI.gameObject.SetActive(true);
        transactionPanelUI.Bind(itemTransactionSystem);

        transactionPanelUI.OnTransactionSelected -= HandleTransactionSelected;
        transactionPanelUI.OnTransactionSelected += HandleTransactionSelected;

        activeTransactionSystem = itemTransactionSystem;

        RefreshUI();
    }

    public void CloseStorage()
    {
        ClearHoveredSlots();
        
        if (storagePanelRoot != null) 
            storagePanelRoot.SetActive(false);

        if (storagePanelUI != null)
            storagePanelUI.gameObject.SetActive(false);
        
        activeStorageContainer = null;
    }

    public void CloseInventoryIfStorageOpen(InventoryContainer exitedContainer)
    {
        if (storagePanelUI != null && storagePanelUI.gameObject.activeSelf && activeStorageContainer == exitedContainer)
        {
            gameStateController.RequestCloseInventory();
        }
    }

    public void CloseInventoryIfTransactionOpen(ItemTransactionSystem exitedTransactionSystem)
    {
        if (transactionPanelUI != null && transactionPanelUI.gameObject.activeSelf && activeTransactionSystem == exitedTransactionSystem)
        {
            gameStateController.RequestCloseInventory();
        }
    }

    public void SetHotbarEnabled(bool enabled)
    {
        SetHotbarVisible(enabled);
        SetHotbarInputActive(enabled);
    }
    public void SetHotbarVisible(bool enabled)
    {
        hotbarPanel.SetActive(enabled);
    }

    public void SetHotbarInputActive(bool enabled)
    {
        if (enabled)
        {
            playerInputActions.Player.HotbarSelect.Enable();
        }
        else
        {
            playerInputActions.Player.HotbarSelect.Disable();
        }
    }
    
}

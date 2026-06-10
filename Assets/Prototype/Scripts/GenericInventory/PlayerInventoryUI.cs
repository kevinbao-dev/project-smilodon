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
    [SerializeField] private RectTransform equipmentPanelRect;
    [SerializeField] private Texture2D cursorTexture;
    [SerializeField] private Vector2 cursorHotspot;
    [SerializeField] private GameStateController gameStateController;
    [SerializeField] private EquipmentPanelUI equipmentPanelUI;
    [SerializeField] private FoodController foodController;
    
    [Header("Personal Crafting")]
    [SerializeField] private ItemTransactionSystem personalCraftingSystem;

    private PlayerInputActions playerInputActions;
    private bool isInventoryOpen;
    public event Action<bool> OnInventoryOpenChanged;
    private InventoryContainer activeStorageContainer;
    private ItemTransactionSystem activeTransactionSystem;

    private InventorySlot cursorInventory;
    private InventoryContainer cursorOriginalContainer;
    private int cursorOriginalSlotIndex = -1;
    private int cursorOriginalEquipmentIndex = -1;

    private Mouse currentMouse;

    private void Awake()
    {
        if (playerInventory == null)
        {
            playerInventory = GetComponent<PlayerInventory>();
        }
        playerInputActions = new PlayerInputActions();
        currentMouse = Mouse.current;
    }

    private void Start()
    {   
        playerInventoryPanel.Bind(playerInventory);
        hotbarPanelUI.Bind(playerInventory);

        if (equipmentPanelUI != null)
        {
            equipmentPanelUI.Bind(playerInventory.GetEquipmentSlots());
            equipmentPanelUI.OnEquipmentSlotClicked += HandleEquipmentSlotClicked;
            equipmentPanelUI.OnEquipmentSlotHoveredChanged += HandleEquipmentSlotHoveredChanged;
        }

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
        playerInventory.OnEquipmentChanged += HandleEquipmentChanged;
        playerInputActions.Player.PersonalCrafting.performed += HandlePersonalCraftingPressed;
    }

    private void OnDisable()
    {
        playerInputActions.Disable();
        playerInventory.OnInventoryChanged -= HandleInventoryChanged;
        playerInventory.OnHotbarSelectionChanged -= HandleHotbarSelectionChanged;
        playerInventory.OnEquipmentChanged -= HandleEquipmentChanged;
        playerInputActions.Player.PersonalCrafting.performed -= HandlePersonalCraftingPressed;
    }
    
    private void RefreshUI()
    {
        UpdateCursorVisual();
        playerInventoryPanel.Refresh();
        hotbarPanelUI.Refresh();

        if (equipmentPanelUI != null) equipmentPanelUI.Refresh();

        if (storagePanelUI.gameObject.activeSelf) storagePanelUI.Refresh();
        if (transactionPanelUI.gameObject.activeSelf) transactionPanelUI.Refresh();
    }

    private void HandlePersonalCraftingPressed(InputAction.CallbackContext ctx)
    {
        // If the personal crafting panel is already the active view, request the GameStateController to close it.
        // This syncs the overarching game state back to 'Playing' and will trigger CloseInventory() naturally.
        if (transactionPanelUI.gameObject.activeSelf && activeTransactionSystem == personalCraftingSystem)
        {
            gameStateController.RequestCloseInventory();
            return;
        }

        // If the inventory wasn't open at all, open the base UI first
        if (!isInventoryOpen)
        {
            OpenInventory();
        }
        else
        {
            // If they had a storage box or another station open, clean those up before switching
            CloseStorage();
            CloseItemTransactionSystem(); 
        }

        // Inject the player's personal crafting system into the UI.
        // (This already safely calls gameStateController.HandleInventoryPressed() inside it!)
        OpenItemTransactionSystem(personalCraftingSystem);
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
        if (currentMouse == null) return;

        Vector2 mousePosition = currentMouse.position.ReadValue();

        if (!cursorInventory.IsEmpty)
        {
            cursorItemHolderVisual.position = mousePosition;
        }
        
        if (isInventoryOpen && !cursorInventory.IsEmpty && playerInputActions.Player.DropItem.triggered)
        {
            DropCursorItemToWorld();
        }
        
        if (isInventoryOpen && !cursorInventory.IsEmpty && playerInputActions.Player.LeftClick.triggered)
        {   
            bool mouseInsideStorage = false;
            bool mouseInsideTransaction = false;
            bool mouseInsideEquipment = false;
            bool mouseInsideInventory = RectTransformUtility.RectangleContainsScreenPoint(inventoryPanelRect, mousePosition);

            if (storagePanelUI != null && storagePanelUI.gameObject.activeSelf)
            {
                mouseInsideStorage = RectTransformUtility.RectangleContainsScreenPoint(storagePanelRect, mousePosition);
            }

            if (transactionPanelUI != null && transactionPanelUI.gameObject.activeSelf)
            {
                mouseInsideTransaction = RectTransformUtility.RectangleContainsScreenPoint(transactionPanelRect, mousePosition);
            }

            if (equipmentPanelRect != null && equipmentPanelUI.gameObject.activeSelf)
            {
                mouseInsideEquipment = RectTransformUtility.RectangleContainsScreenPoint(equipmentPanelRect, mousePosition);
            }
            
            if (!mouseInsideInventory && !mouseInsideStorage && !mouseInsideTransaction && !mouseInsideEquipment)
            {
                DropCursorItemToWorld();
            }
        }
    }

    private void DropCursorItemToWorld()
    {
        if (cursorOriginalContainer != null)
        {
            cursorOriginalContainer.DropItemFromSlot(cursorInventory, cursorInventory.quantity);
        }
        else
        {
            playerInventory.DropItemFromSlot(cursorInventory, cursorInventory.quantity);
        }
                
        cursorOriginalSlotIndex = -1;
        cursorOriginalEquipmentIndex = -1;
        cursorOriginalContainer = null;
        cursorInventory.Clear();
        UpdateCursorVisual();
    }

    private void UpdateCursorVisual()
    {
        if (cursorInventory.IsEmpty)
        {
            cursorItemIcon.enabled = false;
            cursorQuantityText.text = "";
            return;
        }

        cursorItemIcon.enabled = true;
        cursorItemIcon.sprite = cursorInventory.itemData.icon;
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
        if (!cursorInventory.IsEmpty)
        {
            // Safely attempt to return item to its originating slot if it matches criteria
            if (cursorOriginalSlotIndex >= 0 && cursorOriginalContainer != null)
            {
                InventorySlot originalSlot = cursorOriginalContainer.GetSlots()[cursorOriginalSlotIndex];
                if (originalSlot.IsEmpty || originalSlot.itemData == cursorInventory.itemData)
                {
                    originalSlot.itemData = cursorInventory.itemData;
                    originalSlot.quantity += cursorInventory.quantity;
                    cursorOriginalContainer.NotifyChanged();
                }
                else
                {
                    // Fallback to avoid destroying or overlaying items
                    playerInventory.AddObject(cursorInventory.itemData, cursorInventory.quantity);
                }
            }
            else if (cursorOriginalEquipmentIndex >= 0)
            {
                var eqSlots = playerInventory.GetEquipmentSlots();
                if (eqSlots[cursorOriginalEquipmentIndex].IsEmpty)
                {
                    eqSlots[cursorOriginalEquipmentIndex].SetItem(cursorInventory.itemData);
                    playerInventory.NotifyEquipmentChanged();
                }
                else
                {
                    playerInventory.AddObject(cursorInventory.itemData, cursorInventory.quantity);
                }
            }
            else
            {
                playerInventory.AddObject(cursorInventory.itemData, cursorInventory.quantity);
            }
        }

        cursorInventory.Clear();
        cursorOriginalSlotIndex = -1;
        cursorOriginalEquipmentIndex = -1;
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
        if (storagePanelUI != null) storagePanelUI.SetHovered(-1);
        if (transactionPanelUI != null) transactionPanelUI.SetHovered(-1);
        if (equipmentPanelUI != null) equipmentPanelUI.SetHovered(-1);
    }

    private void HandlePanelSlotClicked(InventoryContainer container, int index, PointerEventData.InputButton button)
    {
        bool shiftHeld = Keyboard.current.leftShiftKey.isPressed;
        bool ctrlHeld = Keyboard.current.leftCtrlKey.isPressed;

        if (button == PointerEventData.InputButton.Left)
        {
            HandleSlotLeftClicked(container, index, shiftHeld, ctrlHeld);
        }
        else if (button == PointerEventData.InputButton.Right)
        {
            HandleSlotRightClicked(container, index, shiftHeld, ctrlHeld);
        }
    }

    #region HandleSlotRightClickedMethods
    private void HandleSlotRightClicked(InventoryContainer container, int index, bool shiftHeld, bool ctrlHeld)
    {
        List<InventorySlot> slots = container.GetSlots();
        InventorySlot clickedSlot = slots[index];

        if (!shiftHeld && !ctrlHeld && container == playerInventory)
        {
            bool consumedFood = TryConsumeFoodFromSlot(container, index);

            if (consumedFood)
            {
                return;
            }
        }
        
        if (shiftHeld && !ctrlHeld && cursorInventory.IsEmpty && !clickedSlot.IsEmpty && clickedSlot.quantity >= 1) 
        {
            PickUpHalfSlot(container, index, clickedSlot);
        }
        else if (!shiftHeld && !ctrlHeld)
        {
            if (cursorInventory.IsEmpty)
            {
                if (clickedSlot.IsEmpty) return;
                PickUpOneSlot(container, index, clickedSlot);
            }
            else
            {
                if (clickedSlot.IsEmpty || (clickedSlot.itemData == cursorInventory.itemData && !clickedSlot.IsFull()))
                {
                    PlaceOneFromCursor(container, index, clickedSlot);
                }
            }
        }
        RefreshUI();
        container.NotifyChanged();
    }
    
    private void PickUpHalfSlot(InventoryContainer container, int index, InventorySlot targetSlot)
    {
        int halfQuantity = (int)Math.Ceiling(targetSlot.quantity / 2.0f);
        cursorOriginalContainer = container;
        cursorOriginalSlotIndex = index;
        cursorInventory.itemData = targetSlot.itemData;
        cursorInventory.quantity = halfQuantity;
        targetSlot.quantity -= halfQuantity;

        if (targetSlot.quantity <= 0) targetSlot.Clear();
    }

    private void PickUpOneSlot(InventoryContainer container, int index, InventorySlot targetSlot)
    {
        cursorOriginalContainer = container;
        cursorOriginalSlotIndex = index;
        cursorInventory.itemData = targetSlot.itemData;
        cursorInventory.quantity = 1;
        targetSlot.quantity -= 1;

        if (targetSlot.quantity <= 0) targetSlot.Clear();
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
    #endregion

    #region HandleSlotLeftClickedMethods
    private void HandleSlotLeftClicked(InventoryContainer container, int index, bool shiftHeld, bool ctrlHeld)
    {   
        List<InventorySlot> slots = container.GetSlots();
        InventorySlot clickedSlot = slots[index];

        if (!shiftHeld && !ctrlHeld)
        {
            if (cursorInventory.IsEmpty && !clickedSlot.IsEmpty) 
            {
                PickUpWholeSlot(container, index, clickedSlot);
            }
            else if (!cursorInventory.IsEmpty)
            {
                if (clickedSlot.IsEmpty) PlaceWholeCursorSlot(container, index, clickedSlot);
                else if (clickedSlot.itemData == cursorInventory.itemData) MergeWholeCursorSlot(container, index, clickedSlot);
                else SwapCursorWithSlot(container, index, clickedSlot);
            } 
        }

        if (!shiftHeld && ctrlHeld && container == playerInventory && (storagePanelUI == null || !storagePanelUI.gameObject.activeSelf))
        {
            DropSlot(container, clickedSlot);
        }

        if (shiftHeld && !ctrlHeld && cursorInventory.IsEmpty)
        {
            if (container == playerInventory)
            {
                if (clickedSlot.itemData != null && clickedSlot.itemData.itemType == ItemType.Armor)
                {
                    var eqSlots = playerInventory.GetEquipmentSlots();
                    for (int i = 0; i < eqSlots.Count; i++)
                    {
                        if (eqSlots[i].CanAccept(clickedSlot.itemData) && eqSlots[i].IsEmpty)
                        {
                            eqSlots[i].SetItem(clickedSlot.itemData);
                            clickedSlot.Clear();
                            playerInventory.NotifyEquipmentChanged();
                            container.NotifyChanged();
                            RefreshUI();
                            return;
                        }
                    }
                }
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
        container.NotifyChanged();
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
        if (sourceSlot.quantity <= 0) sourceSlot.Clear();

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

    private void SwapCursorWithSlot(InventoryContainer container, int index, InventorySlot targetSlot)
    {
        // Safe context-free state swap between active clicked container slot and running cursor
        ItemData oldCursorItem = cursorInventory.itemData;
        int oldCursorQuantity = cursorInventory.quantity;

        cursorInventory.SetItem(targetSlot.itemData, targetSlot.quantity);
        targetSlot.SetItem(oldCursorItem, oldCursorQuantity);

        // Update tracking logic based on target's container bounds
        cursorOriginalContainer = container;
        cursorOriginalSlotIndex = index;
        cursorOriginalEquipmentIndex = -1;
    }
    #endregion

    private void HandleEquipmentSlotClicked(int index, PointerEventData.InputButton button)
    {
        if (button != PointerEventData.InputButton.Left) return;

        List<EquipmentSlot> eqSlots = playerInventory.GetEquipmentSlots();
        if (index < 0 || index >= eqSlots.Count) return;
        
        EquipmentSlot clickedSlot = eqSlots[index];

        if (cursorInventory.IsEmpty && !clickedSlot.IsEmpty)
        {
            cursorInventory.SetItem(clickedSlot.itemData, 1);
            cursorOriginalContainer = null;
            cursorOriginalSlotIndex = -1;
            cursorOriginalEquipmentIndex = index;

            clickedSlot.Clear();
            playerInventory.NotifyEquipmentChanged();
        }
        else if (!cursorInventory.IsEmpty && clickedSlot.CanAccept(cursorInventory.itemData))
        {
            if (clickedSlot.IsEmpty)
            {
                clickedSlot.SetItem(cursorInventory.itemData);
                cursorInventory.Clear();
                cursorOriginalContainer = null;
                cursorOriginalSlotIndex = -1;
                cursorOriginalEquipmentIndex = -1;
            }
            else
            {
                ItemData equippedArmor = clickedSlot.itemData;
                clickedSlot.SetItem(cursorInventory.itemData);
                cursorInventory.SetItem(equippedArmor, 1);

                cursorOriginalContainer = null;
                cursorOriginalSlotIndex = -1;
                cursorOriginalEquipmentIndex = index;
            }
            playerInventory.NotifyEquipmentChanged();
        }
        RefreshUI();
    }

    private void HandleEquipmentSlotHoveredChanged(int index, bool isHovered)
    {
        int hoveredIndex = isHovered ? index : -1;
        if (equipmentPanelUI != null) equipmentPanelUI.SetHovered(hoveredIndex);
    }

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
        {
            Debug.Log("Transaction failed?");
        }
        RefreshUI();
    }

    public bool TryConsumeFoodFromSlot(InventoryContainer container, int index)
    {
        if (foodController == null) return false;
        if (container == null) return false;

        List<InventorySlot> slots = container.GetSlots();

        if (index < 0 || index >= slots.Count) return false;

        InventorySlot slot = slots[index];

        if (slot.IsEmpty) return false;
        if (slot.itemData == null) return false;
        if (slot.itemData.itemType != ItemType.Food) return false;

        bool consumed = foodController.TryConsumeFood(slot.itemData);

        if (!consumed)
        {
            return false;
        }

        slot.quantity -= 1;

        if (slot.quantity <= 0)
        {
            slot.Clear();
        }

        container.NotifyChanged();
        RefreshUI();

        return true;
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
        if (storagePanelRoot != null) storagePanelRoot.SetActive(false);
        if (storagePanelUI != null) storagePanelUI.gameObject.SetActive(false);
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
    
    // Helper check used when modifying fields externally or debugging inventory structural changes
    private void HandleEquipmentChanged() 
    {
        if (equipmentPanelUI != null) equipmentPanelUI.Refresh();
    }
}
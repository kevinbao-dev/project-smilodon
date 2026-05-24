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
    [SerializeField] private List<InventorySlotUI> hotbarSlotUis;
    [SerializeField] private List<InventorySlotUI> inventorySlotUis;
    [SerializeField] private GameObject hotbarPanel;
    [SerializeField] private GameObject inventoryPanel;
    [SerializeField] private Image cursorItemIcon;
    [SerializeField] private TMP_Text cursorQuantityText;
    [SerializeField] private RectTransform cursorItemHolderVisual;
    [SerializeField] private RectTransform inventoryPanelRect;
    [SerializeField] private Texture2D cursorTexture;
    [SerializeField] private Vector2 cursorHotspot;

    private PlayerInputActions playerInputActions;
    private bool isInventoryOpen;
    public event Action<bool> OnInventoryOpenChanged;

    private int cursorHoveredSlotIndex = -1;
    private InventorySlot cursorInventory;
    private int cursorOriginalSlotIndex = -1;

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
        cursorInventory = new InventorySlot();
        UpdateCursorVisual();

        InitializeInventorySlots();
        InitializeHotbarSlots();
        UpdateHotbarPanelUI(playerInventory.GetInventorySlots());
        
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
        List<InventorySlot> slots = playerInventory.GetInventorySlots();
        UpdateCursorVisual();
        UpdateInventoryPanelUI(slots);
        UpdateHotbarPanelUI(slots);
    }
    private void SetInventoryCursor()
    {
        cursorHotspot = new Vector2(cursorTexture.width / 2f, cursorTexture.height / 2f);
        Cursor.SetCursor(cursorTexture, cursorHotspot, CursorMode.Auto);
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
        if (!cursorInventory.IsEmpty)
        {
            cursorItemHolderVisual.position = Mouse.current.position.ReadValue();
        }

        if (playerInputActions.Player.Menu.triggered || playerInputActions.Player.ESC.triggered)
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

        if (isInventoryOpen && !cursorInventory.IsEmpty && playerInputActions.Player.DropItem.triggered)
        {
            playerInventory.DropItemFromSlot(cursorInventory, cursorInventory.quantity);
            cursorOriginalSlotIndex = -1;
            UpdateCursorVisual();
        }

        if (isInventoryOpen && !cursorInventory.IsEmpty && playerInputActions.Player.LeftClick.triggered)
        {
            bool mouseInsideInventory = RectTransformUtility.RectangleContainsScreenPoint(
                inventoryPanelRect,
                Mouse.current.position.ReadValue()
            );

            if (!mouseInsideInventory)
            {
                playerInventory.DropItemFromSlot(cursorInventory, cursorInventory.quantity);
                cursorOriginalSlotIndex = -1;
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
    private void OpenInventory()
    {
        isInventoryOpen = true;
        inventoryPanel.SetActive(true);
        hotbarPanel.SetActive(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SetInventoryCursor();
        
        UpdateInventoryPanelUI(playerInventory.GetInventorySlots());
        OnInventoryOpenChanged?.Invoke(isInventoryOpen);
    }

    private void CloseInventory()
    {
        List<InventorySlot> slots = playerInventory.GetInventorySlots();
        if (!cursorInventory.IsEmpty && cursorOriginalSlotIndex >= 0)
        {
            InventorySlot originalSlot = slots[cursorOriginalSlotIndex];
            originalSlot.itemData = cursorInventory.itemData;
            originalSlot.quantity += cursorInventory.quantity;
        }

        cursorInventory.Clear();
        cursorOriginalSlotIndex = -1;
        UpdateCursorVisual();

        isInventoryOpen = false;
        inventoryPanel.SetActive(false);
        hotbarPanel.SetActive(true);


        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        UpdateHotbarPanelUI(slots);
        OnInventoryOpenChanged?.Invoke(isInventoryOpen);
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

    private void InitializeInventorySlots()
    {
        for (int i = 0; i < inventorySlotUis.Count; i++)
        {
            inventorySlotUis[i].Initialize(i);
            inventorySlotUis[i].OnSlotClicked += HandleSlotClicked;
            inventorySlotUis[i].OnSlotHoveredChanged += HandleSlotHoveredChanged;
        }
    }

    private void InitializeHotbarSlots()
    {
        for (int i = 0; i < hotbarSlotUis.Count; i++)
        {
            hotbarSlotUis[i].Initialize(i);
            hotbarSlotUis[i].OnSlotHoveredChanged += HandleSlotHoveredChanged;
        }
    }

    private void HandleSlotClicked(int index, PointerEventData.InputButton button)
    {
        bool shiftHeld = Keyboard.current.leftShiftKey.isPressed;
        bool ctrlHeld = Keyboard.current.leftCtrlKey.isPressed;

        if (button == PointerEventData.InputButton.Left)
        {
            HandleSlotLeftClicked(index, shiftHeld, ctrlHeld);
            return;
        }
        if (button == PointerEventData.InputButton.Right)
        {
            HandleSlotRightClicked(index, shiftHeld, ctrlHeld);
            return;
        }
    }

    #region HandleSlotRightClickedMethods
    private void HandleSlotRightClicked(int index, bool shiftHeld, bool ctrlHeld)
    {
        List<InventorySlot> slots = playerInventory.GetInventorySlots();
        InventorySlot clickedSlot = slots[index];
        
        if (shiftHeld && !ctrlHeld && cursorInventory.IsEmpty && !clickedSlot.IsEmpty && clickedSlot.quantity >= 1) PickUpHalfSlot(index, clickedSlot);

        if (!shiftHeld && !ctrlHeld)
        {
            if (cursorInventory.IsEmpty)
            {
                if (clickedSlot.IsEmpty) return;
                PickUpOneSlot(index, clickedSlot);
            }
            else
            {
                if (clickedSlot.IsEmpty)
                {
                    PlaceOneFromCursor(index, clickedSlot);
                }
                else
                {
                    if (clickedSlot.itemData == cursorInventory.itemData && !clickedSlot.IsFull())
                    {
                        PlaceOneFromCursor(index, clickedSlot);
                    }
                }   
            }
        }
        RefreshUI();

    }
    
    private void PickUpHalfSlot(int index, InventorySlot targetSlot)
    {
        int halfQuantity = (int) Math.Ceiling(targetSlot.quantity / 2.0f);
        cursorOriginalSlotIndex = index;
        cursorInventory.itemData = targetSlot.itemData;
        cursorInventory.quantity = halfQuantity;
        targetSlot.quantity -= halfQuantity;

        if (targetSlot.quantity <= 0)
        {
            targetSlot.Clear();
        }
    }
    private void PickUpOneSlot(int index, InventorySlot targetSlot)
    {
        cursorOriginalSlotIndex = index;
        cursorInventory.itemData = targetSlot.itemData;
        cursorInventory.quantity = 1;
        targetSlot.quantity -= 1;

        if (targetSlot.quantity <= 0)
        {
            targetSlot.Clear();
        }
    }
    private void PlaceOneFromCursor(int index, InventorySlot targetSlot)
    {
        targetSlot.itemData = cursorInventory.itemData;
        targetSlot.quantity += 1;
        cursorInventory.quantity -= 1;

        if (cursorInventory.IsEmpty)
        {   
            cursorOriginalSlotIndex = -1;
            cursorInventory.Clear();
        }
    }
    #endregion HandleSlotRightClickedMethods

    #region HandleSlotLeftClickedMethods
    private void HandleSlotLeftClicked(int index, bool shiftHeld, bool ctrlHeld)
    {   
        List<InventorySlot> slots = playerInventory.GetInventorySlots();
        InventorySlot clickedSlot = slots[index];

        if (!shiftHeld && !ctrlHeld)
        {
            if (cursorInventory.IsEmpty && !clickedSlot.IsEmpty) PickUpWholeSlot(index, clickedSlot);
            else
            {
                if (clickedSlot.IsEmpty) PlaceWholeCursorSlot(index, clickedSlot);
                else
                {
                    if (clickedSlot.itemData == cursorInventory.itemData) MergeWholeCursorSlot(index, clickedSlot);
                    else SwapCursorWithSlot(index, clickedSlot);
                }
            } 
        }

        if (!shiftHeld && ctrlHeld) DropSlot(clickedSlot);

        RefreshUI();
    }
    private void PickUpWholeSlot(int index, InventorySlot targetSlot)
    {
        cursorOriginalSlotIndex = index;
        cursorInventory.itemData = targetSlot.itemData;
        cursorInventory.quantity = targetSlot.quantity;
        targetSlot.Clear();
        if (playerInventory.GetSelectedHotbarIndex() == index) playerInventory.HandleHotbarSelect(index);  
    }
    private void PlaceWholeCursorSlot(int index, InventorySlot targetSlot)
    {
        targetSlot.itemData = cursorInventory.itemData;
        targetSlot.quantity = cursorInventory.quantity;
        cursorOriginalSlotIndex = -1;
        cursorInventory.Clear();
    }
    private void MergeWholeCursorSlot(int index, InventorySlot targetSlot)
    {   
        int spaceAvailable = targetSlot.itemData.stackSize - targetSlot.quantity;
        int amountToMove = Mathf.Min(spaceAvailable, cursorInventory.quantity);
        
        targetSlot.quantity += amountToMove;
        cursorInventory.quantity -= amountToMove;

        if (cursorInventory.quantity <= 0)
        {
            cursorInventory.Clear();
            cursorOriginalSlotIndex = -1;
        }
    }
    private void DropSlot(InventorySlot targetSlot)
    {
        playerInventory.DropItemFromSlot(targetSlot, targetSlot.quantity);
    }

    // Expand later to support cross-container switch
    private void SwapCursorWithSlot(int index, InventorySlot targetSlot)
    {
        if (cursorOriginalSlotIndex >= 0)
        { 
            InventorySlot originalSlot = playerInventory.GetInventorySlots()[cursorOriginalSlotIndex];
            if (originalSlot.IsEmpty || originalSlot.quantity <= 0)
            {
                originalSlot.itemData = targetSlot.itemData;
                originalSlot.quantity = targetSlot.quantity;
                targetSlot.itemData = cursorInventory.itemData;
                targetSlot.quantity = cursorInventory.quantity;
                cursorInventory.Clear();    
            }
        }
    }
    #endregion HandleSlotLeftClickedMethods

    private void HandleSlotHoveredChanged(int index, bool IsHovered)
    {
        cursorHoveredSlotIndex = IsHovered ? index : -1;
        for (int i = 0; i < inventorySlotUis.Count; i++)
        {
            inventorySlotUis[i].SetHovered(i == cursorHoveredSlotIndex);
        }
    }


    private void HandleHotbarSelectionChanged(int index)
    {
        for (int i = 0; i < hotbarSlotUis.Count; i++)
        {
            hotbarSlotUis[i].SetSelected(i == index);
        }
        for (int i = 0; i < inventorySlotUis.Count; i++)
        {
            inventorySlotUis[i].SetSelected(i == index);
        }
    }
}

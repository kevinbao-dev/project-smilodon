using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class InventoryPanelUI : MonoBehaviour
{
    [SerializeField] private List<InventorySlotUI> slotUis;
    private InventoryContainer inventoryContainer;

    public event Action<InventoryContainer, int, PointerEventData.InputButton> OnPanelSlotClicked;
    public event Action<InventoryContainer, int, bool> OnPanelSlotHoveredChanged;

    public void Bind(InventoryContainer container)
    {
        inventoryContainer = container;

        if (slotUis == null || slotUis.Count == 0)
        {
            slotUis = new List<InventorySlotUI>(
                GetComponentsInChildren<InventorySlotUI>(true)
            );
        }
    
        InitializeSlots();
        Refresh();
    }

    public void Refresh()
    {
        if (inventoryContainer == null) return;

        List<InventorySlot> slots = inventoryContainer.GetSlots();

        for (int i = 0; i < slotUis.Count; i++)
        {
            if (i < slots.Count)
            {
                slotUis[i].gameObject.SetActive(true);
                slotUis[i].SetSlot(slots[i]);
            }
            else
            {
                slotUis[i].gameObject.SetActive(false);
            }
        }
    }

    public void SetHovered(int index)
    {
        for (int i = 0; i < slotUis.Count; i++)
        {
            slotUis[i].SetHovered(i == index);
        }
    }

    public void SetSelected(int index)
    {
        for (int i = 0; i < slotUis.Count; i++)
        {
            slotUis[i].SetSelected(i == index);
        }
    }
    public void InitializeSlots()
    {
        for (int i = 0; i < slotUis.Count; i++)
        {
            
            slotUis[i].OnSlotClicked -= HandleSlotClicked;
            slotUis[i].OnSlotHoveredChanged -= HandleSlotHoveredChanged;

            slotUis[i].Initialize(i);

            slotUis[i].OnSlotClicked += HandleSlotClicked;
            slotUis[i].OnSlotHoveredChanged += HandleSlotHoveredChanged;
        }
    }

    private void HandleSlotClicked(int index, PointerEventData.InputButton button)
    {
        if (inventoryContainer == null) return;
        OnPanelSlotClicked?.Invoke(inventoryContainer, index, button);
    }

    private void HandleSlotHoveredChanged(int index, bool isHovered)
    {
        if (inventoryContainer == null) return;
        OnPanelSlotHoveredChanged?.Invoke(inventoryContainer, index, isHovered);
    }
}
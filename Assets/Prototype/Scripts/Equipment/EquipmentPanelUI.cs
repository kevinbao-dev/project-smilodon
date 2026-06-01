using UnityEngine;
using System;
using System.Collections.Generic;
using UnityEngine.EventSystems;

public class EquipmentPanelUI : MonoBehaviour
{
    [SerializeField] private List<EquipmentSlotUI> slotUis;

    private List<EquipmentSlot> equipmentSlots;

    public event Action<int, PointerEventData.InputButton> OnEquipmentSlotClicked;
    public event Action<int, bool> OnEquipmentSlotHoveredChanged;

    public void Bind(List<EquipmentSlot> slots)
    {
        equipmentSlots = slots;

        if (slotUis == null || slotUis.Count == 0)
        {
            slotUis = new List<EquipmentSlotUI>(
                GetComponentsInChildren<EquipmentSlotUI>(true)
            );
        }

        InitializeSlots();
        Refresh();
    }

    public void Refresh()
    {
        if (equipmentSlots == null) return;

        for (int i = 0; i < slotUis.Count; i++)
        {
            if (i < equipmentSlots.Count)
            {
                slotUis[i].gameObject.SetActive(true);
                slotUis[i].SetSlot(equipmentSlots[i]);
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

    public void InitializeSlots()
    {
        for (int i = 0; i < slotUis.Count; i++)
        {
            slotUis[i].OnEquipmentSlotClicked -= HandleEquipmentSlotClicked;
            slotUis[i].OnEquipmentSlotHoveredChanged -= HandleEquipmentSlotHoveredChanged;

            slotUis[i].Initialize(i);

            slotUis[i].OnEquipmentSlotClicked += HandleEquipmentSlotClicked;
            slotUis[i].OnEquipmentSlotHoveredChanged += HandleEquipmentSlotHoveredChanged;
        }
    }

    public void HandleEquipmentSlotClicked(int index, PointerEventData.InputButton button)
    {
        if (equipmentSlots == null) return;
        
        OnEquipmentSlotClicked?.Invoke(index, button);
    }

    public void HandleEquipmentSlotHoveredChanged(int index, bool isHovered)
    {
        if (equipmentSlots == null) return;
        
        OnEquipmentSlotHoveredChanged?.Invoke(index, isHovered);
    }
}
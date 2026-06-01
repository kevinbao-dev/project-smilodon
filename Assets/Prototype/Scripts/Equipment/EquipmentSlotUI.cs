using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using UnityEngine.EventSystems;

public class EquipmentSlotUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [SerializeField] private Image slotIconImage;
    [SerializeField] private GameObject hoveredHighlight;

    public event Action<int, PointerEventData.InputButton> OnEquipmentSlotClicked;
    public event Action<int, bool> OnEquipmentSlotHoveredChanged;
    private int index;

    public void Initialize(int index)
    {
        this.index = index;
    }

    public void SetSlot(EquipmentSlot slot)
    {
        if (slot.IsEmpty || slot == null)
        {
            slotIconImage.enabled = false;
            return;
        }

        slotIconImage.enabled = true;
        slotIconImage.sprite = slot.itemData.icon;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        OnEquipmentSlotHoveredChanged?.Invoke(index, true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        OnEquipmentSlotHoveredChanged?.Invoke(index, false);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        OnEquipmentSlotClicked?.Invoke(index, eventData.button);
    }
    
    public void SetHovered(bool isHovered)
    {
        hoveredHighlight.SetActive(isHovered);
    }
    
}

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using UnityEngine.EventSystems;

public class InventorySlotUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [SerializeField] private Image slotIconImage;
    [SerializeField] private TMP_Text quantityText;
    [SerializeField] private GameObject selectionHighlight;
    [SerializeField] private GameObject hoveredHighlight;

    public event Action<int, PointerEventData.InputButton> OnSlotClicked;
    public event Action<int, bool> OnSlotHoveredChanged;
    private int index;

    public void Initialize(int index)
    {
        this.index = index;
    }

    public void SetSlot(InventorySlot slot)
    {
        if (slot.IsEmpty)
        {
            slotIconImage.enabled = false;
            quantityText.text = "";
            return;
        }

        slotIconImage.enabled = true;
        slotIconImage.sprite = slot.itemData.icon;
        quantityText.text = slot.quantity > 1 ? slot.quantity.ToString() : "";
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        OnSlotHoveredChanged?.Invoke(index, true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        OnSlotHoveredChanged?.Invoke(index, false);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        OnSlotClicked?.Invoke(index, eventData.button);
        
        
    }
    
    
    public void SetSelected(bool isSelected)
    {
        selectionHighlight.SetActive(isSelected);
    }

    public void SetHovered(bool isHovered)
    {
        hoveredHighlight.SetActive(isHovered);
    }
    
    
    
}

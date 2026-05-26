using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class ItemTransactionRowUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [SerializeField] private Image itemTransactionIconImage;
    [SerializeField] private TMP_Text quantityText;
    [SerializeField] private GameObject selectionHighlight;
    [SerializeField] private GameObject hoveredHighlight;
    

    public event Action<int, PointerEventData.InputButton> OnTransactionClicked;
    public event Action<int, bool> OnTransactionHoveredChanged;
    private int index;

    public void Initialize(int index)
    {
        this.index = index;
    }

    public void SetTransaction(ItemTransactionData transactionData)
    {
        if (transactionData == null || transactionData.outputItem == null)
        {
            itemTransactionIconImage.enabled = false;
            quantityText.text = "";
            return;
        }

        itemTransactionIconImage.enabled = true;
        itemTransactionIconImage.sprite = transactionData.outputItem.icon;
        string quantity = transactionData.outputQuantity > 1 
            ? $" x {transactionData.outputQuantity.ToString()}" 
            : "";
        quantityText.text = $"{transactionData.outputItem.itemName}{quantity}";
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        OnTransactionHoveredChanged?.Invoke(index, true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        OnTransactionHoveredChanged?.Invoke(index, false);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        OnTransactionClicked?.Invoke(index, eventData.button);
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
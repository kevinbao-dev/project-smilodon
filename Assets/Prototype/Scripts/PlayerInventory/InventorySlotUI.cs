using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InventorySlotUI : MonoBehaviour
{
    [SerializeField] private Image slotIconImage;
    [SerializeField] private TMP_Text quantityText;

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
    
}

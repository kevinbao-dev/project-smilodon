using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ItemTransactionSlotUI : MonoBehaviour
{
    [SerializeField] private Image slotIconImage;
    [SerializeField] private TMP_Text quantityText;
    [SerializeField] private TMP_Text nameText;
    private int index;

    public void Initialize(int index)
    {
        this.index = index;
    }

    public void SetCost(ItemCost cost)
    {
        if (cost == null || cost.itemData == null)
        {
            Clear();
            return;
        }

        slotIconImage.enabled = true;
        slotIconImage.sprite = cost.itemData.icon;
        nameText.text = cost.itemData.itemName;
        quantityText.text = cost.quantity > 1 ? $"x {cost.quantity.ToString()}" : "";
    }

    public void Clear()
    {
        slotIconImage.enabled = false;
        quantityText.text = "";
        nameText.text = "";
    }
 
}

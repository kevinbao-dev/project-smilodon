using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ItemTransactionSlotUI : MonoBehaviour
{
    [SerializeField] private GameObject statusIndicatorRoot;
    [SerializeField] private Image slotIconImage;
    [SerializeField] private TMP_Text quantityText;
    [SerializeField] private TMP_Text nameText;
    private int index;

    public void Initialize(int index)
    {
        this.index = index;
    }

    public void SetCost(ItemCost cost, InventoryContainer inventory)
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

        bool canAfford = inventory != null && inventory.HasItem(cost);
        SetStatusIndicator(!canAfford);
    }

    public void Clear()
    {
        if (statusIndicatorRoot != null) statusIndicatorRoot.SetActive(false);
        slotIconImage.enabled = false;
        quantityText.text = "";
        nameText.text = "";
    }

    public void SetStatusIndicator(bool shouldEnable)
    {
        if (statusIndicatorRoot != null) 
        {
            statusIndicatorRoot.SetActive(shouldEnable);
        }
    }

 
}

using UnityEngine;

[System.Serializable]
public class InventorySlot
{
    public ItemData itemData;
    public int quantity;
    public bool IsEmpty => (itemData == null || quantity == 0);
    public bool IsFull()
    {
        return !IsEmpty && quantity >= itemData.stackSize;
    }
    public void Clear()
    {
        itemData = null;
        quantity = 0;
    }
    public void SetItem(ItemData newItemData, int newQuantity)
    {
        itemData = newItemData;
        quantity = newQuantity;
    }
    
}

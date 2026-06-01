using UnityEngine;

[System.Serializable]
public class EquipmentSlot
{   
    public ArmorType armorType;
    public ItemData itemData;
    public bool IsEmpty => (itemData == null);
    public bool IsFull()
    {
        return !IsEmpty;
    }
    public void Clear()
    {
        itemData = null;
    }
    public void SetItem(ItemData newItemData)
    {
        itemData = newItemData;
        armorType = newItemData.armorData.armorType;
    }

    public bool CanAccept(ItemData item)
    {
        return item != null
            && item.itemType == ItemType.Armor
            && item.armorData != null
            && item.armorData.armorType == armorType;
    }
    
}

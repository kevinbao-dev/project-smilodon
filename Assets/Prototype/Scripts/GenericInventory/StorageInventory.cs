using UnityEngine;

public class StorageInventory : InventoryContainer
{
    [SerializeField] private string storageName = "Chest";
    public string GetStorageName() => storageName;
}
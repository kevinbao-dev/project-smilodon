using UnityEngine;

public class StorageInteractable : Interactable
{
    [SerializeField] private StorageInventory storageInventory;
    
    [SerializeField] private string storageName;
    public StorageInventory GetStorageInventory() => storageInventory;
    public override void Interact(PlayerInteractor playerInteractor)
    {
        PlayerInventoryUI inventoryUi = playerInteractor.GetComponent<PlayerInventoryUI>();
        if (inventoryUi != null)
        {
            inventoryUi.OpenStorage(storageInventory);
        }
    }
    public override string GetPromptText()
    {
        return $"{storageName}\n──────────\n[E] Open";
    }

    public void HandleStorageExitRadius(PlayerInteractor playerInteractor, InventoryContainer storageContainer)
    {   
           
        PlayerInventoryUI inventoryUi = playerInteractor.GetComponent<PlayerInventoryUI>();
        if (inventoryUi != null)
        {
            inventoryUi.CloseInventoryIfStorageOpen(storageContainer);
        }
    }
}
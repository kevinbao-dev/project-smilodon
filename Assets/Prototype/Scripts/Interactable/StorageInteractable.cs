using UnityEngine;

public class StorageInteractable : Interactable
{
    [SerializeField] private StorageInventory storageInventory;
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
        return $"Open {storageInventory.GetStorageName()}";
    }

    public void HandleStorageExitRadius(PlayerInteractor playerInteractor)
    {
        PlayerInventoryUI inventoryUi = playerInteractor.GetComponent<PlayerInventoryUI>();
        if (inventoryUi != null && inventoryUi.gameObject.activeSelf)
        {
            inventoryUi.CloseInventory();
        }
    }
}
using UnityEngine;

public class StorageExitRadius : MonoBehaviour
{
    [SerializeField] private StorageInteractable storageInteractable;
    
    private void OnTriggerExit(Collider other)
    {
        PlayerInteractor playerInteractor = other.GetComponent<PlayerInteractor>();
        if (playerInteractor == null) return;
        if (storageInteractable.GetStorageInventory() == null) return;

        storageInteractable.HandleStorageExitRadius(playerInteractor, storageInteractable.GetStorageInventory());
    }
}
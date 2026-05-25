using UnityEngine;

public class ItemTransactionExitRadius : MonoBehaviour
{
    [SerializeField] private ItemTransactionInteractable itemTransactionInteractable;
    
    private void OnTriggerExit(Collider other)
    {
        PlayerInteractor playerInteractor = other.GetComponent<PlayerInteractor>();
        if (playerInteractor == null) return;

        itemTransactionInteractable.HandleItemTransactionExitRadius(playerInteractor);
    }
}
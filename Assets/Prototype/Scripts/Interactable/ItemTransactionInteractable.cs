using UnityEngine;

public class ItemTransactionInteractable : Interactable
{
    [SerializeField] private ItemTransactionSystem itemTransactionSystem;
    public override void Interact(PlayerInteractor playerInteractor)
    {
        PlayerInventoryUI inventoryUi = playerInteractor.GetComponent<PlayerInventoryUI>();
        if (inventoryUi != null)
        {
            inventoryUi.OpenItemTransactionSystem(itemTransactionSystem);
        }
    }
    public override string GetPromptText()
    {
        return "Open Sesame";
    }

    public void HandleItemTransactionExitRadius(PlayerInteractor playerInteractor)
    {
        PlayerInventoryUI inventoryUi = playerInteractor.GetComponent<PlayerInventoryUI>();
        if (inventoryUi != null && inventoryUi.gameObject.activeSelf)
        {
            inventoryUi.CloseInventory();
        }
    }
}
using UnityEngine;

public class ItemTransactionInteractable : Interactable
{
    [SerializeField] private ItemTransactionSystem itemTransactionSystem;
    [SerializeField] private string interactableName;
    public ItemTransactionSystem GetItemTransactionSystem() => itemTransactionSystem;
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
        return $"{interactableName}\n──────────\n[E] Use";
    }

    public void HandleItemTransactionExitRadius(PlayerInteractor playerInteractor, ItemTransactionSystem exitedTransactionSystem)
    {   
        PlayerInventoryUI inventoryUi = playerInteractor.GetComponent<PlayerInventoryUI>();
        if (inventoryUi != null)
        {
            inventoryUi.CloseInventoryIfTransactionOpen(exitedTransactionSystem);
        }
    }
}
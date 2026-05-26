using UnityEngine;

public class CollectableInteractable : Interactable
{
    [SerializeField] private int quantity;
    [SerializeField] private ItemData itemData;
    private PlayerInventory inventory;

    private void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
        quantity = 1;
    }
    public override void Interact(PlayerInteractor playerInteractor)
    {
        int remainingItems = playerInteractor.GetPlayerInventory().AddObject(itemData, quantity);
        if (remainingItems == 0)
        {
            Destroy(gameObject);
        }
        quantity = remainingItems;
    }

    public override string GetPromptText()
    {
        string itemAndQuantity = quantity > 1
            ? $"{itemData.itemName} x{quantity.ToString()}"
            : $"{itemData.itemName}";

        return $"{itemAndQuantity}\n──────────\n[E] Pick Up"; 
    }

}

using UnityEngine;

public class CollectableInteractable : Interactable
{
    [SerializeField] private string itemId;
    [SerializeField] private int quantity;
    [SerializeField] private ItemData itemData;
    public string ItemId => itemId;
    private string displayText;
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
            displayText = quantity > 1
                ? $"Gathered {itemData.itemName} x{quantity.ToString()}"
                : $"Gathered {itemData.itemName}";
            ShowFeedback(displayText);
            return;
        }
        else
        {   
            displayText = "No room in inventory";
            ShowFeedback(displayText);
        }
        quantity = remainingItems;

    }

    public override string GetPromptText(bool canInteract)
    {
        string itemAndQuantity = quantity > 1
            ? $"{itemData.itemName} x{quantity.ToString()}"
            : $"{itemData.itemName}";
        
        if (canInteract)
        {
            itemAndQuantity += "\n[E] Pick Up";
        }

        return itemAndQuantity; 
    }

}

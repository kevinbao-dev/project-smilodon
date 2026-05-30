using UnityEngine;

public class CollectableInteractable : Interactable
{
    //TODO: figure out what to do with quantity. initialize with some setter? might need different values, default to 1 and make
    // non serializeable for now
    [SerializeField] private WorldCollectableInteractableManager worldCollectableInteractableManager;
    [SerializeField] private ItemData itemData;
    [SerializeField] private string itemId;
    private int quantity;
    public string ItemId => itemId;
    public int Quantity => quantity;
    private string displayText;
    private PlayerInventory inventory;

    private void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
        quantity = 1;

        
        if (worldCollectableInteractableManager == null)
        {
            worldCollectableInteractableManager =
                FindAnyObjectByType<WorldCollectableInteractableManager>();
        }
        if (worldCollectableInteractableManager != null)
        {
            worldCollectableInteractableManager.RegisterCollectable(this);
        }
    }
    
    public override void Interact(PlayerInteractor playerInteractor)
    {
        int remainingItems = playerInteractor.GetPlayerInventory().AddObject(itemData, quantity);
        if (remainingItems == 0)
        {
            worldCollectableInteractableManager.MarkCollected(this);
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

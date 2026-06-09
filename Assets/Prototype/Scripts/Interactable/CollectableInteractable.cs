using UnityEngine;

public class CollectableInteractable : Interactable
{
    [SerializeField] private WorldCollectableInteractableManager worldCollectableInteractableManager;

    [Header("Collectable Data")]
    [SerializeField] private ItemData itemData;
    [SerializeField] private string itemId;
    [SerializeField] private int quantity = 1;

    public string ItemId => itemId;
    public int Quantity => quantity;

    private string displayText;

    private void Awake()
    {
        if (quantity <= 0)
        {
            quantity = 1;
        }

        if (worldCollectableInteractableManager == null)
        {
            worldCollectableInteractableManager =
                FindAnyObjectByType<WorldCollectableInteractableManager>();
        }
    }

    private void Start()
    {
        RegisterWithWorldManager();
    }

    private void OnDestroy()
    {
        if (worldCollectableInteractableManager != null)
        {
            worldCollectableInteractableManager.UnregisterCollectable(this);
        }
    }

    public void InitializeRuntimeCollectable(string generatedItemId)
    {
        // Unregister the old ID if this object was recycled from the pool
        if (worldCollectableInteractableManager != null && !string.IsNullOrEmpty(itemId))
        {
            worldCollectableInteractableManager.UnregisterCollectable(this);
        }
        
        if (!string.IsNullOrWhiteSpace(generatedItemId))
        {
            itemId = generatedItemId;
        }

        if (quantity <= 0)
        {
            quantity = 1;
        }

        RegisterWithWorldManager();
    }

    private void RegisterWithWorldManager()
    {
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
        if (itemData == null)
        {
            ShowFeedback("Missing item data");
            return;
        }

        int remainingItems = playerInteractor.GetPlayerInventory().AddObject(itemData, quantity);

        if (remainingItems == 0)
        {
            if (worldCollectableInteractableManager != null)
            {
                worldCollectableInteractableManager.MarkCollected(this);
            }

            // POOLING FIX: Deactivate instead of destroying
            gameObject.SetActive(false);

            displayText = quantity > 1
                ? $"Gathered {itemData.itemName} x{quantity}"
                : $"Gathered {itemData.itemName}";

            ShowFeedback(displayText);
            return;
        }

        displayText = "No room in inventory";
        ShowFeedback(displayText);

        quantity = remainingItems;
    }

    public override string GetPromptText(bool canInteract)
    {
        if (itemData == null)
        {
            return "Collectable";
        }

        string itemAndQuantity = quantity > 1
            ? $"{itemData.itemName} x{quantity}"
            : $"{itemData.itemName}";

        if (canInteract)
        {
            itemAndQuantity += "\n[E] Pick Up";
        }

        return itemAndQuantity;
    }
}
using UnityEngine;
public class DroppedInteractable : Interactable
{      
    [SerializeField] private WorldDroppedInteractableManager worldDroppedInteractableManager;
    [SerializeField] private string droppedPromptText;
    [SerializeField] private ItemData itemData;
    [SerializeField] private float minPickupTime = 1.5f;
    [SerializeField] private float pickupSpeed = 10f;
    [SerializeField] private float pickupDistance = 0.35f;
    private int quantity;
    private PlayerInteractor targetPlayer;
    private float timer;
    private bool canPickUp = false;
    private bool isBeingPulled = false;

    public string ItemId => itemData != null ? itemData.itemId : "";
    public int Quantity => quantity;

    private void Awake()
    {
        timer = 0f;
        if (quantity <= 0)
        {
            quantity = 1;
        }
    }

    private void Start()
    {
        Debug.Log("dropped item created");
        if (worldDroppedInteractableManager == null)
        {
            worldDroppedInteractableManager = FindAnyObjectByType<WorldDroppedInteractableManager>();
        }

        if (worldDroppedInteractableManager != null)
        {
            
            Debug.Log("dropped item registered");
            worldDroppedInteractableManager.RegisterDroppedInteractable(this);
        }
    }

    private void Update()
    {
        timer += Time.deltaTime;
        if (timer >= minPickupTime)
        {
            canPickUp = true;
        }

        if (isBeingPulled && targetPlayer != null)
        {
            transform.position = Vector3.MoveTowards(
                transform.position,
                targetPlayer.transform.position,
                pickupSpeed * Time.deltaTime
            );
            if (Vector3.Distance(transform.position, targetPlayer.transform.position) <= pickupDistance)
            {
                TryPickup(targetPlayer);
            }
        }
    }
    public override void Interact(PlayerInteractor playerInteractor)
    {
        timer = minPickupTime;
        TryPickup(playerInteractor);
    }
    private void OnTriggerStay(Collider other)
    {
        if (!canPickUp) return;
        
        PlayerInteractor playerInteractor = other.GetComponent<PlayerInteractor>();
        if (playerInteractor == null) return;
;
        targetPlayer = playerInteractor;
        isBeingPulled = true;
    }

    public void SetItem(ItemData itemData, int quantity)
    {
        this.itemData = itemData;
        this.quantity = quantity;
    }
    public void TryPickup(PlayerInteractor playerInteractor)
    {   
        if (!canPickUp) return;
        int remainingItems = playerInteractor.GetPlayerInventory().AddObject(itemData, quantity);
        if (remainingItems == 0)
        {
            string displayResult = quantity > 1
                ? $"Gathered {itemData.itemName} x{quantity.ToString()}"
                : $"Gathered {itemData.itemName}";
            ShowFeedback(displayResult);
            worldDroppedInteractableManager.UnregisterDroppedInteractable(this);
            Destroy(gameObject);
            return;
        }
        else
        {
            quantity = remainingItems;
            worldDroppedInteractableManager.UnregisterDroppedInteractable(this);
            worldDroppedInteractableManager.RegisterDroppedInteractable(this);
        }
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

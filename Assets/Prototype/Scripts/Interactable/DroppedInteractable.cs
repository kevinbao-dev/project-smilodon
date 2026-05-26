using UnityEngine;

public class DroppedInteractable : Interactable
{
    [SerializeField] private string droppedPromptText;
    [SerializeField] private int quantity;
    [SerializeField] private ItemData itemData;

    private void Awake()
    {
        quantity = 1;
    }
    public override void Interact(PlayerInteractor playerInteractor)
    {
        TryPickup(playerInteractor);
    }
    private void OnTriggerEnter(Collider other)
    {
        PlayerInteractor playerInteractor = other.GetComponent<PlayerInteractor>();
        if (playerInteractor == null)
        {
            return;
        }

        TryPickup(playerInteractor);
    }

    public void SetItem(ItemData itemData, int quantity)
    {
        this.itemData = itemData;
        this.quantity = quantity;
    }
    public void TryPickup(PlayerInteractor playerInteractor)
    {
        int remainingItems = playerInteractor.GetPlayerInventory().AddObject(itemData, quantity);
        if (remainingItems == 0)
        {
            Destroy(gameObject);
            return;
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

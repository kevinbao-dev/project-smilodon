using UnityEngine;

public class CollectableInteractable : Interactable
{
    [SerializeField] private string collectablePromptText = "Press [E] to Pick Up";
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
        playerInteractor.GetPlayerInventory().AddObject(itemData, quantity);
        Destroy(gameObject);
    }

    public override string GetPromptText()
    {
        return collectablePromptText;
    }

}

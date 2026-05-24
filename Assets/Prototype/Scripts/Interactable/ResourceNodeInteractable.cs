using UnityEngine;
using TMPro;

public class ResourceNodeInteractable : Interactable, IPrimaryActionTarget
{
    [SerializeField] private ItemType requiredType;
    [SerializeField] private int durability = 100;
    [SerializeField] private ItemData droppedItem;
    [SerializeField] private int droppedItemQuantity = 1;
    [SerializeField] private string resourceName;
    [SerializeField] private DamagePopup damagePopupPrefab;
    [SerializeField] private Transform damagePopupParent;

    public override void Interact(PlayerInteractor playerInteractor)
    {
        return;
    } 

    public override string GetPromptText()
    {
        return resourceName;
    }

    public void OnPrimaryAction(PlayerAction playerAction, InventorySlot selectedSlot)
    {
        if (selectedSlot == null || selectedSlot.IsEmpty)
        {
            DisplayDamage("0");
        } else
        {
            if (requiredType == selectedSlot.itemData.itemType)
            {
                durability -= selectedSlot.itemData.damage;
                DisplayDamage(selectedSlot.itemData.damage.ToString());

                if (durability <= 0)
                {
                    playerAction.GetPlayerInventory().AddObject(droppedItem, droppedItemQuantity);
                    Destroy(gameObject);
                }
            }
            else
            {
                DisplayDamage("0");
            }
        }        
    }

    private void DisplayDamage(string damage = "0")
    {
        DamagePopup popup = Instantiate(
            damagePopupPrefab,
            damagePopupParent
        );

        popup.Initialize(damage);
    }


}

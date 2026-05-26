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
    [SerializeField] private RectTransform damagePopupParent;
    [SerializeField] private Canvas damagePopupCanvas;
    [SerializeField] private Vector3 worldOffset = new Vector3(0, 2f, 0);

    public override void Interact(PlayerInteractor playerInteractor)
    {
        return;
    } 

    public override string GetPromptText()
    {
        return $"{resourceName}\n──────────\n";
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
            damagePopupParent,
            false
        );

        RectTransform popupRect = popup.GetComponent<RectTransform>();

        Vector2 screenCenter = new Vector2(
            Screen.width / 2f,
            Screen.height / 2f
        );
        Vector3 screenPosition = Camera.main.WorldToScreenPoint(transform.position);

        Vector2 blendedScreenPosition = Vector2.Lerp(
            screenCenter,
            screenPosition,
            0.6f
        );

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            damagePopupParent,
            blendedScreenPosition,
            null,
            out Vector2 localPoint
        );

        popupRect.anchoredPosition = localPoint;
        popup.Initialize(damage);
    }


}

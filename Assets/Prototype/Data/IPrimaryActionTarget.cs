using UnityEngine;

public interface IPrimaryActionTarget
{
    void OnPrimaryAction(PlayerAction playerAction, InventorySlot selectedSlot);
}

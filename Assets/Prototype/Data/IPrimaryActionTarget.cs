using UnityEngine;

public interface IPrimaryActionTarget
{
    void OnPrimaryAction(int damageTaken, InventorySlot selectedSlot);
}

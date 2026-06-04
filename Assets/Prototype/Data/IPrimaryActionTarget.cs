using UnityEngine;

public interface IPrimaryActionTarget
{
    void OnPrimaryAction(DamageInfo damageInfo, InventorySlot selectedSlot);
}

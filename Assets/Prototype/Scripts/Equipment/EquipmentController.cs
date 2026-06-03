using UnityEngine;
using System;
using System.Collections.Generic;

public class EquipmentController : MonoBehaviour
{
    [SerializeField] private PlayerInventory playerInventory;

    public int TotalArmor { get; private set; }

    private void Awake()
    {
        if (playerInventory == null)
        {
            playerInventory = GetComponent<PlayerInventory>();
        }
    }

    private void OnEnable()
    {
        playerInventory.OnEquipmentChanged += RecalculateEquipmentStats;
    }

    private void OnDisable()
    {
        playerInventory.OnEquipmentChanged -= RecalculateEquipmentStats;
    }

    private void RecalculateEquipmentStats()
    {
        TotalArmor = 0;

        List<EquipmentSlot> equipmentSlot = playerInventory.GetEquipmentSlots();

        foreach (EquipmentSlot slot in equipmentSlot)
        {
            if (slot == null || slot.IsEmpty) continue;
            if (slot.itemData.armorData == null) continue;

            TotalArmor += slot.itemData.armorData.armor;
        }
    }
}
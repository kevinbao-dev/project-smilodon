using UnityEngine;
using System;
using System.Collections.Generic;

public class EquipmentVisuals : MonoBehaviour
{
    [SerializeField] private PlayerInventory playerInventory;
    [SerializeField] private List<ArmorVisualSlot> visualSlots;

    private void Awake()
    {
        if (playerInventory == null)
        {
            playerInventory = GetComponent<PlayerInventory>();
        }
    }

    private void OnEnable()
    {
        playerInventory.OnEquipmentChanged += RefreshArmorVisuals;
    }

    private void OnDisable()
    {
        playerInventory.OnEquipmentChanged -= RefreshArmorVisuals;
    }

    private void RefreshArmorVisuals()
    {
        List<EquipmentSlot> equipmentSlots = playerInventory.GetEquipmentSlots();

        foreach (ArmorVisualSlot visualSlot in visualSlots)
        {
            visualSlot.Clear();

            EquipmentSlot matchingSlot = equipmentSlots.Find(
                slot => slot.armorType == visualSlot.armorType
            );

            if (matchingSlot == null || matchingSlot.IsEmpty) continue;

            GameObject armorPrefab = matchingSlot.itemData.armorData.armorPrefab;
            visualSlot.SpawnArmor(armorPrefab);
        }
    }
}
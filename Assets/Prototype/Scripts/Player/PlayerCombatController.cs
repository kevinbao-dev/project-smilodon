using UnityEngine;
using System.Collections.Generic;

public class PlayerCombatController : MonoBehaviour
{
    [SerializeField] private PlayerInventory playerInventory;

    [Header("Base Stats")]
    [SerializeField] private int baseDamage = 1;
    [SerializeField] private int baseArmor = 0;

    public int CurrentWeaponDamage { get; private set; }
    public int CurrentArmor { get; private set;}

    private void Awake()
    {
        if (playerInventory == null)
        {
            playerInventory = GetComponent<PlayerInventory>();
        }
    }

    private void OnEnable()
    {
        playerInventory.OnHotbarSelectionChanged += HandleHotbarSelectionChanged;
        playerInventory.OnEquipmentChanged += HandleEquipmentChanged;
    }

    private void OnDisable()
    {
        playerInventory.OnHotbarSelectionChanged -= HandleHotbarSelectionChanged;
        playerInventory.OnEquipmentChanged -= HandleEquipmentChanged;
    }

    private void Start()
    {
        RecalculateWeaponStats();
        RecalculateArmorStats();
    }

    private void HandleHotbarSelectionChanged(int index)
    {
        RecalculateWeaponStats();
    }

    private void HandleEquipmentChanged()
    {
        RecalculateArmorStats();
    }

    private void RecalculateWeaponStats()
    {
        CurrentWeaponDamage = baseDamage;

        InventorySlot selectedSlot = playerInventory.GetSelectedHotbarSlot();

        if (selectedSlot == null || selectedSlot.IsEmpty) return;
        if (selectedSlot.itemData.weaponData == null) return;

        CurrentWeaponDamage = selectedSlot.itemData.weaponData.damage;
    }

    private void RecalculateArmorStats()
    {
        CurrentArmor = baseArmor;

        List<EquipmentSlot> equipmentSlots = playerInventory.GetEquipmentSlots();

        foreach (EquipmentSlot equipmentSlot in equipmentSlots)
        {
            if (equipmentSlot == null || equipmentSlot.IsEmpty) continue;
            if (equipmentSlot.itemData.armorData == null) continue;

            CurrentArmor += equipmentSlot.itemData.armorData.armor;
        }
    }

    public int CalculateOutgoingDamage()
    {
        return Mathf.Max(CurrentWeaponDamage, 0);
    }

    public int CalculateIncomingDamage(int rawDamage)
    {
        int finalDamage = rawDamage - CurrentArmor;
        return Mathf.Max(finalDamage, 0);
    }

}
using UnityEngine;

[CreateAssetMenu(fileName = "WeaponData", menuName = "Scriptable Objects/Weapon Data")]
public class WeaponData : ScriptableObject
{[
    Header("Animation")]
    public WeaponAnimStyle animStyle;
    public int maxComboStrikes = 3; // How many swings are in this weapon's combo chain
    
    public DamageType damageType;
    public int swingRadius;
    public int damage;
    public int staminaCost;

    [Header("Ranged Combat")]
    public bool isRanged = false;
    public GameObject projectilePrefab;
    public float maxDrawTime = 1.5f;     // Seconds to reach full power
    public float maxArrowSpeed = 40f;    // Speed at full draw
    public float baseInaccuracy = 5f;    // Degrees of random spread (0 = perfect accuracy)

    [Header("Equipment Settings")]
    public EquipHand equipHand = EquipHand.RightHand;
}

public enum WeaponAnimStyle
{
    Unarmed = 0,
    OneHanded = 1,
    TwoHanded = 2,
    Axe = 3,
    Pickaxe = 4,
    Spear = 5,
    Bow = 6
}
public enum EquipHand 
{ 
    RightHand, 
    LeftHand 
}
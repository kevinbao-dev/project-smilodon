using UnityEngine;

[CreateAssetMenu(fileName = "ItemData", menuName = "Scriptable Objects/ItemData")]
public class ItemData : ScriptableObject
{
    [Header("Config")]
    public string itemId;

    public string itemName;
    public Sprite icon;
    public string description;
    public int stackSize = 99;

    public GameObject equippedPrefab;
    public GameObject droppedPrefab;
    public GameObject collectablePrefab;
    public ItemType itemType; 
    public WeaponData weaponData;
    public ArmorData armorData;
    public FoodData foodData;
}

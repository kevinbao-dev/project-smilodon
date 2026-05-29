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
    public int damage = 100;

    public GameObject equippedPrefab;
    public GameObject droppedPrefab;
    public GameObject collectablePrefab;
    public ItemType itemType; 
    public CombatData combatData;
}

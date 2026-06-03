using UnityEngine;

[CreateAssetMenu(fileName = "ArmorData", menuName = "Scriptable Objects/Armor Data")]
public class ArmorData : ScriptableObject
{
    public int armor;
    public ArmorType armorType;
    public GameObject armorPrefab;
}

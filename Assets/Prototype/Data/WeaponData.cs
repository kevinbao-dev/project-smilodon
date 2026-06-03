using UnityEngine;

[CreateAssetMenu(fileName = "WeaponData", menuName = "Scriptable Objects/Weapon Data")]
public class WeaponData : ScriptableObject
{
    public DamageType damageType;
    public int swingRadius;
    public int damage;
    public int staminaCost;
}

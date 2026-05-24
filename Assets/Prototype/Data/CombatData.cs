using UnityEngine;

[CreateAssetMenu(fileName = "CombatData", menuName = "Scriptable Objects/CombatData")]
public class CombatData : ScriptableObject
{
    public Sprite icon;
    public DamageType damageType;
    public int swingRadius;
}

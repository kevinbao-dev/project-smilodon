using UnityEngine;

public struct DamageInfo
{
    public int damage;
    public GameObject attacker;
    public CreatureIdentity attackerIdentity;
    public Vector3 hitPoint;

    public DamageInfo(
        int damage,
        GameObject attacker,
        Vector3 hitPoint = default
    )
    {
        this.damage = damage;
        this.attacker = attacker;
        this.hitPoint = hitPoint;

        this.attackerIdentity = attacker != null
            ? attacker.GetComponentInParent<CreatureIdentity>()
            : null;
    }

    public DamageInfo(
        int damage,
        CreatureIdentity attackerIdentity,
        Vector3 hitPoint = default
    )
    {
        this.damage = damage;
        this.attackerIdentity = attackerIdentity;
        this.attacker = attackerIdentity != null
            ? attackerIdentity.gameObject
            : null;
        this.hitPoint = hitPoint;
    }
}
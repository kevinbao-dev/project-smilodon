using System;
using System.Collections.Generic;
using UnityEngine;

public class CreatureAttackHitbox : MonoBehaviour
{
    [SerializeField] private Collider hitbox;

    public event Action<IDamageable, Collider> OnDamageableHit;

    private readonly HashSet<IDamageable> hitDamageables = new();

    private IDamageable selfDamageable;

    private void Awake()
    {
        if (hitbox == null)
        {
            hitbox = GetComponent<Collider>();
        }

        selfDamageable = GetComponentInParent<IDamageable>();

        DisableAttackHitbox();
    }

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log($"{name} trigger entered: {other.name}");

        IDamageable damageable = other.GetComponentInParent<IDamageable>();

        if (damageable == null)
        {
            Debug.Log($"{name} hit {other.name}, but no IDamageable found.");
            return;
        }

        if (ReferenceEquals(damageable, selfDamageable))
        {
            Debug.Log($"{name} ignored self hit.");
            return;
        }

        if (hitDamageables.Contains(damageable))
        {
            Debug.Log($"{name} already hit this damageable this swing.");
            return;
        }

        hitDamageables.Add(damageable);
        OnDamageableHit?.Invoke(damageable, other);
    }

    public void EnableAttackHitbox()
    {
        hitDamageables.Clear();

        Debug.Log($"{name} attack hitbox ENABLED");

        if (hitbox != null)
        {
            hitbox.enabled = true;
        }
    }

    public void DisableAttackHitbox()
    {
        if (hitbox != null)
        {
            hitbox.enabled = false;
        }
    }
}
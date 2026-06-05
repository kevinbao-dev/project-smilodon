using System;
using System.Collections.Generic;
using UnityEngine;

public class CreatureAttackHitbox : MonoBehaviour
{
    [SerializeField] private Collider hitbox;

    public event Action<IDamageable, Collider> OnDamageableHit;

    private readonly HashSet<IDamageable> hitDamageables = new();

    private void Awake()
    {
        if (hitbox == null)
        {
            hitbox = GetComponent<Collider>();
        }

        DisableAttackHitbox();
    }

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log($"{name} trigger entered: {other.name}");
        if (other.transform.root == transform.root)
        {
            return;
        }

        IDamageable damageable = other.GetComponentInParent<IDamageable>();

        if (damageable == null)
        {
            return;
        }

        if (hitDamageables.Contains(damageable))
        {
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
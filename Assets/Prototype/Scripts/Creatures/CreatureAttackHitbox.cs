using System;
using System.Collections.Generic;
using UnityEngine;

public class CreatureAttackHitbox : MonoBehaviour
{
    [SerializeField] private Collider hitbox;

    public event Action<Collider> OnHitboxEntered;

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
        OnHitboxEntered?.Invoke(other);
    }

    public void EnableAttackHitbox()
    {
        hitDamageables.Clear();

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
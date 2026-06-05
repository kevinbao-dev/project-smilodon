using UnityEngine;
using System.Collections.Generic;
using System;

public class EnemyAttackHitbox : MonoBehaviour
{
    [SerializeField] private Collider hitbox;

    public event Action<Collider> OnEnemyHitSomething;

    private readonly HashSet<Collider> hitTargets = new();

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

        if (hitTargets.Contains(other))
        {
            return;
        }

        hitTargets.Add(other);
        OnEnemyHitSomething?.Invoke(other);
    }

    public void EnableAttackHitbox()
    {
        hitTargets.Clear();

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
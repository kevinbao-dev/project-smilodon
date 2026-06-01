using UnityEngine;
using System.Collections.Generic;
using System;

public class EnemyAttackHitbox : MonoBehaviour
{
    [SerializeField] private Collider hitbox;
    public event Action<Collider> OnEnemyHitPlayer;
    private readonly HashSet<Collider> hitTargets = new();

    public void Awake()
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

        //TODO: Account for potential enemy on enemy combat

        if (!other.CompareTag("Player"))
        {
            return;
        }

        if (hitTargets.Contains(other))
        {
            return;
        }

        hitTargets.Add(other);
        OnEnemyHitPlayer?.Invoke(other);
    }

    public void EnableAttackHitbox()
    {
        hitTargets.Clear();
        hitbox.enabled = true;
    }
    public void DisableAttackHitbox()
    {
        hitbox.enabled = false;
    }
}

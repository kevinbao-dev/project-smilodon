using UnityEngine;
using System.Collections.Generic;
using System;

public class AttackHitbox : MonoBehaviour
{
    [SerializeField] private Collider hitbox;
    public event Action<List<IPrimaryActionTarget>> OnHit;
    private readonly List<IPrimaryActionTarget> targets = new();

    public void Awake()
    {
        DisableAttackHitbox();
    }
    private void OnTriggerEnter(Collider other)
    {   
        
        if (other.transform.root == transform.root)
        {
            return;
        }

        IPrimaryActionTarget target = null;

        if (!other.TryGetComponent(out target))
        {
            target = other.GetComponentInParent<IPrimaryActionTarget>();
        }

        if (target == null)
        {
            return;
        }

        if (!targets.Contains(target))
        {
            Debug.Log($"[1 - HITBOX] Added target to list from collider: {other.gameObject.name}");
            targets.Add(target);
        }

        
    }

    public void EnableAttackHitbox()
    {
        targets.Clear();
        hitbox.enabled = true;
    }
    public void DisableAttackHitbox()
    {
        hitbox.enabled = false;

        if (targets.Count > 0)
        {
            OnHit?.Invoke(targets);
            targets.Clear();
        }
    }
}

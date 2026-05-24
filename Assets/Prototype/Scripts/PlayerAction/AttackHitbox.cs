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

        Interactable interactable = other.GetComponent<Interactable>();
        if (interactable != null)
        {
            if (interactable is IPrimaryActionTarget primaryActionTarget)
            {
                if (!targets.Contains(primaryActionTarget))
                {
                    targets.Add(primaryActionTarget);
                }
            }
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
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

public class CreaturePerception : MonoBehaviour
{
    [SerializeField] private CreatureIdentity selfIdentity;
    [SerializeField] private LayerMask detectableLayers;

    private readonly Collider[] detectionResults = new Collider[32];

    private void Awake()
    {
        if (selfIdentity == null)
        {
            selfIdentity = GetComponent<CreatureIdentity>();
        }
    }

    public List<CreaturePerceptionTarget> GetVisibleTargets(float detectionRange)
    {
        List<CreaturePerceptionTarget> targets = new();

        int count = Physics.OverlapSphereNonAlloc(
            transform.position,
            detectionRange,
            detectionResults,
            detectableLayers
        );

        for (int i = 0; i < count; i++)
        {
            Collider detectedCollider = detectionResults[i];
            if (detectedCollider == null) continue;

            CreatureIdentity otherIdentity =
                detectedCollider.GetComponentInParent<CreatureIdentity>();

            if (otherIdentity == null) continue;
            if (otherIdentity == selfIdentity) continue;

            CreatureHealth otherHealth =
                otherIdentity.GetComponent<CreatureHealth>();

            if (otherHealth != null && otherHealth.IsDead) continue;

            float distance = Vector3.Distance(
                transform.position,
                otherIdentity.transform.position
            );

            targets.Add(new CreaturePerceptionTarget
            {
                identity = otherIdentity,
                transform = otherIdentity.transform,
                distance = distance
            });
        }

        return targets;
    }
}

public class CreaturePerceptionTarget
{
    public CreatureIdentity identity;
    public Transform transform;
    public float distance;
}
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Creatures/Creature Data")]
public class CreatureData : ScriptableObject
{
    [Header("Identity")]
    public string creatureId;
    public string displayName;
    public CreatureFaction faction;
    public CreatureBiome biome;
    public CreatureTemperament temperament;
    public List<ItemDrop> drops;

    [Header("Stats")]
    public int maxHealth = 20;
    public int attackDamage = 5;

    [Header("Movement")]
    public float walkSpeed = 2f;
    public float runSpeed = 5f;
    public float rotationSpeed = 8f;

    [Header("Ranges")]
    public float detectionRange = 12f;
    public float attackRange = 2f;
    public float fleeDistance = 10f;
    public float leashRange = 25f;
    public float stoppingDistance = 1.5f;
    public float attackAngle = 25f;

    [Header("Behavior Timing")]
    public float decisionInterval = 0.25f;
    public float wanderRadius = 8f;
    public float wanderPointReachedDistance = 1.5f;
    public float idleDurationMin = 1.5f;
    public float idleDurationMax = 4f;
    public float aggressionDelay = 2f;
    public float attackCooldown = 1.5f;

    [Header("Damage Response")]
    public bool attacksWhenDamaged = true;
    public bool fleesWhenDamaged = false;

    [Header("Relationships")]
    public List<CreatureFactionRelationship> relationships = new();

    [Header("VFX")]
    public GameObject hitVfxPrefab;
    public GameObject deathVfxPrefab;

    public CreatureRelationshipType GetRelationshipTo(CreatureFaction otherFaction)
    {
        foreach (CreatureFactionRelationship relationship in relationships)
        {
            if (relationship.targetFaction == otherFaction)
            {
                return relationship.relationshipType;
            }
        }

        return GetDefaultRelationship(otherFaction);
    }

    private CreatureRelationshipType GetDefaultRelationship(CreatureFaction otherFaction)
    {
        if (otherFaction == faction)
        {
            return CreatureRelationshipType.Ignore;
        }

        switch (temperament)
        {
            case CreatureTemperament.Passive:
                return otherFaction == CreatureFaction.Player ||
                       otherFaction == CreatureFaction.Predator
                    ? CreatureRelationshipType.Flee
                    : CreatureRelationshipType.Ignore;

            case CreatureTemperament.Neutral:
                return CreatureRelationshipType.Ignore;

            case CreatureTemperament.Territorial:
                return otherFaction == CreatureFaction.Player
                    ? CreatureRelationshipType.Warn
                    : CreatureRelationshipType.Ignore;

            case CreatureTemperament.Hostile:
                return CreatureRelationshipType.Attack;

            default:
                return CreatureRelationshipType.Ignore;
        }
    }
}

[System.Serializable]
public class CreatureFactionRelationship
{
    public CreatureFaction targetFaction;
    public CreatureRelationshipType relationshipType;
}
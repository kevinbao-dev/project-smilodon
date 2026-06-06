using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "World/Biome Data")]
public class BiomeData : ScriptableObject
{
    [Header("Identity")]
    public string biomeId;
    public string displayName;
    [TextArea] public string description;

    [Header("Progression")]
    public int biomeLevel = 1;

    [Header("Visuals")]
    public Color groundColor = Color.green;
    public Material groundMaterial;
    public MaterialWeight[] weightedMaterials;
    public Material riverBankMaterial;

    [Header("Discovery")]
    [TextArea] public string discoveryMessage;

    [Header("Creature Spawning")]
    public List<CreatureSpawnEntry> creatureSpawnEntries = new();

    [Header("Resource Spawning")]
    public List<ResourceSpawnEntry> resourceSpawnEntries = new();

    [Header("Terrain Generation")]
    public float baseHeight = 0f;
    public float heightMultiplier = 2f;
    public float heightNoiseScale = 0.025f;
    public float detailNoiseStrength = 0.5f;
    public float detailNoiseScale = 0.08f;

    [Header("Terrain Shape")]
    public float roughness = 1f;
    public bool flattenNearSpawn;
    public float flattenNearSpawnRadius = 20f;
    public float flattenNearSpawnBlendRadius = 35f;

    [Header("Navigation")]
    public float maxWalkableSlope = 35f;
    
}

[System.Serializable]
public struct MaterialWeight {
    public Material material;
    [Range(0, 1)] public float probability; // e.g., 0.7 for grass, 0.3 for rocks
}
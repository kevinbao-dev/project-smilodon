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

    [Header("River Generation")]
    [Range(0f, 1f)]
    public float riverPresence = 1f;

    [Range(0f, 2f)]
    public float riverWidthMultiplier = 1f;

    [Range(0f, 2f)]
    public float riverDepthMultiplier = 1f;

    [Header("Visual Debug / Legacy Fallback")]
    [Tooltip("Still useful for map/debug views, fallback rendering, discovery UI, etc.")]
    public Color groundColor = Color.green;

    [Tooltip("Legacy fallback only. The new terrain renderer uses the global splat material instead.")]
    public Material groundMaterial;

    [Header("Terrain Splat Mapping")]
    [Tooltip(
        "Primary splat layer for this biome. " +
        "0 = Sand, 1 = Grass, 2 = Dark Grass, 3 = Snow/Tundra, 4 = Rock. " +
        "Layers 5-7 are available for future terrain types."
    )]
    [Range(0, 7)]
    public int terrainSplatLayerIndex = 1;

    [Tooltip("How much this biome allows procedural visual breakup in splat blending.")]
    [Range(0f, 1f)]
    public float splatNoiseInfluence = 0.15f;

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

    [Header("Terrain Modifiers")]
    [Tooltip("Small vertical offset added after global terrain height is calculated.")]
    public float terrainHeightOffset = 0f;

    [Tooltip("Multiplies the global rolling hill height in this biome. 1 = normal.")]
    public float terrainHeightMultiplier = 1f;

    [Tooltip("Multiplies global roughness/detail in this biome. 1 = normal.")]
    public float terrainRoughnessMultiplier = 1f;

    [Tooltip("Multiplies small detail noise in this biome. 1 = normal.")]
    public float terrainDetailStrengthMultiplier = 1f;
}
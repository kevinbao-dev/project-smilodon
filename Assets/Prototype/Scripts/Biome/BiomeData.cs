using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "World/Biome Data")]
public class BiomeData : ScriptableObject
{
    [Header("Identity")]
    public string biomeId;
    public string displayName;
    [TextArea] public string description;
    public int biomeLevel = 1;

    [Header("Terrain Splat Mapping")]
    [Range(0, 7)] public int terrainSplatLayerIndex = 1;
    public Color groundColor = Color.green; // For debug gizmos

    [Header("Stateless Lake Generation")]
    public bool allowsLakes = true;
    [Tooltip("Higher value = fewer lakes. 1.0 = no lakes.")]
    [Range(0.5f, 1f)] public float lakeThreshold = 0.85f;
    public float lakeDepth = 5f;

    [Header("FBM Terrain Generation (Natural Hills)")]
    public float baseHeight = 0f;
    public float heightMultiplier = 20f;
    
    [Tooltip("Number of noise layers. Higher = more detailed/jagged.")]
    [Range(1, 6)] public int octaves = 4;
    
    [Tooltip("How much detail is added per octave.")]
    public float lacunarity = 2f;
    
    [Tooltip("How much influence each subsequent octave has.")]
    [Range(0f, 1f)] public float persistence = 0.5f;
    
    public float baseNoiseScale = 0.005f;

    [Header("Terrain Shape")]
    public bool flattenNearSpawn;
    public float flattenNearSpawnRadius = 20f;
    public float flattenNearSpawnBlendRadius = 35f;

    [Header("Spawning")]
    public List<CreatureSpawnEntry> creatureSpawnEntries = new();
    public List<ResourceSpawnEntry> resourceSpawnEntries = new();

    [Header("Terracing Logic")]
    public float terraceSteps = 10f; // How many steps the terrain should have.
    public float terraceStrength = 0.5f; //0 = smooth FBM, 1 = Minecraft BLockiness.

    // --- NEW POI ENTRIES ---
    [Header("Points of Interest")]
    public List<POISpawnEntry> randomPOIEntries = new();
    public List<POIGuaranteeEntry> guaranteedPOIEntries = new();

    [Header("Slope Textures")]
    [Tooltip("Layer to use for medium slopes (e.g., Mud/Dirt)")]
    [Range(0, 7)] public int midSlopeLayerIndex = 5;
    [Range(0f, 90f)] public float midSlopeStart = 25f;
    [Range(0f, 90f)] public float midSlopeEnd = 35f;

    [Tooltip("Layer to use for steep slopes (e.g., Rock/Cliff)")]
    [Range(0, 7)] public int steepSlopeLayerIndex = 4;
    [Range(0f, 90f)] public float steepSlopeStart = 45f;
    [Range(0f, 90f)] public float steepSlopeEnd = 55f;

    [Header("Discovery")]
    [TextArea] public string discoveryMessage;

    public BiomeWeatherProfile weatherProfile;
}


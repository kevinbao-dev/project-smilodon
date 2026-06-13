using UnityEngine;

[CreateAssetMenu(menuName = "World/POI/POI Data")]
public class POIData : ScriptableObject
{
    [Header("Identity")]
    public string poiId;
    public string displayName;
    [TextArea] public string description;

    [Header("Prefab")]
    public GameObject prefab;

    [Header("Category")]
    public POICategory category;

    [Header("Placement Rules")]
    public SpawnZone allowedZone = SpawnZone.LandOnly; // Reusing your existing enum
    public bool rejectSteepTerrain = true;
    [Range(0f, 1f)] public float minNormalY = 0.85f;

    public float minDistanceFromSpawn = 0f;
    public float minDistanceFromOtherMajorPOIs = 100f;
    public float minDistanceBetweenPOIs = 40f; // NEW: Minimum space between this and ANY other POI

    [Header("Footprint Validation")]
    [Tooltip("Radius to check for valid terrain before spawning.")]
    public float validationRadius = 12f;
    [Tooltip("Maximum allowed height variance across the validation footprint.")]
    public float maxHeightDifferenceAcrossFootprint = 3f;
    public int validationSampleCount = 8;

    [Header("Flattening")]
    public bool flattenTerrain = true;
    public POIFlattenMode flattenMode = POIFlattenMode.Circle;
    public float flattenRadius = 20f;
    public float flattenBlendRadius = 12f;
    public float flattenHeightOffset = 0f;

    [Header("Rotation")]
    public bool randomYaw = true;
    public bool alignToTerrainNormal = false;

    [Header("Streaming")]
    public bool canPool = false;
}
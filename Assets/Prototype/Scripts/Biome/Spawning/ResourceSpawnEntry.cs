using UnityEngine;

[System.Serializable]
public class ResourceSpawnEntry
{
    public string resourceSpawnId;
    public GameObject resourcePrefab;
    
    [Header("Spawn Rules")]
    [Range(0, 1)] public float cellSpawnChance = 1f;
    public int minPerCell = 1;
    public int maxPerCell = 5;
    public float minDistanceFromCellEdge = 1f;
    public float groundOffset = 0f;

    [Header("Foliage/Instancing")]
    [Tooltip("If true, this will be drawn via GPU instancing and will NOT create a GameObject.")]
    public bool isFoliage = false;
    [Tooltip("The index matching the FoliageTypes list in the WorldFoliageManager.")]
    public int foliageTypeIndex = 0;
    [Tooltip("Spacing between instances (only used if isFoliage is true). Lower = denser.")]
    public float foliageSpacing = 1.5f;
    public SpawnZone allowedZone = SpawnZone.LandOnly;
}

public enum SpawnZone { LandOnly, BeachOnly, WaterOnly, Anywhere }
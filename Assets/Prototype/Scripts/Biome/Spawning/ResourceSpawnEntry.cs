using UnityEngine;

[System.Serializable]
public class ResourceSpawnEntry
{
    [Header("Identity")]
    public string resourceSpawnId;

    [Header("Prefab")]
    public GameObject resourcePrefab;

    [Header("Generation")]
    [Min(0)] public int minPerCell = 0;
    [Min(0)] public int maxPerCell = 3;

    [Range(0f, 1f)]
    public float cellSpawnChance = 1f;

    [Header("Placement")]
    public float groundOffset = 0f;
    public float minDistanceFromCellEdge = 2f;
}
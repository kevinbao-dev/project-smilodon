using UnityEngine;

[System.Serializable]
public class POISpawnEntry
{
    public string poiSpawnId;
    public POIData poiData;

    [Header("Random Spawn Counts")]
    public int minPerRegion = 0;
    public int maxPerRegion = 2;

    [Header("Weight")]
    [Range(0f, 100f)]
    public float weight = 1f;

    [Header("Optional Overrides")]
    public bool overridePlacementRules;
    public float minDistanceFromSpawnOverride;
}

[System.Serializable]
public class POIGuaranteeEntry
{
    public string guaranteeId;
    public POIData poiData;

    public POIGuaranteeScope scope;
    public int count = 1;

    [Header("Candidate Search")]
    public int maxCandidateAttempts = 32;
    public float preferredMinDistanceFromSpawn = 150f;
    public float preferredMaxDistanceFromSpawn = 1200f;
}
using UnityEngine;

[System.Serializable]
public struct POIPlacement
{
    public string instanceId;
    public POIData poiData;
    public BiomeData biome;
    
    public Vector2Int cellCoord;
    public Vector3 position;
    public Quaternion rotation;

    public float baseTerrainHeight;

    // Flattening cache (copied from POIData for fast access by the terrain generator)
    public float flattenRadius;
    public float flattenBlendRadius;
    public float flattenHeightOffset;
    public POIFlattenMode flattenMode;

    public POIGuaranteeScope sourceScope;
    public int regionHash;
}
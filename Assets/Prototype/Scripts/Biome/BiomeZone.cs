using UnityEngine;

[System.Serializable]
public class WeightedBiome
{
    public BiomeData biome;
    [Min(0f)] public float weight = 1f;
}

[System.Serializable]
public class BiomeZone
{
    public string zoneName;

    public float minDistanceFromSpawn;
    public float maxDistanceFromSpawn;

    public WeightedBiome[] possibleBiomes;
}

[System.Serializable]
public class BiomeRegion
{
    public Vector2 center;
    public BiomeData biome;
    public int regionSeed;

    public BiomeRegion(Vector2 center, BiomeData biome, int regionSeed)
    {
        this.center = center;
        this.biome = biome;
        this.regionSeed = regionSeed;
    }
}
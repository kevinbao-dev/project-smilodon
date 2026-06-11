using UnityEngine;
using System.Collections.Generic;

public class WorldGenerationController : MonoBehaviour
{
    [Header("World Settings")]
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private int worldSeed = 12345;
    [SerializeField] private float cellSize = 40f;
    [SerializeField] private float globalWaterLevel = 0f;
    
    [Header("POI Integration")]
    [SerializeField] private WorldPOILayoutProvider poiLayoutProvider;

    [Header("Stateless Voronoi Biomes")]
    [Tooltip("Size of the virtual biome grid cells.")]
    [SerializeField] private float biomeGridSize = 600f;
    [Tooltip("How severely the biome borders are distorted.")]
    [SerializeField] private float biomeWarpStrength = 150f;
    [SerializeField] private float biomeWarpScale = 0.005f;

    [Header("Lake Noise Config")]
    [SerializeField] private float globalLakeNoiseScale = 0.008f;
    [SerializeField] private float lakeShoreBlendDistance = 0.03f;

    [Header("Biome Zones & Borders")]
    [SerializeField] private BiomeZone[] biomeZones;
    [SerializeField] private float spawnSafeRadius = 120f;
    [SerializeField] private float islandRadius = 3000f;
    
    [SerializeField] private BiomeData spawnBiome;
    [SerializeField] private BiomeData oceanBiome;

    [SerializeField] private float mountainBorderStartRadius = 850f;
    [SerializeField] private BiomeData mountainBorderBiome;

    public Transform SpawnPoint => spawnPoint;
    public float CellSize => cellSize;
    public float GlobalWaterLevel => globalWaterLevel;
    public int WorldSeed => worldSeed;
    public float IslandRadius => islandRadius;

    // ----------------------------
    // 1. STATELESS HASHING CORE
    // ----------------------------
    
    public int StableHash(int seed, int x, int z)
    {
        unchecked
        {
            // Bit-shifting "Avalanche" Hash for even distribution
            uint h = (uint)seed;
            h ^= (uint)x * 0x85EBCA77;
            h ^= (uint)z * 0xC2B2AE35;
            h ^= h >> 13;
            h *= 0xC2B2AE35;
            h ^= h >> 16;
            return (int)h;
        }
    }
    private float Hash01(int seed, int x, int z)
    {
        int h = StableHash(seed, x, z);
        return (h & 0x7FFFFFFF) / (float)int.MaxValue;
    }

    // ----------------------------
    // 2. STATELESS VORONOI BIOMES
    // ----------------------------
    
    public BiomeRegionInfo GetBiomeRegionInfoAt(Vector3 worldPosition)
    {
        Vector3 spawnPos = spawnPoint != null ? spawnPoint.position : Vector3.zero;

        float warpX = (Mathf.PerlinNoise(worldPosition.x * biomeWarpScale + 100000f, worldPosition.z * biomeWarpScale + 100000f) * 2f - 1f) * biomeWarpStrength;
        float warpZ = (Mathf.PerlinNoise(worldPosition.z * biomeWarpScale + 100000f, worldPosition.x * biomeWarpScale + 100000f) * 2f - 1f) * biomeWarpStrength;
        
        float warpedX = worldPosition.x + warpX;
        float warpedZ = worldPosition.z + warpZ;

        int cellX = Mathf.FloorToInt(warpedX / biomeGridSize);
        int cellZ = Mathf.FloorToInt(warpedZ / biomeGridSize);

        float minDistance = float.MaxValue;
        int closestHash = 0;
        float closestPointX = 0f;
        float closestPointZ = 0f;

        for (int x = -1; x <= 1; x++)
        {
            for (int z = -1; z <= 1; z++)
            {
                int neighborX = cellX + x;
                int neighborZ = cellZ + z;

                float pointX = (neighborX + Hash01(worldSeed, neighborX, neighborZ)) * biomeGridSize;
                float pointZ = (neighborZ + Hash01(worldSeed, neighborZ, neighborX)) * biomeGridSize;

                float dist = Vector2.SqrMagnitude(new Vector2(warpedX, warpedZ) - new Vector2(pointX, pointZ));

                if (dist < minDistance)
                {
                    minDistance = dist;
                    closestHash = StableHash(worldSeed, neighborX, neighborZ);
                    closestPointX = pointX;
                    closestPointZ = pointZ;
                }
            }
        }

        float cellDistanceToSpawn = Vector2.Distance(
            new Vector2(spawnPos.x, spawnPos.z), 
            new Vector2(closestPointX, closestPointZ)
        );

        BiomeData selectedBiome;
        if (cellDistanceToSpawn >= islandRadius) selectedBiome = oceanBiome;
        else if (cellDistanceToSpawn >= mountainBorderStartRadius) selectedBiome = mountainBorderBiome;
        else if (cellDistanceToSpawn <= spawnSafeRadius) selectedBiome = spawnBiome;
        else
        {
            BiomeZone zone = GetBiomeZoneForDistance(cellDistanceToSpawn);
            selectedBiome = PickBiomeFromHash(zone, closestHash);
        }

        return new BiomeRegionInfo
        {
            biome = selectedBiome,
            regionHash = closestHash,
            regionCenter = new Vector2(closestPointX, closestPointZ),
            distanceToSpawn = cellDistanceToSpawn
        };
    }

    // Wrapper to keep your existing code from breaking
    public BiomeData GetBiomeAt(Vector3 worldPosition)
    {
        return GetBiomeRegionInfoAt(worldPosition).biome;
    }

    private BiomeZone GetBiomeZoneForDistance(float distance)
    {
        if (biomeZones == null || biomeZones.Length == 0)
        {
            return null;
        }

        BiomeZone highestZone = biomeZones[0];

        foreach (BiomeZone zone in biomeZones)
        {
            if (zone == null) continue;

            // 1. Check for a perfect match
            if (distance >= zone.minDistanceFromSpawn && distance < zone.maxDistanceFromSpawn)
            {
                return zone;
            }

            // 2. Keep track of the outermost zone we've seen
            if (zone.maxDistanceFromSpawn > highestZone.maxDistanceFromSpawn)
            {
                highestZone = zone;
            }
        }

        // 3. Fallback to the outermost defined zone instead of returning null
        return highestZone;
    }

    private BiomeData PickBiomeFromHash(BiomeZone zone, int hash)
    {
        if (zone == null || zone.possibleBiomes.Length == 0) return spawnBiome;

        // Use the pseudo-random hash to deterministically pick a biome from weights
        float randomVal = (hash & 0x7FFFFFFF) / (float)int.MaxValue;
        
        float totalWeight = 0f;
        foreach (var b in zone.possibleBiomes) totalWeight += b.weight;

        float target = randomVal * totalWeight;
        float cumulative = 0f;

        foreach (var b in zone.possibleBiomes)
        {
            cumulative += b.weight;
            if (target <= cumulative) return b.biome;
        }
        
        return spawnBiome;
    }

    // ----------------------------
    // 3. TERRAIN & LAKES (f(x,z) Pipeline)
    // ----------------------------

    public float GetTerrainHeightRawAt(Vector3 worldPosition)
    {
        BiomeData biome = GetBiomeAt(worldPosition);
        return CalculateFBMHeight(worldPosition, biome);
    }

    public float GetTerrainHeightBlendedAt(Vector3 worldPosition, float blendRadius)
    {
        if (blendRadius <= 0f) return GetTerrainHeightRawAt(worldPosition);

        // Basic 5-point blend for smooth biome height transitions
        float centerHeight = GetTerrainHeightRawAt(worldPosition);
        float heightSum = centerHeight * 2f +
                          GetTerrainHeightRawAt(worldPosition + Vector3.right * blendRadius) +
                          GetTerrainHeightRawAt(worldPosition + Vector3.left * blendRadius) +
                          GetTerrainHeightRawAt(worldPosition + Vector3.forward * blendRadius) +
                          GetTerrainHeightRawAt(worldPosition + Vector3.back * blendRadius);

        return heightSum / 6f;
    }

    private float CalculateFBMHeight(Vector3 worldPosition, BiomeData biome)
    {
        float amplitude = 1f;
        float frequency = biome.baseNoiseScale;
        float noiseHeight = 0f;
        float maxAmplitude = 0f;

        // FBM Loop
        for (int i = 0; i < biome.octaves; i++)
        {
            float sampleX = (worldPosition.x + worldSeed + 100000f) * frequency;
            float sampleZ = (worldPosition.z + worldSeed + 100000f) * frequency;
            
            float perlinValue = Mathf.PerlinNoise(sampleX, sampleZ) * 2f - 1f;
            noiseHeight += perlinValue * amplitude;

            maxAmplitude += amplitude;
            amplitude *= biome.persistence;
            frequency *= biome.lacunarity;
        }

        // Normalize and apply biome modifiers
        noiseHeight /= maxAmplitude;
        float finalHeight = biome.baseHeight + (noiseHeight * biome.heightMultiplier);

        finalHeight = ApplySinglePassLakeCarving(worldPosition, finalHeight, biome);
        finalHeight = ApplySpawnFlattening(worldPosition, finalHeight, biome);

        return finalHeight;
    }

    private float ApplySinglePassLakeCarving(Vector3 worldPosition, float currentHeight, BiomeData biome)
    {
        if (!biome.allowsLakes) return currentHeight;

        float lakeNoiseX = (worldPosition.x - worldSeed + 100000f) * globalLakeNoiseScale;
        float lakeNoiseZ = (worldPosition.z + worldSeed + 100000f) * globalLakeNoiseScale;
        
        // Single low-frequency noise layer for lakes
        float lakeNoise = Mathf.PerlinNoise(lakeNoiseX, lakeNoiseZ);

        if (lakeNoise < biome.lakeThreshold - lakeShoreBlendDistance)
        {
            return currentHeight; // Normal land
        }

        // Smoothly carve out the lake
        float lakeBottom = globalWaterLevel - biome.lakeDepth;
        float t = Mathf.InverseLerp(biome.lakeThreshold - lakeShoreBlendDistance, biome.lakeThreshold, lakeNoise);
        
        // Smoothstep for natural shorelines
        t = Mathf.SmoothStep(0f, 1f, t);

        return Mathf.Lerp(currentHeight, lakeBottom, t);
    }

    private float ApplySpawnFlattening(Vector3 worldPosition, float height, BiomeData biome)
    {
        if (!biome.flattenNearSpawn) return height;

        float distance = Vector2.Distance(
            new Vector2(spawnPoint.position.x, spawnPoint.position.z),
            new Vector2(worldPosition.x, worldPosition.z)
        );

        if (distance >= biome.flattenNearSpawnRadius + biome.flattenNearSpawnBlendRadius) return height;
        if (distance <= biome.flattenNearSpawnRadius) return spawnPoint.position.y;

        float t = Mathf.InverseLerp(biome.flattenNearSpawnRadius, biome.flattenNearSpawnRadius + biome.flattenNearSpawnBlendRadius, distance);
        return Mathf.Lerp(spawnPoint.position.y, height, Mathf.SmoothStep(0f, 1f, t));
    }

    // ----------------------------
    // 4. COORDINATE HELPERS
    // ----------------------------
    
    public Vector2Int GetCellCoord(Vector3 worldPosition)
    {
        Vector3 offset = worldPosition - spawnPoint.position;
        return new Vector2Int(Mathf.FloorToInt(offset.x / cellSize), Mathf.FloorToInt(offset.z / cellSize));
    }

    public Vector3 GetCellOriginWorldPosition(Vector2Int cellCoord)
    {
        return new Vector3(spawnPoint.position.x + cellCoord.x * cellSize, 0f, spawnPoint.position.z + cellCoord.y * cellSize);
    }
    
    public Vector3 GetCellCenterWorldPosition(Vector2Int cellCoord)
    {
        return GetCellOriginWorldPosition(cellCoord) + new Vector3(cellSize * 0.5f, 0f, cellSize * 0.5f);
    }

    public BiomeData GetBiomeForCell(Vector2Int cellCoord)
    {
        return GetBiomeAt(GetCellCenterWorldPosition(cellCoord));
    }
// ----------------------------
    // ADAPTER LAYER: UTILITY & GEOMETRY
    // ----------------------------

    public Bounds GetCellBounds(Vector2Int cellCoord)
    {
        Vector3 center = GetCellCenterWorldPosition(cellCoord);
        return new Bounds(
            center,
            new Vector3(cellSize, 0f, cellSize)
        );
    }

    public Vector3 GetMathematicalNormal(Vector3 worldPos)
    {
        float d = 1f; // Sample distance
        float hL = GetPositionOnTerrain(worldPos + Vector3.left * d).y;
        float hR = GetPositionOnTerrain(worldPos + Vector3.right * d).y;
        float hD = GetPositionOnTerrain(worldPos + Vector3.back * d).y;
        float hU = GetPositionOnTerrain(worldPos + Vector3.forward * d).y;

        float dhDx = (hR - hL) / (2f * d);
        float dhDz = (hU - hD) / (2f * d);

        return new Vector3(-dhDx, 1f, -dhDz).normalized;
    }

    // ----------------------------
    // ADAPTER LAYER: DETERMINISTIC HASHING
    // ----------------------------

    public System.Random CreateCellEntryRandom(Vector2Int cellCoord, string entryId)
    {
        // Rebuilding your stateless seeded random for resource spawning
        int hash = StableHash(worldSeed, cellCoord.x, cellCoord.y);
        
        if (!string.IsNullOrWhiteSpace(entryId))
        {
            for (int i = 0; i < entryId.Length; i++)
            {
                hash = hash * 31 + entryId[i];
            }
        }
        return new System.Random(hash);
    }

    public string GenerateResourceInstanceId(Vector2Int cellCoord, string resourceSpawnId, int index)
    {
        return $"resource_{worldSeed}_{cellCoord.x}_{cellCoord.y}_{resourceSpawnId}_{index}";
    }

    // ----------------------------
    // ADAPTER LAYER: WATER & ENVIRONMENT (The "Y=0" Rule)
    // ----------------------------

    public bool IsInWater(Vector3 worldPosition)
    {
        // No more river masks. If the raw terrain dips below water level, it's water.
        return GetGameplayTerrainHeightAt(worldPosition) <= globalWaterLevel;
    }

    public bool IsWaterSurfacePosition(Vector3 worldPosition, float minDepth = 0.5f)
    {
        return GetGameplayTerrainHeightAt(worldPosition) <= globalWaterLevel - minDepth;
    }

    public bool IsOnBeach(Vector3 worldPosition)
    {
        float height = GetGameplayTerrainHeightAt(worldPosition);
        if (height < globalWaterLevel) return false;
        
        // If it's land, but it's within 1.5 units of the water level, we consider it a beach.
        return height <= globalWaterLevel + 1f;
    }

    public float GetGameplayTerrainHeightAt(Vector3 worldPosition)
    {
        return GetExactMeshHeightAt(worldPosition);
    }

    // ----------------------------
    // GHOST ENDPOINTS: SPLATMAP BUILDER FIXES
    // ----------------------------
    // Note: You can eventually delete these once you remove the river logic 
    // from WorldTerrainSplatmapBuilder.cs, but these will silence the compiler for now.

    public bool GenerateRivers => false;
    public float BeachWidth => 0f;

    public float GetDistanceToRiverCenter(Vector3 worldPosition)
    {
        return float.MaxValue; // Return infinity so the old river logic ignores this area
    }

// ----------------------------
    // ADAPTER LAYER: UTILITY & GEOMETRY
    // ----------------------------
    
    // NOTE: Keep these matched to your WorldTerrainGenerationController settings!
    private int syncVerticesPerLine = 32;
    private float syncBiomeBlendRadius = 10f;

    public Vector3 GetPositionOnTerrain(Vector3 worldPosition)
    {
        return new Vector3(
            worldPosition.x,
            GetExactMeshHeightAt(worldPosition),
            worldPosition.z
        );
    }

    private float GetExactMeshHeightAt(Vector3 worldPosition)
    {
        // 1. Calculate the exact grid spacing used by the mesh generator
        float spacing = cellSize / Mathf.Max(1, syncVerticesPerLine);

        // 2. Find the local grid coordinates of the 4 surrounding vertices
        float gridX = worldPosition.x / spacing;
        float gridZ = worldPosition.z / spacing;

        int x0 = Mathf.FloorToInt(gridX);
        int z0 = Mathf.FloorToInt(gridZ);

        // 3. Find our fractional position within this specific quad (0.0 to 1.0)
        float tx = gridX - x0;
        float tz = gridZ - z0;

        // 4. Sample the blended height at the 4 corners of the quad
        float h00 = GetTerrainHeightWithPOIsAt(new Vector3(x0 * spacing, 0f, z0 * spacing), syncBiomeBlendRadius);
        float h10 = GetTerrainHeightWithPOIsAt(new Vector3((x0 + 1) * spacing, 0f, z0 * spacing), syncBiomeBlendRadius);
        float h01 = GetTerrainHeightWithPOIsAt(new Vector3(x0 * spacing, 0f, (z0 + 1) * spacing), syncBiomeBlendRadius);
        float h11 = GetTerrainHeightWithPOIsAt(new Vector3((x0 + 1) * spacing, 0f, (z0 + 1) * spacing), syncBiomeBlendRadius);

        // 5. Barycentric Interpolation
        // Your terrain mesh triangles are drawn: BottomLeft -> TopLeft -> TopRight AND BottomLeft -> TopRight -> BottomRight.
        // We determine which of the two triangles we are standing on and calculate the exact height of the flat plane.
        if (tx <= tz)
        {
            // Upper/Left Triangle
            return h00 + tx * (h11 - h01) + tz * (h01 - h00);
        }
        else
        {
            // Lower/Right Triangle
            return h00 + tx * (h10 - h00) + tz * (h11 - h10);
        }
    }

    // ----------------------------
    // 3.5 POI TERRAIN ADAPTATION
    // ----------------------------

    public float GetTerrainHeightWithPOIsAt(Vector3 worldPosition, float blendRadius)
    {
        // 1. Get the base blended terrain (FBM + Lakes + Spawn Flattening)
        float currentHeight = GetTerrainHeightBlendedAt(worldPosition, blendRadius);

        if (poiLayoutProvider == null) return currentHeight;

        // 2. Check for nearby POIs. (150f is a safe hardcoded max footprint search for now)
        var nearbyPOIs = poiLayoutProvider.GetPOIsNearPosition(worldPosition, 150f);

        float finalHeight = currentHeight;

        foreach (var poi in nearbyPOIs)
        {
            if (!poi.poiData.flattenTerrain) continue;

            Vector2 p = new Vector2(worldPosition.x, worldPosition.z);
            Vector2 c = new Vector2(poi.position.x, poi.position.z);

            float distance = Vector2.Distance(p, c);
            float inner = poi.flattenRadius;
            float outer = poi.flattenRadius + poi.flattenBlendRadius;

            if (distance >= outer) continue;

            float targetHeight = poi.baseTerrainHeight + poi.flattenHeightOffset;

            // If we are fully inside the flat zone
            if (distance <= inner)
            {
                finalHeight = targetHeight;
                continue; // Move to next POI (though ideally they shouldn't overlap)
            }

            // If we are in the blend zone, SmoothStep the transition
            float t = Mathf.InverseLerp(inner, outer, distance);
            t = Mathf.SmoothStep(0f, 1f, t);

            finalHeight = Mathf.Lerp(targetHeight, finalHeight, t);
        }

        return finalHeight;
    }

    // ----------------------------
    // OPTIMIZED POI TERRAIN ADAPTATION
    // ----------------------------

    // Helper to expose the provider safely
    public List<POIPlacement> GetPOIsNearPosition(Vector3 position, float radius)
    {
        if (poiLayoutProvider == null) return new List<POIPlacement>();
        return poiLayoutProvider.GetPOIsNearPosition(position, radius);
    }

    // NEW OVERLOAD: Use this for bulk generation to avoid O(N^2) layout queries
    public float GetTerrainHeightWithPOIsAt(Vector3 worldPosition, float blendRadius, List<POIPlacement> precalculatedPOIs)
    {
        // 1. Get the base blended terrain (FBM + Lakes + Spawn Flattening)
        float currentHeight = GetTerrainHeightBlendedAt(worldPosition, blendRadius);

        if (precalculatedPOIs == null || precalculatedPOIs.Count == 0) return currentHeight;

        float finalHeight = currentHeight;

        foreach (var poi in precalculatedPOIs)
        {
            if (!poi.poiData.flattenTerrain) continue;

            Vector2 p = new Vector2(worldPosition.x, worldPosition.z);
            Vector2 c = new Vector2(poi.position.x, poi.position.z);

            float distance = Vector2.Distance(p, c);
            float inner = poi.flattenRadius;
            float outer = poi.flattenRadius + poi.flattenBlendRadius;

            if (distance >= outer) continue;

            float targetHeight = poi.baseTerrainHeight + poi.flattenHeightOffset;

            // If we are fully inside the flat zone
            if (distance <= inner)
            {
                finalHeight = targetHeight;
                continue; 
            }

            // If we are in the blend zone, SmoothStep the transition
            float t = Mathf.InverseLerp(inner, outer, distance);
            t = Mathf.SmoothStep(0f, 1f, t);

            finalHeight = Mathf.Lerp(targetHeight, finalHeight, t);
        }

        return finalHeight;
    }

    // ----------------------------
    // OPTIMIZED FAST-PATHS FOR CACHED TERRAIN GEN
    // ----------------------------

    public float GetTerrainHeightBlendedAt(Vector3 worldPosition, float blendRadius, BiomeData c, BiomeData l, BiomeData r, BiomeData f, BiomeData b)
    {
        if (blendRadius <= 0f) return CalculateFBMHeight(worldPosition, c);

        float centerHeight = CalculateFBMHeight(worldPosition, c);
        float heightSum = centerHeight * 2f +
                          CalculateFBMHeight(worldPosition + Vector3.left * blendRadius, l) +
                          CalculateFBMHeight(worldPosition + Vector3.right * blendRadius, r) +
                          CalculateFBMHeight(worldPosition + Vector3.forward * blendRadius, f) +
                          CalculateFBMHeight(worldPosition + Vector3.back * blendRadius, b);

        return heightSum / 6f;
    }

    public float GetTerrainHeightWithPOIsAt(Vector3 worldPosition, float blendRadius, List<POIPlacement> precalculatedPOIs, BiomeData c, BiomeData l, BiomeData r, BiomeData f, BiomeData b)
    {
        float currentHeight = GetTerrainHeightBlendedAt(worldPosition, blendRadius, c, l, r, f, b);

        if (precalculatedPOIs == null || precalculatedPOIs.Count == 0) return currentHeight;

        float finalHeight = currentHeight;

        foreach (var poi in precalculatedPOIs)
        {
            if (!poi.poiData.flattenTerrain) continue;

            Vector2 p = new Vector2(worldPosition.x, worldPosition.z);
            Vector2 cPos = new Vector2(poi.position.x, poi.position.z);

            float distance = Vector2.Distance(p, cPos);
            float inner = poi.flattenRadius;
            float outer = poi.flattenRadius + poi.flattenBlendRadius;

            if (distance >= outer) continue;

            float targetHeight = poi.baseTerrainHeight + poi.flattenHeightOffset;

            if (distance <= inner)
            {
                finalHeight = targetHeight;
                continue; 
            }

            float t = Mathf.InverseLerp(inner, outer, distance);
            t = Mathf.SmoothStep(0f, 1f, t);
            finalHeight = Mathf.Lerp(targetHeight, finalHeight, t);
        }

        return finalHeight;
    }
}
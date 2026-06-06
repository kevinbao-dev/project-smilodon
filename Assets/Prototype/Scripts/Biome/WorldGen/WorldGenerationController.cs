using UnityEngine;
using System;
using System.Collections.Generic;

public class WorldGenerationController : MonoBehaviour
{
    [Header("World Origin")]
    [SerializeField] private Transform spawnPoint;

    [Header("World Settings")]
    [SerializeField] private int worldSeed = 12345;
    [SerializeField] private float cellSize = 40f;

    [Header("Terrain Query Settings")]
    [SerializeField] private bool useBlendedTerrainHeightQueries = true;
    [SerializeField] private float terrainHeightQueryBlendRadius = 10f;

    [Header("Biome Zones")]
    [SerializeField] private BiomeZone[] biomeZones;

    [Header("Biome Border Noise")]
    [SerializeField] private bool useBiomeBorderNoise = true;
    [SerializeField] private float biomeNoiseScale = 0.003f;
    [SerializeField] private float biomeBorderNoiseStrength = 40f;

    [Header("River Generation")]
    [SerializeField] private bool generateRivers = true;
    [SerializeField] private float riverNoiseScale = 0.0015f; // Very small for long, winding rivers
    [SerializeField] private float riverWidth = 0.05f;        // Width of the trench in noise-space
    [SerializeField] private float riverDepth = 4.0f;         // How deep the trench cuts
    [SerializeField] private float globalWaterLevel = 0.5f;   // The fixed Y-height of your water prefabs

    [Header("Island Shape")]
    [SerializeField] private float islandRadius = 1000f;
    [SerializeField] private float mountainBorderStartRadius = 850f;
    [SerializeField] private float spawnSafeRadius = 120f;

    [SerializeField] private BiomeData spawnBiome;
    [SerializeField] private BiomeData mountainBorderBiome;
    [SerializeField] private BiomeData oceanBiome;

    [Header("Voronoi Biome Regions")]
    [SerializeField] private bool useVoronoiRegions = true;
    [SerializeField] private int regionCount = 45;
    [SerializeField] private float minRegionDistanceFromSpawn = 140f;
    [SerializeField] private float regionEdgeNoiseStrength = 25f;
    [SerializeField] private float regionEdgeNoiseScale = 0.015f;
    [SerializeField] private int nearestRegionSearchCount = 4;

    private readonly List<BiomeRegion> biomeRegions = new();
    private bool biomeRegionsGenerated;


    public Transform SpawnPoint => spawnPoint;
    public int WorldSeed => worldSeed;
    public float CellSize => cellSize;
    public float GlobalWaterLevel => globalWaterLevel;

    // ----------------------------
    // BIOME QUERIES
    // ----------------------------
    #if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (spawnPoint == null)
        {
            return;
        }

        Gizmos.color = Color.white;
        Gizmos.DrawWireSphere(spawnPoint.position, spawnSafeRadius);

        Gizmos.color = Color.gray;
        Gizmos.DrawWireSphere(spawnPoint.position, mountainBorderStartRadius);

        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(spawnPoint.position, islandRadius);

        GenerateBiomeRegionsIfNeeded();

        foreach (BiomeRegion region in biomeRegions)
        {
            if (region == null)
            {
                continue;
            }

            Color color = region.biome != null ? region.biome.groundColor : Color.magenta;
            Gizmos.color = color;

            Vector3 pos = new Vector3(region.center.x, spawnPoint.position.y + 2f, region.center.y);
            Gizmos.DrawSphere(pos, 8f);
        }
    }
    #endif

    private void Awake()
    {
        GenerateBiomeRegionsIfNeeded();
    }

    private void GenerateBiomeRegionsIfNeeded()
    {
        if (biomeRegionsGenerated)
        {
            return;
        }

        biomeRegionsGenerated = true;
        biomeRegions.Clear();

        if (!useVoronoiRegions || spawnPoint == null)
        {
            return;
        }

        System.Random random = new System.Random(worldSeed);

        int safety = 0;
        int created = 0;

        while (created < regionCount && safety < regionCount * 50)
        {
            safety++;

            float angle = (float)(random.NextDouble() * Mathf.PI * 2f);

            // sqrt gives a more even distribution across the island area.
            float t = Mathf.Sqrt((float)random.NextDouble());
            float radius = Mathf.Lerp(
                minRegionDistanceFromSpawn,
                mountainBorderStartRadius - cellSize,
                t
            );

            Vector2 center = new Vector2(
                spawnPoint.position.x + Mathf.Cos(angle) * radius,
                spawnPoint.position.z + Mathf.Sin(angle) * radius
            );

            float distance = Vector2.Distance(
                new Vector2(spawnPoint.position.x, spawnPoint.position.z),
                center
            );

            BiomeData biome = PickBiomeForRegion(center, distance, random);

            if (biome == null)
            {
                continue;
            }

            int regionSeed = StableHash(worldSeed, created, Mathf.RoundToInt(radius), "biome_region");

            biomeRegions.Add(new BiomeRegion(center, biome, regionSeed));
            created++;
        }

        Debug.Log($"Generated {biomeRegions.Count} biome regions.");
    }

    private BiomeData PickBiomeForRegion(Vector2 regionCenter, float distanceFromSpawn, System.Random random)
    {
        BiomeZone zone = GetBiomeZoneForDistance(distanceFromSpawn);

        if (zone == null || zone.possibleBiomes == null || zone.possibleBiomes.Length == 0)
        {
            return spawnBiome;
        }

        float totalWeight = 0f;

        foreach (WeightedBiome weightedBiome in zone.possibleBiomes)
        {
            if (weightedBiome == null || weightedBiome.biome == null)
            {
                continue;
            }

            totalWeight += Mathf.Max(0f, weightedBiome.weight);
        }

        if (totalWeight <= 0f)
        {
            return spawnBiome;
        }

        float roll = (float)random.NextDouble() * totalWeight;
        float cumulative = 0f;

        foreach (WeightedBiome weightedBiome in zone.possibleBiomes)
        {
            if (weightedBiome == null || weightedBiome.biome == null)
            {
                continue;
            }

            cumulative += Mathf.Max(0f, weightedBiome.weight);

            if (roll <= cumulative)
            {
                return weightedBiome.biome;
            }
        }

        return spawnBiome;
    }

    private BiomeZone GetBiomeZoneForDistance(float distance)
    {
        if (biomeZones == null || biomeZones.Length == 0)
        {
            return null;
        }

        foreach (BiomeZone zone in biomeZones)
        {
            if (zone == null)
            {
                continue;
            }

            if (distance >= zone.minDistanceFromSpawn &&
                distance < zone.maxDistanceFromSpawn)
            {
                return zone;
            }
        }

        return null;
    }

    public BiomeData GetBiomeAt(Vector3 worldPosition)
    {
        if (spawnPoint == null)
        {
            Debug.LogWarning("WorldGenerationController has no spawn point assigned.");
            return null;
        }

        GenerateBiomeRegionsIfNeeded();

        float rawDistance = GetFlatDistanceFromSpawn(worldPosition);

        // Outside island.
        if (rawDistance >= islandRadius)
        {
            return oceanBiome;
        }

        // Mountain barrier ring.
        if (rawDistance >= mountainBorderStartRadius)
        {
            return mountainBorderBiome;
        }

        // Safe starter area.
        if (rawDistance <= spawnSafeRadius)
        {
            return spawnBiome;
        }

        if (useVoronoiRegions)
        {
            BiomeRegion region = GetNearestBiomeRegion(worldPosition);

            if (region != null && region.biome != null)
            {
                return region.biome;
            }
        }

        // Fallback if regions fail.
        BiomeZone zone = GetBiomeZoneForDistance(rawDistance);
        return PickBiomeFromZoneByNoise(zone, worldPosition);
    }

    private BiomeRegion GetNearestBiomeRegion(Vector3 worldPosition)
    {
        if (biomeRegions == null || biomeRegions.Count == 0)
        {
            return null;
        }

        Vector2 point = new Vector2(worldPosition.x, worldPosition.z);

        BiomeRegion bestRegion = null;
        float bestDistance = float.MaxValue;

        foreach (BiomeRegion region in biomeRegions)
        {
            if (region == null)
            {
                continue;
            }

            float distance = Vector2.SqrMagnitude(point - region.center);

            // Optional noisy edge distortion.
            distance += GetRegionEdgeNoise(worldPosition, region) * regionEdgeNoiseStrength;

            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestRegion = region;
            }
        }

        return bestRegion;
    }

    private float GetRegionEdgeNoise(Vector3 worldPosition, BiomeRegion region)
    {
        float x = (worldPosition.x + region.regionSeed) * regionEdgeNoiseScale;
        float z = (worldPosition.z + region.regionSeed) * regionEdgeNoiseScale;

        float noise = Mathf.PerlinNoise(x, z);
        return noise * 2f - 1f;
    }

    private BiomeData PickBiomeFromZoneByNoise(BiomeZone zone, Vector3 worldPosition)
    {
        if (zone == null || zone.possibleBiomes == null || zone.possibleBiomes.Length == 0)
        {
            return spawnBiome;
        }

        float totalWeight = 0f;

        foreach (WeightedBiome weightedBiome in zone.possibleBiomes)
        {
            if (weightedBiome == null || weightedBiome.biome == null)
            {
                continue;
            }

            totalWeight += Mathf.Max(0f, weightedBiome.weight);
        }

        if (totalWeight <= 0f)
        {
            return spawnBiome;
        }

        float noise = Mathf.PerlinNoise(
            (worldPosition.x + worldSeed * 19.17f) * biomeNoiseScale,
            (worldPosition.z + worldSeed * 41.31f) * biomeNoiseScale
        );

        float target = noise * totalWeight;
        float cumulative = 0f;

        foreach (WeightedBiome weightedBiome in zone.possibleBiomes)
        {
            if (weightedBiome == null || weightedBiome.biome == null)
            {
                continue;
            }

            cumulative += Mathf.Max(0f, weightedBiome.weight);

            if (target <= cumulative)
            {
                return weightedBiome.biome;
            }
        }

        return spawnBiome;
    }

    // Expose your beach width (matching the 0.12f from your material check)
    public float BeachWidth => 0.12f; 

    public bool IsInWater(Vector3 worldPosition)
    {
        if (!generateRivers) return false;
        
        // Trust the physical elevation. 
        // Adding a tiny 0.05f epsilon ensures objects right on the shoreline don't get confused.
        return worldPosition.y <= globalWaterLevel + 0.05f;
    }

    public bool IsOnBeach(Vector3 worldPosition)
    {
        if (!generateRivers) return false;
        
        // If it's physically underwater, it cannot be a beach.
        if (IsInWater(worldPosition)) return false;

        // If it's above water, we use our mathematical distance to see if it's close enough to the river to be sand.
        float distanceToRiver = GetDistanceToRiverCenter(worldPosition);
        return distanceToRiver <= BeachWidth;
    }

    public Color GetTerrainColorAt(Vector3 worldPosition)
    {
        BiomeData biome = GetBiomeAt(worldPosition);

        if (biome == null)
        {
            return Color.magenta;
        }

        // --- NEW: NOISY SHORELINE CHECK ---
        if (generateRivers)
        {
            float distanceToRiver = GetDistanceToRiverCenter(worldPosition);
            
            // 1. Generate high-frequency noise for an organic, jagged shoreline
            // We multiply by a larger number so the noise changes rapidly across small distances
            float shoreNoiseX = (worldPosition.x + worldSeed) * 0.4f; 
            float shoreNoiseZ = (worldPosition.z + worldSeed) * 0.4f;
            float shoreNoise = (Mathf.PerlinNoise(shoreNoiseX, shoreNoiseZ) * 2f) - 1f;

            // 2. Apply the noise to the beach width. 
            // noiseStrength controls how deep the "bites" of sand go into the grass
            float noiseStrength = 0.05f; 
            float warpedBeachWidth = BeachWidth + (shoreNoise * noiseStrength);
            
            // 3. Hard cutoff. If we are inside the noisy width, we are PURE sand. 
            if (distanceToRiver <= warpedBeachWidth)
            {
                return new Color(0.85f, 0.81f, 0.70f); // Crisp Synty Sand Color
            }
        }
        // ------------------------------

        // If we are outside the noisy beach, we are PURE grass.
        return biome.groundColor;
    }

    public Material GetTerrainMaterialAt(Vector3 worldPosition)
    {
        BiomeData biome = GetBiomeAt(worldPosition);

        if (biome == null)
        {
            return null;
        }
        
        if (generateRivers)
    {
        float distanceToRiver = GetDistanceToRiverCenter(worldPosition);
        
        // Multiplying by 1.2f makes the sand spill slightly over the top edge of the trench
        float sandyBankWidth = riverWidth * 0.8f; 
        
        if (distanceToRiver < sandyBankWidth)
        {
            // If we are close to the river, force the riverbed material
            return biome.riverBankMaterial != null ? biome.riverBankMaterial : biome.groundMaterial;
        }
    }

        return biome.groundMaterial;
    }

    // ----------------------------
    // TERRAIN QUERIES
    // ----------------------------

    public float GetTerrainHeightAt(Vector3 worldPosition)
    {
        if (useBlendedTerrainHeightQueries)
        {
            return GetTerrainHeightBlendedAt(worldPosition, terrainHeightQueryBlendRadius);
        }

        return GetTerrainHeightRawAt(worldPosition);
    }

    public float GetDistanceToRiverCenter(Vector3 worldPosition)
    {
        if (!generateRivers) return float.MaxValue;

        // 1. DOMAIN WARPING
        float warpScale = 0.01f;
        float warpStrength = 25f; 
        
        float warpX = (Mathf.PerlinNoise(worldPosition.x * warpScale, worldPosition.z * warpScale) * 2f) - 1f;
        float warpZ = (Mathf.PerlinNoise(worldPosition.x * warpScale + 500f, worldPosition.z * warpScale + 500f) * 2f) - 1f;

        float warpedX = worldPosition.x + (warpX * warpStrength);
        float warpedZ = worldPosition.z + (warpZ * warpStrength);

        // 2. INTERSECTING NETWORKS
        float rX1 = (warpedX + worldSeed * 1.73f) * riverNoiseScale;
        float rZ1 = (warpedZ + worldSeed * 0.45f) * riverNoiseScale;
        float river1 = Mathf.Abs(Mathf.PerlinNoise(rX1, rZ1) - 0.5f) * 2f;

        float rX2 = (warpedX - worldSeed * 2.11f) * riverNoiseScale;
        float rZ2 = (warpedZ + worldSeed * 1.88f) * riverNoiseScale;
        float river2 = Mathf.Abs(Mathf.PerlinNoise(rX2, rZ2) - 0.5f) * 2f;

        return Mathf.Min(river1, river2);
    }

    public float GetTerrainHeightRawAt(Vector3 worldPosition)
    {
        BiomeData biome = GetBiomeAt(worldPosition);

        if (biome == null)
        {
            return 0f;
        }

        float mainX = (worldPosition.x + worldSeed) * biome.heightNoiseScale;
        float mainZ = (worldPosition.z + worldSeed) * biome.heightNoiseScale;

        float mainNoise = Mathf.PerlinNoise(mainX, mainZ);
        float centeredMainNoise = mainNoise * 2f - 1f;

        float detailX = (worldPosition.x + worldSeed) * biome.detailNoiseScale;
        float detailZ = (worldPosition.z + worldSeed) * biome.detailNoiseScale;

        float detailNoise = Mathf.PerlinNoise(detailX, detailZ);
        float centeredDetailNoise = detailNoise * 2f - 1f;

        float height =
            biome.baseHeight +
            centeredMainNoise * biome.heightMultiplier +
            centeredDetailNoise * biome.detailNoiseStrength;

        // --- RIVER TRENCH CARVING ---
        if (generateRivers)
        {
            float distanceToRiverCenter = GetDistanceToRiverCenter(worldPosition);

            // 3. CARVING THE TRENCH
            if (distanceToRiverCenter < riverWidth)
            {
                float normalizedDist = distanceToRiverCenter / riverWidth;
                
                // --- U-SHAPE CHANNEL FIX ---
                // Force the inner 40% of the river to be a perfectly flat, deep bed
                float flatBottomZone = 0.4f;
                float bankShape = 0f;

                if (normalizedDist > flatBottomZone)
                {
                    // The remaining 60% (outer edges) forms the steep riverbank
                    float slopeDist = (normalizedDist - flatBottomZone) / (1f - flatBottomZone);
                    bankShape = Mathf.SmoothStep(0f, 1f, slopeDist);
                    
                    // Square it for those sheer, stylized Synty cliffs
                    bankShape *= bankShape; 
                }

                // Absolute depth below the water line
                float riverBedBottom = globalWaterLevel - 1.5f; 

                // Lerp the terrain down into the riverbed
                height = Mathf.Lerp(riverBedBottom, height, bankShape);
            }
        }
        // -----------------------------
        height = ApplySpawnFlattening(worldPosition, height, biome);

        return height;
    }

    private float ApplySpawnFlattening(Vector3 worldPosition, float height, BiomeData biome)
    {
        if (spawnPoint == null)
        {
            return height;
        }

        if (biome == null || !biome.flattenNearSpawn)
        {
            return height;
        }

        Vector3 flatSpawnPosition = new Vector3(
            spawnPoint.position.x,
            0f,
            spawnPoint.position.z
        );

        Vector3 flatWorldPosition = new Vector3(
            worldPosition.x,
            0f,
            worldPosition.z
        );

        float distanceFromSpawn = Vector3.Distance(flatSpawnPosition, flatWorldPosition);

        float innerRadius = Mathf.Max(0f, biome.flattenNearSpawnRadius);
        float blendRadius = Mathf.Max(0.01f, biome.flattenNearSpawnBlendRadius);
        float outerRadius = innerRadius + blendRadius;

        float flatHeight = spawnPoint.position.y;

        if (distanceFromSpawn <= innerRadius)
        {
            return flatHeight;
        }

        if (distanceFromSpawn >= outerRadius)
        {
            return height;
        }

        float t = Mathf.InverseLerp(innerRadius, outerRadius, distanceFromSpawn);
        t = Mathf.SmoothStep(0f, 1f, t);

        return Mathf.Lerp(flatHeight, height, t);
    }

    public float GetTerrainHeightBlendedAt(Vector3 worldPosition, float blendRadius)
    {
        if (blendRadius <= 0f)
        {
            return GetTerrainHeightRawAt(worldPosition);
        }

        float centerHeight = GetTerrainHeightRawAt(worldPosition);

        Vector3 right = worldPosition + Vector3.right * blendRadius;
        Vector3 left = worldPosition + Vector3.left * blendRadius;
        Vector3 forward = worldPosition + Vector3.forward * blendRadius;
        Vector3 back = worldPosition + Vector3.back * blendRadius;

        float heightSum =
            centerHeight * 2f +
            GetTerrainHeightRawAt(right) +
            GetTerrainHeightRawAt(left) +
            GetTerrainHeightRawAt(forward) +
            GetTerrainHeightRawAt(back);

        return heightSum / 6f;
    }

    public Color GetTerrainColorBlendedAt(Vector3 worldPosition, float blendRadius)
    {
        if (blendRadius <= 0f)
        {
            return GetTerrainColorAt(worldPosition);
        }

        // --- NEW: SHIELD THE RIVERS FROM THE BLUR ---
        if (generateRivers)
        {
            // If we are anywhere near a riverbank, bypass the blur completely.
            // We use BeachWidth + 0.15f as a safe buffer zone to keep the noise crisp.
            if (GetDistanceToRiverCenter(worldPosition) < BeachWidth + 0.15f)
            {
                return GetTerrainColorAt(worldPosition);
            }
        }
        // --------------------------------------------

        Color centerColor = GetTerrainColorAt(worldPosition);

        Vector3 right = worldPosition + Vector3.right * blendRadius;
        Vector3 left = worldPosition + Vector3.left * blendRadius;
        Vector3 forward = worldPosition + Vector3.forward * blendRadius;
        Vector3 back = worldPosition + Vector3.back * blendRadius;

        Color colorSum =
            centerColor * 2f +
            GetTerrainColorAt(right) +
            GetTerrainColorAt(left) +
            GetTerrainColorAt(forward) +
            GetTerrainColorAt(back);

        return colorSum / 6f;
    }

    public Vector3 GetPositionOnTerrain(Vector3 worldPosition)
    {
        return new Vector3(
            worldPosition.x,
            GetTerrainHeightAt(worldPosition),
            worldPosition.z
        );
    }

    // ----------------------------
    // CELL QUERIES
    // ----------------------------

    public Vector2Int GetCellCoord(Vector3 worldPosition)
    {
        if (spawnPoint == null)
        {
            Debug.LogWarning("WorldGenerationController has no spawn point assigned.");
            return Vector2Int.zero;
        }

        Vector3 offset = worldPosition - spawnPoint.position;

        int cellX = Mathf.FloorToInt(offset.x / cellSize);
        int cellZ = Mathf.FloorToInt(offset.z / cellSize);

        return new Vector2Int(cellX, cellZ);
    }

    public Vector3 GetCellOriginWorldPosition(Vector2Int cellCoord)
    {
        if (spawnPoint == null)
        {
            Debug.LogWarning("WorldGenerationController has no spawn point assigned.");
            return Vector3.zero;
        }

        return new Vector3(
            spawnPoint.position.x + cellCoord.x * cellSize,
            0f,
            spawnPoint.position.z + cellCoord.y * cellSize
        );
    }

    public Vector3 GetCellCenterWorldPosition(Vector2Int cellCoord)
    {
        Vector3 cellOrigin = GetCellOriginWorldPosition(cellCoord);

        return cellOrigin + new Vector3(
            cellSize * 0.5f,
            0f,
            cellSize * 0.5f
        );
    }

    public Bounds GetCellBounds(Vector2Int cellCoord)
    {
        Vector3 center = GetCellCenterWorldPosition(cellCoord);

        return new Bounds(
            center,
            new Vector3(cellSize, 0f, cellSize)
        );
    }

    public BiomeData GetBiomeForCell(Vector2Int cellCoord)
    {
        Vector3 cellCenter = GetCellCenterWorldPosition(cellCoord);
        return GetBiomeAt(cellCenter);
    }

    // ----------------------------
    // RESOURCE / INSTANCE HELPERS
    // ----------------------------

    public string GenerateResourceInstanceId(
        Vector2Int cellCoord,
        string resourceSpawnId,
        int index
    )
    {
        return $"resource_{worldSeed}_{cellCoord.x}_{cellCoord.y}_{resourceSpawnId}_{index}";
    }

    public string GenerateCellInstanceId(
        Vector2Int cellCoord,
        string prefix,
        string entryId,
        int index
    )
    {
        return $"{prefix}_{worldSeed}_{cellCoord.x}_{cellCoord.y}_{entryId}_{index}";
    }

    public System.Random CreateCellEntryRandom(Vector2Int cellCoord, string entryId)
    {
        int hash = StableHash(
            worldSeed,
            cellCoord.x,
            cellCoord.y,
            entryId
        );

        return new System.Random(hash);
    }

    public int StableHash(int seed, int x, int z, string id)
    {
        unchecked
        {
            int hash = 17;

            hash = hash * 31 + seed;
            hash = hash * 31 + x;
            hash = hash * 31 + z;

            if (!string.IsNullOrWhiteSpace(id))
            {
                for (int i = 0; i < id.Length; i++)
                {
                    hash = hash * 31 + id[i];
                }
            }

            return hash;
        }
    }

    // ----------------------------
    // PRIVATE HELPERS
    // ----------------------------

    private float GetFlatDistanceFromSpawn(Vector3 worldPosition)
    {
        Vector3 flatSpawnPosition = new Vector3(
            spawnPoint.position.x,
            0f,
            spawnPoint.position.z
        );

        Vector3 flatWorldPosition = new Vector3(
            worldPosition.x,
            0f,
            worldPosition.z
        );

        return Vector3.Distance(flatSpawnPosition, flatWorldPosition);
    }

    private float GetBiomeDistanceNoise(Vector3 worldPosition)
    {
        float x = (worldPosition.x + worldSeed) * biomeNoiseScale;
        float z = (worldPosition.z + worldSeed) * biomeNoiseScale;

        float noise = Mathf.PerlinNoise(x, z);
        float centeredNoise = noise * 2f - 1f;

        return centeredNoise * biomeBorderNoiseStrength;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (cellSize <= 0f)
        {
            cellSize = 1f;
        }

        if (biomeNoiseScale < 0f)
        {
            biomeNoiseScale = 0f;
        }

        if (biomeBorderNoiseStrength < 0f)
        {
            biomeBorderNoiseStrength = 0f;
        }
    }
#endif
}
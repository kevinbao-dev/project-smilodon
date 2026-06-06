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

    [Header("Global Terrain Generation")]
    [Tooltip("Base world height before hills, biome offsets, rivers, and spawn flattening.")]
    [SerializeField] private float globalBaseHeight = 5f;

    [Tooltip("Overall height of the large rolling terrain.")]
    [SerializeField] private float globalHeightMultiplier = 5f;

    [Tooltip("Lower values create larger, wider hills.")]
    [SerializeField] private float globalHeightNoiseScale = 0.0025f;

    [Tooltip("Overall roughness multiplier for main hills and detail noise.")]
    [SerializeField, Range(0f, 2f)] private float globalRoughness = 0.4f;

    [Tooltip("Small detail bump strength layered on top of large hills.")]
    [SerializeField] private float globalDetailNoiseStrength = 0.02f;

    [Tooltip("Scale of small terrain detail. Higher = smaller details.")]
    [SerializeField] private float globalDetailNoiseScale = 0.04f;

    [Header("Terrain Query Settings")]
    [Tooltip("Gameplay queries can use this. Terrain mesh generation should usually use raw height queries for performance.")]
    [SerializeField] private bool useBlendedTerrainHeightQueries = true;

    [SerializeField] private float terrainHeightQueryBlendRadius = 8f;

    [Header("Biome Zones")]
    [SerializeField] private BiomeZone[] biomeZones;

    [Header("Biome Border Noise")]
    [SerializeField] private bool useBiomeBorderNoise = true;
    [SerializeField] private float biomeNoiseScale = 0.003f;
    [SerializeField] private float biomeBorderNoiseStrength = 40f;

    [Header("River Generation")]
    [SerializeField] private bool generateRivers = true;

    [Tooltip("Very small values create long, winding river paths.")]
    [SerializeField] private float riverNoiseScale = 0.0015f;

    [Tooltip("Global river width in noise-space. Per-biome multipliers are applied on top.")]
    [SerializeField] private float riverWidth = 0.05f;

    [Tooltip("Global maximum river carving depth. Per-biome multipliers are applied on top.")]
    [SerializeField] private float riverDepth = 4.0f;

    [Tooltip("The fixed Y-height of your water prefab / global water plane.")]
    [SerializeField] private float globalWaterLevel = 0f;

    [Header("River Shape")]
    [SerializeField] private float riverWarpScale = 0.01f;
    [SerializeField] private float riverWarpStrength = 25f;

    [Tooltip("Inner percentage of the river that becomes a flatter riverbed.")]
    [SerializeField, Range(0f, 0.95f)] private float riverFlatBottomZone = 0.4f;

    [Tooltip("How far below water level the riverbed sits at full river presence.")]
    [SerializeField] private float riverBedDepthBelowWater = 1.5f;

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

    public bool GenerateRivers => generateRivers;
    public float RiverWidth => riverWidth;

    // Kept as a gameplay/query helper.
    // The splat map owns visual beach/shoreline appearance.
    public float BeachWidth => riverWidth * 0.8f;

    private void Awake()
    {
        GenerateBiomeRegionsIfNeeded();
    }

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

            Vector3 pos = new Vector3(
                region.center.x,
                spawnPoint.position.y + 2f,
                region.center.y
            );

            Gizmos.DrawSphere(pos, 8f);
        }
    }
#endif

    // ----------------------------
    // BIOME REGION GENERATION
    // ----------------------------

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

            int regionSeed = StableHash(
                worldSeed,
                created,
                Mathf.RoundToInt(radius),
                "biome_region"
            );

            biomeRegions.Add(new BiomeRegion(center, biome, regionSeed));
            created++;
        }

        Debug.Log($"Generated {biomeRegions.Count} biome regions.");
    }

    private BiomeData PickBiomeForRegion(
        Vector2 regionCenter,
        float distanceFromSpawn,
        System.Random random
    )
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

    // ----------------------------
    // BIOME QUERIES
    // ----------------------------

    public BiomeData GetBiomeAt(Vector3 worldPosition)
    {
        if (spawnPoint == null)
        {
            Debug.LogWarning("WorldGenerationController has no spawn point assigned.");
            return null;
        }

        GenerateBiomeRegionsIfNeeded();

        float rawDistance = GetFlatDistanceFromSpawn(worldPosition);

        if (rawDistance >= islandRadius)
        {
            return oceanBiome;
        }

        if (rawDistance >= mountainBorderStartRadius)
        {
            return mountainBorderBiome;
        }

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

        int checkedCount = 0;
        int maxChecks = nearestRegionSearchCount <= 0
            ? biomeRegions.Count
            : biomeRegions.Count;

        foreach (BiomeRegion region in biomeRegions)
        {
            if (region == null)
            {
                continue;
            }

            float distance = Vector2.SqrMagnitude(point - region.center);

            distance += GetRegionEdgeNoise(worldPosition, region) * regionEdgeNoiseStrength;

            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestRegion = region;
            }

            checkedCount++;

            if (checkedCount >= maxChecks)
            {
                // Currently intentionally not early-outing because the list is unsorted.
                // nearestRegionSearchCount is left serialized for future optimization.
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

        float distanceNoise = useBiomeBorderNoise
            ? GetBiomeDistanceNoise(worldPosition)
            : 0f;

        Vector3 noisyPosition = worldPosition + new Vector3(distanceNoise, 0f, distanceNoise);

        float noise = Mathf.PerlinNoise(
            (noisyPosition.x + worldSeed * 19.17f) * biomeNoiseScale,
            (noisyPosition.z + worldSeed * 41.31f) * biomeNoiseScale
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

    // ----------------------------
    // WATER / RIVER QUERIES
    // ----------------------------

    public bool IsInWater(Vector3 worldPosition)
    {
        if (!generateRivers)
        {
            return false;
        }

        BiomeData biome = GetBiomeAt(worldPosition);
        float riverPresence = GetRiverPresenceBlendedAt(worldPosition, biome);

        if (riverPresence <= 0f)
        {
            return false;
        }

        return worldPosition.y <= globalWaterLevel + 0.05f;
    }

    public bool IsOnBeach(Vector3 worldPosition)
    {
        if (!generateRivers)
        {
            return false;
        }

        if (IsInWater(worldPosition))
        {
            return false;
        }

        return GetRiverInfluence01(worldPosition) > 0f;
    }

    public float GetDistanceToRiverCenter(Vector3 worldPosition)
    {
        if (!generateRivers)
        {
            return float.MaxValue;
        }

        float warpX =
            Mathf.PerlinNoise(
                worldPosition.x * riverWarpScale,
                worldPosition.z * riverWarpScale
            ) * 2f - 1f;

        float warpZ =
            Mathf.PerlinNoise(
                worldPosition.x * riverWarpScale + 500f,
                worldPosition.z * riverWarpScale + 500f
            ) * 2f - 1f;

        float warpedX = worldPosition.x + warpX * riverWarpStrength;
        float warpedZ = worldPosition.z + warpZ * riverWarpStrength;

        float rX1 = (warpedX + worldSeed * 1.73f) * riverNoiseScale;
        float rZ1 = (warpedZ + worldSeed * 0.45f) * riverNoiseScale;
        float river1 = Mathf.Abs(Mathf.PerlinNoise(rX1, rZ1) - 0.5f) * 2f;

        float rX2 = (warpedX - worldSeed * 2.11f) * riverNoiseScale;
        float rZ2 = (warpedZ + worldSeed * 1.88f) * riverNoiseScale;
        float river2 = Mathf.Abs(Mathf.PerlinNoise(rX2, rZ2) - 0.5f) * 2f;

        return Mathf.Min(river1, river2);
    }

    public float GetRiverInfluence01(Vector3 worldPosition)
    {
        if (!generateRivers || riverWidth <= 0f)
        {
            return 0f;
        }

        BiomeData biome = GetBiomeAt(worldPosition);
        float riverPresence = GetRiverPresenceBlendedAt(worldPosition, biome);

        if (riverPresence <= 0f)
        {
            return 0f;
        }

        float effectiveRiverWidth = GetEffectiveRiverWidth(biome);

        if (effectiveRiverWidth <= 0f)
        {
            return 0f;
        }

        float distanceToRiverCenter = GetDistanceToRiverCenter(worldPosition);

        if (distanceToRiverCenter >= effectiveRiverWidth)
        {
            return 0f;
        }

        float normalizedDistance = distanceToRiverCenter / effectiveRiverWidth;
        float baseInfluence = 1f - Mathf.Clamp01(normalizedDistance);

        return baseInfluence * riverPresence;
    }

    private float GetRiverPresenceRaw(BiomeData biome)
    {
        if (biome == null)
        {
            return 1f;
        }

        return Mathf.Clamp01(biome.riverPresence);
    }

    private float GetBiomeRiverPresenceAt(Vector3 worldPosition)
    {
        BiomeData biome = GetBiomeAt(worldPosition);
        return GetRiverPresenceRaw(biome);
    }

    private float GetRiverPresenceBlendedAt(Vector3 worldPosition, BiomeData centerBiome)
    {
        float centerPresence = GetRiverPresenceRaw(centerBiome);

        if (!useBlendedTerrainHeightQueries || terrainHeightQueryBlendRadius <= 0f)
        {
            return centerPresence;
        }

        float blendRadius = terrainHeightQueryBlendRadius;

        Vector3 right = worldPosition + Vector3.right * blendRadius;
        Vector3 left = worldPosition + Vector3.left * blendRadius;
        Vector3 forward = worldPosition + Vector3.forward * blendRadius;
        Vector3 back = worldPosition + Vector3.back * blendRadius;

        float presenceSum =
            centerPresence * 2f +
            GetBiomeRiverPresenceAt(right) +
            GetBiomeRiverPresenceAt(left) +
            GetBiomeRiverPresenceAt(forward) +
            GetBiomeRiverPresenceAt(back);

        return Mathf.Clamp01(presenceSum / 6f);
    }

    private float GetEffectiveRiverWidth(BiomeData biome)
    {
        float widthMultiplier = biome != null
            ? Mathf.Max(0f, biome.riverWidthMultiplier)
            : 1f;

        return riverWidth * widthMultiplier;
    }

    private float GetEffectiveRiverDepth(BiomeData biome, float riverPresence)
    {
        float depthMultiplier = biome != null
            ? Mathf.Max(0f, biome.riverDepthMultiplier)
            : 1f;

        return riverDepth * depthMultiplier * riverPresence;
    }

    private float GetEffectiveRiverBedDepthBelowWater(BiomeData biome, float riverPresence)
    {
        float depthMultiplier = biome != null
            ? Mathf.Max(0f, biome.riverDepthMultiplier)
            : 1f;

        return Mathf.Abs(riverBedDepthBelowWater) * depthMultiplier * riverPresence;
    }

    // ----------------------------
    // TERRAIN HEIGHT QUERIES
    // ----------------------------

    public float GetTerrainHeightAt(Vector3 worldPosition)
    {
        if (useBlendedTerrainHeightQueries)
        {
            return GetTerrainHeightBlendedAt(worldPosition, terrainHeightQueryBlendRadius);
        }

        return GetTerrainHeightRawAt(worldPosition);
    }

    public float GetTerrainHeightRawAt(Vector3 worldPosition)
    {
        BiomeData biome = GetBiomeAt(worldPosition);
        return GetTerrainHeightRawAt(worldPosition, biome);
    }

    public float GetTerrainHeightRawAt(Vector3 worldPosition, BiomeData biome)
    {
        float height = CalculateGlobalTerrainHeight(worldPosition);

        height = ApplyBiomeTerrainModifiers(height, biome);
        height = ApplyRiverCarving(worldPosition, height, biome);
        height = ApplySpawnFlattening(worldPosition, height, biome);

        return height;
    }

    private float CalculateGlobalTerrainHeight(Vector3 worldPosition)
    {
        float mainX = (worldPosition.x + worldSeed) * globalHeightNoiseScale;
        float mainZ = (worldPosition.z + worldSeed) * globalHeightNoiseScale;

        float mainNoise = Mathf.PerlinNoise(mainX, mainZ);
        float centeredMainNoise = mainNoise * 2f - 1f;

        float detailX = (worldPosition.x + worldSeed * 3.17f) * globalDetailNoiseScale;
        float detailZ = (worldPosition.z + worldSeed * 7.91f) * globalDetailNoiseScale;

        float detailNoise = Mathf.PerlinNoise(detailX, detailZ);
        float centeredDetailNoise = detailNoise * 2f - 1f;

        float mainHeight = centeredMainNoise * globalHeightMultiplier * globalRoughness;
        float detailHeight = centeredDetailNoise * globalDetailNoiseStrength * globalRoughness;

        return globalBaseHeight + mainHeight + detailHeight;
    }

    private float ApplyBiomeTerrainModifiers(float height, BiomeData biome)
    {
        if (biome == null)
        {
            return height;
        }

        float heightDelta = height - globalBaseHeight;

        float heightMultiplier = Mathf.Max(0f, biome.terrainHeightMultiplier);
        float roughnessMultiplier = Mathf.Max(0f, biome.terrainRoughnessMultiplier);

        heightDelta *= heightMultiplier;
        heightDelta *= roughnessMultiplier;

        return globalBaseHeight + heightDelta + biome.terrainHeightOffset;
    }

    private float ApplyRiverCarving(Vector3 worldPosition, float height, BiomeData biome)
    {
        if (!generateRivers || riverWidth <= 0f)
        {
            return height;
        }

        float riverPresence = GetRiverPresenceRaw(biome);

        if (riverPresence <= 0f)
        {
            return height;
        }

        float effectiveRiverWidth = GetEffectiveRiverWidth(biome);
        float effectiveRiverDepth = GetEffectiveRiverDepth(biome, riverPresence);

        if (effectiveRiverWidth <= 0f || effectiveRiverDepth <= 0f)
        {
            return height;
        }

        float distanceToRiverCenter = GetDistanceToRiverCenter(worldPosition);

        float largeBankNoise = Mathf.PerlinNoise(
            worldPosition.x * 0.018f + worldSeed * 0.11f,
            worldPosition.z * 0.018f + worldSeed * 0.17f
        );

        float smallBankNoise = Mathf.PerlinNoise(
            worldPosition.x * 0.065f + worldSeed * 0.31f,
            worldPosition.z * 0.065f + worldSeed * 0.43f
        );

        float widthVariation =
            Mathf.Lerp(0.65f, 1.35f, largeBankNoise) *
            Mathf.Lerp(0.9f, 1.1f, smallBankNoise);

        float variedRiverWidth = effectiveRiverWidth * widthVariation;

        if (distanceToRiverCenter >= variedRiverWidth)
        {
            return height;
        }

        float normalizedDistance = distanceToRiverCenter / variedRiverWidth;
        float flatBottom = Mathf.Clamp01(riverFlatBottomZone);

        float bankShape = 0f;

        if (normalizedDistance > flatBottom)
        {
            float slopeDistance = (normalizedDistance - flatBottom) / (1f - flatBottom);
            bankShape = Mathf.SmoothStep(0f, 1f, slopeDistance);
            bankShape *= bankShape;
        }

        float effectiveBedDepthBelowWater =
            GetEffectiveRiverBedDepthBelowWater(biome, riverPresence);

        float riverBedBottom = globalWaterLevel - effectiveBedDepthBelowWater;

        float carvedHeight = Mathf.Lerp(
            riverBedBottom,
            height,
            bankShape
        );

        float depthLimitedHeight = Mathf.Max(
            carvedHeight,
            height - Mathf.Abs(effectiveRiverDepth)
        );

        return Mathf.Min(height, depthLimitedHeight);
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

    public Vector3 GetPositionOnTerrain(Vector3 worldPosition)
    {
        return new Vector3(
            worldPosition.x,
            GetTerrainHeightAt(worldPosition),
            worldPosition.z
        );
    }

    public Vector3 GetPositionOnTerrainRaw(Vector3 worldPosition)
    {
        return new Vector3(
            worldPosition.x,
            GetTerrainHeightRawAt(worldPosition),
            worldPosition.z
        );
    }

    // ----------------------------
    // VISUAL DEBUG QUERIES
    // ----------------------------

    public Color GetBiomeDebugColorAt(Vector3 worldPosition)
    {
        BiomeData biome = GetBiomeAt(worldPosition);

        if (biome == null)
        {
            return Color.magenta;
        }

        return biome.groundColor;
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

        if (globalHeightNoiseScale < 0f)
        {
            globalHeightNoiseScale = 0f;
        }

        if (globalDetailNoiseScale < 0f)
        {
            globalDetailNoiseScale = 0f;
        }

        if (globalHeightMultiplier < 0f)
        {
            globalHeightMultiplier = 0f;
        }

        if (globalDetailNoiseStrength < 0f)
        {
            globalDetailNoiseStrength = 0f;
        }

        if (terrainHeightQueryBlendRadius < 0f)
        {
            terrainHeightQueryBlendRadius = 0f;
        }

        if (biomeNoiseScale < 0f)
        {
            biomeNoiseScale = 0f;
        }

        if (biomeBorderNoiseStrength < 0f)
        {
            biomeBorderNoiseStrength = 0f;
        }

        if (riverNoiseScale < 0f)
        {
            riverNoiseScale = 0f;
        }

        if (riverWidth < 0f)
        {
            riverWidth = 0f;
        }

        if (riverDepth < 0f)
        {
            riverDepth = 0f;
        }

        if (riverWarpScale < 0f)
        {
            riverWarpScale = 0f;
        }

        if (riverWarpStrength < 0f)
        {
            riverWarpStrength = 0f;
        }

        if (riverBedDepthBelowWater < 0f)
        {
            riverBedDepthBelowWater = 0f;
        }

        if (islandRadius < 1f)
        {
            islandRadius = 1f;
        }

        if (mountainBorderStartRadius < 0f)
        {
            mountainBorderStartRadius = 0f;
        }

        if (spawnSafeRadius < 0f)
        {
            spawnSafeRadius = 0f;
        }

        if (regionCount < 0)
        {
            regionCount = 0;
        }

        if (minRegionDistanceFromSpawn < 0f)
        {
            minRegionDistanceFromSpawn = 0f;
        }

        if (regionEdgeNoiseStrength < 0f)
        {
            regionEdgeNoiseStrength = 0f;
        }

        if (regionEdgeNoiseScale < 0f)
        {
            regionEdgeNoiseScale = 0f;
        }

        if (nearestRegionSearchCount < 0)
        {
            nearestRegionSearchCount = 0;
        }
    }
#endif
}
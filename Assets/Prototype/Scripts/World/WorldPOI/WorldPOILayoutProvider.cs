using UnityEngine;
using System.Collections.Generic;

public class WorldPOILayoutProvider : MonoBehaviour
{
    [Header("Dependencies")]
    [SerializeField] private WorldGenerationController worldGen;
    
    // Internal Caches
    private Dictionary<Vector2Int, List<POIPlacement>> poiByCell = new Dictionary<Vector2Int, List<POIPlacement>>();
    
    // Future guarantees
    private Dictionary<int, POIPlacement> bossArenaByRegionHash = new Dictionary<int, POIPlacement>();
    private Dictionary<string, POIPlacement> merchantByBiomeId = new Dictionary<string, POIPlacement>();
    
    // NEW: Global caches for Major POIs
    private HashSet<int> processedRegions = new HashSet<int>();
    private List<POIPlacement> activeMajorPOIs = new List<POIPlacement>();

    private void Start()
    {
        // Generate our "One-Per-World" guarantees as soon as the layout provider boots up
        GenerateGlobalPOIs();
    }

    // -------------------------------------------------------------
    // PUBLIC API
    // -------------------------------------------------------------

    /// <summary>
    /// Gets all POIs assigned to a specific cell. Generates them deterministically if not cached.
    /// Used by the WorldPOIGenerationController for streaming prefabs.
    /// </summary>
    public IReadOnlyList<POIPlacement> GetPOIsForCell(Vector2Int cellCoord)
    {
        // THE FIX: If we already did the math for this cell, return it instantly.
        // This stops the game from doing 81,000 region calculations per frame.
        if (poiByCell.TryGetValue(cellCoord, out var cachedPOIs))
        {
            return cachedPOIs;
        }

        // 1. Discover the Voronoi Region & Ensure Boss Exists
        Vector3 cellCenter = worldGen.GetCellCenterWorldPosition(cellCoord);
        BiomeRegionInfo regionInfo = worldGen.GetBiomeRegionInfoAt(cellCenter);
        EnsureBossForRegion(regionInfo);

        // 2. Generate Minor POIs
        List<POIPlacement> cellPOIs = GenerateRandomPOIsForCell(cellCoord);

        // 3. Bake Major POIs directly into this cell's list!
        foreach (var majorPoi in activeMajorPOIs)
        {
            if (majorPoi.cellCoord == cellCoord)
            {
                cellPOIs.Add(majorPoi);
            }
        }

        // Cache it forever so we never run this heavy logic again for this cell
        poiByCell[cellCoord] = cellPOIs;
        return cellPOIs;
    }

    public List<POIPlacement> GetPOIsNearPosition(Vector3 worldPosition, float searchRadius)
    {
        List<POIPlacement> nearbyPOIs = new List<POIPlacement>();
        float searchSqr = searchRadius * searchRadius;

        Vector2Int centerCell = worldGen.GetCellCoord(worldPosition);
        int cellRadius = Mathf.CeilToInt(searchRadius / worldGen.CellSize);

        for (int x = -cellRadius; x <= cellRadius; x++)
        {
            for (int z = -cellRadius; z <= cellRadius; z++)
            {
                Vector2Int checkCell = new Vector2Int(centerCell.x + x, centerCell.y + z);
                
                // This is now lightning fast because of the dictionary cache check above
                var cellPOIs = GetPOIsForCell(checkCell);
                
                // Fast distance check without Vector2 struct allocation overhead
                for (int i = 0; i < cellPOIs.Count; i++)
                {
                    var poi = cellPOIs[i];
                    float dx = worldPosition.x - poi.position.x;
                    float dz = worldPosition.z - poi.position.z;
                    
                    if ((dx * dx + dz * dz) <= searchSqr)
                    {
                        nearbyPOIs.Add(poi);
                    }
                }
            }
        }

        // We completely removed the global activeMajorPOIs loop here
        // because we safely baked them into the cell caches above!
        
        return nearbyPOIs;
    }

    

    private void EnsureBossForRegion(BiomeRegionInfo region)
    {
        // Skip if we already checked this region
        if (processedRegions.Contains(region.regionHash)) return;
        processedRegions.Add(region.regionHash);

        if (region.biome == null || region.biome.guaranteedPOIEntries == null) return;

        // Find a boss guarantee for this biome
        POIGuaranteeEntry bossEntry = null;
        foreach (var entry in region.biome.guaranteedPOIEntries)
        {
            if (entry.scope == POIGuaranteeScope.PerVoronoiBiomeRegion)
            {
                bossEntry = entry;
                break;
            }
        }

        if (bossEntry == null || bossEntry.poiData == null) return;

        // Seed a random number generator specifically for this unique Region Hash
        System.Random prng = new System.Random(region.regionHash ^ worldGen.WorldSeed);

        // Try to place it near the center of the Voronoi region
        int maxAttempts = bossEntry.maxCandidateAttempts > 0 ? bossEntry.maxCandidateAttempts : 32;
        
        for (int i = 0; i < maxAttempts; i++)
        {
            // Pick a random angle and distance from the region's mathematical center
            float angle = (float)prng.NextDouble() * Mathf.PI * 2f;
            float distance = (float)prng.NextDouble() * 250f; // Bosses can spawn within 250 units of region center
            
            Vector3 candidatePos = new Vector3(
                region.regionCenter.x + Mathf.Cos(angle) * distance,
                0f,
                region.regionCenter.y + Mathf.Sin(angle) * distance
            );

            float baseHeight = worldGen.GetTerrainHeightRawAt(candidatePos);
            candidatePos.y = baseHeight;

            // Empty list for now, since we skipped inter-POI spacing for this test
            if (ValidateCandidate(bossEntry.poiData, candidatePos))
            {
                POIPlacement placement = new POIPlacement
                {
                    instanceId = $"poi_boss_{region.regionHash}_{bossEntry.guaranteeId}",
                    poiData = bossEntry.poiData,
                    biome = region.biome,
                    cellCoord = worldGen.GetCellCoord(candidatePos), // Link to actual physical cell
                    position = candidatePos,
                    rotation = bossEntry.poiData.randomYaw ? Quaternion.Euler(0, (float)prng.NextDouble() * 360f, 0) : Quaternion.identity,
                    baseTerrainHeight = baseHeight,
                    flattenRadius = bossEntry.poiData.flattenRadius,
                    flattenBlendRadius = bossEntry.poiData.flattenBlendRadius,
                    flattenHeightOffset = bossEntry.poiData.flattenHeightOffset,
                    flattenMode = bossEntry.poiData.flattenMode,
                    sourceScope = POIGuaranteeScope.PerVoronoiBiomeRegion,
                    regionHash = region.regionHash
                };

                activeMajorPOIs.Add(placement);
                break; // Found our boss spot, stop looking!
            }
        }
    }
    
    private void GenerateGlobalPOIs()
    {
        // 1. Scan the island to map out the available Voronoi regions
        // We take large steps to keep the startup calculation lightning fast
        float scanStep = worldGen.CellSize * 3f; 
        float islandRadius = worldGen.IslandRadius; // Change this to worldGen.IslandRadius if you have it exposed

        Dictionary<string, List<BiomeRegionInfo>> regionsByBiomeType = new Dictionary<string, List<BiomeRegionInfo>>();
        Vector3 spawnCenter = worldGen.SpawnPoint != null ? worldGen.SpawnPoint.position : Vector3.zero;

        for (float x = -islandRadius; x <= islandRadius; x += scanStep)
        {
            for (float z = -islandRadius; z <= islandRadius; z += scanStep)
            {
                // Keep the scan strictly circular
                if (x * x + z * z > islandRadius * islandRadius) continue;

                Vector3 samplePos = new Vector3(spawnCenter.x + x, 0, spawnCenter.z + z);
                BiomeRegionInfo info = worldGen.GetBiomeRegionInfoAt(samplePos);

                if (!regionsByBiomeType.ContainsKey(info.biome.biomeId))
                {
                    regionsByBiomeType[info.biome.biomeId] = new List<BiomeRegionInfo>();
                }

                // Ensure we only store unique regions
                bool alreadyAdded = false;
                foreach (var r in regionsByBiomeType[info.biome.biomeId])
                {
                    if (r.regionHash == info.regionHash)
                    {
                        alreadyAdded = true;
                        break;
                    }
                }

                if (!alreadyAdded)
                {
                    regionsByBiomeType[info.biome.biomeId].Add(info);
                }
            }
        }

        // 2. Deterministically place exactly ONE Merchant for each biome type that requests it
        System.Random globalPrng = new System.Random(worldGen.WorldSeed ^ 777);

        foreach (var kvp in regionsByBiomeType)
        {
            BiomeData biome = kvp.Value[0].biome;
            if (biome.guaranteedPOIEntries == null) continue;

            POIGuaranteeEntry merchantEntry = null;
            foreach (var entry in biome.guaranteedPOIEntries)
            {
                if (entry.scope == POIGuaranteeScope.PerBiomeTypePerWorld)
                {
                    merchantEntry = entry;
                    break;
                }
            }

            if (merchantEntry == null || merchantEntry.poiData == null) continue;

            // Pick a random region of this specific biome type across the entire island
            List<BiomeRegionInfo> candidateRegions = kvp.Value;
            BiomeRegionInfo selectedRegion = candidateRegions[globalPrng.Next(candidateRegions.Count)];

            // Try to find a valid, flat spot within that specific region
            int maxAttempts = merchantEntry.maxCandidateAttempts > 0 ? merchantEntry.maxCandidateAttempts : 32;
            for (int i = 0; i < maxAttempts; i++)
            {
                float angle = (float)globalPrng.NextDouble() * Mathf.PI * 2f;
                float distance = (float)globalPrng.NextDouble() * 200f; // Merchants can wander a bit from region center
                
                Vector3 candidatePos = new Vector3(
                    selectedRegion.regionCenter.x + Mathf.Cos(angle) * distance,
                    0f,
                    selectedRegion.regionCenter.y + Mathf.Sin(angle) * distance
                );

                float baseHeight = worldGen.GetTerrainHeightRawAt(candidatePos);
                candidatePos.y = baseHeight;

                if (ValidateCandidate(merchantEntry.poiData, candidatePos))
                {
                    POIPlacement placement = new POIPlacement
                    {
                        instanceId = $"poi_merchant_{biome.biomeId}_{merchantEntry.guaranteeId}",
                        poiData = merchantEntry.poiData,
                        biome = biome,
                        cellCoord = worldGen.GetCellCoord(candidatePos),
                        position = candidatePos,
                        rotation = merchantEntry.poiData.randomYaw ? Quaternion.Euler(0, (float)globalPrng.NextDouble() * 360f, 0) : Quaternion.identity,
                        baseTerrainHeight = baseHeight,
                        flattenRadius = merchantEntry.poiData.flattenRadius,
                        flattenBlendRadius = merchantEntry.poiData.flattenBlendRadius,
                        flattenHeightOffset = merchantEntry.poiData.flattenHeightOffset,
                        flattenMode = merchantEntry.poiData.flattenMode,
                        sourceScope = POIGuaranteeScope.PerBiomeTypePerWorld,
                        regionHash = selectedRegion.regionHash
                    };

                    activeMajorPOIs.Add(placement);
                    break; // Merchant placed successfully! Move to next biome type.
                }
            }
        }
    }
    

    // -------------------------------------------------------------
    // GENERATION LOGIC
    // -------------------------------------------------------------

    private List<POIPlacement> GenerateRandomPOIsForCell(Vector2Int cellCoord)
    {
        List<POIPlacement> placements = new List<POIPlacement>();
        BiomeData biome = worldGen.GetBiomeForCell(cellCoord);

        if (biome == null || biome.randomPOIEntries == null || biome.randomPOIEntries.Count == 0)
        {
            return placements;
        }

        // Tap into your existing deterministic hash logic
        System.Random prng = worldGen.CreateCellEntryRandom(cellCoord, "RandomPOIs");

        foreach (var entry in biome.randomPOIEntries)
        {
            // Simple deterministic roll against weight
            if (prng.NextDouble() * 100f > entry.weight) continue;

            int count = prng.Next(entry.minPerRegion, entry.maxPerRegion + 1);

            for (int i = 0; i < count; i++)
            {
                if (TryGeneratePlacement(entry, cellCoord, prng, out POIPlacement placement))
                {
                    placements.Add(placement);
                }
            }
        }

        return placements;
    }

    private bool TryGeneratePlacement(POISpawnEntry entry, Vector2Int cellCoord, System.Random prng, out POIPlacement placement)
    {
        placement = default;
        POIData poiData = entry.poiData;
        if (poiData == null) return false;

        float halfSize = worldGen.CellSize * 0.5f;
        Vector3 cellCenter = worldGen.GetCellCenterWorldPosition(cellCoord);

        int maxAttempts = 10;
        for (int i = 0; i < maxAttempts; i++)
        {
            float rx = (float)(prng.NextDouble() * 2.0 - 1.0) * (halfSize - poiData.validationRadius);
            float rz = (float)(prng.NextDouble() * 2.0 - 1.0) * (halfSize - poiData.validationRadius);
            
            Vector3 candidatePos = new Vector3(cellCenter.x + rx, 0f, cellCenter.z + rz);

            float baseHeight = worldGen.GetTerrainHeightRawAt(candidatePos);
            candidatePos.y = baseHeight;

            // THE FIX: Pass the whole entry so we can read the Inspector Overrides
            if (ValidateCandidate(entry, candidatePos))
            {
                placement = new POIPlacement
                {
                    instanceId = $"poi_minor_{cellCoord.x}_{cellCoord.y}_{entry.poiSpawnId}_{i}",
                    poiData = poiData,
                    biome = worldGen.GetBiomeAt(candidatePos),
                    cellCoord = cellCoord,
                    position = candidatePos,
                    rotation = poiData.randomYaw ? Quaternion.Euler(0, (float)prng.NextDouble() * 360f, 0) : Quaternion.identity,
                    baseTerrainHeight = baseHeight,
                    flattenRadius = poiData.flattenRadius,
                    flattenBlendRadius = poiData.flattenBlendRadius,
                    flattenHeightOffset = poiData.flattenHeightOffset,
                    flattenMode = poiData.flattenMode,
                    sourceScope = POIGuaranteeScope.NearSpawn
                };
                return true;
            }
        }
        return false;
    }

    // 1. For Minor POIs (uses POISpawnEntry to check for Inspector overrides)
    private bool ValidateCandidate(POISpawnEntry entry, Vector3 position)
    {
        float requiredDist = entry.overridePlacementRules ? entry.minDistanceFromSpawnOverride : entry.poiData.minDistanceFromSpawn;
        return ValidateCandidateCore(entry.poiData, position, requiredDist);
    }

    // 2. For Major POIs (Bosses/Merchants pass raw POIData)
    private bool ValidateCandidate(POIData poiData, Vector3 position)
    {
        return ValidateCandidateCore(poiData, position, poiData.minDistanceFromSpawn);
    }

    // 3. The Shared Validation Logic
    private bool ValidateCandidateCore(POIData poiData, Vector3 position, float requiredDist)
    {
        // 1. Check distance from spawn
        float distToSpawn = Vector2.Distance(
            new Vector2(position.x, position.z), 
            new Vector2(worldGen.SpawnPoint.position.x, worldGen.SpawnPoint.position.z)
        );
        
        if (distToSpawn < requiredDist) return false;

        // 2. Water / Land checks (Using RAW height to prevent Stack Overflow!)
        // Since position.y was set to GetTerrainHeightRawAt before this method was called,
        // we can safely compare it directly against the global water level.
        bool isWater = position.y <= worldGen.GlobalWaterLevel;
        if (poiData.allowedZone == SpawnZone.LandOnly && isWater) return false;
        if (poiData.allowedZone == SpawnZone.WaterOnly && !isWater) return false;

        // 3. Slope check (Using RAW height to prevent Stack Overflow!)
        if (poiData.rejectSteepTerrain)
        {
            // We calculate the mathematical normal manually using only raw terrain data
            float d = 1f; 
            float hL = worldGen.GetTerrainHeightRawAt(position + Vector3.left * d);
            float hR = worldGen.GetTerrainHeightRawAt(position + Vector3.right * d);
            float hD = worldGen.GetTerrainHeightRawAt(position + Vector3.back * d);
            float hU = worldGen.GetTerrainHeightRawAt(position + Vector3.forward * d);

            float dhDx = (hR - hL) / (2f * d);
            float dhDz = (hU - hD) / (2f * d);

            Vector3 rawNormal = new Vector3(-dhDx, 1f, -dhDz).normalized;

            if (rawNormal.y < poiData.minNormalY) return false;
        }

        return true;
    }

    #if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (!Application.isPlaying) return;

        foreach (var cellKvp in poiByCell)
        {
            foreach (POIPlacement poi in cellKvp.Value)
            {
                Gizmos.color = GetColorForCategory(poi.poiData.category);
                
                // Inner Flatten Radius
                Gizmos.DrawWireSphere(poi.position, poi.flattenRadius);
                
                // Outer Blend Radius (faded)
                Gizmos.color = new Color(Gizmos.color.r, Gizmos.color.g, Gizmos.color.b, 0.3f);
                //Gizmos.DrawWireSphere(poi.position, poi.flattenRadius + poi.flattenBlendRadius);
                Gizmos.DrawWireSphere(poi.position, 100f);
            }
        }

        // 2. NEW: Draw Major POIs (Bosses / Merchants)
        foreach (POIPlacement majorPoi in activeMajorPOIs)
        {
            Gizmos.color = GetColorForCategory(majorPoi.poiData.category);
            Gizmos.DrawWireSphere(majorPoi.position, majorPoi.flattenRadius);
            
            Gizmos.color = new Color(Gizmos.color.r, Gizmos.color.g, Gizmos.color.b, 0.3f);
            Gizmos.DrawWireSphere(majorPoi.position, 100f);
        }
    }

    private Color GetColorForCategory(POICategory category)
    {
        return category switch
        {
            POICategory.BossArena => Color.red,
            POICategory.Merchant => Color.green,
            POICategory.Minor => Color.blue,
            _ => Color.white
        };
    }
#endif
}
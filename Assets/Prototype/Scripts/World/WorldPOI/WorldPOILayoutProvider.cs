using UnityEngine;
using System.Collections.Generic;

public class WorldPOILayoutProvider : MonoBehaviour
{
    [Header("Dependencies")]
    [SerializeField] private WorldGenerationController worldGen;
    [SerializeField] private WorldTerrainGenerationController worldTerrainGen;
    

    [Header("Spawn POI")]
    [SerializeField] private POIData spawnPOIData;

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

    private void GenerateGlobalPOIs()
    {
        if (spawnPOIData != null && worldGen.SpawnPoint != null)
        {
            Vector3 spawnPos = worldGen.SpawnPoint.position;
        
            POIPlacement spawnPlacement = new POIPlacement
            {
                instanceId = "poi_world_spawn",
                poiData = spawnPOIData,
                biome = worldGen.GetBiomeAt(spawnPos),
                cellCoord = worldGen.GetCellCoord(spawnPos),
                position = spawnPos,
                rotation = Quaternion.identity,
                baseTerrainHeight = spawnPos.y, 
                flattenRadius = spawnPOIData.flattenRadius,
                flattenBlendRadius = spawnPOIData.flattenBlendRadius,
                flattenHeightOffset = spawnPOIData.flattenHeightOffset,
                flattenMode = spawnPOIData.flattenMode,
                sourceScope = POIGuaranteeScope.PerBiomeTypePerWorld 
            };

            activeMajorPOIs.Add(spawnPlacement);
        }

        // 1. Scan the island to map out the available Voronoi regions
        float scanStep = worldGen.CellSize * 3f; 
        float islandRadius = worldGen.IslandRadius; 

        Dictionary<string, List<BiomeRegionInfo>> regionsByBiomeType = new Dictionary<string, List<BiomeRegionInfo>>();
        Vector3 spawnCenter = worldGen.SpawnPoint != null ? worldGen.SpawnPoint.position : Vector3.zero;

        for (float x = -islandRadius; x <= islandRadius; x += scanStep)
        {
            for (float z = -islandRadius; z <= islandRadius; z += scanStep)
            {
                if (x * x + z * z > islandRadius * islandRadius) continue;

                Vector3 samplePos = new Vector3(spawnCenter.x + x, 0, spawnCenter.z + z);
                BiomeRegionInfo info = worldGen.GetBiomeRegionInfoAt(samplePos);

                if (!regionsByBiomeType.ContainsKey(info.biome.biomeId))
                {
                    regionsByBiomeType[info.biome.biomeId] = new List<BiomeRegionInfo>();
                }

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

        // 2. Process all PerBiomeTypePerWorld guarantees
        System.Random globalPrng = new System.Random(worldGen.WorldSeed ^ 777);

        foreach (var kvp in regionsByBiomeType)
        {
            BiomeData biome = kvp.Value[0].biome;
            if (biome.guaranteedPOIEntries == null) continue;

            List<BiomeRegionInfo> candidateRegions = kvp.Value;

            foreach (var entry in biome.guaranteedPOIEntries)
            {
                if (entry.scope == POIGuaranteeScope.PerBiomeTypePerWorld)
                {
                    if (entry.poiData == null) continue;

                    int requestedCount = Mathf.Max(1, entry.count); 
                    
                    // Create our temporary pool of regions
                    List<BiomeRegionInfo> availableRegions = new List<BiomeRegionInfo>(candidateRegions);
                    
                    // Cap the spawns to the maximum available regions
                    int actualSpawns = Mathf.Min(requestedCount, availableRegions.Count);

                    // Warn the developer if we had to cap it
                    if (requestedCount > availableRegions.Count)
                    {
                        Debug.LogWarning($"[World Gen] Requested {requestedCount} {entry.poiData.category}s for {biome.biomeId}, but only found {availableRegions.Count} valid regions. Capping at {availableRegions.Count}.");
                    }

                    // FIX: Loop using 'actualSpawns'
                    for (int c = 0; c < actualSpawns; c++)
                    {
                        // FIX: Pick from 'availableRegions' 
                        int randomIndex = globalPrng.Next(availableRegions.Count);
                        BiomeRegionInfo selectedRegion = availableRegions[randomIndex];
                        
                        // FIX: Remove it so no other POI of this type can spawn in this exact region
                        availableRegions.RemoveAt(randomIndex);

                        int maxAttempts = entry.maxCandidateAttempts > 0 ? entry.maxCandidateAttempts : 200;
                        bool successfullyPlaced = false;

                        for (int i = 0; i < maxAttempts; i++)
                        {
                            float angle = (float)globalPrng.NextDouble() * Mathf.PI * 2f;
                            float distance = (float)globalPrng.NextDouble() * 400f; 
                            
                            Vector3 candidatePos = new Vector3(
                                selectedRegion.regionCenter.x + Mathf.Cos(angle) * distance,
                                0f,
                                selectedRegion.regionCenter.y + Mathf.Sin(angle) * distance
                            );

                            float baseHeight = worldGen.GetTerrainHeightRawAt(candidatePos);
                            candidatePos.y = baseHeight;

                            if (ValidateCandidate(entry.poiData, candidatePos))
                            {
                                POIPlacement placement = new POIPlacement
                                {
                                    instanceId = $"poi_global_{biome.biomeId}_{entry.guaranteeId}_{c}",
                                    poiData = entry.poiData,
                                    biome = biome,
                                    cellCoord = worldGen.GetCellCoord(candidatePos),
                                    position = candidatePos,
                                    rotation = entry.poiData.randomYaw ? Quaternion.Euler(0, (float)globalPrng.NextDouble() * 360f, 0) : Quaternion.identity,
                                    baseTerrainHeight = baseHeight,
                                    flattenRadius = entry.poiData.flattenRadius,
                                    flattenBlendRadius = entry.poiData.flattenBlendRadius,
                                    flattenHeightOffset = entry.poiData.flattenHeightOffset,
                                    flattenMode = entry.poiData.flattenMode,
                                    sourceScope = POIGuaranteeScope.PerBiomeTypePerWorld,
                                    regionHash = selectedRegion.regionHash
                                };
                                
                                successfullyPlaced = true;
                                activeMajorPOIs.Add(placement);
                                
                                Debug.Log($"[World Gen] Placed {entry.poiData.category} ({c + 1}/{actualSpawns}) for {biome.biomeId} at {candidatePos}");
                                break; 
                            }
                        }

                        if (!successfullyPlaced)
                        {
                            Debug.LogWarning($"[World Gen] FAILED to place {entry.poiData.category} ({c + 1}/{actualSpawns}) for {biome.biomeId} after {maxAttempts} attempts!");
                        }
                    }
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
                if (TryGeneratePlacement(entry, cellCoord, prng, placements, out POIPlacement placement))
                {
                    placements.Add(placement);
                }
            }
        }

        return placements;
    }

    private bool TryGeneratePlacement(POISpawnEntry entry, Vector2Int cellCoord, System.Random prng, List<POIPlacement> existingPlacements, out POIPlacement placement)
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

            float baseHeight = worldGen.GetTerrainHeightBlendedAt(candidatePos, worldTerrainGen.BiomeHeightBlendRadius);
            candidatePos.y = baseHeight;

            // THE FIX: Pass the whole entry so we can read the Inspector Overrides
            if (ValidateCandidate(entry, candidatePos, existingPlacements))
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
    private bool ValidateCandidate(POISpawnEntry entry, Vector3 position, List<POIPlacement> existingPlacements)
    {
        float requiredDist = entry.overridePlacementRules ? entry.minDistanceFromSpawnOverride : entry.poiData.minDistanceFromSpawn;
        return ValidateCandidateCore(entry.poiData, position, requiredDist, existingPlacements);
    }

    // 2. For Major POIs (Bosses/Merchants pass raw POIData)
    private bool ValidateCandidate(POIData poiData, Vector3 position)
    {
        // We pass null here, or just rely on the optional parameter default below
        return ValidateCandidateCore(poiData, position, poiData.minDistanceFromSpawn, null);
    }

    // 3. The Shared Validation Logic
    // THE FIX: Added "= null" to make existingPlacements optional
    private bool ValidateCandidateCore(POIData poiData, Vector3 position, float requiredDist, List<POIPlacement> existingPlacements = null)
    {
        // 1. Check distance from spawn
        float distToSpawn = Vector2.Distance(
            new Vector2(position.x, position.z), 
            new Vector2(worldGen.SpawnPoint.position.x, worldGen.SpawnPoint.position.z)
        );
        
        if (distToSpawn < requiredDist) return false;

        // 2. Water / Land checks (Using RAW height to prevent Stack Overflow!)
        bool isWater = position.y <= worldGen.GlobalWaterLevel;
        if (poiData.allowedZone == SpawnZone.LandOnly && isWater) return false;
        if (poiData.allowedZone == SpawnZone.WaterOnly && !isWater) return false;

        // 3. Slope check (Using RAW height to prevent Stack Overflow!)
        if (poiData.rejectSteepTerrain)
        {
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

        // 4. Check distance against Major POIs (Bosses, Merchants, Spawn)
        foreach (var majorPoi in activeMajorPOIs)
        {
            float dist = Vector2.Distance(new Vector2(position.x, position.z), new Vector2(majorPoi.position.x, majorPoi.position.z));
            if (dist < poiData.minDistanceBetweenPOIs) return false;
        }

        // 5. Check distance against Minor POIs already placed in this cell
        // THE FIX: Null check ensures this is safely bypassed for Major POIs
        if (existingPlacements != null)
        {
            foreach (var existingPoi in existingPlacements)
            {
                float dist = Vector2.Distance(new Vector2(position.x, position.z), new Vector2(existingPoi.position.x, existingPoi.position.z));
                if (dist < poiData.minDistanceBetweenPOIs) return false;
            }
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
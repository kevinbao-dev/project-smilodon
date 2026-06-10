using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics; // Added for Stopwatch
using Debug = UnityEngine.Debug; // Resolve ambiguity

public class WorldResourceGenerationController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private WorldGenerationController worldGenerationController;
    [SerializeField] private WorldTerrainGenerationController terrainGenerationController;
    [SerializeField] private WorldFoliageManager worldFoliageManager;
    [SerializeField] private WorldCollectableInteractableManager worldCollectableManager;
    [SerializeField] private WorldHarvestableNodeManager worldHarvestableManager;
    [SerializeField] private WorldResourceNodeManager worldNodeManager;
    [SerializeField] private LayerMask terrainLayerMask;
    [SerializeField] private Transform spawnedResourceParent;

    [Header("Diagnostics")]
    [Tooltip("Enable to print millisecond timings to the console.")]
    [SerializeField] private bool enableDiagnostics = true;
    [SerializeField] private bool disableFoliage = true;
    [Tooltip("Only print if the operation takes longer than this (in milliseconds).")]
    [SerializeField] private float logThresholdMs = 0.5f;

    [Header("World Generation")]
    [SerializeField] private int activeCellRadius = 2;
    [SerializeField] private int unloadBufferRadius = 1;
    [SerializeField] private float updateInterval = 0.5f;

    [Header("Streaming Performance")]
    [SerializeField] private int maxCellsLoadedPerFrame = 1;
    [SerializeField] private int maxAttemptsPerFrame = 50;

    [Header("Placement Rules")]
    [SerializeField] private int maxPlacementAttemptsPerResource = 8;
    [SerializeField] private bool rejectSteepTerrain = true;
    [SerializeField] private float steepnessThreshold = 0.7f;

    private Dictionary<GameObject, Queue<GameObject>> resourcePools = new Dictionary<GameObject, Queue<GameObject>>();

    private struct SpawnedItem
    {
        public GameObject Instance;
        public GameObject Prefab;
    }

    private Dictionary<Vector2Int, List<SpawnedItem>> spawnedResources = new Dictionary<Vector2Int, List<SpawnedItem>>();
    private HashSet<Vector2Int> currentlyLoadingCells = new HashSet<Vector2Int>();
    private Vector2Int lastPlayerCell = new Vector2Int(-999, -999);

    // Reusable stopwatch for high-precision timing
    private Stopwatch timer = new Stopwatch();

    private void Start()
    {
        StartCoroutine(UpdateStreamingRoutine());
    }

    private IEnumerator UpdateStreamingRoutine()
    {
        while (true)
        {
            if (playerTransform != null)
            {
                Vector2Int currentCell = worldGenerationController.GetCellCoord(playerTransform.position);
                if (currentCell != lastPlayerCell)
                {
                    UpdateLoadedCells(currentCell);
                    lastPlayerCell = currentCell;
                }
            }
            yield return new WaitForSeconds(updateInterval);
        }
    }

    private void UpdateLoadedCells(Vector2Int centerCell)
    {
        List<Vector2Int> cellsToLoad = new List<Vector2Int>();
        int range = activeCellRadius;

        for (int x = -range; x <= range; x++)
        {
            for (int z = -range; z <= range; z++)
            {
                Vector2Int cell = new Vector2Int(centerCell.x + x, centerCell.y + z);
                if (!spawnedResources.ContainsKey(cell) && !currentlyLoadingCells.Contains(cell))
                {
                    cellsToLoad.Add(cell);
                }
            }
        }

        foreach (var cell in cellsToLoad)
        {
            StartCoroutine(GenerateCellResourcesRoutine(cell));
        }

        List<Vector2Int> cellsToUnload = new List<Vector2Int>();
        int unloadRange = activeCellRadius + unloadBufferRadius;

        foreach (var cell in spawnedResources.Keys)
        {
            if (Mathf.Abs(cell.x - centerCell.x) > unloadRange || Mathf.Abs(cell.y - centerCell.y) > unloadRange)
            {
                cellsToUnload.Add(cell);
            }
        }

        foreach (var cell in cellsToUnload)
        {
            UnloadCell(cell);
        }
    }

    private IEnumerator GenerateCellResourcesRoutine(Vector2Int cellCoord)
    {
        currentlyLoadingCells.Add(cellCoord);
        List<SpawnedItem> cellObjects = new List<SpawnedItem>();

        var biome = worldGenerationController.GetBiomeForCell(cellCoord);

        if (biome == null || biome.resourceSpawnEntries == null)
        {
            currentlyLoadingCells.Remove(cellCoord);
            spawnedResources.Remove(cellCoord);
            yield break;
        }

        // ==========================================
        // THE MASTER PROBE: Wait for the terrain collider to bake!
        // ==========================================
        Vector3 cellCenter = worldGenerationController.GetCellCenterWorldPosition(cellCoord);
        Vector3 probeStart = new Vector3(cellCenter.x + 0.1f, 2000f, cellCenter.z + 0.1f);
        int maxRetries = 25; // 5 seconds max

        while (!Physics.Raycast(probeStart, Vector3.down, 4000f, terrainLayerMask) && maxRetries > 0)
        {
            yield return new WaitForSeconds(0.2f);
            maxRetries--;
        }

        // Abort if the terrain never baked
        if (maxRetries <= 0) 
        {
            Debug.LogWarning($"Cell {cellCoord} failed terrain probe. Will retry later.");
            currentlyLoadingCells.Remove(cellCoord);
            spawnedResources.Remove(cellCoord);
            yield break; 
        }
        // ==========================================

        System.Random prng = new System.Random(cellCoord.GetHashCode() + 123);
        int totalAttemptsThisFrame = 0;

        foreach (var entry in biome.resourceSpawnEntries)
        {
            if (entry.isFoliage) continue;

            int min = Mathf.Max(0, entry.minPerCell);
            int max = Mathf.Max(min, entry.maxPerCell);
            int count = prng.Next(min, max + 1);

            for (int i = 0; i < count; i++)
            {
                if (!TryGetPositionInCell(entry, cellCoord, prng, out Vector3 pos, out Vector3 normal)) continue;

                // 1. Generate the deterministic ID first// Use a more robust generation:
                int slotHash = (pos.x.GetHashCode() ^ pos.z.GetHashCode()); 
                string deterministicId = $"Cell_{cellCoord.x}_{cellCoord.y}_{entry.resourcePrefab.name}_{slotHash}";

                // 2. Check if it's already "dead" BEFORE doing expensive raycasts or pooling
                bool isAlreadyCollected = worldCollectableManager != null && worldCollectableManager.IsCollected(deterministicId);
                bool isAlreadyDestroyed = worldNodeManager != null && worldNodeManager.IsDestroyed(deterministicId);
                bool isHarvestableDestroyed = worldHarvestableManager != null && worldHarvestableManager.IsDestroyed(deterministicId);

                if (isAlreadyCollected || isAlreadyDestroyed || isHarvestableDestroyed)
                {
                    continue; // Skip this iteration entirely. Save performance!
                }

                Quaternion spawnRot = Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0, (float)prng.NextDouble() * 360f, 0);
                GameObject obj = GetResourceFromPool(entry.resourcePrefab, pos, spawnRot);

                // 4. Assign the ID
                if (obj.TryGetComponent(out CollectableInteractable collectable))
                {
                    collectable.InitializeRuntimeCollectable(deterministicId);
                }
                else if (obj.TryGetComponent(out ResourceNodeInteractable resourceNode))
                {
                    resourceNode.InitializeRuntimeNode(deterministicId);
                }
                else if (obj.TryGetComponent(out HarvestableInteractable harvestableNode))
                {
                    harvestableNode.InitializeRuntimeNode(deterministicId);
                }

                cellObjects.Add(new SpawnedItem { Instance = obj, Prefab = entry.resourcePrefab });
                

                totalAttemptsThisFrame++;
                
                if (totalAttemptsThisFrame >= maxAttemptsPerFrame)
                {
                    totalAttemptsThisFrame = 0;
                    yield return null;
                }
            }
        }

        
        spawnedResources[cellCoord] = cellObjects;
        currentlyLoadingCells.Remove(cellCoord);
    }

    // private IEnumerator GenerateFullCoverageFoliageRoutine(ResourceSpawnEntry entry, Vector2Int cellCoord)
    // {
    //     if (worldFoliageManager == null) yield break;

    //     float spacing = Mathf.Max(0.25f, entry.foliageSpacing); 
    //     float halfSize = worldGenerationController.CellSize * 0.5f;
    //     Vector3 cellCenter = worldGenerationController.GetCellCenterWorldPosition(cellCoord);
        
    //     System.Random prng = new System.Random(cellCoord.GetHashCode() + entry.resourceSpawnId.GetHashCode());

    //     int calculationsThisFrame = 0;
    //     int maxFoliageCalculationsPerFrame = 1000; 

    //     for (float x = -halfSize; x < halfSize; x += spacing)
    //     {
    //         for (float z = -halfSize; z < halfSize; z += spacing)
    //         {
    //             float jitterX = (float)(prng.NextDouble() - 0.5f) * spacing;
    //             float jitterZ = (float)(prng.NextDouble() - 0.5f) * spacing;

    //             Vector3 rayStart = new Vector3(cellCenter.x + x + jitterX, 2000f, cellCenter.z + z + jitterZ);

    //             if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, 4000f, terrainLayerMask))
    //             {
    //                 if (rejectSteepTerrain && hit.normal.y < steepnessThreshold) continue;
    //                 if (entry.allowedZone == SpawnZone.LandOnly && worldGenerationController.IsInWater(hit.point)) continue;

    //                 Vector3 spawnPos = hit.point + (hit.normal * entry.groundOffset);
    //                 Quaternion rotation = Quaternion.FromToRotation(Vector3.up, hit.normal) * Quaternion.Euler(0, (float)prng.NextDouble() * 360f, 0);
                    
    //                 Vector3 scale = Vector3.one * (float)(0.4 + prng.NextDouble() * 0.4); 

    //                 worldFoliageManager.AddFoliage(entry.foliageTypeIndex, cellCoord, spawnPos, rotation, scale);
    //             }

    //             calculationsThisFrame++;
    //             if (calculationsThisFrame >= maxFoliageCalculationsPerFrame)
    //             {
    //                 calculationsThisFrame = 0;
    //                 yield return null;
    //             }
    //         }
    //     }

    //     Texture2D map0 = null;
    //     Texture2D map1 = null;
        
    //     if (terrainGenerationController != null && terrainGenerationController.CellTerrainData.TryGetValue(cellCoord, out var terrainResult))
    //     {
    //         map0 = terrainResult.controlMap0;
    //         map1 = terrainResult.controlMap1;
    //     }

    //     worldFoliageManager.FinalizeCellFoliage(cellCoord, map0, map1);
    // }

    private bool TryGetPositionInCell(ResourceSpawnEntry entry, Vector2Int cellCoord, System.Random random, out Vector3 spawnPosition, out Vector3 terrainNormal)
    {
        spawnPosition = Vector3.zero;
        terrainNormal = Vector3.up;

        float halfSize = worldGenerationController.CellSize * 0.5f;
        Vector3 cellCenter = worldGenerationController.GetCellCenterWorldPosition(cellCoord);

        for (int attempt = 0; attempt < maxPlacementAttemptsPerResource; attempt++)
        {
            float rx = (float)(random.NextDouble() * 2.0 - 1.0) * (halfSize - 1f);
            float rz = (float)(random.NextDouble() * 2.0 - 1.0) * (halfSize - 1f);
            Vector3 rayStart = new Vector3(cellCenter.x + rx, 2000f, cellCenter.z + rz);

            if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, 4000f, terrainLayerMask))
            {
                if (rejectSteepTerrain && hit.normal.y < steepnessThreshold) continue;
                if (!IsAllowedForZone(entry, hit.point)) continue;

                if (entry.allowedZone == SpawnZone.WaterOnly)
                {
                    spawnPosition = new Vector3(
                        hit.point.x,
                        worldGenerationController.GlobalWaterLevel + entry.groundOffset,
                        hit.point.z
                    );
                    terrainNormal = Vector3.up;
                }
                else
                {
                    spawnPosition = hit.point + (hit.normal * entry.groundOffset);
                    terrainNormal = hit.normal;
                }
                return true;
            }
        }
        return false;
    }

    private bool IsAllowedForZone(ResourceSpawnEntry entry, Vector3 hitPoint)
    {
        bool isWater = worldGenerationController.IsInWater(hitPoint);
        bool isBeach = worldGenerationController.IsOnBeach(hitPoint);

        switch (entry.allowedZone)
        {
            case SpawnZone.LandOnly:
                return !isWater;

            case SpawnZone.WaterOnly:
                return worldGenerationController.IsWaterSurfacePosition(hitPoint, 0.5f);

            case SpawnZone.BeachOnly:
                return isBeach;

            default:
                return true;
        }
    }


    private void UnloadCell(Vector2Int cellCoord)
    {   
        timer.Restart();
        if (spawnedResources.TryGetValue(cellCoord, out List<SpawnedItem> items))
        {
            foreach (var item in items)
            {
                if (item.Instance != null)
                {
                    ReturnResourceToPool(item.Prefab, item.Instance);
                }
            }
            spawnedResources.Remove(cellCoord);
        }
        timer.Stop();
        LogIfSlow($"Unload & Deactivate Cell {cellCoord}", timer);
    }

    private GameObject GetResourceFromPool(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (!resourcePools.ContainsKey(prefab))
        {
            resourcePools[prefab] = new Queue<GameObject>();
        }

        if (resourcePools[prefab].Count > 0)
        {
            GameObject obj = resourcePools[prefab].Dequeue();
            obj.transform.SetPositionAndRotation(position, rotation);
            obj.SetActive(true);
            return obj;
        }

        return Instantiate(prefab, position, rotation, spawnedResourceParent);
    }

    private void ReturnResourceToPool(GameObject prefab, GameObject instance)
    {
        instance.SetActive(false); 
        
        if (!resourcePools.ContainsKey(prefab))
        {
            resourcePools[prefab] = new Queue<GameObject>();
        }
        
        resourcePools[prefab].Enqueue(instance);
    }

    private void LogIfSlow(string operationName, Stopwatch sw)
    {
        if (!enableDiagnostics) return;

        double ms = sw.Elapsed.TotalMilliseconds;
        if (ms > logThresholdMs)
        {
            Debug.LogWarning($"[Profiling] {operationName} took {ms:F2} ms");
        }
    }
}
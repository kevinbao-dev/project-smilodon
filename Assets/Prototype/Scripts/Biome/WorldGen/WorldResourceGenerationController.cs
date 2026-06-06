using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class WorldResourceGenerationController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private WorldGenerationController worldGenerationController;
    [SerializeField] private WorldTerrainGenerationController terrainGenerationController;
    [SerializeField] private WorldResourceNodeManager worldResourceNodeManager;
    [SerializeField] private WorldCollectableInteractableManager worldCollectableInteractableManager;
    [SerializeField] private WorldFoliageManager worldFoliageManager;

    [Header("World Generation")]
    [SerializeField] private int activeCellRadius = 2;
    [SerializeField] private float updateInterval = 1f;

    [Header("Streaming Performance")]
    [SerializeField] private int maxCellsLoadedPerFrame = 1;
    [SerializeField] private float initialRefreshFallbackDelay = 1f;
    [SerializeField] private bool logCellStreaming = false;

    [Header("Placement")]
    [SerializeField] private int maxPlacementAttemptsPerResource = 8;
    [SerializeField] private LayerMask overlapCheckLayers;
    [SerializeField] private float overlapCheckRadius = 1.25f;
    [SerializeField] private LayerMask terrainLayerMask;

    [Header("Terrain Placement")]
    [SerializeField] private bool rejectSteepTerrain = false;
    [SerializeField] private float maxTerrainSlopeAngle = 35f;
    [SerializeField] private bool alignToTerrainNormal = false;

    [Header("Hierarchy")]
    [SerializeField] private Transform spawnedResourceParent;

    private readonly Dictionary<Vector2Int, List<GameObject>> loadedCells = new();

    private readonly Queue<Vector2Int> pendingCellsToLoad = new();
    private readonly HashSet<Vector2Int> pendingCellsSet = new();
    private HashSet<Vector2Int> currentDesiredCells = new();

    private Vector2Int lastPlayerCell;
    private bool hasInitialized;
    private float updateTimer;

    private Coroutine loadCellsCoroutine;
    private Coroutine fallbackRefreshCoroutine;

    private void OnEnable()
    {
        if (terrainGenerationController != null)
        {
            terrainGenerationController.OnTerrainCellsChanged += HandleTerrainCellsChanged;
        }
    }

    private void OnDisable()
    {
        if (terrainGenerationController != null)
        {
            terrainGenerationController.OnTerrainCellsChanged -= HandleTerrainCellsChanged;
        }
    }

    private void Start()
    {
        fallbackRefreshCoroutine = StartCoroutine(InitialFallbackRefresh());
    }

    private IEnumerator InitialFallbackRefresh()
    {
        yield return new WaitForSeconds(initialRefreshFallbackDelay);
        yield return new WaitForFixedUpdate();

        ForceRefreshLoadedCells();
        fallbackRefreshCoroutine = null;
    }

    private void Update()
    {
        updateTimer += Time.deltaTime;

        if (updateTimer < updateInterval)
        {
            return;
        }

        updateTimer = 0f;
        RefreshLoadedCellsIfNeeded();
    }

    private void HandleTerrainCellsChanged()
    {
        StartCoroutine(RefreshAfterTerrainPhysicsUpdate());
    }

    private IEnumerator RefreshAfterTerrainPhysicsUpdate()
    {
        yield return new WaitForFixedUpdate();
        ForceRefreshLoadedCells();
    }

    public void ForceRefreshLoadedCells()
    {
        if (!CanGenerate())
        {
            return;
        }

        Vector2Int playerCell = worldGenerationController.GetCellCoord(playerTransform.position);

        lastPlayerCell = playerCell;
        hasInitialized = true;

        RefreshLoadedCells(playerCell);
    }

    private void RefreshLoadedCellsIfNeeded()
    {
        if (!CanGenerate())
        {
            return;
        }

        Vector2Int playerCell = worldGenerationController.GetCellCoord(playerTransform.position);

        if (hasInitialized && playerCell == lastPlayerCell)
        {
            return;
        }

        lastPlayerCell = playerCell;
        hasInitialized = true;

        RefreshLoadedCells(playerCell);
    }

    private void RefreshLoadedCells(Vector2Int playerCell)
    {
        HashSet<Vector2Int> desiredCells = GetDesiredCells(playerCell);
        currentDesiredCells = desiredCells;

        UnloadCellsNotIn(desiredCells);

        foreach (Vector2Int cellCoord in desiredCells)
        {
            if (loadedCells.ContainsKey(cellCoord))
            {
                continue;
            }

            if (pendingCellsSet.Contains(cellCoord))
            {
                continue;
            }

            pendingCellsToLoad.Enqueue(cellCoord);
            pendingCellsSet.Add(cellCoord);
        }

        if (pendingCellsToLoad.Count > 0 && loadCellsCoroutine == null)
        {
            loadCellsCoroutine = StartCoroutine(ProcessPendingCellLoads());
        }
    }

    private IEnumerator ProcessPendingCellLoads()
    {
        while (pendingCellsToLoad.Count > 0)
        {
            int loadedThisFrame = 0;
            int maxThisFrame = Mathf.Max(1, maxCellsLoadedPerFrame);

            while (pendingCellsToLoad.Count > 0 && loadedThisFrame < maxThisFrame)
            {
                Vector2Int cellCoord = pendingCellsToLoad.Dequeue();
                pendingCellsSet.Remove(cellCoord);

                if (!currentDesiredCells.Contains(cellCoord))
                {
                    continue;
                }

                if (loadedCells.ContainsKey(cellCoord))
                {
                    continue;
                }

                LoadCell(cellCoord);
                loadedThisFrame++;

                if (logCellStreaming)
                {
                    Debug.Log($"Loaded resource cell {cellCoord}");
                }
            }

            yield return null;
        }

        loadCellsCoroutine = null;
    }

    private HashSet<Vector2Int> GetDesiredCells(Vector2Int centerCell)
    {
        HashSet<Vector2Int> desiredCells = new();

        int radius = Mathf.Max(0, activeCellRadius);

        for (int x = -radius; x <= radius; x++)
        {
            for (int z = -radius; z <= radius; z++)
            {
                desiredCells.Add(new Vector2Int(centerCell.x + x, centerCell.y + z));
            }
        }

        return desiredCells;
    }

    private void LoadCell(Vector2Int cellCoord)
    {
        List<GameObject> spawnedInCell = new();

        BiomeData biome = worldGenerationController.GetBiomeForCell(cellCoord);

        if (biome == null)
        {
            loadedCells[cellCoord] = spawnedInCell;
            return;
        }

        if (biome.resourceSpawnEntries == null || biome.resourceSpawnEntries.Count == 0)
        {
            loadedCells[cellCoord] = spawnedInCell;
            return;
        }

        foreach (ResourceSpawnEntry entry in biome.resourceSpawnEntries)
        {
            if (entry == null)
            {
                continue;
            }

            if (entry.isFoliage)
            {
                GenerateFullCoverageFoliage(entry, cellCoord);
            }
            else
            {
                TryGenerateInteractableEntryInCell(entry, cellCoord, spawnedInCell);
            }
        }

        loadedCells[cellCoord] = spawnedInCell;
    }

    private void GenerateFullCoverageFoliage(ResourceSpawnEntry entry, Vector2Int cellCoord)
    {
        if (!IsValidEntry(entry))
        {
            return;
        }

        if (worldFoliageManager == null)
        {
            return;
        }

        float spacing = Mathf.Max(0.5f, entry.foliageSpacing);
        float cellSize = worldGenerationController.CellSize;
        Vector3 cellCenter = worldGenerationController.GetCellCenterWorldPosition(cellCoord);

        System.Random random = worldGenerationController.CreateCellEntryRandom(cellCoord, entry.resourceSpawnId);

        for (float x = -cellSize / 2f; x < cellSize / 2f; x += spacing)
        {
            for (float z = -cellSize / 2f; z < cellSize / 2f; z += spacing)
            {
                float jitterX = (float)(random.NextDouble() - 0.5f) * spacing;
                float jitterZ = (float)(random.NextDouble() - 0.5f) * spacing;

                Vector3 rawPos = cellCenter + new Vector3(x + jitterX, 100f, z + jitterZ);

                if (!Physics.Raycast(rawPos, Vector3.down, out RaycastHit hit, 200f, terrainLayerMask))
                {
                    continue;
                }

                if (rejectSteepTerrain && IsTooSteep(hit.normal))
                {
                    continue;
                }

                bool inWater = worldGenerationController.IsInWater(hit.point);
                bool onBeach = worldGenerationController.IsOnBeach(hit.point);
                bool onLand = !inWater && !onBeach;

                if (entry.allowedZone == SpawnZone.LandOnly && !onLand)
                {
                    continue;
                }

                if (entry.allowedZone == SpawnZone.BeachOnly && !onBeach)
                {
                    continue;
                }

                if (entry.allowedZone == SpawnZone.WaterOnly && !inWater)
                {
                    continue;
                }

                Vector3 spawnPos = hit.point + Vector3.up * entry.groundOffset;
                Quaternion rotation = GetResourceRotation(random, hit.normal);

                worldFoliageManager.AddFoliage(
                    entry.foliageTypeIndex,
                    cellCoord,
                    spawnPos,
                    rotation,
                    Vector3.one
                );
            }
        }
    }

    private void TryGenerateInteractableEntryInCell(
        ResourceSpawnEntry entry,
        Vector2Int cellCoord,
        List<GameObject> spawnedInCell
    )
    {
        if (!IsValidEntry(entry))
        {
            return;
        }

        if (entry.resourcePrefab == null)
        {
            return;
        }

        System.Random random = worldGenerationController.CreateCellEntryRandom(
            cellCoord,
            entry.resourceSpawnId
        );

        if (random.NextDouble() > entry.cellSpawnChance)
        {
            return;
        }

        int min = Mathf.Max(0, entry.minPerCell);
        int max = Mathf.Max(min, entry.maxPerCell);
        int spawnCount = random.Next(min, max + 1);

        for (int i = 0; i < spawnCount; i++)
        {
            string instanceId = worldGenerationController.GenerateResourceInstanceId(
                cellCoord,
                entry.resourceSpawnId,
                i
            );

            if (ShouldSkipBecauseAlreadyHarvested(entry, instanceId))
            {
                continue;
            }

            if (!TryGetPositionInCell(
                    entry,
                    cellCoord,
                    random,
                    out Vector3 spawnPosition,
                    out Vector3 terrainNormal
                ))
            {
                continue;
            }

            Quaternion rotation = GetResourceRotation(random, terrainNormal);
            GameObject spawned = SpawnResource(entry, instanceId, cellCoord, spawnPosition, rotation);

            if (spawned != null)
            {
                spawnedInCell.Add(spawned);
            }
        }
    }

    private bool TryGetPositionInCell(
        ResourceSpawnEntry entry,
        Vector2Int cellCoord,
        System.Random random,
        out Vector3 spawnPosition,
        out Vector3 terrainNormal
    )
    {
        spawnPosition = Vector3.zero;
        terrainNormal = Vector3.up;

        float halfCell = worldGenerationController.CellSize * 0.5f;
        float margin = Mathf.Clamp(entry.minDistanceFromCellEdge, 0f, halfCell - 0.1f);
        Vector3 cellCenter = worldGenerationController.GetCellCenterWorldPosition(cellCoord);

        for (int attempt = 0; attempt < maxPlacementAttemptsPerResource; attempt++)
        {
            Vector3 rawPos = cellCenter + new Vector3(
                Mathf.Lerp(-halfCell + margin, halfCell - margin, (float)random.NextDouble()),
                100f,
                Mathf.Lerp(-halfCell + margin, halfCell - margin, (float)random.NextDouble())
            );

            if (!Physics.Raycast(rawPos, Vector3.down, out RaycastHit hit, 200f, terrainLayerMask))
            {
                continue;
            }

            Vector3 candidate = hit.point;
            terrainNormal = hit.normal;

            if (rejectSteepTerrain && IsTooSteep(terrainNormal))
            {
                continue;
            }

            if (IsBlocked(candidate + Vector3.up * entry.groundOffset))
            {
                continue;
            }

            bool inWater = worldGenerationController.IsInWater(candidate);
            bool onBeach = worldGenerationController.IsOnBeach(candidate);
            bool onLand = !inWater && !onBeach;

            if (entry.allowedZone == SpawnZone.LandOnly && !onLand)
            {
                continue;
            }

            if (entry.allowedZone == SpawnZone.BeachOnly && !onBeach)
            {
                continue;
            }

            if (entry.allowedZone == SpawnZone.WaterOnly && !inWater)
            {
                continue;
            }

            spawnPosition = candidate + Vector3.up * entry.groundOffset;
            return true;
        }

        return false;
    }

    private GameObject SpawnResource(
        ResourceSpawnEntry entry,
        string instanceId,
        Vector2Int cellCoord,
        Vector3 position,
        Quaternion rotation
    )
    {
        GameObject spawned = Instantiate(entry.resourcePrefab, position, rotation, spawnedResourceParent);

        SpawnedWorldResource spawnedWorldResource =
            spawned.GetComponent<SpawnedWorldResource>() ??
            spawned.AddComponent<SpawnedWorldResource>();

        spawnedWorldResource.Initialize(instanceId, entry.resourceSpawnId, cellCoord);

        spawned.GetComponent<ResourceNodeInteractable>()?.InitializeRuntimeNode(instanceId);
        spawned.GetComponent<CollectableInteractable>()?.InitializeRuntimeCollectable(instanceId);

        return spawned;
    }

    private void UnloadCellsNotIn(HashSet<Vector2Int> desiredCells)
    {
        List<Vector2Int> cellsToUnload = new();

        foreach (Vector2Int cellCoord in loadedCells.Keys)
        {
            if (!desiredCells.Contains(cellCoord))
            {
                cellsToUnload.Add(cellCoord);
            }
        }

        foreach (Vector2Int cellCoord in cellsToUnload)
        {
            UnloadCell(cellCoord);
        }
    }

    private void UnloadCell(Vector2Int cellCoord)
    {
        if (!loadedCells.TryGetValue(cellCoord, out List<GameObject> resources))
        {
            return;
        }

        foreach (GameObject resource in resources)
        {
            if (resource != null)
            {
                Destroy(resource);
            }
        }

        loadedCells.Remove(cellCoord);

        if (worldFoliageManager != null)
        {
            worldFoliageManager.ClearCellFoliage(cellCoord);
        }
    }

    private bool IsBlocked(Vector3 pos)
    {
        return overlapCheckRadius > 0f &&
               Physics.CheckSphere(
                   pos,
                   overlapCheckRadius,
                   overlapCheckLayers,
                   QueryTriggerInteraction.Ignore
               );
    }

    private bool IsTooSteep(Vector3 normal)
    {
        return Vector3.Angle(normal, Vector3.up) > maxTerrainSlopeAngle;
    }

    private Quaternion GetResourceRotation(System.Random random, Vector3 normal)
    {
        float yRotation = (float)(random.NextDouble() * 360f);

        if (!alignToTerrainNormal)
        {
            return Quaternion.Euler(0f, yRotation, 0f);
        }

        return Quaternion.FromToRotation(Vector3.up, normal) *
               Quaternion.Euler(0f, yRotation, 0f);
    }

    private bool IsValidEntry(ResourceSpawnEntry entry)
    {
        return entry != null &&
               !string.IsNullOrWhiteSpace(entry.resourceSpawnId);
    }

    private bool ShouldSkipBecauseAlreadyHarvested(ResourceSpawnEntry entry, string id)
    {
        if (entry.resourcePrefab == null)
        {
            return false;
        }

        bool isResourceNode = entry.resourcePrefab.GetComponent<ResourceNodeInteractable>() != null;
        bool isCollectable = entry.resourcePrefab.GetComponent<CollectableInteractable>() != null;

        return (isResourceNode && worldResourceNodeManager?.IsDestroyed(id) == true) ||
               (isCollectable && worldCollectableInteractableManager?.IsCollected(id) == true);
    }

    private bool CanGenerate()
    {
        return playerTransform != null &&
               worldGenerationController != null;
    }
}
using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

public class WorldResourceGenerationController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private WorldGenerationController worldGenerationController;
    [SerializeField] private WorldResourceNodeManager worldResourceNodeManager;
    [SerializeField] private WorldCollectableInteractableManager worldCollectableInteractableManager;

    [Header("World Generation")]
    [SerializeField] private int activeCellRadius = 2;

    [Header("Update")]
    [SerializeField] private float updateInterval = 1f;

    [Header("Placement")]
    [SerializeField] private int maxPlacementAttemptsPerResource = 8;
    [SerializeField] private LayerMask overlapCheckLayers;
    [SerializeField] private float overlapCheckRadius = 1.25f;

    [Header("Terrain Placement")]
    [SerializeField] private bool rejectSteepTerrain = false;
    [SerializeField] private float maxTerrainSlopeAngle = 35f;
    [SerializeField] private float terrainNormalSampleDistance = 1f;
    [SerializeField] private bool alignToTerrainNormal = false;

    [Header("Optional NavMesh Filter")]
    [SerializeField] private bool useNavMeshPlacement = false;
    [SerializeField] private float navMeshSampleDistance = 5f;

    [Header("Hierarchy")]
    [SerializeField] private Transform spawnedResourceParent;

    [Header("Debug")]
    [SerializeField] private bool logCellLoading;
    [SerializeField] private bool logFailedPlacements;

    private readonly Dictionary<Vector2Int, List<GameObject>> loadedCells = new();

    private Vector2Int lastPlayerCell;
    private bool hasInitialized;
    private float updateTimer;

    private void Start()
    {
        ForceRefreshLoadedCells();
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

        foreach (Vector2Int cellCoord in desiredCells)
        {
            if (!loadedCells.ContainsKey(cellCoord))
            {
                LoadCell(cellCoord);
            }
        }

        UnloadCellsNotIn(desiredCells);
    }

    private HashSet<Vector2Int> GetDesiredCells(Vector2Int centerCell)
    {
        HashSet<Vector2Int> desiredCells = new();

        int radius = Mathf.Max(0, activeCellRadius);

        for (int x = -radius; x <= radius; x++)
        {
            for (int z = -radius; z <= radius; z++)
            {
                Vector2Int cellCoord = new Vector2Int(
                    centerCell.x + x,
                    centerCell.y + z
                );

                desiredCells.Add(cellCoord);
            }
        }

        return desiredCells;
    }

    private void LoadCell(Vector2Int cellCoord)
    {
        List<GameObject> spawnedInCell = new();
        loadedCells[cellCoord] = spawnedInCell;

        BiomeData biome = worldGenerationController.GetBiomeForCell(cellCoord);

        if (biome == null || biome.resourceSpawnEntries == null)
        {
            if (logCellLoading)
            {
                Debug.Log($"Loaded resource cell {cellCoord}, but no biome/resources were found.");
            }

            return;
        }

        if (logCellLoading)
        {
            Debug.Log($"Loading resource cell {cellCoord} / biome: {biome.displayName}");
        }

        foreach (ResourceSpawnEntry entry in biome.resourceSpawnEntries)
        {
            TryGenerateEntryInCell(
                entry,
                cellCoord,
                spawnedInCell
            );
        }
    }

    private void TryGenerateEntryInCell(
        ResourceSpawnEntry entry,
        Vector2Int cellCoord,
        List<GameObject> spawnedInCell
    )
    {
        if (!IsValidEntry(entry))
        {
            return;
        }

        System.Random random = worldGenerationController.CreateCellEntryRandom(
            cellCoord,
            entry.resourceSpawnId
        );

        double chanceRoll = random.NextDouble();

        if (chanceRoll > entry.cellSpawnChance)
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
                if (logFailedPlacements)
                {
                    Debug.Log($"Failed to place resource {entry.resourceSpawnId} in cell {cellCoord}");
                }

                continue;
            }

            Quaternion rotation = GetResourceRotation(random, terrainNormal);

            GameObject spawned = SpawnResource(
                entry,
                instanceId,
                cellCoord,
                spawnPosition,
                rotation
            );

            if (spawned != null)
            {
                spawnedInCell.Add(spawned);
            }
        }
    }

    private bool IsValidEntry(ResourceSpawnEntry entry)
    {
        if (entry == null)
        {
            return false;
        }

        if (entry.resourcePrefab == null)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(entry.resourceSpawnId))
        {
            return false;
        }

        if (entry.maxPerCell <= 0)
        {
            return false;
        }

        return true;
    }

    private bool ShouldSkipBecauseAlreadyHarvested(ResourceSpawnEntry entry, string instanceId)
    {
        if (entry == null || entry.resourcePrefab == null)
        {
            return true;
        }

        ResourceNodeInteractable nodePrefab =
            entry.resourcePrefab.GetComponent<ResourceNodeInteractable>();

        if (nodePrefab != null &&
            worldResourceNodeManager != null &&
            worldResourceNodeManager.IsDestroyed(instanceId))
        {
            return true;
        }

        CollectableInteractable collectablePrefab =
            entry.resourcePrefab.GetComponent<CollectableInteractable>();

        if (collectablePrefab != null &&
            worldCollectableInteractableManager != null &&
            worldCollectableInteractableManager.IsCollected(instanceId))
        {
            return true;
        }

        return false;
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

        float cellSize = worldGenerationController.CellSize;
        float halfCell = cellSize * 0.5f;

        float margin = Mathf.Clamp(
            entry.minDistanceFromCellEdge,
            0f,
            halfCell - 0.1f
        );

        Vector3 cellCenter = worldGenerationController.GetCellCenterWorldPosition(cellCoord);

        for (int attempt = 0; attempt < maxPlacementAttemptsPerResource; attempt++)
        {
            float localX = Mathf.Lerp(
                -halfCell + margin,
                halfCell - margin,
                (float)random.NextDouble()
            );

            float localZ = Mathf.Lerp(
                -halfCell + margin,
                halfCell - margin,
                (float)random.NextDouble()
            );

            Vector3 rawPosition = cellCenter + new Vector3(
                localX,
                0f,
                localZ
            );

            Vector3 candidate = worldGenerationController.GetPositionOnTerrain(rawPosition);
            terrainNormal = EstimateTerrainNormal(candidate);

            if (rejectSteepTerrain && IsTooSteep(terrainNormal))
            {
                continue;
            }

            if (useNavMeshPlacement)
            {
                if (!TryProjectToNavMesh(candidate, out candidate))
                {
                    continue;
                }

                terrainNormal = EstimateTerrainNormal(candidate);
            }

            candidate += Vector3.up * entry.groundOffset;

            if (IsBlocked(candidate))
            {
                continue;
            }

            spawnPosition = candidate;
            return true;
        }

        return false;
    }

    private bool TryProjectToNavMesh(Vector3 position, out Vector3 navMeshPosition)
    {
        navMeshPosition = position;

        if (!NavMesh.SamplePosition(
            position,
            out NavMeshHit hit,
            navMeshSampleDistance,
            NavMesh.AllAreas
        ))
        {
            return false;
        }

        navMeshPosition = hit.position;
        return true;
    }

    private Vector3 EstimateTerrainNormal(Vector3 worldPosition)
    {
        float sampleDistance = Mathf.Max(0.1f, terrainNormalSampleDistance);

        Vector3 center = worldGenerationController.GetPositionOnTerrain(worldPosition);

        Vector3 rightSamplePosition = worldPosition + Vector3.right * sampleDistance;
        Vector3 forwardSamplePosition = worldPosition + Vector3.forward * sampleDistance;

        Vector3 right = worldGenerationController.GetPositionOnTerrain(rightSamplePosition) - center;
        Vector3 forward = worldGenerationController.GetPositionOnTerrain(forwardSamplePosition) - center;

        Vector3 normal = Vector3.Cross(forward, right).normalized;

        if (normal.y < 0f)
        {
            normal = -normal;
        }

        if (normal == Vector3.zero)
        {
            normal = Vector3.up;
        }

        return normal;
    }

    private bool IsTooSteep(Vector3 terrainNormal)
    {
        float slopeAngle = Vector3.Angle(terrainNormal, Vector3.up);
        return slopeAngle > maxTerrainSlopeAngle;
    }

    private Quaternion GetResourceRotation(System.Random random, Vector3 terrainNormal)
    {
        float yaw = (float)(random.NextDouble() * 360f);

        Quaternion yawRotation = Quaternion.Euler(0f, yaw, 0f);

        if (!alignToTerrainNormal)
        {
            return yawRotation;
        }

        Quaternion slopeRotation = Quaternion.FromToRotation(Vector3.up, terrainNormal);

        return slopeRotation * yawRotation;
    }

    private GameObject SpawnResource(
        ResourceSpawnEntry entry,
        string instanceId,
        Vector2Int cellCoord,
        Vector3 position,
        Quaternion rotation
    )
    {
        GameObject spawned = Instantiate(
            entry.resourcePrefab,
            position,
            rotation,
            spawnedResourceParent
        );

        SpawnedWorldResource spawnedWorldResource =
            spawned.GetComponent<SpawnedWorldResource>();

        if (spawnedWorldResource == null)
        {
            spawnedWorldResource = spawned.AddComponent<SpawnedWorldResource>();
        }

        spawnedWorldResource.Initialize(
            instanceId,
            entry.resourceSpawnId,
            cellCoord
        );

        ResourceNodeInteractable resourceNode =
            spawned.GetComponent<ResourceNodeInteractable>();

        if (resourceNode != null)
        {
            resourceNode.InitializeRuntimeNode(instanceId);
        }

        CollectableInteractable collectable =
            spawned.GetComponent<CollectableInteractable>();

        if (collectable != null)
        {
            collectable.InitializeRuntimeCollectable(instanceId);
        }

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

        if (logCellLoading)
        {
            Debug.Log($"Unloaded resource cell {cellCoord}");
        }
    }

    private bool IsBlocked(Vector3 position)
    {
        if (overlapCheckRadius <= 0f)
        {
            return false;
        }

        return Physics.CheckSphere(
            position,
            overlapCheckRadius,
            overlapCheckLayers,
            QueryTriggerInteraction.Ignore
        );
    }

    private bool CanGenerate()
    {
        if (playerTransform == null)
        {
            return false;
        }

        if (worldGenerationController == null)
        {
            return false;
        }

        return true;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (activeCellRadius < 0)
        {
            activeCellRadius = 0;
        }

        if (updateInterval < 0.05f)
        {
            updateInterval = 0.05f;
        }

        if (maxPlacementAttemptsPerResource < 1)
        {
            maxPlacementAttemptsPerResource = 1;
        }

        if (overlapCheckRadius < 0f)
        {
            overlapCheckRadius = 0f;
        }

        if (navMeshSampleDistance < 0.1f)
        {
            navMeshSampleDistance = 0.1f;
        }

        if (terrainNormalSampleDistance < 0.1f)
        {
            terrainNormalSampleDistance = 0.1f;
        }

        if (maxTerrainSlopeAngle < 0f)
        {
            maxTerrainSlopeAngle = 0f;
        }

        if (maxTerrainSlopeAngle > 90f)
        {
            maxTerrainSlopeAngle = 90f;
        }
    }
#endif
}
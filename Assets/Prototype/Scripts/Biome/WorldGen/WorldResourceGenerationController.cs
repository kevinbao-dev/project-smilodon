using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

public class WorldResourceGenerationController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private Transform worldSpawnPoint;
    [SerializeField] private WorldGenerationController worldGenerationController;
    [SerializeField] private WorldResourceNodeManager worldResourceNodeManager;
    [SerializeField] private WorldCollectableInteractableManager worldCollectableInteractableManager;

    [Header("World Generation")]
    [SerializeField] private int worldSeed = 12345;
    [SerializeField] private float cellSize = 40f;
    [SerializeField] private int activeCellRadius = 2;

    [Header("Update")]
    [SerializeField] private float updateInterval = 1f;

    [Header("Placement")]
    [SerializeField] private int maxPlacementAttemptsPerResource = 8;
    [SerializeField] private float navMeshSampleDistance = 5f;
    [SerializeField] private LayerMask overlapCheckLayers;
    [SerializeField] private float overlapCheckRadius = 1.25f;

    [Header("Hierarchy")]
    [SerializeField] private Transform spawnedResourceParent;

    private readonly Dictionary<Vector2Int, List<GameObject>> loadedCells = new();
    private float updateTimer;

    private void Start()
    {
        RefreshLoadedCells();
    }

    private void Update()
    {
        updateTimer += Time.deltaTime;

        if (updateTimer >= updateInterval)
        {
            updateTimer = 0f;
            RefreshLoadedCells();
        }
    }

    private void RefreshLoadedCells()
    {
        if (playerTransform == null || worldSpawnPoint == null || worldGenerationController == null)
        {
            return;
        }

        Vector2Int playerCell = GetCellCoord(playerTransform.position);
        HashSet<Vector2Int> desiredCells = new();

        for (int x = -activeCellRadius; x <= activeCellRadius; x++)
        {
            for (int z = -activeCellRadius; z <= activeCellRadius; z++)
            {
                Vector2Int cellCoord = new Vector2Int(
                    playerCell.x + x,
                    playerCell.y + z
                );

                desiredCells.Add(cellCoord);

                if (!loadedCells.ContainsKey(cellCoord))
                {
                    LoadCell(cellCoord);
                }
            }
        }

        UnloadCellsNotIn(desiredCells);
    }

    private void LoadCell(Vector2Int cellCoord)
    {
        List<GameObject> spawnedInCell = new();
        loadedCells[cellCoord] = spawnedInCell;

        Vector3 cellCenter = GetCellCenterWorldPosition(cellCoord);
        BiomeData biome = worldGenerationController.GetBiomeAt(cellCenter);

        if (biome == null || biome.resourceSpawnEntries == null)
        {
            return;
        }

        foreach (ResourceSpawnEntry entry in biome.resourceSpawnEntries)
        {
            TryGenerateEntryInCell(biome, entry, cellCoord, spawnedInCell);
        }
    }

    private void TryGenerateEntryInCell(
        BiomeData biome,
        ResourceSpawnEntry entry,
        Vector2Int cellCoord,
        List<GameObject> spawnedInCell
    )
    {
        if (entry == null) return;
        if (entry.resourcePrefab == null) return;
        if (string.IsNullOrWhiteSpace(entry.resourceSpawnId)) return;
        if (entry.maxPerCell <= 0) return;

        System.Random random = CreateCellEntryRandom(cellCoord, entry.resourceSpawnId);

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
            string instanceId = GenerateInstanceId(cellCoord, entry.resourceSpawnId, i);

            if (ShouldSkipBecauseAlreadyHarvested(entry, instanceId))
            {
                continue;
            }

            if (!TryGetPositionInCell(entry, cellCoord, random, out Vector3 spawnPosition))
            {
                continue;
            }

            Quaternion rotation = Quaternion.Euler(
                0f,
                (float)(random.NextDouble() * 360f),
                0f
            );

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
        out Vector3 spawnPosition
    )
    {
        spawnPosition = Vector3.zero;

        float halfCell = cellSize * 0.5f;
        float margin = Mathf.Clamp(
            entry.minDistanceFromCellEdge,
            0f,
            halfCell - 0.1f
        );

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

            Vector3 rawPosition = GetCellCenterWorldPosition(cellCoord) + new Vector3(
                localX,
                0f,
                localZ
            );

            if (!NavMesh.SamplePosition(
                rawPosition,
                out NavMeshHit hit,
                navMeshSampleDistance,
                NavMesh.AllAreas
            ))
            {
                continue;
            }

            Vector3 candidate = hit.position + Vector3.up * entry.groundOffset;

            if (IsBlocked(candidate))
            {
                continue;
            }

            spawnPosition = candidate;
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

    private Vector2Int GetCellCoord(Vector3 worldPosition)
    {
        Vector3 offset = worldPosition - worldSpawnPoint.position;

        int cellX = Mathf.FloorToInt(offset.x / cellSize);
        int cellZ = Mathf.FloorToInt(offset.z / cellSize);

        return new Vector2Int(cellX, cellZ);
    }

    private Vector3 GetCellCenterWorldPosition(Vector2Int cellCoord)
    {
        return worldSpawnPoint.position + new Vector3(
            cellCoord.x * cellSize + cellSize * 0.5f,
            0f,
            cellCoord.y * cellSize + cellSize * 0.5f
        );
    }

    private string GenerateInstanceId(
        Vector2Int cellCoord,
        string resourceSpawnId,
        int index
    )
    {
        return $"resource_{worldSeed}_{cellCoord.x}_{cellCoord.y}_{resourceSpawnId}_{index}";
    }

    private System.Random CreateCellEntryRandom(Vector2Int cellCoord, string resourceSpawnId)
    {
        int hash = StableHash(
            worldSeed,
            cellCoord.x,
            cellCoord.y,
            resourceSpawnId
        );

        return new System.Random(hash);
    }

    private int StableHash(int seed, int x, int z, string id)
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
}
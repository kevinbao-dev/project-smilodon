using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

public struct TerrainGenerationResult
{
    public Mesh mesh;
    public Material[] materials;
}

public class WorldTerrainGenerationController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private WorldGenerationController worldGenerationController;
    [SerializeField] private GameObject syntyWaterPrefab;

    [Header("Terrain Cell")]
    [SerializeField] private WorldTerrainCell terrainCellPrefab;
    [SerializeField] private Transform terrainCellParent;

    [Header("Generation Settings")]
    [SerializeField] private int activeCellRadius = 3;
    [SerializeField] private int verticesPerLine = 16;
    [SerializeField] private float textureScale = 10f;
    [SerializeField] private float updateInterval = 0.1f;

    [Header("Streaming Safety")]
    [Tooltip("Cells around the player that load immediately instead of being queued. 1 = 3x3 safety area.")]
    [SerializeField] private int immediateSafetyRadius = 1;

    [Tooltip("Extra cells kept loaded beyond activeCellRadius before unloading. Helps prevent edge gaps.")]
    [SerializeField] private int unloadBufferRadius = 1;

    [Header("Streaming Performance")]
    [SerializeField] private int maxCellsLoadedPerFrame = 1;
    [SerializeField] private bool logCellStreaming = false;

    [Header("Biome Blending")]
    [SerializeField] private bool useVertexColors = true;
    [SerializeField] private float biomeColorBlendRadius = 25f;
    [SerializeField] private float biomeHeightBlendRadius = 10f;

    public event Action OnTerrainCellsChanged;

    private readonly Dictionary<Vector2Int, WorldTerrainCell> loadedCells = new();

    private readonly Queue<Vector2Int> pendingCellsToLoad = new();
    private readonly HashSet<Vector2Int> pendingCellsSet = new();

    private HashSet<Vector2Int> currentDesiredCells = new();

    private Vector2Int lastPlayerCell;
    private bool hasInitialized;
    private float updateTimer;

    private Coroutine loadCellsCoroutine;
    private bool terrainChangedDuringQueue;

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
        if (playerTransform == null || worldGenerationController == null)
        {
            return;
        }

        lastPlayerCell = worldGenerationController.GetCellCoord(playerTransform.position);
        hasInitialized = true;

        RefreshLoadedCells(lastPlayerCell);
    }

    private void RefreshLoadedCellsIfNeeded()
    {
        if (playerTransform == null || worldGenerationController == null)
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
        HashSet<Vector2Int> unloadSafeCells = GetUnloadSafeCells(playerCell);

        currentDesiredCells = desiredCells;

        bool changedThisRefresh = false;

        // ----------------------------------------------------
        // Critical safety pass:
        // Load a solid bubble around the player immediately.
        // This prevents the player from crossing into an unloaded
        // neighboring cell while the outer ring streams in.
        // ----------------------------------------------------
        if (LoadImmediateSafetyCells(playerCell))
        {
            changedThisRefresh = true;
        }

        // ----------------------------------------------------
        // Lazy unload:
        // Do not unload immediately outside active radius.
        // Keep an extra buffer ring so terrain does not disappear
        // aggressively behind or beside the player.
        // ----------------------------------------------------
        if (UnloadCellsNotIn(unloadSafeCells))
        {
            changedThisRefresh = true;
        }

        // ----------------------------------------------------
        // Queue remaining active cells nearest-to-farthest.
        // These are non-critical outer cells and can stream in.
        // ----------------------------------------------------
        QueueMissingDesiredCellsNearestFirst(playerCell, desiredCells);

        if (pendingCellsToLoad.Count > 0)
        {
            terrainChangedDuringQueue = terrainChangedDuringQueue || changedThisRefresh;

            if (loadCellsCoroutine == null)
            {
                loadCellsCoroutine = StartCoroutine(ProcessPendingCellLoads());
            }

            return;
        }

        if (changedThisRefresh)
        {
            OnTerrainCellsChanged?.Invoke();
        }
    }

    private bool LoadImmediateSafetyCells(Vector2Int playerCell)
    {
        bool changed = false;
        int radius = Mathf.Max(0, immediateSafetyRadius);

        for (int x = -radius; x <= radius; x++)
        {
            for (int z = -radius; z <= radius; z++)
            {
                Vector2Int cellCoord = new Vector2Int(
                    playerCell.x + x,
                    playerCell.y + z
                );

                if (loadedCells.ContainsKey(cellCoord))
                {
                    continue;
                }

                if (pendingCellsSet.Contains(cellCoord))
                {
                    RemovePendingCell(cellCoord);
                }

                LoadCell(cellCoord);
                changed = true;

                if (logCellStreaming)
                {
                    Debug.Log($"Immediately loaded safety terrain cell {cellCoord}");
                }
            }
        }

        return changed;
    }

    private void QueueMissingDesiredCellsNearestFirst(
        Vector2Int playerCell,
        HashSet<Vector2Int> desiredCells
    )
    {
        List<Vector2Int> cellsToQueue = new();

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

            cellsToQueue.Add(cellCoord);
        }

        cellsToQueue.Sort((a, b) =>
        {
            int distanceA = Mathf.Abs(a.x - playerCell.x) + Mathf.Abs(a.y - playerCell.y);
            int distanceB = Mathf.Abs(b.x - playerCell.x) + Mathf.Abs(b.y - playerCell.y);

            return distanceA.CompareTo(distanceB);
        });

        foreach (Vector2Int cellCoord in cellsToQueue)
        {
            pendingCellsToLoad.Enqueue(cellCoord);
            pendingCellsSet.Add(cellCoord);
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
                terrainChangedDuringQueue = true;
                loadedThisFrame++;

                if (logCellStreaming)
                {
                    Debug.Log($"Queued loaded terrain cell {cellCoord}");
                }
            }

            yield return null;
        }

        loadCellsCoroutine = null;

        if (terrainChangedDuringQueue)
        {
            terrainChangedDuringQueue = false;
            OnTerrainCellsChanged?.Invoke();
        }
    }

    private void RemovePendingCell(Vector2Int cellCoord)
    {
        if (!pendingCellsSet.Contains(cellCoord))
        {
            return;
        }

        pendingCellsSet.Remove(cellCoord);

        Queue<Vector2Int> rebuiltQueue = new();

        while (pendingCellsToLoad.Count > 0)
        {
            Vector2Int queuedCell = pendingCellsToLoad.Dequeue();

            if (queuedCell != cellCoord)
            {
                rebuiltQueue.Enqueue(queuedCell);
            }
        }

        while (rebuiltQueue.Count > 0)
        {
            pendingCellsToLoad.Enqueue(rebuiltQueue.Dequeue());
        }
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

    private HashSet<Vector2Int> GetUnloadSafeCells(Vector2Int centerCell)
    {
        HashSet<Vector2Int> unloadSafeCells = new();

        int radius = Mathf.Max(0, activeCellRadius + unloadBufferRadius);

        for (int x = -radius; x <= radius; x++)
        {
            for (int z = -radius; z <= radius; z++)
            {
                unloadSafeCells.Add(new Vector2Int(centerCell.x + x, centerCell.y + z));
            }
        }

        return unloadSafeCells;
    }

    private void LoadCell(Vector2Int cellCoord)
    {
        Vector3 cellOrigin = worldGenerationController.GetCellOriginWorldPosition(cellCoord);
        BiomeData biome = worldGenerationController.GetBiomeForCell(cellCoord);

        TerrainGenerationResult result = GenerateTerrainMesh(cellCoord, biome);

        WorldTerrainCell terrainCell = Instantiate(
            terrainCellPrefab,
            cellOrigin,
            Quaternion.identity,
            terrainCellParent
        );

        terrainCell.Initialize(
            cellCoord,
            biome,
            result.mesh,
            result.materials,
            biome != null ? biome.groundColor : Color.magenta
        );

        if (syntyWaterPrefab != null)
        {
            Vector3 cellCenter = worldGenerationController.GetCellCenterWorldPosition(cellCoord);

            Vector3 waterPos = new Vector3(
                cellCenter.x,
                worldGenerationController.GlobalWaterLevel,
                cellCenter.z
            );

            Instantiate(syntyWaterPrefab, waterPos, Quaternion.identity, terrainCell.transform);
        }

        loadedCells.Add(cellCoord, terrainCell);
    }

    private TerrainGenerationResult GenerateTerrainMesh(Vector2Int cellCoord, BiomeData biome)
    {
        float cellSize = worldGenerationController.CellSize;
        int vertexCount = verticesPerLine + 1;

        Vector3[] vertices = new Vector3[vertexCount * vertexCount];
        Vector2[] uvs = new Vector2[vertices.Length];
        Color[] colors = new Color[vertices.Length];

        Vector3 cellOrigin = worldGenerationController.GetCellOriginWorldPosition(cellCoord);

        for (int z = 0; z < vertexCount; z++)
        {
            for (int x = 0; x < vertexCount; x++)
            {
                float localX = (x / (float)verticesPerLine) * cellSize;
                float localZ = (z / (float)verticesPerLine) * cellSize;

                float worldX = cellOrigin.x + localX;
                float worldZ = cellOrigin.z + localZ;

                Vector3 worldPos = new Vector3(worldX, 0f, worldZ);

                float height = worldGenerationController.GetTerrainHeightBlendedAt(
                    worldPos,
                    biomeHeightBlendRadius
                );

                int index = z * vertexCount + x;

                vertices[index] = new Vector3(localX, height, localZ);
                uvs[index] = new Vector2(worldX / textureScale, worldZ / textureScale);

                colors[index] = worldGenerationController.GetTerrainColorBlendedAt(
                    worldPos,
                    biomeColorBlendRadius
                );
            }
        }

        Dictionary<Material, List<int>> subMeshTriangles = new();

        for (int z = 0; z < verticesPerLine; z++)
        {
            for (int x = 0; x < verticesPerLine; x++)
            {
                float localX = (x / (float)verticesPerLine) * cellSize;
                float localZ = (z / (float)verticesPerLine) * cellSize;

                Vector3 worldPos = new Vector3(
                    cellOrigin.x + localX,
                    0f,
                    cellOrigin.z + localZ
                );

                BiomeData quadBiome = worldGenerationController.GetBiomeAt(worldPos);
                Material mat = GetStableMaterial(cellCoord, x, z, worldPos, quadBiome);

                if (mat == null)
                {
                    mat = quadBiome != null ? quadBiome.groundMaterial : null;
                }

                if (mat == null)
                {
                    continue;
                }

                if (!subMeshTriangles.ContainsKey(mat))
                {
                    subMeshTriangles[mat] = new List<int>();
                }

                int bl = z * vertexCount + x;
                int tl = bl + vertexCount;
                int tr = tl + 1;
                int br = bl + 1;

                subMeshTriangles[mat].AddRange(new[] { bl, tl, tr, bl, tr, br });
            }
        }

        Mesh mesh = new Mesh
        {
            subMeshCount = subMeshTriangles.Count
        };

        mesh.vertices = vertices;
        mesh.uv = uvs;

        if (useVertexColors)
        {
            mesh.colors = colors;
        }

        int subMeshIndex = 0;
        List<Material> finalMaterials = new();

        foreach (KeyValuePair<Material, List<int>> kvp in subMeshTriangles)
        {
            mesh.SetTriangles(kvp.Value, subMeshIndex);
            finalMaterials.Add(kvp.Key);
            subMeshIndex++;
        }

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        return new TerrainGenerationResult
        {
            mesh = mesh,
            materials = finalMaterials.ToArray()
        };
    }

    private Material GetStableMaterial(
        Vector2Int cell,
        int x,
        int z,
        Vector3 worldPos,
        BiomeData biome
    )
    {
        if (worldGenerationController != null && biome != null && biome.riverBankMaterial != null)
        {
            float distanceToRiver = worldGenerationController.GetDistanceToRiverCenter(worldPos);
            float sandyBankWidth = 0.12f;

            if (distanceToRiver < sandyBankWidth)
            {
                return biome.riverBankMaterial;
            }
        }

        if (biome == null || biome.weightedMaterials == null || biome.weightedMaterials.Length == 0)
        {
            return biome != null ? biome.groundMaterial : null;
        }

        float worldX = cell.x * verticesPerLine + x;
        float worldZ = cell.y * verticesPerLine + z;

        float noise = Mathf.PerlinNoise(worldX * 0.05f, worldZ * 0.05f);

        int seed = worldGenerationController.StableHash(
            worldGenerationController.WorldSeed,
            cell.x + x,
            cell.y + z,
            "mat_blob"
        );

        float randomVariation = (float)new System.Random(seed).NextDouble();
        float finalRoll = noise * 0.7f + randomVariation * 0.3f;

        float totalWeight = 0f;

        foreach (var item in biome.weightedMaterials)
        {
            totalWeight += Mathf.Max(0f, item.probability);
        }

        if (totalWeight <= 0f)
        {
            return biome.groundMaterial;
        }

        float cumulative = 0f;

        foreach (var item in biome.weightedMaterials)
        {
            cumulative += Mathf.Max(0f, item.probability) / totalWeight;

            if (finalRoll <= cumulative)
            {
                return item.material;
            }
        }

        return biome.weightedMaterials[0].material;
    }

    private bool UnloadCellsNotIn(HashSet<Vector2Int> cellsToKeep)
    {
        List<Vector2Int> toUnload = new();

        foreach (Vector2Int coord in loadedCells.Keys)
        {
            if (!cellsToKeep.Contains(coord))
            {
                toUnload.Add(coord);
            }
        }

        foreach (Vector2Int coord in toUnload)
        {
            Destroy(loadedCells[coord].gameObject);
            loadedCells.Remove(coord);
        }

        return toUnload.Count > 0;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (activeCellRadius < 0)
        {
            activeCellRadius = 0;
        }

        if (immediateSafetyRadius < 0)
        {
            immediateSafetyRadius = 0;
        }

        if (unloadBufferRadius < 0)
        {
            unloadBufferRadius = 0;
        }

        if (maxCellsLoadedPerFrame < 1)
        {
            maxCellsLoadedPerFrame = 1;
        }

        if (updateInterval <= 0f)
        {
            updateInterval = 0.1f;
        }

        if (verticesPerLine < 1)
        {
            verticesPerLine = 1;
        }

        if (textureScale <= 0f)
        {
            textureScale = 1f;
        }
    }
#endif
}
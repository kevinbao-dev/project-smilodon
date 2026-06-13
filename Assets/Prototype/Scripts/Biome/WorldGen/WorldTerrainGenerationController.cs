using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;
using System.Diagnostics;
using Unity.Jobs; 
using System.Threading.Tasks;

public struct TerrainGenerationResult
{
    public Mesh mesh;
    public Texture2D controlMap0;
    public Texture2D controlMap1;
}

public struct BakeCollisionMeshJob : IJob
{
    public int meshInstanceId;
    public void Execute()
    {
        Physics.BakeMesh(meshInstanceId, false);
    }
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

    [Header("Terrain Splat Mapping")]
    [SerializeField] private TerrainSplatMapSettings terrainSplatMapSettings;
    [SerializeField] private WorldTerrainSplatmapBuilder splatmapBuilder;

    [Header("Generation Settings")]
    [SerializeField] private int activeCellRadius = 3;
    [SerializeField] private int verticesPerLine = 32;
    [SerializeField] private float textureScale = 10f;
    [SerializeField] private float updateInterval = 0.1f;

    [Header("Streaming Safety")]
    [SerializeField] private int immediateSafetyRadius = 1;
    [SerializeField] private int unloadBufferRadius = 1;

    [Header("Streaming Performance")]
    [SerializeField] private int maxCellsLoadedPerFrame = 1;
    [SerializeField] private int maxTerrainCellsDestroyedPerFrame = 1;
    [SerializeField] private float biomeHeightBlendRadius = 10f;

    [Header("Time Slicing Settings")]
    [SerializeField] private float maxMillisecondsPerFrame = 4.0f;

    [Header("Diagnostics")]
    [SerializeField] private bool enableDiagnostics = false;
    
    private HashSet<Vector2Int> currentlyLoadingCells = new HashSet<Vector2Int>();
    private Queue<WorldTerrainCell> terrainCellPool = new Queue<WorldTerrainCell>();

    public event Action OnTerrainCellsChanged;
    public Dictionary<Vector2Int, TerrainGenerationResult> CellTerrainData { get; private set; } = new();
    private readonly Dictionary<Vector2Int, WorldTerrainCell> loadedCells = new();

    private readonly Queue<Vector2Int> pendingCellsToLoad = new();
    private readonly HashSet<Vector2Int> pendingCellsSet = new();

    private readonly Queue<WorldTerrainCell> pendingTerrainCellsToDestroy = new();

    private HashSet<Vector2Int> currentDesiredCells = new();
    private Vector2Int lastPlayerCell;
    private bool hasInitialized;
    private float updateTimer;
    private Coroutine loadCellsCoroutine;
    private bool terrainChangedDuringQueue;
    private bool terrainChangedDuringDestroyQueue;
    public float BiomeHeightBlendRadius => biomeHeightBlendRadius;

    private void Awake() { EnsureSplatmapBuilder(); }
    private void Start() { ForceRefreshLoadedCells(); }

    private void Update()
    {
        ProcessPendingTerrainCellDestroys();
        updateTimer += Time.deltaTime;
        if (updateTimer < updateInterval) return;
        updateTimer = 0f;
        RefreshLoadedCellsIfNeeded();
    }

    private void LogDebug(string message)
    {
        if (enableDiagnostics) UnityEngine.Debug.Log($"[TerrainProfiler] {message}");
    }

    public void ForceRefreshLoadedCells()
    {
        if (playerTransform == null || worldGenerationController == null) return;
        lastPlayerCell = worldGenerationController.GetCellCoord(playerTransform.position);
        hasInitialized = true;
        RefreshLoadedCells(lastPlayerCell);
    }

    private void RefreshLoadedCellsIfNeeded()
    {
        if (playerTransform == null || worldGenerationController == null) return;
        Vector2Int playerCell = worldGenerationController.GetCellCoord(playerTransform.position);
        if (hasInitialized && playerCell == lastPlayerCell) return;
        lastPlayerCell = playerCell;
        hasInitialized = true;
        RefreshLoadedCells(playerCell);
    }

    private void RefreshLoadedCells(Vector2Int playerCell)
    {
        HashSet<Vector2Int> desiredCells = GetDesiredCells(playerCell);
        HashSet<Vector2Int> unloadSafeCells = GetUnloadSafeCells(playerCell);
        currentDesiredCells = desiredCells;

        bool changedThisRefresh = LoadImmediateSafetyCells(playerCell) || UnloadCellsNotIn(unloadSafeCells);
        QueueMissingDesiredCellsNearestFirst(playerCell, desiredCells);

        if (pendingCellsToLoad.Count > 0)
        {
            terrainChangedDuringQueue = terrainChangedDuringQueue || changedThisRefresh;
            if (loadCellsCoroutine == null) loadCellsCoroutine = StartCoroutine(ProcessPendingCellLoads());
            return;
        }

        if (changedThisRefresh) OnTerrainCellsChanged?.Invoke();
    }

    private bool LoadImmediateSafetyCells(Vector2Int playerCell)
    {
        bool changed = false;
        int radius = Mathf.Max(0, immediateSafetyRadius);

        for (int x = -radius; x <= radius; x++)
        {
            for (int z = -radius; z <= radius; z++)
            {
                Vector2Int cellCoord = new Vector2Int(playerCell.x + x, playerCell.y + z);
                if (loadedCells.ContainsKey(cellCoord)) continue;
                if (pendingCellsSet.Contains(cellCoord)) RemovePendingCell(cellCoord);
                LoadCell(cellCoord);
                changed = true;
            }
        }
        return changed;
    }

    private void QueueMissingDesiredCellsNearestFirst(Vector2Int playerCell, HashSet<Vector2Int> desiredCells)
    {
        List<Vector2Int> cellsToQueue = new();
        foreach (Vector2Int cellCoord in desiredCells)
        {
            if (loadedCells.ContainsKey(cellCoord) || pendingCellsSet.Contains(cellCoord)) continue;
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
        Stopwatch queueSw = null;
        if (enableDiagnostics) queueSw = new Stopwatch();

        while (pendingCellsToLoad.Count > 0)
        {
            if (enableDiagnostics) queueSw.Restart();

            int loadedThisFrame = 0;
            int maxThisFrame = Mathf.Max(1, maxCellsLoadedPerFrame);

            while (pendingCellsToLoad.Count > 0 && loadedThisFrame < maxThisFrame)
            {
                Vector2Int cellCoord = pendingCellsToLoad.Dequeue();
                pendingCellsSet.Remove(cellCoord);

                if (!currentDesiredCells.Contains(cellCoord) || loadedCells.ContainsKey(cellCoord)) continue;

                LoadCell(cellCoord);
                terrainChangedDuringQueue = true;
                loadedThisFrame++;
            }

            if (enableDiagnostics)
            {
                queueSw.Stop();
                if (queueSw.Elapsed.TotalMilliseconds > 5.0) 
                {
                    LogDebug($"Processed {loadedThisFrame} pending loads in {queueSw.Elapsed.TotalMilliseconds:F2} ms");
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
        if (!pendingCellsSet.Contains(cellCoord)) return;
        pendingCellsSet.Remove(cellCoord);

        Queue<Vector2Int> rebuiltQueue = new();
        while (pendingCellsToLoad.Count > 0)
        {
            Vector2Int queuedCell = pendingCellsToLoad.Dequeue();
            if (queuedCell != cellCoord) rebuiltQueue.Enqueue(queuedCell);
        }

        while (rebuiltQueue.Count > 0) pendingCellsToLoad.Enqueue(rebuiltQueue.Dequeue());
    }

    private HashSet<Vector2Int> GetDesiredCells(Vector2Int centerCell)
    {
        HashSet<Vector2Int> desiredCells = new();
        int radius = Mathf.Max(0, activeCellRadius);
        for (int x = -radius; x <= radius; x++)
            for (int z = -radius; z <= radius; z++)
                desiredCells.Add(new Vector2Int(centerCell.x + x, centerCell.y + z));
        return desiredCells;
    }

    private HashSet<Vector2Int> GetUnloadSafeCells(Vector2Int centerCell)
    {
        HashSet<Vector2Int> unloadSafeCells = new();
        int radius = Mathf.Max(0, activeCellRadius + unloadBufferRadius);
        for (int x = -radius; x <= radius; x++)
            for (int z = -radius; z <= radius; z++)
                unloadSafeCells.Add(new Vector2Int(centerCell.x + x, centerCell.y + z));
        return unloadSafeCells;
    }

    private WorldTerrainCell GetTerrainCellFromPool(Vector3 position)
    {
        if (terrainCellPool.Count > 0)
        {
            WorldTerrainCell cell = terrainCellPool.Dequeue();
            cell.transform.position = position;
            cell.gameObject.SetActive(true);
            return cell;
        }
        return Instantiate(terrainCellPrefab, position, Quaternion.identity, terrainCellParent);
    }

    private void ReturnTerrainCellToPool(WorldTerrainCell cell)
    {
        if (cell != null)
        {
            cell.gameObject.SetActive(false);
            terrainCellPool.Enqueue(cell);
        }
    }

    private void LoadCell(Vector2Int cellCoord)
    {
        if (worldGenerationController == null || terrainCellPrefab == null) return;
        if (loadedCells.ContainsKey(cellCoord) || currentlyLoadingCells.Contains(cellCoord)) return;

        currentlyLoadingCells.Add(cellCoord);
        StartCoroutine(LoadCellRoutine(cellCoord));
    }

    private IEnumerator LoadCellRoutine(Vector2Int cellCoord)
    {
        EnsureSplatmapBuilder();
        Stopwatch cellStepTimer = new Stopwatch();
        
        // 1. POI Fetching
        cellStepTimer.Start();
        Vector3 cellCenter = worldGenerationController.GetCellCenterWorldPosition(cellCoord);
        float searchRadius = 150f + worldGenerationController.CellSize;
        List<POIPlacement> cellPOIs = worldGenerationController.GetPOIsNearPosition(cellCenter, searchRadius);
        cellStepTimer.Stop();
        LogDebug($"Cell {cellCoord} [1/4] POI Fetch: {cellStepTimer.Elapsed.TotalMilliseconds:F2} ms");

        // 2. Mesh Gen
        Mesh generatedMesh = null;
        yield return StartCoroutine(GenerateTerrainMeshRoutine(cellCoord, cellPOIs, result => generatedMesh = result));

        // 2.5 Start Async Physics Bake
        BakeCollisionMeshJob bakeJob = new BakeCollisionMeshJob { meshInstanceId = generatedMesh.GetInstanceID() };
        JobHandle physicsBakeHandle = bakeJob.Schedule();
        yield return null;

        // 3. Splatmaps
        cellStepTimer.Restart();
        WorldTerrainSplatmapResult splatResult = default;
        Vector3 cellOrigin = worldGenerationController.GetCellOriginWorldPosition(cellCoord);

        yield return StartCoroutine(splatmapBuilder.BuildSplatMapsRoutine(
            cellOrigin,
            worldGenerationController.CellSize,
            (pos) => 
            {
                BiomeData b = worldGenerationController.GetBiomeAt(pos);
                return object.ReferenceEquals(b, null) ? 1 : b.terrainSplatLayerIndex; 
            },
            (pos) => worldGenerationController.GetDistanceToRiverCenter(pos),
            worldGenerationController.BeachWidth,
            (x, z) => worldGenerationController.GetTerrainHeightWithPOIsAt(new Vector3(x, 0f, z), biomeHeightBlendRadius, cellPOIs),
            result => splatResult = result
        ));

        cellStepTimer.Stop();
        LogDebug($"Cell {cellCoord} [3/4] Splatmap Gen Async: {cellStepTimer.Elapsed.TotalMilliseconds:F2} ms");

        TerrainGenerationResult result = new TerrainGenerationResult
        {
            mesh = generatedMesh,
            controlMap0 = splatResult.controlMap0,
            controlMap1 = splatResult.controlMap1
        };
        CellTerrainData[cellCoord] = result;

        while (!physicsBakeHandle.IsCompleted)
        {
            yield return null;
        }
        physicsBakeHandle.Complete();

        // 4. Pool Initialization
        cellStepTimer.Restart();
        BiomeData biome = worldGenerationController.GetBiomeForCell(cellCoord);

        WorldTerrainCell terrainCell = GetTerrainCellFromPool(cellOrigin);
        Material terrainMaterial = terrainSplatMapSettings != null ? terrainSplatMapSettings.TerrainSplatMaterial : null;

        terrainCell.Initialize(
            cellCoord,
            biome,
            result.mesh,
            terrainMaterial,
            result.controlMap0,
            result.controlMap1,
            biome != null ? biome.groundColor : Color.magenta
        );

        if (syntyWaterPrefab != null && terrainCell.transform.childCount == 0)
        {
            Vector3 waterPos = new Vector3(cellCenter.x, worldGenerationController.GlobalWaterLevel, cellCenter.z);
            Instantiate(syntyWaterPrefab, waterPos, Quaternion.identity, terrainCell.transform);
        }
        
        cellStepTimer.Stop();
        LogDebug($"Cell {cellCoord} [4/4] Unity Pooled Init: {cellStepTimer.Elapsed.TotalMilliseconds:F2} ms");

        loadedCells.Add(cellCoord, terrainCell);
        currentlyLoadingCells.Remove(cellCoord);
    }

    private IEnumerator GenerateTerrainMeshRoutine(Vector2Int cellCoord, List<POIPlacement> cellPOIs, Action<Mesh> onComplete)
    {
        Stopwatch meshSw = null;
        if (enableDiagnostics) meshSw = Stopwatch.StartNew();

        float cellSize = worldGenerationController.CellSize;
        int safeVerticesPerLine = Mathf.Max(1, verticesPerLine);
        int vertexCount = safeVerticesPerLine + 1;

        Vector3[] vertices = new Vector3[vertexCount * vertexCount];
        Vector2[] uvs = new Vector2[vertices.Length];
        int[] triangles = new int[safeVerticesPerLine * safeVerticesPerLine * 6];

        Vector3 cellOrigin = worldGenerationController.GetCellOriginWorldPosition(cellCoord);
        float blendRadius = biomeHeightBlendRadius; 

        Task meshTask = Task.Run(() =>
        {
            int cacheSize = vertexCount + 2; 
            BiomeData[,] biomeCache = new BiomeData[cacheSize, cacheSize];

            for (int cz = 0; cz < cacheSize; cz++)
            {
                for (int cx = 0; cx < cacheSize; cx++)
                {
                    float localX = ((cx - 1) / (float)safeVerticesPerLine) * cellSize;
                    float localZ = ((cz - 1) / (float)safeVerticesPerLine) * cellSize;
                    Vector3 worldPos = new Vector3(cellOrigin.x + localX, 0f, cellOrigin.z + localZ);
                    
                    biomeCache[cx, cz] = worldGenerationController.GetBiomeAt(worldPos);
                }
            }

            for (int z = 0; z < vertexCount; z++)
            {
                for (int x = 0; x < vertexCount; x++)
                {
                    float localX = (x / (float)safeVerticesPerLine) * cellSize;
                    float localZ = (z / (float)safeVerticesPerLine) * cellSize;
                    float worldX = cellOrigin.x + localX;
                    float worldZ = cellOrigin.z + localZ;
                    Vector3 worldPos = new Vector3(worldX, 0f, worldZ);

                    BiomeData c = biomeCache[x + 1, z + 1];
                    BiomeData l = biomeCache[x, z + 1];
                    BiomeData r = biomeCache[x + 2, z + 1];
                    BiomeData b = biomeCache[x + 1, z];
                    BiomeData f = biomeCache[x + 1, z + 2];

                    float height = worldGenerationController.GetTerrainHeightWithPOIsAt(
                        worldPos, blendRadius, cellPOIs, c, l, r, f, b
                    );

                    int index = z * vertexCount + x;
                    vertices[index] = new Vector3(localX, height, localZ);
                    uvs[index] = new Vector2(x / (float)safeVerticesPerLine, z / (float)safeVerticesPerLine);
                }
            }

            int triangleIndex = 0;
            for (int z = 0; z < safeVerticesPerLine; z++)
            {
                for (int x = 0; x < safeVerticesPerLine; x++)
                {
                    int bl = z * vertexCount + x;
                    int tl = bl + vertexCount;
                    int tr = tl + 1;
                    int br = bl + 1;

                    triangles[triangleIndex++] = bl;
                    triangles[triangleIndex++] = tl;
                    triangles[triangleIndex++] = tr;
                    triangles[triangleIndex++] = bl;
                    triangles[triangleIndex++] = tr;
                    triangles[triangleIndex++] = br;
                }
            }
        });

        yield return new WaitUntil(() => meshTask.IsCompleted);

        if (meshTask.IsFaulted)
        {
            LogDebug($"Mesh Thread crashed: {meshTask.Exception}");
            yield break;
        }

        Mesh mesh = new Mesh
        {
            name = $"Terrain Mesh {cellCoord.x}, {cellCoord.y}"
        };

        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        if (enableDiagnostics)
        {
            meshSw.Stop();
            LogDebug($"Cell {cellCoord} [2/4] Mesh Task + Main Thread Init: {meshSw.Elapsed.TotalMilliseconds:F2} ms");
        }

        onComplete?.Invoke(mesh);
    }

    private BiomeData GetBiomeAtWorldPosition(Vector3 worldPosition) { return worldGenerationController.GetBiomeAt(worldPosition); }

    private bool UnloadCellsNotIn(HashSet<Vector2Int> cellsToKeep)
    {
        List<Vector2Int> toUnload = new();
        foreach (Vector2Int coord in loadedCells.Keys)
        {
            if (!cellsToKeep.Contains(coord)) toUnload.Add(coord);
        }
        foreach (Vector2Int coord in toUnload) QueueTerrainCellDestroy(coord);
        return toUnload.Count > 0;
    }

    private void QueueTerrainCellDestroy(Vector2Int cellCoord)
    {
        if (!loadedCells.TryGetValue(cellCoord, out WorldTerrainCell terrainCell)) return;
        loadedCells.Remove(cellCoord);
        CellTerrainData.Remove(cellCoord);
        if (terrainCell != null)
        {
            pendingTerrainCellsToDestroy.Enqueue(terrainCell);
            terrainChangedDuringDestroyQueue = true;
        }
    }

    private void ProcessPendingTerrainCellDestroys()
    {
        int destroyedThisFrame = 0;
        int maxThisFrame = Mathf.Max(1, maxTerrainCellsDestroyedPerFrame);
        if (pendingTerrainCellsToDestroy.Count == 0) return;

        Stopwatch destroyTimer = Stopwatch.StartNew();
        while (pendingTerrainCellsToDestroy.Count > 0 && destroyedThisFrame < maxThisFrame)
        {
            WorldTerrainCell terrainCell = pendingTerrainCellsToDestroy.Dequeue();
            ReturnTerrainCellToPool(terrainCell);
            destroyedThisFrame++;
        }
        destroyTimer.Stop();

        if (destroyedThisFrame > 0) LogDebug($"Returned {destroyedThisFrame} cell(s) to pool in {destroyTimer.Elapsed.TotalMilliseconds:F2} ms");
        if (pendingTerrainCellsToDestroy.Count == 0 && terrainChangedDuringDestroyQueue)
        {
            terrainChangedDuringDestroyQueue = false;
            OnTerrainCellsChanged?.Invoke();
        }
    }

    private void EnsureSplatmapBuilder()
    {
        if (splatmapBuilder == null) splatmapBuilder = GetComponent<WorldTerrainSplatmapBuilder>();
        if (splatmapBuilder == null) splatmapBuilder = gameObject.AddComponent<WorldTerrainSplatmapBuilder>();
        splatmapBuilder.SetSettings(terrainSplatMapSettings);
    }
}
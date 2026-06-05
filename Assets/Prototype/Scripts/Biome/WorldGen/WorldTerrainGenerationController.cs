using UnityEngine;
using System.Collections.Generic;
using System;

public class WorldTerrainGenerationController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private WorldGenerationController worldGenerationController;

    [Header("Terrain Cell")]
    [SerializeField] private WorldTerrainCell terrainCellPrefab;
    [SerializeField] private Transform terrainCellParent;

    [Header("Generation Settings")]
    [SerializeField] private int activeCellRadius = 3;
    [SerializeField] private int verticesPerLine = 16;

    [Header("Update")]
    [SerializeField] private float updateInterval = 0.5f;

    [Header("Debug")]
    [SerializeField] private bool logCellLoading;

    [Header("Biome Blending")]
    [SerializeField] private bool useVertexColors = true;
    [SerializeField] private float biomeColorBlendRadius = 25f;
    [SerializeField] private float biomeHeightBlendRadius = 10f;
    [SerializeField] private Material terrainVertexColorMaterial;

    [Header("Player Spawn Safety")]
    [SerializeField] private bool snapPlayerToTerrainOnStart = true;
    [SerializeField] private float playerSpawnYOffset = 1f;

    private readonly Dictionary<Vector2Int, WorldTerrainCell> loadedCells = new();

    public event Action OnTerrainCellsChanged;

    private Vector2Int lastPlayerCell;
    private bool hasInitialized;
    private float updateTimer;

    private void Start()
    {
        ForceRefreshLoadedCells();

        if (snapPlayerToTerrainOnStart)
        {
            SnapPlayerToTerrain();
        }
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

    private void SnapPlayerToTerrain()
    {
        if (playerTransform == null || worldGenerationController == null)
        {
            return;
        }

        Vector3 currentPosition = playerTransform.position;
        Vector3 terrainPosition = worldGenerationController.GetPositionOnTerrain(currentPosition);

        playerTransform.position = new Vector3(
            currentPosition.x,
            terrainPosition.y + playerSpawnYOffset,
            currentPosition.z
        );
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
        bool changed = false;

        HashSet<Vector2Int> desiredCells = GetDesiredCells(playerCell);

        foreach (Vector2Int cellCoord in desiredCells)
        {
            if (!loadedCells.ContainsKey(cellCoord))
            {
                LoadCell(cellCoord);
                changed = true;
            }
        }

        if (UnloadCellsNotIn(desiredCells))
        {
            changed = true;
        }

        if (changed)
        {
            OnTerrainCellsChanged?.Invoke();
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
        if (terrainCellPrefab == null)
        {
            Debug.LogWarning("WorldTerrainGenerationController has no terrain cell prefab assigned.");
            return;
        }

        Vector3 cellOrigin = worldGenerationController.GetCellOriginWorldPosition(cellCoord);
        BiomeData biome = worldGenerationController.GetBiomeForCell(cellCoord);

        Mesh mesh = GenerateTerrainMesh(cellCoord);

        WorldTerrainCell terrainCell = Instantiate(
            terrainCellPrefab,
            cellOrigin,
            Quaternion.identity,
            terrainCellParent
        );

        Material material = terrainVertexColorMaterial != null
            ? terrainVertexColorMaterial
            : biome != null
                ? biome.groundMaterial
                : null;
        Color color = biome != null ? biome.groundColor : Color.magenta;

        terrainCell.Initialize(
            cellCoord,
            biome,
            mesh,
            material,
            color
        );

        loadedCells.Add(cellCoord, terrainCell);

        if (logCellLoading)
        {
            Debug.Log($"Loaded terrain cell {cellCoord} / biome: {(biome != null ? biome.displayName : "None")}");
        }
    }

    private Mesh GenerateTerrainMesh(Vector2Int cellCoord)
    {
        float cellSize = worldGenerationController.CellSize;

        int safeVerticesPerLine = Mathf.Max(1, verticesPerLine);
        int vertexCount = safeVerticesPerLine + 1;

        Vector3[] vertices = new Vector3[vertexCount * vertexCount];
        Vector2[] uvs = new Vector2[vertices.Length];
        Color[] colors = new Color[vertices.Length];
        int[] triangles = new int[safeVerticesPerLine * safeVerticesPerLine * 6];

        Vector3 cellOrigin = worldGenerationController.GetCellOriginWorldPosition(cellCoord);

        int vertexIndex = 0;

        for (int z = 0; z < vertexCount; z++)
        {
            for (int x = 0; x < vertexCount; x++)
            {
                float percentX = x / (float)safeVerticesPerLine;
                float percentZ = z / (float)safeVerticesPerLine;

                float localX = percentX * cellSize;
                float localZ = percentZ * cellSize;

                float worldX = cellOrigin.x + localX;
                float worldZ = cellOrigin.z + localZ;

                Vector3 worldPosition = new Vector3(worldX, 0f, worldZ);

                float height = worldGenerationController.GetTerrainHeightBlendedAt(
                    worldPosition,
                    biomeHeightBlendRadius
                );

                Color vertexColor = useVertexColors
                    ? worldGenerationController.GetTerrainColorBlendedAt(
                        worldPosition,
                        biomeColorBlendRadius
                    )
                    : worldGenerationController.GetTerrainColorAt(worldPosition);

                vertices[vertexIndex] = new Vector3(
                    localX,
                    height,
                    localZ
                );

                uvs[vertexIndex] = new Vector2(percentX, percentZ);
                colors[vertexIndex] = vertexColor;

                vertexIndex++;
            }
        }

        int triangleIndex = 0;

        for (int z = 0; z < safeVerticesPerLine; z++)
        {
            for (int x = 0; x < safeVerticesPerLine; x++)
            {
                int bottomLeft = z * vertexCount + x;
                int bottomRight = bottomLeft + 1;
                int topLeft = bottomLeft + vertexCount;
                int topRight = topLeft + 1;

                triangles[triangleIndex] = bottomLeft;
                triangles[triangleIndex + 1] = topLeft;
                triangles[triangleIndex + 2] = topRight;

                triangles[triangleIndex + 3] = bottomLeft;
                triangles[triangleIndex + 4] = topRight;
                triangles[triangleIndex + 5] = bottomRight;

                triangleIndex += 6;
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = $"Terrain Mesh {cellCoord.x}, {cellCoord.y}";

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uvs;
        mesh.colors = colors;

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        return mesh;
    }

    private bool UnloadCellsNotIn(HashSet<Vector2Int> desiredCells)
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

        return cellsToUnload.Count > 0;
    }

    private void UnloadCell(Vector2Int cellCoord)
    {
        if (!loadedCells.TryGetValue(cellCoord, out WorldTerrainCell cell))
        {
            return;
        }

        if (cell != null)
        {
            Destroy(cell.gameObject);
        }

        loadedCells.Remove(cellCoord);

        if (logCellLoading)
        {
            Debug.Log($"Unloaded terrain cell {cellCoord}");
        }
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

        if (verticesPerLine < 1)
        {
            verticesPerLine = 1;
        }

        if (updateInterval < 0.05f)
        {
            updateInterval = 0.05f;
        }
    }
#endif
}
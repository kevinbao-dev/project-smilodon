using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

public class WorldFoliageManagerV2 : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private WorldGenerationController worldGen;
    [SerializeField] private WorldTerrainGenerationController terrainGen;

    [Header("Foliage Types")]
    [SerializeField] private List<FoliageTypeData> foliageTypes = new();

    [Header("Streaming")]
    [SerializeField] private int activeCellRadius = 2;
    [SerializeField] private int unloadBufferRadius = 1;
    [SerializeField] private float updateInterval = 0.25f;
    [SerializeField] private int maxCellsGeneratedPerFrame = 1;

    private struct FoliageInstanceData
    {
        public Matrix4x4 objectToWorld;
        public Vector4 color;
    }

    private class CellTypeBuffer
    {
        public ComputeBuffer instanceBuffer;
        public ComputeBuffer argsBuffer;
        public int instanceCount;
        public Bounds bounds;

        public void Release()
        {
            instanceBuffer?.Release();
            argsBuffer?.Release();
            instanceBuffer = null;
            argsBuffer = null;
        }
    }

    private class CellFoliageData
    {
        public readonly Dictionary<int, CellTypeBuffer> buffersByType = new();
        public void Release()
        {
            foreach (var buffer in buffersByType.Values)
                buffer.Release();
            buffersByType.Clear();
        }
    }

    private readonly Dictionary<Vector2Int, CellFoliageData> loadedCells = new();
    private readonly HashSet<Vector2Int> loadingCells = new();
    private readonly Queue<Vector2Int> pendingGenerateQueue = new();
    private readonly HashSet<Vector2Int> pendingGenerateSet = new();

    private readonly Dictionary<int, MaterialPropertyBlock> propertyBlocks = new();

    private Vector2Int lastPlayerCell = new Vector2Int(int.MinValue, int.MinValue);
    private Coroutine generateQueueRoutine;

    private void Start()
    {
        StartCoroutine(StreamingRoutine());
    }

    private void Update()
    {
        Render();
    }

    private IEnumerator StreamingRoutine()
    {
        while (true)
        {
            if (playerTransform != null && worldGen != null)
            {
                Vector2Int currentCell = worldGen.GetCellCoord(playerTransform.position);
                if (currentCell != lastPlayerCell)
                {
                    RefreshStreaming(currentCell);
                    lastPlayerCell = currentCell;
                }
            }
            yield return new WaitForSeconds(updateInterval);
        }
    }

    private void RefreshStreaming(Vector2Int centerCell)
    {
        UnloadFarCells(centerCell);
        QueueMissingCells(centerCell);

        if (generateQueueRoutine == null)
            generateQueueRoutine = StartCoroutine(ProcessGenerateQueue());
    }

    private void UnloadFarCells(Vector2Int centerCell)
    {
        List<Vector2Int> toUnload = new();
        int unloadRadius = activeCellRadius + unloadBufferRadius;

        foreach (var kvp in loadedCells)
        {
            Vector2Int cell = kvp.Key;
            if (Mathf.Abs(cell.x - centerCell.x) > unloadRadius || Mathf.Abs(cell.y - centerCell.y) > unloadRadius)
            {
                toUnload.Add(cell);
            }
        }

        foreach (Vector2Int cell in toUnload)
        {
            loadedCells[cell].Release();
            loadedCells.Remove(cell);
        }
    }

    private void QueueMissingCells(Vector2Int centerCell)
    {
        List<Vector2Int> cells = new();

        for (int x = -activeCellRadius; x <= activeCellRadius; x++)
        {
            for (int z = -activeCellRadius; z <= activeCellRadius; z++)
            {
                Vector2Int cell = new Vector2Int(centerCell.x + x, centerCell.y + z);
                if (loadedCells.ContainsKey(cell) || loadingCells.Contains(cell) || pendingGenerateSet.Contains(cell)) 
                    continue;

                cells.Add(cell);
            }
        }

        cells.Sort((a, b) =>
        {
            int da = Mathf.Abs(a.x - centerCell.x) + Mathf.Abs(a.y - centerCell.y);
            int db = Mathf.Abs(b.x - centerCell.x) + Mathf.Abs(b.y - centerCell.y);
            return da.CompareTo(db);
        });

        foreach (Vector2Int cell in cells)
        {
            pendingGenerateQueue.Enqueue(cell);
            pendingGenerateSet.Add(cell);
        }
    }

    private IEnumerator ProcessGenerateQueue()
    {
        while (pendingGenerateQueue.Count > 0)
        {
            int generatedThisFrame = 0;
            while (pendingGenerateQueue.Count > 0 && generatedThisFrame < maxCellsGeneratedPerFrame)
            {
                Vector2Int cell = pendingGenerateQueue.Dequeue();
                pendingGenerateSet.Remove(cell);

                if (!loadedCells.ContainsKey(cell) && !loadingCells.Contains(cell))
                {
                    StartCoroutine(GenerateCellRoutine(cell));
                    generatedThisFrame++;
                }
            }
            yield return null;
        }
        generateQueueRoutine = null;
    }

    private IEnumerator GenerateCellRoutine(Vector2Int cellCoord)
    {
        loadingCells.Add(cellCoord);

        while (terrainGen == null || !terrainGen.CellTerrainData.ContainsKey(cellCoord))
            yield return null;

        CellFoliageData cellData = new CellFoliageData();
        float minHeight = float.MaxValue;
        float maxHeight = float.MinValue;

        for (int typeIndex = 0; typeIndex < foliageTypes.Count; typeIndex++)
        {
            FoliageTypeData type = foliageTypes[typeIndex];
            if (type == null || type.material == null) continue;

            Mesh mesh = type.mesh != null ? type.mesh : GrassCrossMeshGenerator.Create();
            type.mesh = mesh;

            List<FoliageInstanceData> instances = GenerateInstancesForType(cellCoord, type, typeIndex, ref minHeight, ref maxHeight);

            if (instances.Count == 0) continue;

            CellTypeBuffer buffer = CreateBuffer(mesh, instances, cellCoord, minHeight, maxHeight);
            cellData.buffersByType[typeIndex] = buffer;
        }

        loadedCells[cellCoord] = cellData;
        loadingCells.Remove(cellCoord);
    }


    private int GetFoliageSeed(Vector2Int cellCoord, int typeIndex)
    {
        unchecked
        {
            int hash = 17;
            hash = hash * 31 + cellCoord.x;
            hash = hash * 31 + cellCoord.y;
            hash = hash * 31 + typeIndex;
            hash = hash * 31 + 918273;
            return hash;
        }
    }

    private List<FoliageInstanceData> GenerateInstancesForType(Vector2Int cellCoord, FoliageTypeData type, int typeIndex, ref float minH, ref float maxH)
    {
        List<FoliageInstanceData> instances = new();
        float cellSize = worldGen.CellSize;
        Vector3 cellOrigin = worldGen.GetCellOriginWorldPosition(cellCoord);

        int seed = GetFoliageSeed(cellCoord, typeIndex);
        System.Random prng = new System.Random(seed);

        float spacing = Mathf.Max(0.25f, type.spacing);

        for (float localX = 0f; localX < cellSize; localX += spacing)
        {
            for (float localZ = 0f; localZ < cellSize; localZ += spacing)
            {
                if ((float)prng.NextDouble() > type.spawnChance) continue;

                float jitterX = ((float)prng.NextDouble() - 0.5f) * spacing;
                float jitterZ = ((float)prng.NextDouble() - 0.5f) * spacing;

                Vector3 rawPos = new Vector3(cellOrigin.x + localX + jitterX, 0f, cellOrigin.z + localZ + jitterZ);

                if (!terrainGen.TryGetCachedSurface(cellCoord, rawPos, out float height, out Vector3 normal)) continue;

                bool isUnderWater = height <= worldGen.GlobalWaterLevel;
                if (isUnderWater && !type.allowUnderWater) continue;
                if (normal.y < type.minNormalY) continue;

                if (height < minH) minH = height;
                if (height > maxH) maxH = height;

                Vector3 pos = new Vector3(rawPos.x, height, rawPos.z) + normal * type.groundOffset;
                Quaternion rot = Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0f, (float)prng.NextDouble() * 360f, 0f);

                float widthScale = Mathf.Lerp(type.widthScaleRange.x, type.widthScaleRange.y, (float)prng.NextDouble());
                float heightScale = Mathf.Lerp(type.heightScaleRange.x, type.heightScaleRange.y, (float)prng.NextDouble());
                Vector3 scale = new Vector3(widthScale, heightScale, widthScale);

                Color biomeColor = GetBiomeFoliageColor(pos);
                Color finalColor = Color.Lerp(type.tint, biomeColor, type.biomeColorStrength);

                instances.Add(new FoliageInstanceData { objectToWorld = Matrix4x4.TRS(pos, rot, scale), color = finalColor });
            }
        }
        return instances;
    }

    private Color GetBiomeFoliageColor(Vector3 worldPos)
    {
        BiomeData biome = worldGen.GetBiomeAt(worldPos);
        if (biome == null) return Color.white;

        Color c = biome.groundColor;
        c.a = 1f;
        return c;
    }

    private CellTypeBuffer CreateBuffer(Mesh mesh, List<FoliageInstanceData> instances, Vector2Int cellCoord, float minHeight, float maxHeight)
    {
        CellTypeBuffer buffer = new CellTypeBuffer();
        buffer.instanceCount = instances.Count;

        int stride = sizeof(float) * 20; // 4x4 matrix (16) + color (4)
        buffer.instanceBuffer = new ComputeBuffer(buffer.instanceCount, stride);
        buffer.instanceBuffer.SetData(instances);

        uint[] args = new uint[5] { mesh.GetIndexCount(0), (uint)buffer.instanceCount, mesh.GetIndexStart(0), mesh.GetBaseVertex(0), 0 };
        buffer.argsBuffer = new ComputeBuffer(1, args.Length * sizeof(uint), ComputeBufferType.IndirectArguments);
        buffer.argsBuffer.SetData(args);

        // Optimized Bounds: Fit tightly to the cell's actual height variance
        Vector3 center = worldGen.GetCellCenterWorldPosition(cellCoord);
        center.y = (minHeight + maxHeight) / 2f;
        float size = worldGen.CellSize;
        float heightVariance = Mathf.Max(10f, (maxHeight - minHeight) + 10f);

        buffer.bounds = new Bounds(center, new Vector3(size + 5f, heightVariance, size + 5f));
        return buffer;
    }

    private void Render()
    {
        if (playerTransform == null) return;

        foreach (var cellKvp in loadedCells)
        {
            foreach (var typeKvp in cellKvp.Value.buffersByType)
            {
                int typeIndex = typeKvp.Key;
                CellTypeBuffer buffer = typeKvp.Value;
                FoliageTypeData type = foliageTypes[typeIndex];

                MaterialPropertyBlock block = GetPropertyBlock(typeIndex);
                block.SetBuffer("_FoliageInstanceData", buffer.instanceBuffer);
                block.SetVector("_PlayerPosition", playerTransform.position);
                block.SetFloat("_FadeStartDistance", type.fadeStartDistance);
                block.SetFloat("_FadeEndDistance", type.fadeEndDistance);

                Graphics.DrawMeshInstancedIndirect(
                    type.mesh,
                    0,
                    type.material,
                    buffer.bounds,
                    buffer.argsBuffer,
                    0,
                    block,
                    UnityEngine.Rendering.ShadowCastingMode.Off,
                    true,
                    gameObject.layer
                );
            }
        }
    }

    private MaterialPropertyBlock GetPropertyBlock(int typeIndex)
    {
        if (!propertyBlocks.TryGetValue(typeIndex, out MaterialPropertyBlock block))
        {
            block = new MaterialPropertyBlock();
            propertyBlocks[typeIndex] = block;
        }
        return block;
    }

    private void OnDestroy()
    {
        foreach (var cell in loadedCells.Values) cell.Release();
        loadedCells.Clear();
    }
}
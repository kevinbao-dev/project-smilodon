using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

[System.Serializable]
public class FoliageType
{
    public string name;
    public Mesh mesh;
    public Material material;

    [Header("Rendering")]
    public ShadowCastingMode shadowCastingMode = ShadowCastingMode.Off;
    public bool receiveShadows = false;
}

public class WorldFoliageManager : MonoBehaviour
{
    private const int MaxInstancesPerBatch = 1023;

    [Header("References")]
    [Tooltip("The camera used for frustum and distance culling. Defaults to Camera.main if left empty.")]
    [SerializeField] private Camera mainCamera;

    [Tooltip("Required to get the physical bounds of each cell for culling.")]
    [SerializeField] private WorldGenerationController worldGenController;

    [Header("Foliage Definitions")]
    [SerializeField] private List<FoliageType> foliageTypes = new();

    [Header("Culling")]
    [SerializeField] private float maxFoliageDrawDistance = 80f;

    [Tooltip("Expands cell bounds vertically so foliage does not disappear on uneven terrain.")]
    [SerializeField] private float verticalBoundsPadding = 500f;

    // CellCoord -> FoliageTypeIndex -> Matrices
    private readonly Dictionary<Vector2Int, Dictionary<int, List<Matrix4x4>>> cellData = new();

    // Reusable buffer to avoid allocations every frame.
    private readonly Matrix4x4[] batchBuffer = new Matrix4x4[MaxInstancesPerBatch];

    private void Awake()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        PrepareMaterials();
    }

    private void PrepareMaterials()
    {
        for (int i = 0; i < foliageTypes.Count; i++)
        {
            FoliageType foliageType = foliageTypes[i];

            if (foliageType == null || foliageType.material == null)
            {
                continue;
            }

            foliageType.material.enableInstancing = true;
        }
    }

    public void AddFoliage(
        int typeIndex,
        Vector2Int cellCoord,
        Vector3 position,
        Quaternion rotation,
        Vector3 scale)
    {
        if (!IsValidTypeIndex(typeIndex))
        {
            return;
        }

        if (!cellData.TryGetValue(cellCoord, out Dictionary<int, List<Matrix4x4>> foliageByType))
        {
            foliageByType = new Dictionary<int, List<Matrix4x4>>();
            cellData[cellCoord] = foliageByType;
        }

        if (!foliageByType.TryGetValue(typeIndex, out List<Matrix4x4> matrices))
        {
            matrices = new List<Matrix4x4>();
            foliageByType[typeIndex] = matrices;
        }

        matrices.Add(Matrix4x4.TRS(position, rotation, scale));
    }

    public void ClearCellFoliage(Vector2Int cellCoord)
    {
        cellData.Remove(cellCoord);
    }

    public void ClearAllFoliage()
    {
        cellData.Clear();
    }

    private void LateUpdate()
    {
        if (mainCamera == null || worldGenController == null)
        {
            return;
        }

        Plane[] cameraFrustum = GeometryUtility.CalculateFrustumPlanes(mainCamera);
        Vector3 cameraPosition = mainCamera.transform.position;
        float maxSqrDistance = maxFoliageDrawDistance * maxFoliageDrawDistance;

        foreach (KeyValuePair<Vector2Int, Dictionary<int, List<Matrix4x4>>> cellEntry in cellData)
        {
            Vector2Int cellCoord = cellEntry.Key;

            Bounds cellBounds = worldGenController.GetCellBounds(cellCoord);
            cellBounds.Expand(new Vector3(0f, verticalBoundsPadding, 0f));

            if (IsCellTooFar(cellBounds, cameraPosition, maxSqrDistance))
            {
                continue;
            }

            if (!GeometryUtility.TestPlanesAABB(cameraFrustum, cellBounds))
            {
                continue;
            }

            DrawCellFoliage(cellEntry.Value);
        }
    }

    private bool IsCellTooFar(Bounds cellBounds, Vector3 cameraPosition, float maxSqrDistance)
    {
        Vector3 closestPoint = cellBounds.ClosestPoint(cameraPosition);
        float sqrDistance = (closestPoint - cameraPosition).sqrMagnitude;

        return sqrDistance > maxSqrDistance;
    }

    private void DrawCellFoliage(Dictionary<int, List<Matrix4x4>> foliageByType)
    {
        foreach (KeyValuePair<int, List<Matrix4x4>> foliageEntry in foliageByType)
        {
            int typeIndex = foliageEntry.Key;

            if (!IsValidTypeIndex(typeIndex))
            {
                continue;
            }

            FoliageType config = foliageTypes[typeIndex];

            if (config == null || config.mesh == null || config.material == null)
            {
                continue;
            }

            DrawBatches(config, foliageEntry.Value);
        }
    }

    private void DrawBatches(FoliageType config, List<Matrix4x4> matrices)
    {
        if (matrices == null || matrices.Count == 0)
        {
            return;
        }

        for (int startIndex = 0; startIndex < matrices.Count; startIndex += MaxInstancesPerBatch)
        {
            int count = Mathf.Min(MaxInstancesPerBatch, matrices.Count - startIndex);

            for (int i = 0; i < count; i++)
            {
                batchBuffer[i] = matrices[startIndex + i];
            }

            Graphics.DrawMeshInstanced(
                config.mesh,
                0,
                config.material,
                batchBuffer,
                count,
                null,
                config.shadowCastingMode,
                config.receiveShadows,
                gameObject.layer
            );
        }
    }

    private bool IsValidTypeIndex(int typeIndex)
    {
        return typeIndex >= 0 && typeIndex < foliageTypes.Count;
    }
}
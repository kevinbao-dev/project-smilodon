using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class WorldPOIGenerationController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private WorldGenerationController worldGenerationController;
    [SerializeField] private WorldPOILayoutProvider poiLayoutProvider;
    [SerializeField] private LayerMask terrainLayerMask;
    [SerializeField] private Transform spawnedPOIParent;

    [Header("Streaming Settings")]
    [SerializeField] private int activeCellRadius = 2;
    [SerializeField] private int unloadBufferRadius = 1;
    [SerializeField] private float updateInterval = 0.5f;

    private Dictionary<GameObject, Queue<GameObject>> poiPools = new Dictionary<GameObject, Queue<GameObject>>();

    private struct SpawnedPOI
    {
        public string InstanceId;
        public GameObject Instance;
        public GameObject Prefab;
        public bool CanPool;
    }

    private Dictionary<Vector2Int, List<SpawnedPOI>> spawnedPOIs = new Dictionary<Vector2Int, List<SpawnedPOI>>();
    private HashSet<Vector2Int> currentlyLoadingCells = new HashSet<Vector2Int>();
    private Vector2Int lastPlayerCell = new Vector2Int(-999, -999);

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
                if (!spawnedPOIs.ContainsKey(cell) && !currentlyLoadingCells.Contains(cell))
                {
                    cellsToLoad.Add(cell);
                }
            }
        }

        foreach (var cell in cellsToLoad)
        {
            StartCoroutine(GenerateCellPOIsRoutine(cell));
        }

        List<Vector2Int> cellsToUnload = new List<Vector2Int>();
        int unloadRange = activeCellRadius + unloadBufferRadius;

        foreach (var cell in spawnedPOIs.Keys)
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

    private IEnumerator GenerateCellPOIsRoutine(Vector2Int cellCoord)
    {
        currentlyLoadingCells.Add(cellCoord);

        // ==========================================
        // THE MASTER PROBE IS DEAD. 
        // We no longer wait for physics to bake.
        // ==========================================

        // Ask the Layout Provider for the architectural blueprint of this cell
        IReadOnlyList<POIPlacement> placements = poiLayoutProvider.GetPOIsForCell(cellCoord);
        List<SpawnedPOI> cellObjects = new List<SpawnedPOI>();

        foreach (POIPlacement placement in placements)
        {
            if (placement.poiData.prefab == null) continue;

            Vector3 spawnPos = placement.position;
            
            // 1. Math-based Height & Normal Check
            spawnPos = worldGenerationController.GetPositionOnTerrain(spawnPos);
            Vector3 terrainNormal = worldGenerationController.GetMathematicalNormal(spawnPos);
            
            Quaternion spawnRot = placement.rotation;
            if (placement.poiData.alignToTerrainNormal)
            {
                // 2. Align to the mathematical normal instead of raycast hit
                spawnRot = Quaternion.FromToRotation(Vector3.up, terrainNormal) * spawnRot;
            }

            GameObject obj = GetPOIFromPool(placement.poiData.prefab, spawnPos, spawnRot);
            
            cellObjects.Add(new SpawnedPOI 
            { 
                InstanceId = placement.instanceId,
                Instance = obj, 
                Prefab = placement.poiData.prefab,
                CanPool = placement.poiData.canPool
            });
        }

        spawnedPOIs[cellCoord] = cellObjects;
        currentlyLoadingCells.Remove(cellCoord);
        
        yield break; // Keep the yield break since it's still an IEnumerator
    }

    private void UnloadCell(Vector2Int cellCoord)
    {   
        if (spawnedPOIs.TryGetValue(cellCoord, out List<SpawnedPOI> items))
        {
            foreach (var item in items)
            {
                if (item.Instance != null)
                {
                    if (item.CanPool)
                    {
                        ReturnPOIToPool(item.Prefab, item.Instance);
                    }
                    else
                    {
                        Destroy(item.Instance); // Destroy unique/major POIs entirely
                    }
                }
            }
            spawnedPOIs.Remove(cellCoord);
        }
    }

    private GameObject GetPOIFromPool(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (!poiPools.ContainsKey(prefab))
        {
            poiPools[prefab] = new Queue<GameObject>();
        }

        if (poiPools[prefab].Count > 0)
        {
            GameObject obj = poiPools[prefab].Dequeue();
            obj.transform.SetPositionAndRotation(position, rotation);
            obj.SetActive(true);
            return obj;
        }

        return Instantiate(prefab, position, rotation, spawnedPOIParent);
    }

    private void ReturnPOIToPool(GameObject prefab, GameObject instance)
    {
        instance.SetActive(false); 
        
        if (!poiPools.ContainsKey(prefab))
        {
            poiPools[prefab] = new Queue<GameObject>();
        }
        
        poiPools[prefab].Enqueue(instance);
    }
}
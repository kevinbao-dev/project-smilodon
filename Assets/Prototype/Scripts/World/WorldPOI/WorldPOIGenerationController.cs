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
        // THE MASTER PROBE: Wait for the terrain collider to bake!
        // (Identical safety net to your resource controller)
        // ==========================================
        Vector3 cellCenter = worldGenerationController.GetCellCenterWorldPosition(cellCoord);
        Vector3 probeStart = new Vector3(cellCenter.x + 0.1f, 2000f, cellCenter.z + 0.1f);
        int maxRetries = 25; // 5 seconds max

        while (!Physics.Raycast(probeStart, Vector3.down, 4000f, terrainLayerMask) && maxRetries > 0)
        {
            yield return new WaitForSeconds(0.2f);
            maxRetries--;
        }

        if (maxRetries <= 0) 
        {
            Debug.LogWarning($"POI Cell {cellCoord} failed terrain probe. Will retry later.");
            currentlyLoadingCells.Remove(cellCoord);
            yield break; 
        }
        // ==========================================

        // Ask the Layout Provider for the architectural blueprint of this cell
        IReadOnlyList<POIPlacement> placements = poiLayoutProvider.GetPOIsForCell(cellCoord);
        List<SpawnedPOI> cellObjects = new List<SpawnedPOI>();

        foreach (POIPlacement placement in placements)
        {
            if (placement.poiData.prefab == null) continue;

            // Optional: Raycast down exactly at the placement position to snap perfectly to the baked mesh
            Vector3 spawnPos = placement.position;
            Vector3 rayStart = new Vector3(spawnPos.x, 2000f, spawnPos.z);
            
            if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, 4000f, terrainLayerMask))
            {
                spawnPos.y = hit.point.y; // Snap to the actual physical mesh height
                
                Quaternion spawnRot = placement.rotation;
                if (placement.poiData.alignToTerrainNormal)
                {
                    spawnRot = Quaternion.FromToRotation(Vector3.up, hit.normal) * spawnRot;
                }

                GameObject obj = GetPOIFromPool(placement.poiData.prefab, spawnPos, spawnRot);
                
                // If you have a POI base script, initialize it here with the instanceId
                // e.g., if (obj.TryGetComponent(out POIInteractable poiBase)) poiBase.Initialize(placement.instanceId);

                cellObjects.Add(new SpawnedPOI 
                { 
                    InstanceId = placement.instanceId,
                    Instance = obj, 
                    Prefab = placement.poiData.prefab,
                    CanPool = placement.poiData.canPool
                });
            }
        }

        spawnedPOIs[cellCoord] = cellObjects;
        currentlyLoadingCells.Remove(cellCoord);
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
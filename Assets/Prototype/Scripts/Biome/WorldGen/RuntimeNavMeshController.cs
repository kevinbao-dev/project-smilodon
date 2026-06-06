using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using System.Collections;

[RequireComponent(typeof(NavMeshSurface))]
public class RuntimeNavMeshController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WorldTerrainGenerationController terrainGenerationController;
    [SerializeField] private NavMeshSurface navMeshSurface;

    [Header("Build Settings")]
    [SerializeField] private bool buildOnStart = true;
    [SerializeField] private bool rebuildWhenTerrainChanges = true;

    [Tooltip("Increase this if terrain/resource streaming still causes small spikes.")]
    [SerializeField] private float rebuildDelay = 0.75f;

    [Tooltip("Prevents rapid repeated rebuilds when crossing cell boundaries.")]
    [SerializeField] private float minimumSecondsBetweenBuilds = 0.75f;

    [Header("Async Rebuild")]
    [SerializeField] private bool useAsyncRebuild = true;

    [Header("Debug")]
    [SerializeField] private bool logBuilds = true;

    private Coroutine rebuildCoroutine;
    private bool isBuilding;
    private bool rebuildRequestedWhileBuilding;
    private float lastBuildTime = -999f;

    private void Awake()
    {
        if (navMeshSurface == null)
        {
            navMeshSurface = GetComponent<NavMeshSurface>();
        }
    }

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
        if (buildOnStart)
        {
            RequestRebuild();
        }
    }

    private void HandleTerrainCellsChanged()
    {
        if (!rebuildWhenTerrainChanges)
        {
            return;
        }

        RequestRebuild();
    }

    public void RequestRebuild()
    {
        if (isBuilding)
        {
            rebuildRequestedWhileBuilding = true;
            return;
        }

        if (rebuildCoroutine != null)
        {
            StopCoroutine(rebuildCoroutine);
        }

        rebuildCoroutine = StartCoroutine(RebuildAfterDelay());
    }

    private IEnumerator RebuildAfterDelay()
    {
        float secondsSinceLastBuild = Time.time - lastBuildTime;
        float minimumWait = Mathf.Max(0f, minimumSecondsBetweenBuilds - secondsSinceLastBuild);
        float waitTime = Mathf.Max(rebuildDelay, minimumWait);

        yield return new WaitForSeconds(waitTime);
        yield return new WaitForEndOfFrame();

        if (useAsyncRebuild)
        {
            yield return RebuildNavMeshAsync();
        }
        else
        {
            RebuildNavMeshBlocking();
        }

        rebuildCoroutine = null;
    }

    private IEnumerator RebuildNavMeshAsync()
    {
        if (navMeshSurface == null)
        {
            Debug.LogWarning("RuntimeNavMeshController has no NavMeshSurface assigned.");
            yield break;
        }

        isBuilding = true;
        rebuildRequestedWhileBuilding = false;

        if (navMeshSurface.navMeshData == null)
        {
            navMeshSurface.BuildNavMesh();
            lastBuildTime = Time.time;

            if (logBuilds)
            {
                Debug.Log("Runtime NavMesh built for first time.");
            }

            isBuilding = false;
            yield break;
        }

        AsyncOperation operation = navMeshSurface.UpdateNavMesh(navMeshSurface.navMeshData);

        while (!operation.isDone)
        {
            yield return null;
        }

        lastBuildTime = Time.time;

        if (logBuilds)
        {
            Debug.Log("Runtime NavMesh updated async.");
        }

        isBuilding = false;

        if (rebuildRequestedWhileBuilding)
        {
            RequestRebuild();
        }
    }

    private void RebuildNavMeshBlocking()
    {
        if (navMeshSurface == null)
        {
            Debug.LogWarning("RuntimeNavMeshController has no NavMeshSurface assigned.");
            return;
        }

        isBuilding = true;
        rebuildRequestedWhileBuilding = false;

        navMeshSurface.BuildNavMesh();
        lastBuildTime = Time.time;

        if (logBuilds)
        {
            Debug.Log("Runtime NavMesh rebuilt blocking.");
        }

        isBuilding = false;

        if (rebuildRequestedWhileBuilding)
        {
            RequestRebuild();
        }
    }
}
using UnityEngine;

public class SpawnedWorldResource : MonoBehaviour
{
    public string InstanceId { get; private set; }
    public string ResourceSpawnId { get; private set; }
    public Vector2Int CellCoord { get; private set; }

    public void Initialize(string instanceId, string resourceSpawnId, Vector2Int cellCoord)
    {
        InstanceId = instanceId;
        ResourceSpawnId = resourceSpawnId;
        CellCoord = cellCoord;
    }
}
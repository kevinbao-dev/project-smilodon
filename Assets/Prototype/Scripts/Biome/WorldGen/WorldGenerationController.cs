using UnityEngine;

public class WorldGenerationController : MonoBehaviour
{
    [Header("World Origin")]
    [SerializeField] private Transform spawnPoint;

    [Header("Biome Zones")]
    [SerializeField] private BiomeZone[] biomeZones;

    public BiomeData GetBiomeAt(Vector3 worldPosition)
    {
        if (spawnPoint == null)
        {
            Debug.LogWarning("WorldGenerationController has no spawn point assigned.");
            return null;
        }

        Vector3 flatSpawnPosition = new Vector3(spawnPoint.position.x, 0f, spawnPoint.position.z);
        Vector3 flatWorldPosition = new Vector3(worldPosition.x, 0f, worldPosition.z);

        float distanceFromSpawn = Vector3.Distance(flatSpawnPosition, flatWorldPosition);

        foreach (BiomeZone zone in biomeZones)
        {
            if (zone == null || zone.biome == null)
            {
                continue;
            }

            if (distanceFromSpawn >= zone.minDistanceFromSpawn &&
                distanceFromSpawn < zone.maxDistanceFromSpawn)
            {
                return zone.biome;
            }
        }

        return null;
    }
}
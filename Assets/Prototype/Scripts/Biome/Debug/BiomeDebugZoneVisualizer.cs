using UnityEngine;

public class BiomeDebugZoneVisualizer : MonoBehaviour
{
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private BiomeZone[] biomeZones;
    [SerializeField] private float planeHeight = -0.01f;

    private void OnDrawGizmos()
    {
        if (spawnPoint == null || biomeZones == null)
        {
            return;
        }

        foreach (BiomeZone zone in biomeZones)
        {
            if (zone == null || zone.biome == null)
            {
                continue;
            }

            Gizmos.color = zone.biome.groundColor;

            Vector3 center = new Vector3(
                spawnPoint.position.x,
                planeHeight,
                spawnPoint.position.z
            );

            float radius = zone.maxDistanceFromSpawn;

            Gizmos.DrawWireSphere(center, radius);
        }
    }
}
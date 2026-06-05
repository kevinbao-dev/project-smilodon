using UnityEngine;
using System;

public class WorldGenerationController : MonoBehaviour
{
    [Header("World Origin")]
    [SerializeField] private Transform spawnPoint;

    [Header("World Settings")]
    [SerializeField] private int worldSeed = 12345;
    [SerializeField] private float cellSize = 40f;

    [Header("Biome Zones")]
    [SerializeField] private BiomeZone[] biomeZones;

    [Header("Biome Border Noise")]
    [SerializeField] private bool useBiomeBorderNoise = true;
    [SerializeField] private float biomeNoiseScale = 0.003f;
    [SerializeField] private float biomeBorderNoiseStrength = 40f;

    public Transform SpawnPoint => spawnPoint;
    public int WorldSeed => worldSeed;
    public float CellSize => cellSize;

    // ----------------------------
    // BIOME QUERIES
    // ----------------------------

    public BiomeData GetBiomeAt(Vector3 worldPosition)
    {
        if (spawnPoint == null)
        {
            Debug.LogWarning("WorldGenerationController has no spawn point assigned.");
            return null;
        }

        float distanceFromSpawn = GetFlatDistanceFromSpawn(worldPosition);

        if (useBiomeBorderNoise)
        {
            distanceFromSpawn += GetBiomeDistanceNoise(worldPosition);
        }

        if (biomeZones == null || biomeZones.Length == 0)
        {
            return null;
        }

        foreach (BiomeZone zone in biomeZones)
        {
            if (zone == null || zone.biome == null)
            {
                continue;
            }

            bool isInsideZone =
                distanceFromSpawn >= zone.minDistanceFromSpawn &&
                distanceFromSpawn < zone.maxDistanceFromSpawn;

            if (isInsideZone)
            {
                return zone.biome;
            }
        }

        return null;
    }

    public Color GetTerrainColorAt(Vector3 worldPosition)
    {
        BiomeData biome = GetBiomeAt(worldPosition);

        if (biome == null)
        {
            return Color.magenta;
        }

        return biome.groundColor;
    }

    public Material GetTerrainMaterialAt(Vector3 worldPosition)
    {
        BiomeData biome = GetBiomeAt(worldPosition);

        if (biome == null)
        {
            return null;
        }

        return biome.groundMaterial;
    }

    // ----------------------------
    // TERRAIN QUERIES
    // ----------------------------

    public float GetTerrainHeightAt(Vector3 worldPosition)
    {
        return GetTerrainHeightRawAt(worldPosition);
    }

    public float GetTerrainHeightRawAt(Vector3 worldPosition)
    {
        BiomeData biome = GetBiomeAt(worldPosition);

        if (biome == null)
        {
            return 0f;
        }

        float mainX = (worldPosition.x + worldSeed) * biome.heightNoiseScale;
        float mainZ = (worldPosition.z + worldSeed) * biome.heightNoiseScale;

        float mainNoise = Mathf.PerlinNoise(mainX, mainZ);
        float centeredMainNoise = mainNoise * 2f - 1f;

        float detailX = (worldPosition.x + worldSeed) * biome.detailNoiseScale;
        float detailZ = (worldPosition.z + worldSeed) * biome.detailNoiseScale;

        float detailNoise = Mathf.PerlinNoise(detailX, detailZ);
        float centeredDetailNoise = detailNoise * 2f - 1f;

        float height =
            biome.baseHeight +
            centeredMainNoise * biome.heightMultiplier +
            centeredDetailNoise * biome.detailNoiseStrength;

        height = ApplySpawnFlattening(worldPosition, height, biome);

        return height;
    }

    private float ApplySpawnFlattening(Vector3 worldPosition, float height, BiomeData biome)
    {
        if (spawnPoint == null)
        {
            return height;
        }

        if (biome == null || !biome.flattenNearSpawn)
        {
            return height;
        }

        Vector3 flatSpawnPosition = new Vector3(
            spawnPoint.position.x,
            0f,
            spawnPoint.position.z
        );

        Vector3 flatWorldPosition = new Vector3(
            worldPosition.x,
            0f,
            worldPosition.z
        );

        float distanceFromSpawn = Vector3.Distance(flatSpawnPosition, flatWorldPosition);

        float innerRadius = Mathf.Max(0f, biome.flattenNearSpawnRadius);
        float blendRadius = Mathf.Max(0.01f, biome.flattenNearSpawnBlendRadius);
        float outerRadius = innerRadius + blendRadius;

        float flatHeight = spawnPoint.position.y;

        if (distanceFromSpawn <= innerRadius)
        {
            return flatHeight;
        }

        if (distanceFromSpawn >= outerRadius)
        {
            return height;
        }

        float t = Mathf.InverseLerp(innerRadius, outerRadius, distanceFromSpawn);
        t = Mathf.SmoothStep(0f, 1f, t);

        return Mathf.Lerp(flatHeight, height, t);
    }

    public float GetTerrainHeightBlendedAt(Vector3 worldPosition, float blendRadius)
    {
        if (blendRadius <= 0f)
        {
            return GetTerrainHeightRawAt(worldPosition);
        }

        float centerHeight = GetTerrainHeightRawAt(worldPosition);

        Vector3 right = worldPosition + Vector3.right * blendRadius;
        Vector3 left = worldPosition + Vector3.left * blendRadius;
        Vector3 forward = worldPosition + Vector3.forward * blendRadius;
        Vector3 back = worldPosition + Vector3.back * blendRadius;

        float heightSum =
            centerHeight * 2f +
            GetTerrainHeightRawAt(right) +
            GetTerrainHeightRawAt(left) +
            GetTerrainHeightRawAt(forward) +
            GetTerrainHeightRawAt(back);

        return heightSum / 6f;
    }

    public Color GetTerrainColorBlendedAt(Vector3 worldPosition, float blendRadius)
    {
        if (blendRadius <= 0f)
        {
            return GetTerrainColorAt(worldPosition);
        }

        Color centerColor = GetTerrainColorAt(worldPosition);

        Vector3 right = worldPosition + Vector3.right * blendRadius;
        Vector3 left = worldPosition + Vector3.left * blendRadius;
        Vector3 forward = worldPosition + Vector3.forward * blendRadius;
        Vector3 back = worldPosition + Vector3.back * blendRadius;

        Color colorSum =
            centerColor * 2f +
            GetTerrainColorAt(right) +
            GetTerrainColorAt(left) +
            GetTerrainColorAt(forward) +
            GetTerrainColorAt(back);

        return colorSum / 6f;
    }

    public Vector3 GetPositionOnTerrain(Vector3 worldPosition)
    {
        return new Vector3(
            worldPosition.x,
            GetTerrainHeightAt(worldPosition),
            worldPosition.z
        );
    }

    // ----------------------------
    // CELL QUERIES
    // ----------------------------

    public Vector2Int GetCellCoord(Vector3 worldPosition)
    {
        if (spawnPoint == null)
        {
            Debug.LogWarning("WorldGenerationController has no spawn point assigned.");
            return Vector2Int.zero;
        }

        Vector3 offset = worldPosition - spawnPoint.position;

        int cellX = Mathf.FloorToInt(offset.x / cellSize);
        int cellZ = Mathf.FloorToInt(offset.z / cellSize);

        return new Vector2Int(cellX, cellZ);
    }

    public Vector3 GetCellOriginWorldPosition(Vector2Int cellCoord)
    {
        if (spawnPoint == null)
        {
            Debug.LogWarning("WorldGenerationController has no spawn point assigned.");
            return Vector3.zero;
        }

        return new Vector3(
            spawnPoint.position.x + cellCoord.x * cellSize,
            0f,
            spawnPoint.position.z + cellCoord.y * cellSize
        );
    }

    public Vector3 GetCellCenterWorldPosition(Vector2Int cellCoord)
    {
        Vector3 cellOrigin = GetCellOriginWorldPosition(cellCoord);

        return cellOrigin + new Vector3(
            cellSize * 0.5f,
            0f,
            cellSize * 0.5f
        );
    }

    public Bounds GetCellBounds(Vector2Int cellCoord)
    {
        Vector3 center = GetCellCenterWorldPosition(cellCoord);

        return new Bounds(
            center,
            new Vector3(cellSize, 0f, cellSize)
        );
    }

    public BiomeData GetBiomeForCell(Vector2Int cellCoord)
    {
        Vector3 cellCenter = GetCellCenterWorldPosition(cellCoord);
        return GetBiomeAt(cellCenter);
    }

    // ----------------------------
    // RESOURCE / INSTANCE HELPERS
    // ----------------------------

    public string GenerateResourceInstanceId(
        Vector2Int cellCoord,
        string resourceSpawnId,
        int index
    )
    {
        return $"resource_{worldSeed}_{cellCoord.x}_{cellCoord.y}_{resourceSpawnId}_{index}";
    }

    public string GenerateCellInstanceId(
        Vector2Int cellCoord,
        string prefix,
        string entryId,
        int index
    )
    {
        return $"{prefix}_{worldSeed}_{cellCoord.x}_{cellCoord.y}_{entryId}_{index}";
    }

    public System.Random CreateCellEntryRandom(Vector2Int cellCoord, string entryId)
    {
        int hash = StableHash(
            worldSeed,
            cellCoord.x,
            cellCoord.y,
            entryId
        );

        return new System.Random(hash);
    }

    public int StableHash(int seed, int x, int z, string id)
    {
        unchecked
        {
            int hash = 17;

            hash = hash * 31 + seed;
            hash = hash * 31 + x;
            hash = hash * 31 + z;

            if (!string.IsNullOrWhiteSpace(id))
            {
                for (int i = 0; i < id.Length; i++)
                {
                    hash = hash * 31 + id[i];
                }
            }

            return hash;
        }
    }

    // ----------------------------
    // PRIVATE HELPERS
    // ----------------------------

    private float GetFlatDistanceFromSpawn(Vector3 worldPosition)
    {
        Vector3 flatSpawnPosition = new Vector3(
            spawnPoint.position.x,
            0f,
            spawnPoint.position.z
        );

        Vector3 flatWorldPosition = new Vector3(
            worldPosition.x,
            0f,
            worldPosition.z
        );

        return Vector3.Distance(flatSpawnPosition, flatWorldPosition);
    }

    private float GetBiomeDistanceNoise(Vector3 worldPosition)
    {
        float x = (worldPosition.x + worldSeed) * biomeNoiseScale;
        float z = (worldPosition.z + worldSeed) * biomeNoiseScale;

        float noise = Mathf.PerlinNoise(x, z);
        float centeredNoise = noise * 2f - 1f;

        return centeredNoise * biomeBorderNoiseStrength;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (cellSize <= 0f)
        {
            cellSize = 1f;
        }

        if (biomeNoiseScale < 0f)
        {
            biomeNoiseScale = 0f;
        }

        if (biomeBorderNoiseStrength < 0f)
        {
            biomeBorderNoiseStrength = 0f;
        }
    }
#endif
}
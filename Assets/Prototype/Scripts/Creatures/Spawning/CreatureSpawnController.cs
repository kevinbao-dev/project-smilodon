using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

public class CreatureSpawnController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private BiomeController biomeController;
    [SerializeField] private WorldGenerationController worldGenerationController;

    [Header("Spawn Timing")]
    [SerializeField] private float spawnCheckInterval = 5f;

    [Header("Spawn Limits")]
    [SerializeField] private int maxTotalAliveNearPlayer = 12;
    [SerializeField] private float despawnDistance = 100f;

    [Header("Spawn Position")]
    [SerializeField] private int maxSpawnPositionAttempts = 12;
    [SerializeField] private bool useNavMeshForSpawn = true;
    [SerializeField] private float navMeshSampleDistance = 4f;
    [SerializeField] private float terrainNormalSampleDistance = 1f;

    [Header("Overlap Check")]
    [SerializeField] private bool useOverlapCheck = true;
    [SerializeField] private float overlapCheckRadius = 1f;
    [SerializeField] private LayerMask overlapCheckLayers;

    [Header("Hierarchy")]
    [SerializeField] private Transform spawnedCreatureParent;

    [Header("Debug")]
    [SerializeField] private bool logSpawnFailures;
    [SerializeField] private bool debugDrawSpawnPoints;
    [SerializeField] private float debugDrawDuration = 3f;

    private readonly List<GameObject> spawnedCreatures = new();

    private float spawnTimer;

    private void Update()
    {
        spawnTimer += Time.deltaTime;

        if (spawnTimer >= spawnCheckInterval)
        {
            spawnTimer = 0f;

            CleanupSpawnedCreatures();
            DespawnFarCreatures();
            TrySpawnCreature();
        }
    }

    private void TrySpawnCreature()
    {
        if (playerTransform == null || biomeController == null || worldGenerationController == null)
        {
            return;
        }

        BiomeData currentBiome = biomeController.CurrentBiome;

        if (currentBiome == null)
        {
            return;
        }

        if (currentBiome.creatureSpawnEntries == null || currentBiome.creatureSpawnEntries.Count == 0)
        {
            return;
        }

        int totalAliveNearPlayer = CountAliveNearPlayer();

        if (totalAliveNearPlayer >= maxTotalAliveNearPlayer)
        {
            return;
        }

        CreatureSpawnEntry selectedEntry = ChooseSpawnEntry(currentBiome.creatureSpawnEntries);

        if (selectedEntry == null || selectedEntry.creaturePrefab == null)
        {
            return;
        }

        int aliveOfThisType = CountAliveNearPlayerOfPrefab(selectedEntry.creaturePrefab);

        if (aliveOfThisType >= selectedEntry.maxAliveNearPlayer)
        {
            return;
        }

        if (!TryGetSpawnPosition(
            selectedEntry,
            currentBiome,
            out Vector3 spawnPosition
        ))
        {
            if (logSpawnFailures)
            {
                Debug.Log($"Failed to find creature spawn position for {selectedEntry.creaturePrefab.name}.");
            }

            return;
        }

        SpawnCreature(selectedEntry, spawnPosition);
    }

    private CreatureSpawnEntry ChooseSpawnEntry(List<CreatureSpawnEntry> entries)
    {
        List<CreatureSpawnEntry> validEntries = new();
        int totalWeight = 0;

        foreach (CreatureSpawnEntry entry in entries)
        {
            if (entry == null) continue;
            if (entry.creaturePrefab == null) continue;
            if (entry.spawnWeight <= 0) continue;
            if (entry.maxAliveNearPlayer <= 0) continue;

            int aliveOfThisType = CountAliveNearPlayerOfPrefab(entry.creaturePrefab);

            if (aliveOfThisType >= entry.maxAliveNearPlayer)
            {
                continue;
            }

            validEntries.Add(entry);
            totalWeight += entry.spawnWeight;
        }

        if (validEntries.Count == 0 || totalWeight <= 0)
        {
            return null;
        }

        int randomValue = Random.Range(0, totalWeight);
        int runningWeight = 0;

        foreach (CreatureSpawnEntry entry in validEntries)
        {
            runningWeight += entry.spawnWeight;

            if (randomValue < runningWeight)
            {
                return entry;
            }
        }

        return validEntries[validEntries.Count - 1];
    }

    private bool TryGetSpawnPosition(
        CreatureSpawnEntry entry,
        BiomeData playerBiome,
        out Vector3 spawnPosition
    )
    {
        spawnPosition = Vector3.zero;

        if (playerTransform == null || entry == null)
        {
            return false;
        }

        for (int i = 0; i < maxSpawnPositionAttempts; i++)
        {
            Vector2 randomDirection = Random.insideUnitCircle;

            if (randomDirection.sqrMagnitude <= 0.01f)
            {
                continue;
            }

            randomDirection.Normalize();

            float randomDistance = Random.Range(
                entry.minSpawnDistance,
                entry.maxSpawnDistance
            );

            Vector3 rawPosition = playerTransform.position + new Vector3(
                randomDirection.x,
                0f,
                randomDirection.y
            ) * randomDistance;

            Vector3 terrainPosition = worldGenerationController.GetPositionOnTerrain(rawPosition);

            if (entry.requireSameBiomeAsPlayer)
            {
                BiomeData spawnBiome = worldGenerationController.GetBiomeAt(terrainPosition);

                if (spawnBiome != playerBiome)
                {
                    continue;
                }
            }

            Vector3 terrainNormal = EstimateTerrainNormal(terrainPosition);

            if (entry.rejectSteepTerrain && IsTooSteep(terrainNormal, entry.maxSlopeAngle))
            {
                continue;
            }

            Vector3 candidate = terrainPosition + Vector3.up * entry.groundOffset;

            if (useNavMeshForSpawn)
            {
                if (!TryProjectToNavMesh(candidate, out candidate))
                {
                    continue;
                }
            }

            if (IsBlocked(candidate))
            {
                continue;
            }

            spawnPosition = candidate;

            if (debugDrawSpawnPoints)
            {
                Debug.DrawRay(spawnPosition, Vector3.up * 2f, Color.green, debugDrawDuration);
                Debug.DrawRay(spawnPosition, Vector3.down * 1f, Color.red, debugDrawDuration);
            }

            return true;
        }

        return false;
    }

    private bool TryProjectToNavMesh(Vector3 position, out Vector3 navMeshPosition)
    {
        navMeshPosition = position;

        if (!NavMesh.SamplePosition(
            position,
            out NavMeshHit hit,
            navMeshSampleDistance,
            NavMesh.AllAreas
        ))
        {
            return false;
        }

        navMeshPosition = hit.position;
        return true;
    }

    private Vector3 EstimateTerrainNormal(Vector3 worldPosition)
    {
        float sampleDistance = Mathf.Max(0.1f, terrainNormalSampleDistance);

        Vector3 center = worldGenerationController.GetPositionOnTerrain(worldPosition);

        Vector3 rightSamplePosition = worldPosition + Vector3.right * sampleDistance;
        Vector3 forwardSamplePosition = worldPosition + Vector3.forward * sampleDistance;

        Vector3 right = worldGenerationController.GetPositionOnTerrain(rightSamplePosition) - center;
        Vector3 forward = worldGenerationController.GetPositionOnTerrain(forwardSamplePosition) - center;

        Vector3 normal = Vector3.Cross(forward, right).normalized;

        if (normal.y < 0f)
        {
            normal = -normal;
        }

        if (normal == Vector3.zero)
        {
            normal = Vector3.up;
        }

        return normal;
    }

    private bool IsTooSteep(Vector3 terrainNormal, float maxSlopeAngle)
    {
        float slopeAngle = Vector3.Angle(terrainNormal, Vector3.up);
        return slopeAngle > maxSlopeAngle;
    }

    private bool IsBlocked(Vector3 position)
    {
        if (!useOverlapCheck)
        {
            return false;
        }

        if (overlapCheckRadius <= 0f)
        {
            return false;
        }

        return Physics.CheckSphere(
            position,
            overlapCheckRadius,
            overlapCheckLayers,
            QueryTriggerInteraction.Ignore
        );
    }

    private void SpawnCreature(CreatureSpawnEntry entry, Vector3 spawnPosition)
    {
        Quaternion spawnRotation = Quaternion.Euler(
            0f,
            Random.Range(0f, 360f),
            0f
        );

        GameObject spawnedCreature = Instantiate(
            entry.creaturePrefab,
            spawnPosition,
            spawnRotation,
            spawnedCreatureParent
        );

        CreatureMotor creatureMotor = spawnedCreature.GetComponent<CreatureMotor>();

        if (creatureMotor != null)
        {
            creatureMotor.TryWarpToNavMesh(spawnPosition, navMeshSampleDistance);
            creatureMotor.SetHomePosition(spawnedCreature.transform.position);
        }

        SpawnedCreature spawnedCreatureTracker =
            spawnedCreature.GetComponent<SpawnedCreature>();

        if (spawnedCreatureTracker == null)
        {
            spawnedCreatureTracker = spawnedCreature.AddComponent<SpawnedCreature>();
        }

        spawnedCreatureTracker.Initialize(entry.creaturePrefab);

        spawnedCreatures.Add(spawnedCreature);
    }

    private int CountAliveNearPlayer()
    {
        int count = 0;

        foreach (GameObject creature in spawnedCreatures)
        {
            if (creature == null) continue;

            float distance = Vector3.Distance(
                playerTransform.position,
                creature.transform.position
            );

            if (distance <= despawnDistance)
            {
                count++;
            }
        }

        return count;
    }

    private int CountAliveNearPlayerOfPrefab(GameObject prefab)
    {
        if (prefab == null)
        {
            return 0;
        }

        int count = 0;

        foreach (GameObject creature in spawnedCreatures)
        {
            if (creature == null) continue;

            SpawnedCreature spawnedCreature = creature.GetComponent<SpawnedCreature>();

            if (spawnedCreature == null) continue;

            if (spawnedCreature.SourcePrefab == prefab)
            {
                float distance = Vector3.Distance(
                    playerTransform.position,
                    creature.transform.position
                );

                if (distance <= despawnDistance)
                {
                    count++;
                }
            }
        }

        return count;
    }

    private void CleanupSpawnedCreatures()
    {
        for (int i = spawnedCreatures.Count - 1; i >= 0; i--)
        {
            if (spawnedCreatures[i] == null)
            {
                spawnedCreatures.RemoveAt(i);
            }
        }
    }

    private void DespawnFarCreatures()
    {
        if (playerTransform == null)
        {
            return;
        }

        for (int i = spawnedCreatures.Count - 1; i >= 0; i--)
        {
            GameObject creature = spawnedCreatures[i];

            if (creature == null)
            {
                spawnedCreatures.RemoveAt(i);
                continue;
            }

            float distance = Vector3.Distance(
                playerTransform.position,
                creature.transform.position
            );

            if (distance > despawnDistance)
            {
                spawnedCreatures.RemoveAt(i);
                Destroy(creature);
            }
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (spawnCheckInterval < 0.25f)
        {
            spawnCheckInterval = 0.25f;
        }

        if (maxTotalAliveNearPlayer < 0)
        {
            maxTotalAliveNearPlayer = 0;
        }

        if (despawnDistance < 1f)
        {
            despawnDistance = 1f;
        }

        if (maxSpawnPositionAttempts < 1)
        {
            maxSpawnPositionAttempts = 1;
        }

        if (navMeshSampleDistance < 0.1f)
        {
            navMeshSampleDistance = 0.1f;
        }

        if (terrainNormalSampleDistance < 0.1f)
        {
            terrainNormalSampleDistance = 0.1f;
        }

        if (overlapCheckRadius < 0f)
        {
            overlapCheckRadius = 0f;
        }
    }
#endif
}
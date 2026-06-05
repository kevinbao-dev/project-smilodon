using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

public class CreatureSpawnController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private BiomeController biomeController;

    [Header("Spawn Timing")]
    [SerializeField] private float spawnCheckInterval = 5f;

    [Header("Spawn Limits")]
    [SerializeField] private int maxTotalAliveNearPlayer = 12;
    [SerializeField] private float despawnDistance = 100f;

    [Header("Spawn Position")]
    [SerializeField] private int maxSpawnPositionAttempts = 10;
    [SerializeField] private float navMeshSampleDistance = 5f;

    [Header("Hierarchy")]
    [SerializeField] private Transform spawnedCreatureParent;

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
        if (playerTransform == null || biomeController == null)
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

        if (!TryGetSpawnPosition(selectedEntry, out Vector3 spawnPosition))
        {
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

    private bool TryGetSpawnPosition(CreatureSpawnEntry entry, out Vector3 spawnPosition)
    {
        spawnPosition = Vector3.zero;

        if (playerTransform == null || entry == null)
        {
            return false;
        }

        for (int i = 0; i < maxSpawnPositionAttempts; i++)
        {
            Vector2 randomDirection = Random.insideUnitCircle.normalized;
            float randomDistance = Random.Range(entry.minSpawnDistance, entry.maxSpawnDistance);

            Vector3 rawPosition = playerTransform.position + new Vector3(
                randomDirection.x,
                0f,
                randomDirection.y
            ) * randomDistance;

            if (NavMesh.SamplePosition(
                rawPosition,
                out NavMeshHit hit,
                navMeshSampleDistance,
                NavMesh.AllAreas
            ))
            {
                spawnPosition = hit.position;
                return true;
            }
        }

        return false;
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
}
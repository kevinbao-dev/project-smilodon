using UnityEngine;

[System.Serializable]
public class CreatureSpawnEntry
{
    public GameObject creaturePrefab;

    [Min(0)] public int spawnWeight = 1;
    [Min(0)] public int maxAliveNearPlayer = 3;

    public float minSpawnDistance = 20f;
    public float maxSpawnDistance = 45f;

    public bool isRare;
}
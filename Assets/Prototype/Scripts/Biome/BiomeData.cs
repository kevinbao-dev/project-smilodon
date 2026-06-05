using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "World/Biome Data")]
public class BiomeData : ScriptableObject
{
    [Header("Identity")]
    public string biomeId;
    public string displayName;
    [TextArea] public string description;

    [Header("Progression")]
    public int biomeLevel = 1;

    [Header("Visuals")]
    public Color groundColor = Color.green;
    public Material groundMaterial;

    [Header("Discovery")]
    [TextArea] public string discoveryMessage;

    [Header("Creature Spawning")]
    public List<CreatureSpawnEntry> creatureSpawnEntries = new();

    [Header("Resource Spawning")]
    public List<ResourceSpawnEntry> resourceSpawnEntries = new();
}
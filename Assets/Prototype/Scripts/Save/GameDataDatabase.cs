using System.Collections.Generic;
using UnityEngine;

public class GameDataDatabase : MonoBehaviour
{
    [Header("Items")]
    [SerializeField] private List<ItemData> items = new();

    [Header("Buildables")]
    [SerializeField] private List<BuildableData> buildables = new();

    [Header("Biomes")]
    [SerializeField] private List<BiomeData> biomes = new();

    public ItemData GetItemById(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        return items.Find(item => item != null && item.itemId == id);
    }

    public BuildableData GetBuildableById(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        return buildables.Find(buildable => buildable != null && buildable.buildableId == id);
    }

    public BiomeData GetBiomeById(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        return biomes.Find(biome => biome != null && biome.biomeId == id);
    }
}
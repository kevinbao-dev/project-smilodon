using System.Collections.Generic;
using UnityEngine;

public class GameDataDatabase : MonoBehaviour
{
    [SerializeField] private List<ItemData> items;
    [SerializeField] private List<BuildableData> buildables;

    public ItemData GetItemById(string id)
    {
        return items.Find(item => item.itemId == id);
    }

    public BuildableData GetBuildableById(string id)
    {
        return buildables.Find(buildable => buildable.buildableId == id);
    }
}
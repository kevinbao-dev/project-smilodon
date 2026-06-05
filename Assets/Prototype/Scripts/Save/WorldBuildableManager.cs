using UnityEngine;
using System.Collections.Generic;

public class WorldBuildableManager : MonoBehaviour
{
    private readonly List<PlacedBuildable> placedBuildables = new();
    public IReadOnlyList<PlacedBuildable> PlacedBuildables => placedBuildables;

    public void RegisterBuildable(PlacedBuildable buildable)
    {
        if (buildable == null) return;
        if (placedBuildables.Contains(buildable)) return;

        placedBuildables.Add(buildable);
    }

    public void UnregisterBuildable(PlacedBuildable buildable)
    { 
        if (buildable == null) return;
        placedBuildables.Remove(buildable);
    }

    public List<PlacedBuildableSaveData> GetSaveData()
    {
        List<PlacedBuildableSaveData> saveData = new();

        foreach (PlacedBuildable buildable in placedBuildables)
        {
            if (buildable == null) continue;
            if (buildable.buildableData == null) continue;

            InventoryContainer container = buildable.GetComponent<InventoryContainer>();

            saveData.Add(new PlacedBuildableSaveData{
                buildableId = buildable.buildableData.buildableId,
                position = new SerializableVector3(buildable.transform.position),
                rotation = new SerializableVector3(buildable.transform.rotation.eulerAngles),
                currentHealth = buildable.CurrentHealth,
                inventoryItems = container != null
                    ? container.GetSaveData()
                    : null
            });
        }

        return saveData;
    }

    // Fallback for world palced or world gen buildables
    // Note: findobjectssortmode is deprecated // obsolete
    public void RegisterExistingBuildables()
    {
        PlacedBuildable[] existingBuildables = FindObjectsByType<PlacedBuildable>(
            FindObjectsSortMode.None
        );

        foreach (PlacedBuildable existing in existingBuildables)
        {
            RegisterBuildable(existing);
        }

        Debug.Log($"Registered {existingBuildables.Length} existing buildables.");
    }

    //TODO: Think about also mapping save data to session ID to support different save games. (associate save data with save slot / world ID)
    //TODO: Consider workflow for registering starter, POI, dungeon type buildables. (ie, register these at world gen?)
}
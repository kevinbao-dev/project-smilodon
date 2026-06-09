using UnityEngine;
using System;
using System.Collections.Generic;

[Serializable]
public class SaveGameData
{
    public SerializableVector3 playerPosition;
    public SerializableVector3 playerRotation;
    public SerializableVector3 cameraRotation;
    public List<InventorySaveData> inventoryItems = new();
    public List<PlacedBuildableSaveData> placedBuildables = new();
    public List<string> destroyedNodes = new();
    public List<DroppedInteractableSaveData> droppedInteractables = new();
    public List<string> collectedCollectables = new();
    public PlayerStatusSaveData playerStatus = new();
    public DiscoverySaveData discoverySaveData = new();
    public TimeSaveData timeSaveData = new();
    public List<string> destroyedHarvestables = new();
    public List<WorldHarvestableNodeManager.HarvestData> harvestTimestamps = new();
}

[Serializable]
public class SerializableVector3
{
    public float x;
    public float y;
    public float z;

    public SerializableVector3(UnityEngine.Vector3 vector)
    {
        x = vector.x;
        y = vector.y; 
        z = vector.z;
    }

    public Vector3 ToVector3()
    {
        return new Vector3(x, y, z);
    }
}

[Serializable]
public class InventorySaveData
{
    public string itemId;
    public int index;
    public int quantity;
}

[Serializable]
public class PlacedBuildableSaveData
{
    public string buildableId;
    public SerializableVector3 position;
    public SerializableVector3 rotation;
    public int currentHealth;

    public List<InventorySaveData> inventoryItems;
}

[Serializable]
public class DroppedInteractableSaveData
{
    public string itemId;
    public int quantity;
    public SerializableVector3 position;
}

[Serializable]
public class PlayerStatusSaveData
{
    public int currentHealth;
    public int currentStamina;
    public List<ActiveFoodBuffSaveData> activeFoodBuffs;
}

[Serializable]
public class ActiveFoodBuffSaveData
{
    public string itemId;
    public float remainingDuration;
}

[Serializable]
public class DiscoverySaveData
{
    public List<string> discoveredItemIds = new();
    public List<string> discoveredBiomeIds = new();
}

[Serializable]
public class TimeSaveData
{
    public float currentTime;
    public int currentDay;
}
using UnityEngine;
using System.Collections.Generic;
using System.IO;
using System;

public class SaveController : MonoBehaviour
{
    [SerializeField] private Transform playerTransform;
    [SerializeField] private PlayerInventory playerInventory;
    [SerializeField] private WorldBuildableManager worldBuildableManager;

    private string SavePath => 
        Path.Combine(Application.persistentDataPath, "save.json");
    
    public bool SaveGame()
    {
        try
        {
            SaveGameData saveData = new SaveGameData();

            saveData.playerPosition = new SerializableVector3(
                playerTransform.position
            );

            saveData.inventoryItems = playerInventory.GetSaveData();
            saveData.placedBuildables = worldBuildableManager.GetSaveData();

            string json = JsonUtility.ToJson(saveData, true);
            File.WriteAllText(SavePath, json);

            Debug.Log($"Saved game to: {SavePath}");
            return true;
        }
        catch (Exception e)
        {
            Debug.Log($"Save failed: {e}");
            return false;
        }
    }
}
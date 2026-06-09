using UnityEngine;
using System.Collections.Generic;
using System.IO;
using System;

public class SaveController : MonoBehaviour
{
    [SerializeField] private Transform playerTransform;
    [SerializeField] private PlayerInventory playerInventory;
    [SerializeField] private WorldBuildableManager worldBuildableManager;
    [SerializeField] private GameDataDatabase gameDataDatabase;
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private WorldResourceNodeManager worldResourceNodeManager;
    [SerializeField] private WorldDroppedInteractableManager worldDroppedInteractableManager;
    [SerializeField] private WorldCollectableInteractableManager worldCollectableInteractableManager;
    [SerializeField] private WorldHarvestableNodeManager worldHarvestableManager;

    [Header("Player Vitals")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerStamina playerStamina;
    [SerializeField] private PlayerVitalsController playerVitalsController;
    [SerializeField] private FoodController foodController;
    [SerializeField] private PlayerDiscoveryController discoveryController;

    [Header("World Systems")]
    [SerializeField] private WorldTimeManager worldTimeManager;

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
            saveData.playerRotation = new SerializableVector3(
                playerTransform.eulerAngles
            );
            saveData.inventoryItems = playerInventory.GetSaveData();
            saveData.placedBuildables = worldBuildableManager.GetSaveData();
            saveData.destroyedNodes = worldResourceNodeManager.GetSaveData();
            saveData.droppedInteractables = worldDroppedInteractableManager.GetSaveData();
            saveData.collectedCollectables = worldCollectableInteractableManager.GetSaveData();
            saveData.destroyedHarvestables = worldHarvestableManager.GetDestroyedSaveData();
            saveData.harvestTimestamps = worldHarvestableManager.GetHarvestSaveData();
            saveData.playerStatus = GetPlayerStatusSaveData();
            saveData.discoverySaveData = discoveryController.GetSaveData();

            if (worldTimeManager != null)
            {
                saveData.timeSaveData = worldTimeManager.GetSaveData();
            }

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

    public bool LoadGame()
    {
        try
        {
            if (!File.Exists(SavePath))
            {
                Debug.Log("No save file found");
                return false;
            }

            string json = File.ReadAllText(SavePath);
            SaveGameData saveData = JsonUtility.FromJson<SaveGameData>(json);
            playerTransform.position = ResolvePlayerPosition(saveData); 
            playerTransform.rotation = Quaternion.Euler(
                saveData.playerRotation.ToVector3()
            );
            playerInventory.LoadSaveData(saveData.inventoryItems, gameDataDatabase);
            LoadBuildables(saveData.placedBuildables);
            RemoveNodes(saveData.destroyedNodes);
            LoadDroppedInteractables(saveData.droppedInteractables);
            RemoveCollectables(saveData.collectedCollectables);
            worldHarvestableManager.LoadSaveData(saveData.destroyedHarvestables, saveData.harvestTimestamps);
            if (worldTimeManager != null && saveData.timeSaveData != null)
            {
                worldTimeManager.LoadSaveData(saveData.timeSaveData);
            }

            LoadPlayerStatus(saveData.playerStatus);
            discoveryController.LoadSaveData(
                saveData.discoverySaveData,
                gameDataDatabase
            );

            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"Error occured on load: {e}");
            return false;
        }
    }

    private PlayerStatusSaveData GetPlayerStatusSaveData()
    {
        PlayerStatusSaveData statusSaveData = new();

        if (playerHealth != null) statusSaveData.currentHealth = playerHealth.CurrentHealth;
        if (playerStamina != null) statusSaveData.currentStamina = playerStamina.CurrentStamina;
        if (foodController != null) statusSaveData.activeFoodBuffs = foodController.GetSaveData();

        return statusSaveData;
    }

    private void LoadPlayerStatus(PlayerStatusSaveData playerStatus)
    {
        if (playerStatus == null) return;
        
        if (foodController != null)
        {
            foodController.LoadSaveData(
                playerStatus.activeFoodBuffs,
                gameDataDatabase
            );
        }

        if (playerVitalsController != null) playerVitalsController.RefreshVitals();
        if (playerHealth != null) playerHealth.LoadSaveData(playerStatus.currentHealth);
        if (playerStamina != null) playerStamina.LoadSaveData(playerStatus.currentStamina);
    }

    private void RemoveNodes(List<string> destroyedNodeIds)
    {   
        if (destroyedNodeIds == null || destroyedNodeIds.Count == 0) return;
        worldResourceNodeManager.RemoveDestroyedNodes(destroyedNodeIds);
    }

    private void RemoveCollectables(List<string> collectedIds)
    {
        worldCollectableInteractableManager.RemoveCollected(collectedIds);
    }

    private void LoadBuildables(List<PlacedBuildableSaveData> placedBuildables)
    {
        if (placedBuildables == null) return;

        foreach (PlacedBuildableSaveData saved in placedBuildables)
        {
            BuildableData buildableData = gameDataDatabase.GetBuildableById(saved.buildableId);

            if (buildableData == null) continue;

            GameObject placedObject = Instantiate(
                buildableData.buildablePrefab,
                saved.position.ToVector3(),
                Quaternion.Euler(saved.rotation.ToVector3())
            );

            PlacedBuildable placedBuildable = placedObject.GetComponent<PlacedBuildable>();

            if (placedBuildable != null)
            {
                placedBuildable.buildableData = buildableData;
                placedBuildable.LoadHealth(saved.currentHealth);
                worldBuildableManager.RegisterBuildable(placedBuildable);
            }

            InventoryContainer container = placedObject.GetComponent<InventoryContainer>();
            if (container != null && saved.inventoryItems != null)
            {
                container.LoadSaveData(
                    saved.inventoryItems,
                    gameDataDatabase
                );
            }
        }
    }

    private void LoadDroppedInteractables(List<DroppedInteractableSaveData> droppedInteractables)
    {
        if (droppedInteractables == null) return;

        foreach (DroppedInteractableSaveData saved in droppedInteractables)
        {
            ItemData droppedItemData = gameDataDatabase.GetItemById(saved.itemId);
            if (droppedItemData == null) continue;
            if (droppedItemData.droppedPrefab == null) continue;
            
            GameObject droppedItem = Instantiate(
                droppedItemData.droppedPrefab,
                saved.position.ToVector3(),
                Quaternion.identity
            );

            DroppedInteractable droppedInteractable = droppedItem.GetComponent<DroppedInteractable>();
            if (droppedInteractable != null)
            {
                droppedInteractable.SetItem(droppedItemData, saved.quantity);
                worldDroppedInteractableManager.RegisterDroppedInteractable(droppedInteractable);
            }
        }
    }

    public Vector3 ResolvePlayerPosition(SaveGameData saveData)
    {
        CharacterController controller = playerTransform.GetComponent<CharacterController>();
        Vector3 playerPosition = playerTransform.position;

        if (controller != null && saveData.playerPosition != null)
        {
            // Disable controller temporarily to prevent position resolution
            controller.enabled = false;
            playerPosition = saveData.playerPosition.ToVector3();
            controller.enabled = true;
            return playerPosition;
        }

        return playerPosition;
    }
}
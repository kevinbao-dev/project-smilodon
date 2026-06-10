using System.Collections;
using UnityEngine;

public class PlayerSpawnBootstrap : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private CharacterController characterController;
    [SerializeField] private PlayerMovement movementController;
    [SerializeField] private WorldGenerationController worldGenerationController;
    [SerializeField] private WorldTerrainGenerationController terrainGenerationController;
    [SerializeField] private SaveController saveController;
    [SerializeField] private LayerMask terrainLayerMask;

    [Header("Load Behavior")]
    [SerializeField] private bool loadSaveOnStart = true;

    [Header("Spawn Safety")]
    [SerializeField] private float safeStartHeight = 200f;
    [SerializeField] private float spawnHeightOffset = 2f;
    [SerializeField] private int maxRaycastRetries = 30;

    private IEnumerator Start()
    {
        SetPlayerControlEnabled(false);

        bool loadedSave = false;

        if (loadSaveOnStart && saveController != null && saveController.HasSaveFile())
        {
            loadedSave = saveController.LoadGame();
        }

        Vector3 desiredPosition = GetDesiredStartPosition(loadedSave);

        // Important:
        // Move the player X/Z before forcing terrain refresh,
        // because terrain loading is centered on playerTransform.position.
        player.position = new Vector3(
            desiredPosition.x,
            safeStartHeight,
            desiredPosition.z
        );

        terrainGenerationController.ForceRefreshLoadedCells();

        yield return PlacePlayerOnConfirmedTerrain(desiredPosition);

        if (loadedSave && saveController != null && saveController.HasLoadedPlayerPosition)
        {
            saveController.ApplyLoadedPlayerRotation();
        }

        SetPlayerControlEnabled(true);
    }

    private Vector3 GetDesiredStartPosition(bool loadedSave)
    {
        if (
            loadedSave &&
            saveController != null &&
            saveController.HasLoadedPlayerPosition
        )
        {
            // Use saved X/Z, but final Y will be resolved by raycast.
            return saveController.LoadedPlayerPosition;
        }

        if (worldGenerationController != null && worldGenerationController.SpawnPoint != null)
        {
            return worldGenerationController.SpawnPoint.position;
        }

        return Vector3.zero;
    }

    private IEnumerator PlacePlayerOnConfirmedTerrain(Vector3 desiredPosition)
    {
        Vector3 rayStart = new Vector3(
            desiredPosition.x,
            safeStartHeight,
            desiredPosition.z
        );

        RaycastHit hit;
        int retries = maxRaycastRetries;

        while (
            !Physics.Raycast(rayStart, Vector3.down, out hit, safeStartHeight * 2f, terrainLayerMask) &&
            retries > 0
        )
        {
            retries--;
            yield return null;
        }

        if (retries > 0)
        {
            player.position = hit.point + Vector3.up * spawnHeightOffset;
            yield break;
        }

        Debug.LogWarning("Could not find terrain under player spawn. Using mathematical terrain height fallback.");

        float terrainY = worldGenerationController.GetGameplayTerrainHeightAt(desiredPosition);

        player.position = new Vector3(
            desiredPosition.x,
            terrainY + spawnHeightOffset,
            desiredPosition.z
        );
    }

    private void SetPlayerControlEnabled(bool enabled)
    {
        if (characterController != null)
        {
            characterController.enabled = enabled;
        }

        if (movementController != null)
        {
            movementController.enabled = enabled;
        }
    }
}
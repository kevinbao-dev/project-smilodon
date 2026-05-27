using System.Collections.Generic;
using UnityEngine;

public class WorldManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform playerTransform;

    [Header("Chunk Settings")]
    [SerializeField] private int chunkSize = 16; // 16x16 vertices per chunk
    [SerializeField] private float cellSize = 1f;
    [SerializeField] private int viewDistance = 3; // How many chunks out in every direction to load

    [Header("Noise Settings")]
    [SerializeField] private float noiseScale = 0.05f;
    [SerializeField] private float noiseAmplitude = 7f;

    // A dictionary to track chunks we already spawned so we don't duplicate them
    // Key: Vector2Int(ChunkX, ChunkZ)
    private Dictionary<Vector2Int, GameObject> activeChunks = new Dictionary<Vector2Int, GameObject>();
    
    private Vector2Int currentChunkCoord;

    private void Start()
    {
        if (playerTransform == null)
        {
            playerTransform = GameObject.FindWithTag("Player").transform;
        }

        // 1. Force the player to absolute center safely while we build the floor
        if (playerTransform != null)
        {
            playerTransform.position = new Vector3(0, 5f, 0); // Spawns them slightly in the air
        }

        // 2. Run the initialization chunk pass at (0,0) so the ground exists!
        currentChunkCoord = new Vector2Int(0, 0);
        UpdateChunksAroundPlayer();
    }

    private void Update()
    {
        if (playerTransform == null) return; // Safety check if player isn't spawned yet

        // 3. Convert player's 3D Position into 2D Chunk Grid Coordinates
        int playerChunkX = Mathf.FloorToInt(playerTransform.position.x / (chunkSize * cellSize));
        int playerChunkZ = Mathf.FloorToInt(playerTransform.position.z / (chunkSize * cellSize));

        Vector2Int newChunkCoord = new Vector2Int(playerChunkX, playerChunkZ);

        // Check if the player stepped into a brand new chunk
        if (newChunkCoord != currentChunkCoord)
        {
            currentChunkCoord = newChunkCoord;
            UpdateChunksAroundPlayer();
        }
    }

    private void UpdateChunksAroundPlayer()
    {
        HashSet<Vector2Int> chunksThatShouldBeActive = new HashSet<Vector2Int>();

        // Loop through the view grid radius around the player
        for (int xOffset = -viewDistance; xOffset <= viewDistance; xOffset++)
        {
            for (int zOffset = -viewDistance; zOffset <= viewDistance; zOffset++)
            {
                Vector2Int targetChunkCoord = new Vector2Int(currentChunkCoord.x + xOffset, currentChunkCoord.y + zOffset);
                chunksThatShouldBeActive.Add(targetChunkCoord);

                // If we haven't created this chunk yet, spawn it!
                if (!activeChunks.ContainsKey(targetChunkCoord))
                {
                    SpawnChunk(targetChunkCoord);
                }
            }
        }

        // Clean up: Delete chunks that are too far away now to save performance!
        List<Vector2Int> chunksToRemove = new List<Vector2Int>();
        foreach (var chunk in activeChunks)
        {
            if (!chunksThatShouldBeActive.Contains(chunk.Key))
            {
                Destroy(chunk.Value);
                chunksToRemove.Add(chunk.Key);
            }
        }

        // Remove deleted chunks from tracking dictionary
        foreach (Vector2Int coord in chunksToRemove)
        {
            activeChunks.Remove(coord);
        }
    }

    private void SpawnChunk(Vector2Int coord)
    {
        // Create an empty GameObject to hold the chunk features
        GameObject chunkObject = new GameObject($"Chunk_{coord.x}_{coord.y}");
        chunkObject.transform.parent = this.transform;

        // Attach our structural components
        TerrainChunk chunkComponent = chunkObject.AddComponent<TerrainChunk>();
        
        // Give it a generic material so we can see light hitting it
        MeshRenderer renderer = chunkObject.GetComponent<MeshRenderer>();
        renderer.material = new Material(Shader.Find("Standard"));

        // Trigger execution pass
        chunkComponent.Generate(coord.x, coord.y, chunkSize, cellSize, noiseScale, noiseAmplitude);

        // Save it to memory tracking layout
        activeChunks.Add(coord, chunkObject);
    }
}
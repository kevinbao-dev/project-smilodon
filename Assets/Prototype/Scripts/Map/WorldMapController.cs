using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class WorldMapController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WorldGenerationController worldGen;
    
    [Header("UI Element")]
    [Tooltip("The UI RawImage that will display the generated texture.")]
    [SerializeField] private RawImage mapDisplay;

    [Header("Map Settings")]
    [Tooltip("Resolution of the generated texture (e.g., 512x512).")]
    [SerializeField] private int mapResolution = 512;
    
    [Tooltip("How many world meters the map covers end-to-end.")]
    [SerializeField] private float mapWorldSize = 2000f; 

    private Texture2D mapTexture;
    private bool isGenerating = false;

    private void Start()
    {
        // Generate the map in the background as soon as the game starts
        GenerateMap();
    }

    public void GenerateMap()
    {
        if (isGenerating || worldGen == null || mapDisplay == null) return;
        
        // FIX 1: Turn the RawImage black (or transparent) while we wait, 
        // so we don't blind the player with a solid white box.
        mapDisplay.color = Color.black; 
        
        StartCoroutine(GenerateMapRoutine());
    }

    private IEnumerator GenerateMapRoutine()
    {
        Debug.Log("[World Map] Generation started...");
        isGenerating = true;

        mapTexture = new Texture2D(mapResolution, mapResolution, TextureFormat.RGBA32, false);
        mapTexture.filterMode = FilterMode.Point; 
        
        Color[] pixels = new Color[mapResolution * mapResolution];

        float halfSize = mapWorldSize / 2f;
        
        // Safety check for SpawnPoint
        Vector3 center = worldGen.SpawnPoint != null ? worldGen.SpawnPoint.position : Vector3.zero;

        float startX = center.x - halfSize;
        float startZ = center.z - halfSize;
        float step = mapWorldSize / mapResolution;

        // Dropped this to 2500. Even with fast math, 10,000 pixels is a massive chunk for one frame!
        int pixelsPerFrame = 2500; 
        int processed = 0;

        Vector3 sunDirection = new Vector3(-1f, 0.5f, -1f).normalized;

        for (int y = 0; y < mapResolution; y++)
        {
            for (int x = 0; x < mapResolution; x++)
            {
                try
                {
                    float worldX = startX + x * step;
                    float worldZ = startZ + y * step;
                    Vector3 samplePos = new Vector3(worldX, 0f, worldZ);

                    float height = worldGen.GetTerrainHeightRawAt(samplePos);
                    BiomeData biome = worldGen.GetBiomeAt(samplePos);

                    Color pixelColor;

                    if (height <= worldGen.GlobalWaterLevel + 0.05f)
                    {
                        float depth = Mathf.Clamp01(Mathf.Abs(height - worldGen.GlobalWaterLevel) / 8f);
                        pixelColor = Color.Lerp(new Color(0.2f, 0.6f, 0.8f), new Color(0.05f, 0.2f, 0.4f), depth);
                    }
                    else
                    {
                        pixelColor = biome != null ? biome.groundColor : Color.magenta;

                        // --- FAST PATH NORMAL CALCULATION ---
                        // Sample the raw noise surface directly, skipping the expensive POI/Mesh syncing
                        float d = 1f;
                        float hL = worldGen.GetTerrainHeightRawAt(samplePos + Vector3.left * d);
                        float hR = worldGen.GetTerrainHeightRawAt(samplePos + Vector3.right * d);
                        float hD = worldGen.GetTerrainHeightRawAt(samplePos + Vector3.back * d);
                        float hU = worldGen.GetTerrainHeightRawAt(samplePos + Vector3.forward * d);

                        float dhDx = (hR - hL) / (2f * d);
                        float dhDz = (hU - hD) / (2f * d);
                        Vector3 fastNormal = new Vector3(-dhDx, 1f, -dhDz).normalized;

                        // Calculate lighting using the fast normal
                        float light = Vector3.Dot(fastNormal, sunDirection);
                        float shadeMultiplier = Mathf.Lerp(0.4f, 1.3f, (light + 1f) / 2f);
                        
                        pixelColor = new Color(
                            Mathf.Clamp01(pixelColor.r * shadeMultiplier),
                            Mathf.Clamp01(pixelColor.g * shadeMultiplier),
                            Mathf.Clamp01(pixelColor.b * shadeMultiplier),
                            1f
                        );
                    }

                    pixels[y * mapResolution + x] = pixelColor;
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[World Map] Math crashed at Pixel ({x},{y}). Error: {e.ToString()}");
                    isGenerating = false;
                    yield break;
                }

                processed++;
                if (processed >= pixelsPerFrame)
                {
                    processed = 0;
                    yield return null; 
                }
            }
        }

        mapTexture.SetPixels(pixels);
        mapTexture.Apply();

        mapDisplay.texture = mapTexture;
        mapDisplay.color = Color.white; 
        isGenerating = false;

        Debug.Log("[World Map] Generation SUCCESS. Map applied to UI.");
    }
}


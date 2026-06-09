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

        int pixelsPerFrame = 10000; 
        int processed = 0;

        Vector3 sunDirection = new Vector3(-1f, 0.5f, -1f).normalized;

        for (int y = 0; y < mapResolution; y++)
        {
            for (int x = 0; x < mapResolution; x++)
            {
                // Wrap the math in a try-catch. If your math throws an error 
                // for some reason, this will catch it instead of silently killing the map.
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

                        Vector3 normal = worldGen.GetMathematicalNormal(samplePos);
                        float light = Vector3.Dot(normal, sunDirection);
                        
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
                    yield break; // Stop the coroutine safely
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
        
        // FIX 2: Reveal the texture! We set the tint back to pure white 
        // so the colors from our Texture2D pass through perfectly.
        mapDisplay.color = Color.white; 
        isGenerating = false;

        Debug.Log("[World Map] Generation SUCCESS. Map applied to UI.");
    }
}
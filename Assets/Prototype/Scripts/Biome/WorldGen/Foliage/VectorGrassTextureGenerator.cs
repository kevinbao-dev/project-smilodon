#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.IO;

public static class VectorGrassTextureGenerator
{
    [MenuItem("Tools/Project Smilodon/Generate Vector Low-Poly Grass")]
    public static void Generate()
    {
        int size = 256; // Higher resolution for crisp, smooth edges
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color clear = new Color(1f, 1f, 1f, 0f);

        for (int x = 0; x < size; x++)
        {
            // Set a solid base so the grass doesn't float
            float height = 30; 

            // Define sharp, overlapping triangular spikes: (x_coordinate, center, width, peakHeight)
            height = Mathf.Max(height, GetSpikeHeight(x, 40, 90, 200));
            height = Mathf.Max(height, GetSpikeHeight(x, 110, 120, 250));
            height = Mathf.Max(height, GetSpikeHeight(x, 180, 100, 180));
            height = Mathf.Max(height, GetSpikeHeight(x, 230, 80, 220));

            for (int y = 0; y < size; y++)
            {
                // If the pixel is under the spike height, color it white. Otherwise, clear.
                tex.SetPixel(x, y, y <= height ? Color.white : clear);
            }
        }

        tex.Apply();
        
        string folder = "Assets/Generated";
        if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

        string path = $"{folder}/Vector_GrassBlade.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.Refresh();
        
        // Auto-configure for smooth vector-style alpha cutouts
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Default;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear; // Crucial: Keeps the diagonal edges smooth
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 256;
            importer.SaveAndReimport();
        }
        
        Debug.Log($"Generated vector grass texture at {path}");
    }

    private static float GetSpikeHeight(float x, float center, float width, float peakHeight)
    {
        float halfWidth = width / 2f;
        float distance = Mathf.Abs(x - center);
        if (distance > halfWidth) return 0;
        
        // Linear math creates a perfectly straight, razor-sharp edge
        return Mathf.Lerp(peakHeight, 0, distance / halfWidth);
    }
}
#endif
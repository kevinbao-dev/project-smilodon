#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.IO;

public static class ValheimGrassTextureGenerator
{
    [MenuItem("Tools/Project Smilodon/Generate Valheim Pixel Grass")]
    public static void Generate()
    {
        const int size = 64; // Valheim uses very low-res textures (64x64) for that crunchy pixel look
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color clear = new Color(1f, 1f, 1f, 0f);

        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, clear);

        // Draw sparse, jagged blades (texture, startX, startY, height, topOffsetX)
        DrawJaggedBlade(tex, 32, 2, 60, 0);   // Center tall
        DrawJaggedBlade(tex, 20, 0, 45, -12); // Mid left
        DrawJaggedBlade(tex, 44, 0, 50, 15);  // Mid right
        DrawJaggedBlade(tex, 10, 0, 25, -18); // Far left short
        DrawJaggedBlade(tex, 54, 0, 30, 20);  // Far right short

        tex.Apply();
        
        string folder = "Assets/Generated";
        if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

        string path = $"{folder}/ValheimPixel_GrassBlade.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.Refresh();
        
        // Auto-configure the texture settings for crisp pixel art
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Default;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.filterMode = FilterMode.Point; // Crucial for the Valheim look
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 64;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
        }
        
        Debug.Log($"Generated Valheim pixel grass texture at {path}");
    }

    private static void DrawJaggedBlade(Texture2D tex, int rootX, int rootY, int height, float targetOffsetX)
    {
        for (int y = 0; y < height; y++)
        {
            float t = (float)y / height;
            
            // Linear push towards the target offset
            float currentX = rootX + (targetOffsetX * t);

            // Add a "staircase" pixel effect by snapping to integer coordinates
            int px = Mathf.RoundToInt(currentX);
            int py = rootY + y;

            // Make the blade 2-3 pixels wide at the bottom, aggressively tapering to 1 pixel
            int width = (t < 0.4f) ? 1 : 0;

            for (int w = -width; w <= width; w++)
            {
                if (px + w >= 0 && px + w < tex.width && py >= 0 && py < tex.height)
                {
                    tex.SetPixel(px + w, py, Color.white);
                }
            }
        }
    }
}
#endif
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.IO;

public static class GrassClumpTextureGenerator
{
    [MenuItem("Tools/Project Smilodon/Generate True Clump Texture")]
    public static void Generate()
    {
        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color clear = new Color(1f, 1f, 1f, 0f);

        // Clear background
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, clear);

        Vector2 root = new Vector2(size / 2f, 5f);

        // Draw distinct fanned blades (texture, root, height, bend_amount, base_width)
        DrawBlade(tex, root, 105f, 0f, 8f);      // Center tall
        DrawBlade(tex, root, 85f, -30f, 6f);     // Mid left
        DrawBlade(tex, root, 90f, 35f, 6f);      // Mid right
        DrawBlade(tex, root, 60f, -55f, 5f);     // Outer left
        DrawBlade(tex, root, 65f, 60f, 5f);      // Outer right
        DrawBlade(tex, root, 40f, -75f, 4f);     // Low left
        DrawBlade(tex, root, 45f, 80f, 4f);      // Low right

        tex.Apply();

        string folder = "Assets/Generated";
        if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

        string path = $"{folder}/TrueClump_GrassBlade.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.Refresh();

        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Default;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 128;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
        }

        Debug.Log($"Generated true clump grass texture at {path}");
    }

    private static void DrawBlade(Texture2D tex, Vector2 root, float height, float bend, float baseWidth)
    {
        int steps = (int)height;
        for (int i = 0; i < steps; i++)
        {
            float t = (float)i / steps;
            float width = Mathf.Lerp(baseWidth, 0f, t); // Taper to point
            float xOffset = bend * t * t; // Quadratic bend curve

            int w = Mathf.CeilToInt(width / 2f);
            for (int dx = -w; dx <= w; dx++)
            {
                int px = Mathf.RoundToInt(root.x + xOffset + dx);
                int py = Mathf.RoundToInt(root.y + i);

                if (px >= 0 && px < tex.width && py >= 0 && py < tex.height)
                {
                    tex.SetPixel(px, py, Color.white);
                }
            }
        }
    }
}
#endif
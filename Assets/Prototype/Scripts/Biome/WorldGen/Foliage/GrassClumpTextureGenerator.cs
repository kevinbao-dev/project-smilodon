#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.IO;

public static class GrassClumpTextureGenerator
{
    [MenuItem("Tools/Project Smilodon/Generate Thick Patch Texture")]
    public static void Generate()
    {
        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color clear = new Color(1f, 1f, 1f, 0f);

        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, clear);

        // Fill the bottom 40% as a solid block so there are no gaps near the roots
        for (int y = 0; y < 50; y++)
            for (int x = 10; x < size - 10; x++)
                tex.SetPixel(x, y, Color.white);

        // Draw 5 thick triangles pointing up from the base
        DrawThickTriangle(tex, new Vector2(64, 40), 80, 20); // Center tall
        DrawThickTriangle(tex, new Vector2(35, 40), 60, 25); // Mid left
        DrawThickTriangle(tex, new Vector2(93, 40), 65, 25); // Mid right
        DrawThickTriangle(tex, new Vector2(15, 30), 45, 20);  // Outer left
        DrawThickTriangle(tex, new Vector2(113, 30), 50, 20); // Outer right

        tex.Apply();
        
        string folder = "Assets/Generated";
        if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

        string path = $"{folder}/ThickPatch_GrassBlade.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.Refresh();
        
        // Auto-configure the texture settings for pixel art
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
        
        Debug.Log($"Generated thick patch grass texture at {path}");
    }

    private static void DrawThickTriangle(Texture2D tex, Vector2 baseCenter, float height, float baseWidth)
    {
        for (int y = 0; y < height; y++)
        {
            float t = y / height;
            float currentWidth = Mathf.Lerp(baseWidth, 0f, t);
            
            // Add a slight curve so it looks organic
            float curveOffset = Mathf.Sin(t * Mathf.PI) * 10f * (baseCenter.x > 64 ? 1 : -1);

            int w = Mathf.CeilToInt(currentWidth);
            for (int dx = -w; dx <= w; dx++)
            {
                int px = Mathf.RoundToInt(baseCenter.x + curveOffset + dx);
                int py = Mathf.RoundToInt(baseCenter.y + y);

                if (px >= 0 && px < tex.width && py >= 0 && py < tex.height)
                    tex.SetPixel(px, py, Color.white);
            }
        }
    }
}
#endif
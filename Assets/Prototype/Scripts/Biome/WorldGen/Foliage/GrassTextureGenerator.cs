#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.IO;

public static class GrassTextureGenerator
{
    [MenuItem("Tools/Project Smilodon/Generate Simple Grass Texture")]
    public static void Generate()
    {
        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color clear = new Color(1f, 1f, 1f, 0f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                tex.SetPixel(x, y, clear);
            }
        }

        DrawBlade(tex, new Vector2(58, 8), new Vector2(38, 82), 10);
        DrawBlade(tex, new Vector2(62, 7), new Vector2(58, 112), 11);
        DrawBlade(tex, new Vector2(66, 8), new Vector2(86, 88), 10);
        DrawBlade(tex, new Vector2(60, 8), new Vector2(20, 55), 8);
        DrawBlade(tex, new Vector2(68, 8), new Vector2(110, 60), 8);
        DrawBlade(tex, new Vector2(63, 7), new Vector2(48, 54), 7);
        DrawBlade(tex, new Vector2(65, 7), new Vector2(76, 56), 7);

        tex.Apply();

        string folder = "Assets/Generated";
        if (!Directory.Exists(folder))
            Directory.CreateDirectory(folder);

        string path = $"{folder}/Generated_GrassBlade.png";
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

        Debug.Log($"Generated grass texture at {path}");
    }

    private static void DrawBlade(Texture2D tex, Vector2 root, Vector2 tip, int width)
    {
        Vector2 dir = (tip - root).normalized;
        Vector2 normal = new Vector2(-dir.y, dir.x);

        int steps = Mathf.CeilToInt(Vector2.Distance(root, tip));

        for (int i = 0; i < steps; i++)
        {
            float t = i / (float)(steps - 1);
            Vector2 center = Vector2.Lerp(root, tip, t);

            float bladeWidth = Mathf.Lerp(width, 1f, t);
            Color color = Color.white;

            for (int w = -Mathf.CeilToInt(bladeWidth); w <= Mathf.CeilToInt(bladeWidth); w++)
            {
                Vector2 p = center + normal * w;
                int px = Mathf.RoundToInt(p.x);
                int py = Mathf.RoundToInt(p.y);

                if (px >= 0 && px < tex.width && py >= 0 && py < tex.height)
                {
                    float alpha = 1f - Mathf.Abs(w) / Mathf.Max(1f, bladeWidth);
                    tex.SetPixel(px, py, new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha)));
                }
            }
        }
    }
}
#endif
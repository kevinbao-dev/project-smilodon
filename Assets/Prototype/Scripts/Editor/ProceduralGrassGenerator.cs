#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

public class ProceduralGrassGenerator : EditorWindow
{
    [MenuItem("Tools/Generate Optimized Grass Blade")]
    public static void ShowWindow()
    {
        GetWindow<ProceduralGrassGenerator>("Grass Generator");
    }

    private float width = 0.15f;
    private float height = 0.6f;
    private float curve = 0.2f;

    private void OnGUI()
    {
        GUILayout.Label("Grass Blade Settings", EditorStyles.boldLabel);
        width = EditorGUILayout.FloatField("Width", width);
        height = EditorGUILayout.FloatField("Height", height);
        curve = EditorGUILayout.FloatField("Curve Forward", curve);

        if (GUILayout.Button("Generate and Save Mesh"))
        {
            GenerateGrassMesh();
        }
    }

    private void GenerateGrassMesh()
    {
        Mesh mesh = new Mesh { name = "SolidGrassBlade" };

        // 7 Vertices for a smooth, tapered curve
        Vector3[] vertices = new Vector3[7];
        // 0 & 1: Root (Pinned to ground)
        vertices[0] = new Vector3(-width * 0.5f, 0, 0);
        vertices[1] = new Vector3(width * 0.5f, 0, 0);
        // 2 & 3: Lower Midpoint
        vertices[2] = new Vector3(-width * 0.35f, height * 0.33f, curve * 0.2f);
        vertices[3] = new Vector3(width * 0.35f, height * 0.33f, curve * 0.2f);
        // 4 & 5: Upper Midpoint
        vertices[4] = new Vector3(-width * 0.15f, height * 0.66f, curve * 0.6f);
        vertices[5] = new Vector3(width * 0.15f, height * 0.66f, curve * 0.6f);
        // 6: Tip
        vertices[6] = new Vector3(0, height, curve);

        // UVs for texture/gradient mapping (Y axis is V)
        Vector2[] uvs = new Vector2[7];
        uvs[0] = new Vector2(0, 0); uvs[1] = new Vector2(1, 0);
        uvs[2] = new Vector2(0, 0.33f); uvs[3] = new Vector2(1, 0.33f);
        uvs[4] = new Vector2(0, 0.66f); uvs[5] = new Vector2(1, 0.66f);
        uvs[6] = new Vector2(0.5f, 1);

        // Vertex Colors for Wind Data (R channel: 0 at root, 1 at tip)
        Color[] colors = new Color[7];
        colors[0] = colors[1] = new Color(0, 0, 0, 1);
        colors[2] = colors[3] = new Color(0.33f, 0, 0, 1);
        colors[4] = colors[5] = new Color(0.66f, 0, 0, 1);
        colors[6] = new Color(1, 0, 0, 1);

        // 3 Quads (6 triangles) = 18 integers
        int[] triangles = new int[]
        {
            0, 2, 1,   1, 2, 3, // Bottom Quad
            2, 4, 3,   3, 4, 5, // Middle Quad
            4, 6, 5             // Top Triangle
        };

        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.colors = colors;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        // Save it to the project
        string path = EditorUtility.SaveFilePanelInProject("Save Grass Mesh", "SM_OptimizedGrass", "asset", "Save the grass mesh");
        if (!string.IsNullOrEmpty(path))
        {
            AssetDatabase.CreateAsset(mesh, path);
            AssetDatabase.SaveAssets();
            Debug.Log($"Optimized Grass Mesh saved to {path}");
        }
    }
}
#endif
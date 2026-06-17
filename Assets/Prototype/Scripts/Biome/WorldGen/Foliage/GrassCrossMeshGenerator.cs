using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public static class GrassCrossMeshGenerator
{
    // 1. The Core Method: Creates and returns the 3-plane star mesh
    public static Mesh Create(float width = 0.8f, float height = 1.0f)
    {
        float hw = width * 0.5f;
        Mesh mesh = new Mesh();
        mesh.name = "Optimized Star Grass Mesh";

        Vector3[] vertices = new Vector3[12];
        Vector2[] uvs = new Vector2[12];
        int[] tris = new int[18];

        // Create 3 quads rotated 60 degrees from each other
        for (int i = 0; i < 3; i++)
        {
            float angle = i * 60f * Mathf.Deg2Rad;
            float cos = Mathf.Cos(angle) * hw;
            float sin = Mathf.Sin(angle) * hw;

            int v = i * 4;
            // Front-facing vertices
            vertices[v + 0] = new Vector3(-cos, 0f, -sin);
            vertices[v + 1] = new Vector3(cos, 0f, sin);
            vertices[v + 2] = new Vector3(-cos, height, -sin);
            vertices[v + 3] = new Vector3(cos, height, sin);

            uvs[v + 0] = new Vector2(0, 0); uvs[v + 1] = new Vector2(1, 0);
            uvs[v + 2] = new Vector2(0, 1); uvs[v + 3] = new Vector2(1, 1);

            // Front-facing triangles (URP shader handles backfaces)
            int t = i * 6;
            tris[t + 0] = v + 0; tris[t + 1] = v + 2; tris[t + 2] = v + 1;
            tris[t + 3] = v + 1; tris[t + 4] = v + 2; tris[t + 5] = v + 3;
        }

        mesh.vertices = vertices; 
        mesh.uv = uvs; 
        mesh.triangles = tris;
        mesh.RecalculateBounds(); 
        mesh.RecalculateNormals();

        return mesh;
    }

#if UNITY_EDITOR
    // 2. The Editor Tool: Calls Create() and saves it to your hard drive
    [MenuItem("Tools/Project Smilodon/Generate 3-Plane Star Mesh")]
    public static void GenerateAndSaveMesh()
    {
        Mesh mesh = Create(); // Call the core method above

        string folder = "Assets/Generated";
        if (!AssetDatabase.IsValidFolder(folder))
        {
            AssetDatabase.CreateFolder("Assets", "Generated");
        }

        string path = $"{folder}/OptimizedStarMesh.asset";
        AssetDatabase.CreateAsset(mesh, path);
        AssetDatabase.SaveAssets();

        Debug.Log($"Generated 3-Plane Star Mesh at {path}");
        EditorGUIUtility.PingObject(mesh); // Highlights the file in the project window
    }
#endif
}
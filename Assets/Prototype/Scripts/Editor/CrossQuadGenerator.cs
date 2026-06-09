#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public class CrossQuadGenerator
{
    [MenuItem("Tools/Generate Cross-Quad Grass Mesh")]
    public static void GenerateMesh()
    {
        Mesh mesh = new Mesh { name = "CrossQuadGrass" };

        float halfWidth = 0.5f;
        float height = 1.0f;

        Vector3[] vertices = new Vector3[8]
        {
            new Vector3(-halfWidth, 0, 0), new Vector3(-halfWidth, height, 0), 
            new Vector3(halfWidth, height, 0), new Vector3(halfWidth, 0, 0),
            
            new Vector3(0, 0, -halfWidth), new Vector3(0, height, -halfWidth), 
            new Vector3(0, height, halfWidth), new Vector3(0, 0, halfWidth)
        };

        Vector2[] uvs = new Vector2[8]
        {
            new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0),
            new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0)
        };

        // int[] triangles = new int[24]
        // {
        //     0, 1, 2, 0, 2, 3,
        //     2, 1, 0, 3, 2, 0,
        //     4, 5, 6, 4, 6, 7,
        //     6, 5, 4, 7, 6, 4
        // };

        // Use this simplified triangle layout
        int[] triangles = new int[12]
        {
            0, 1, 2, 0, 2, 3, // Front side
            2, 1, 0, 3, 2, 0  // Back side
        };

        // 1. Force all normals straight UP so the grass matches the terrain lighting
        Vector3[] normals = new Vector3[8];
        for (int i = 0; i < 8; i++) normals[i] = Vector3.up;

        // 2. CRITICAL FIX: Add Tangents so the URP Shader stops dividing by zero!
        Vector4[] tangents = new Vector4[8];
        Vector4 standardTangent = new Vector4(1f, 0f, 0f, -1f);
        for (int i = 0; i < 8; i++) tangents[i] = standardTangent;

        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.normals = normals;
        mesh.tangents = tangents;

        AssetDatabase.CreateAsset(mesh, "Assets/CrossQuadGrass.asset");
        AssetDatabase.SaveAssets();
        
        Debug.Log("Cross-Quad Grass Mesh generated successfully!");
    }
}
#endif
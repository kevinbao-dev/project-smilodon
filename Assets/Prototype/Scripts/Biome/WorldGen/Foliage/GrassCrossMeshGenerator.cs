using UnityEngine;

public static class GrassCrossMeshGenerator
{
    public static Mesh Create(float width = 0.6f, float height = 1.0f)
    {
        Mesh mesh = new Mesh();
        mesh.name = "Optimized Grass Cross Mesh";

        float hw = width * 0.5f;

        Vector3[] vertices =
        {
            // Quad 1 (X-axis)
            new Vector3(-hw, 0f, 0f),
            new Vector3(hw, 0f, 0f),
            new Vector3(-hw, height, 0f),
            new Vector3(hw, height, 0f),

            // Quad 2 (Z-axis)
            new Vector3(0f, 0f, -hw),
            new Vector3(0f, 0f, hw),
            new Vector3(0f, height, -hw),
            new Vector3(0f, height, hw),
        };

        Vector2[] uvs =
        {
            new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1),
            new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1),
        };

        // Front faces only! The shader's 'Cull Off' handles the back.
        int[] tris =
        {
            0, 2, 1,
            1, 2, 3,

            4, 6, 5,
            5, 6, 7
        };

        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateBounds();
        mesh.RecalculateNormals();

        return mesh;
    }
}
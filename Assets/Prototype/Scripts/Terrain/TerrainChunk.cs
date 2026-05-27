using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
[RequireComponent(typeof(MeshCollider))]
public class TerrainChunk : MonoBehaviour
{
    private Mesh mesh;
    private MeshFilter meshFilter;
    private MeshCollider meshCollider;

    private Vector3[] vertices;
    private int[] triangles;

    public void Generate(int chunkX, int chunkZ, int size, float cellSize, float scale, float amplitude)
    {
        meshFilter = GetComponent<MeshFilter>();
        meshCollider = GetComponent<MeshCollider>();
        
        mesh = new Mesh();
        mesh.name = $"Chunk_{chunkX}_{chunkZ}";

        // Set the physical position of this chunk in the Unity world
        transform.position = new Vector3(chunkX * size * cellSize, 0, chunkZ * size * cellSize);

        vertices = new Vector3[(size + 1) * (size + 1)];
        triangles = new int[size * size * 6];

        // 1. Generate Vertices with shifted world-space noise coordinates
        for (int i = 0, z = 0; z <= size; z++)
        {
            for (int x = 0; x <= size; x++)
            {
                // Absolute coordinate in the entire infinite world grid
                float worldX = (chunkX * size) + x;
                float worldZ = (chunkZ * size) + z;

                float xNoise = worldX * scale;
                float zNoise = worldZ * scale;
                float height = Mathf.PerlinNoise(xNoise, zNoise) * amplitude;

                // Local position relative to this chunk's pivot
                vertices[i] = new Vector3(x * cellSize, height, z * cellSize);
                i++;
            }
        }

        // 2. Generate Triangles
        int vert = 0;
        int tris = 0;
        for (int z = 0; z < size; z++)
        {
            for (int x = 0; x < size; x++)
            {
                triangles[tris + 0] = vert;
                triangles[tris + 1] = vert + size + 1;
                triangles[tris + 2] = vert + 1;

                triangles[tris + 3] = vert + 1;
                triangles[tris + 4] = vert + size + 1;
                triangles[tris + 5] = vert + size + 2;

                vert++;
                tris += 6;
            }
            vert++;
        }

        // 3. Assign to components
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();

        meshFilter.mesh = mesh;
        meshCollider.sharedMesh = mesh;
    }
}
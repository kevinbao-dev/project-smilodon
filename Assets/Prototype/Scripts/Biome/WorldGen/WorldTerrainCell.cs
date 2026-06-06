using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
[RequireComponent(typeof(MeshCollider))]
public class WorldTerrainCell : MonoBehaviour
{
    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;
    private MeshCollider meshCollider;

    private Vector2Int cellCoord;
    private BiomeData biome;

    public Vector2Int CellCoord => cellCoord;
    public BiomeData Biome => biome;

    private void Awake()
    {
        meshFilter = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();
        meshCollider = GetComponent<MeshCollider>();
    }

    public void Initialize(
        Vector2Int newCellCoord,
        BiomeData newBiome,
        Mesh mesh,
        Material[] materials,
        Color fallbackColor
    )
    {
        cellCoord = newCellCoord;
        biome = newBiome;
        name = $"Terrain Cell {cellCoord.x}, {cellCoord.y}";

        meshFilter.sharedMesh = mesh;
        meshCollider.sharedMesh = mesh;

        if (materials != null && materials.Length > 0)
        {
            meshRenderer.sharedMaterials = materials;
        }
        else
        {
            // Fallback for empty material lists
            meshRenderer.material.color = fallbackColor;
        }
    }
}
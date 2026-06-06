using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
[RequireComponent(typeof(MeshCollider))]
public class WorldTerrainCell : MonoBehaviour
{
    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;
    private MeshCollider meshCollider;

    private MaterialPropertyBlock propertyBlock;

    private Texture2D generatedControlMap0;
    private Texture2D generatedControlMap1;

    private Vector2Int cellCoord;
    private BiomeData biome;

    public Vector2Int CellCoord => cellCoord;
    public BiomeData Biome => biome;

    private static readonly int Control0Id = Shader.PropertyToID("_Control0");
    private static readonly int Control1Id = Shader.PropertyToID("_Control1");

    private void Awake()
    {
        meshFilter = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();
        meshCollider = GetComponent<MeshCollider>();

        propertyBlock = new MaterialPropertyBlock();
    }

    public void Initialize(
        Vector2Int newCellCoord,
        BiomeData newBiome,
        Mesh mesh,
        Material terrainSplatMaterial,
        Texture2D controlMap0,
        Texture2D controlMap1,
        Color fallbackColor
    )
    {
        cellCoord = newCellCoord;
        biome = newBiome;
        name = $"Terrain Cell {cellCoord.x}, {cellCoord.y}";

        meshFilter.sharedMesh = mesh;

        AssignCollisionMesh(mesh);
        AssignMaterial(terrainSplatMaterial, fallbackColor);
        AssignControlMaps(controlMap0, controlMap1);
    }

    private void AssignCollisionMesh(Mesh mesh)
    {
        meshCollider.sharedMesh = null;

        if (!IsValidCollisionMesh(mesh))
        {
            Debug.LogWarning($"{name} received an invalid collision mesh. MeshCollider disabled for this cell.");
            return;
        }

        meshCollider.sharedMesh = mesh;
    }

    private bool IsValidCollisionMesh(Mesh mesh)
    {
        if (mesh == null)
        {
            return false;
        }

        if (mesh.vertexCount < 3)
        {
            return false;
        }

        int[] triangles = mesh.triangles;

        if (triangles == null || triangles.Length < 3)
        {
            return false;
        }

        Vector3[] vertices = mesh.vertices;

        for (int i = 0; i < triangles.Length; i += 3)
        {
            Vector3 a = vertices[triangles[i]];
            Vector3 b = vertices[triangles[i + 1]];
            Vector3 c = vertices[triangles[i + 2]];

            float area = Vector3.Cross(b - a, c - a).sqrMagnitude;

            if (area > 0.000001f)
            {
                return true;
            }
        }

        return false;
    }

    private void AssignMaterial(Material terrainSplatMaterial, Color fallbackColor)
    {
        if (terrainSplatMaterial != null)
        {
            meshRenderer.sharedMaterial = terrainSplatMaterial;
            return;
        }

        Material fallbackMaterial = new Material(Shader.Find("Standard"));
        fallbackMaterial.color = fallbackColor;
        meshRenderer.sharedMaterial = fallbackMaterial;
    }

    private void AssignControlMaps(Texture2D controlMap0, Texture2D controlMap1)
    {
        ReleaseGeneratedControlMaps();

        generatedControlMap0 = controlMap0;
        generatedControlMap1 = controlMap1;

        meshRenderer.GetPropertyBlock(propertyBlock);

        if (generatedControlMap0 != null)
        {
            propertyBlock.SetTexture(Control0Id, generatedControlMap0);
        }

        if (generatedControlMap1 != null)
        {
            propertyBlock.SetTexture(Control1Id, generatedControlMap1);
        }

        meshRenderer.SetPropertyBlock(propertyBlock);
    }

    private void OnDestroy()
    {
        ReleaseGeneratedControlMaps();
    }

    private void ReleaseGeneratedControlMaps()
    {
        if (generatedControlMap0 != null)
        {
            Destroy(generatedControlMap0);
            generatedControlMap0 = null;
        }

        if (generatedControlMap1 != null)
        {
            Destroy(generatedControlMap1);
            generatedControlMap1 = null;
        }
    }
}
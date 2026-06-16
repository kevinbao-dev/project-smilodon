using UnityEngine;

[CreateAssetMenu(menuName = "Project Smilodon/Foliage Type")]
public class FoliageTypeData : ScriptableObject
{
    [Header("Rendering")]
    public Mesh mesh;
    public Material material;

    [Header("Placement")]
    public float spacing = 1.2f;
    [Range(0f, 1f)] public float spawnChance = 0.85f;
    public float minNormalY = 0.7f;
    public float groundOffset = 0.02f;

    [Header("Scale")]
    public Vector2 widthScaleRange = new Vector2(0.7f, 1.2f);
    public Vector2 heightScaleRange = new Vector2(0.7f, 1.4f);

    [Header("Distance Fade")]
    public float fadeStartDistance = 28f;
    public float fadeEndDistance = 45f;

    [Header("Color")]
    public Color tint = Color.white;
    [Range(0f, 1f)] public float biomeColorStrength = 0.8f;

    [Header("Water")]
    public bool allowUnderWater = false;
}
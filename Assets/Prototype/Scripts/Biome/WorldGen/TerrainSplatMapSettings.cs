using UnityEngine;

[CreateAssetMenu(menuName = "World/Terrain Splat Map Settings")]
public class TerrainSplatMapSettings : ScriptableObject
{
    [Header("Material")]
    [SerializeField] private Material terrainSplatMaterial;

    [Header("Splat Map")]
    [SerializeField, Min(8)] private int splatMapResolution = 64;

    [Tooltip("Higher values make biome transitions softer.")]
    [SerializeField, Min(0f)] private float biomeBlendRadius = 8f;

    [Tooltip("0 = hard biome sampling, 1 = 3x3, 2 = 5x5, 3 = 7x7.")]
    [SerializeField, Range(0, 3)] private int biomeBlendSampleRadius = 1;

    [Header("Global Water Level")]
    [SerializeField] private float waterLevel = 0f;

    [Header("Shoreline Sand")]
    [Tooltip("Terrain at or below this height above water becomes full sand.")]
    [SerializeField] private float fullSandHeightAboveWater = 0.35f;

    [Tooltip("Terrain stops blending into sand by this height above water.")]
    [SerializeField] private float sandFadeOutHeightAboveWater = 1.25f;

    [Tooltip("Adds uneven shoreline height variation.")]
    [SerializeField, Range(0f, 3f)] private float shorelineNoiseHeight = 0.35f;

    [Tooltip("Lower = larger shoreline noise shapes. Higher = smaller details.")]
    [SerializeField] private float shorelineNoiseScale = 0.04f;

    [Header("Riverbed Sand")]
    [Tooltip("If enabled, river sand must pass both river-distance and height checks.")]
    [SerializeField] private bool useHeightGatedRiverSand = true;

    [Tooltip("River terrain at or below this height above water becomes full sand.")]
    [SerializeField] private float riverFullSandHeightAboveWater = 0.25f;

    [Tooltip("River terrain stops blending into sand by this height above water.")]
    [SerializeField] private float riverSandFadeOutHeightAboveWater = 0.9f;

    [Tooltip("Adds subtle breakup to river edge sand.")]
    [SerializeField, Range(0f, 3f)] private float riverEdgeNoiseDistance = 0.025f;

    [Header("Grass Variation")]
    [Tooltip("Whether normal grass can procedurally break into dark grass patches.")]
    [SerializeField] private bool useDarkGrassVariation = true;

    [Tooltip("Layer used for darker grass patches.")]
    [SerializeField, Range(0, 7)] private int darkGrassLayerIndex = 2;

    [Tooltip("How strongly normal grass breaks into dark grass patches.")]
    [SerializeField, Range(0f, 1f)] private float darkGrassStrength = 0.35f;

    [Tooltip("Lower = larger dark grass patches. Higher = smaller patches.")]
    [SerializeField] private float darkGrassNoiseScale = 0.045f;

    [Tooltip("Noise value where dark grass starts appearing.")]
    [SerializeField, Range(0f, 1f)] private float darkGrassThreshold = 0.55f;

    [Header("Altitude Snow")]
    [Tooltip("Whether high elevation terrain can procedurally blend into snow.")]
    [SerializeField] private bool useAltitudeSnow = false;

    [Tooltip("Height where snow starts appearing.")]
    [SerializeField] private float snowStartHeight = 18f;

    [Tooltip("Height where snow becomes full strength.")]
    [SerializeField] private float snowFullHeight = 28f;

    [Tooltip("Adds uneven variation to the snowline.")]
    [SerializeField] private float snowlineNoiseHeight = 3f;

    [Tooltip("Lower = broader snowline variation. Higher = noisier snow edge.")]
    [SerializeField] private float snowlineNoiseScale = 0.025f;

    [Tooltip("Maximum strength of altitude-based snow override.")]
    [SerializeField, Range(0f, 1f)] private float snowStrength = 1f;

    [Header("Slope / Rock")]
    [SerializeField] private bool useSlopeRock = true;

    [Tooltip("Slope angle where rock starts appearing.")]
    [SerializeField, Range(0f, 90f)] private float rockSlopeStart = 38f;

    [Tooltip("Slope angle where terrain becomes fully rock.")]
    [SerializeField, Range(0f, 90f)] private float rockSlopeEnd = 58f;

    [SerializeField] private float slopeSampleDistance = 1.5f;

    [Header("Layer Mapping")]
    [Tooltip("Layer 0 by convention.")]
    [SerializeField, Range(0, 7)] private int sandLayerIndex = 0;

    [Tooltip("Layer 1 by convention.")]
    [SerializeField, Range(0, 7)] private int normalGrassLayerIndex = 1;

    [Tooltip("Layer 3 by convention.")]
    [SerializeField, Range(0, 7)] private int snowLayerIndex = 3;

    [Tooltip("Layer 4 by convention.")]
    [SerializeField, Range(0, 7)] private int rockLayerIndex = 4;

    [Tooltip("Used when biome data is missing or invalid.")]
    [SerializeField, Range(0, 7)] private int fallbackBiomeLayerIndex = 1;

    public Material TerrainSplatMaterial => terrainSplatMaterial;
    public int SplatMapResolution => splatMapResolution;

    public float BiomeBlendRadius => biomeBlendRadius;
    public int BiomeBlendSampleRadius => biomeBlendSampleRadius;

    public float WaterLevel => waterLevel;

    public float FullSandHeightAboveWater => fullSandHeightAboveWater;
    public float SandFadeOutHeightAboveWater => sandFadeOutHeightAboveWater;
    public float ShorelineNoiseHeight => shorelineNoiseHeight;
    public float ShorelineNoiseScale => shorelineNoiseScale;

    public bool UseHeightGatedRiverSand => useHeightGatedRiverSand;
    public float RiverFullSandHeightAboveWater => riverFullSandHeightAboveWater;
    public float RiverSandFadeOutHeightAboveWater => riverSandFadeOutHeightAboveWater;
    public float RiverEdgeNoiseDistance => riverEdgeNoiseDistance;

    public bool UseDarkGrassVariation => useDarkGrassVariation;
    public int DarkGrassLayerIndex => darkGrassLayerIndex;
    public float DarkGrassStrength => darkGrassStrength;
    public float DarkGrassNoiseScale => darkGrassNoiseScale;
    public float DarkGrassThreshold => darkGrassThreshold;

    public bool UseAltitudeSnow => useAltitudeSnow;
    public float SnowStartHeight => snowStartHeight;
    public float SnowFullHeight => snowFullHeight;
    public float SnowlineNoiseHeight => snowlineNoiseHeight;
    public float SnowlineNoiseScale => snowlineNoiseScale;
    public float SnowStrength => snowStrength;

    public bool UseSlopeRock => useSlopeRock;
    public float RockSlopeStart => rockSlopeStart;
    public float RockSlopeEnd => rockSlopeEnd;
    public float SlopeSampleDistance => slopeSampleDistance;

    public int SandLayerIndex => sandLayerIndex;
    public int NormalGrassLayerIndex => normalGrassLayerIndex;
    public int DarkGrassLayerIndexSafe => darkGrassLayerIndex;
    public int SnowLayerIndex => snowLayerIndex;
    public int RockLayerIndex => rockLayerIndex;
    public int FallbackBiomeLayerIndex => fallbackBiomeLayerIndex;
}
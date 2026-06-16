using System;
using System.Threading.Tasks;
using System.Collections;
using UnityEngine;

public struct WorldTerrainSplatmapResult
{
    public Texture2D controlMap0;
    public Texture2D controlMap1;
}

public class WorldTerrainSplatmapBuilder : MonoBehaviour
{
    [SerializeField] private TerrainSplatMapSettings settings;
    public TerrainSplatMapSettings Settings => settings;

    public void SetSettings(TerrainSplatMapSettings newSettings)
    {
        settings = newSettings;
    }

    private struct ThreadSafeSettings
    {
        // ... [Keep your existing ThreadSafeSettings fields exactly as they are] ...
        public int resolution;
        public float biomeBlendRadius;
        public int biomeBlendSampleRadius;
        public float waterLevel;
        public float fullSandHeightAboveWater;
        public float sandFadeOutHeightAboveWater;
        public float shorelineNoiseHeight;
        public float shorelineNoiseScale;
        public bool useHeightGatedRiverSand;
        public float riverFullSandHeightAboveWater;
        public float riverSandFadeOutHeightAboveWater;
        public float riverEdgeNoiseDistance;
        public bool useDarkGrassVariation;
        public int normalGrassLayerIndex;
        public int darkGrassLayerIndex;
        public float darkGrassStrength;
        public float darkGrassNoiseScale;
        public float darkGrassThreshold;
        public bool useAltitudeSnow;
        public float snowStartHeight;
        public float snowFullHeight;
        public float snowlineNoiseHeight;
        public float snowlineNoiseScale;
        public float snowStrength;
        public int snowLayerIndex;
        public bool useSlopeRock;
        public float slopeSampleDistance; 
        public int sandLayerIndex;
        public int fallbackBiomeLayerIndex;
        // Note: I removed rockSlopeStart, rockSlopeEnd, and rockLayerIndex 
        // from ThreadSafeSettings since the BiomeSplatProfile handles them now!
    }

    // --- STEP 3B: UPDATE DELEGATE SIGNATURE ---
    public IEnumerator BuildSplatMapsRoutine(
        Vector3 cellWorldOrigin,
        float cellSize,
        Func<Vector3, BiomeSplatProfile> biomeProfileLookup, 
        Func<Vector3, float> riverDistanceLookup,
        float beachWidth,
        Func<float, float, float> heightLookup,
        Action<WorldTerrainSplatmapResult> onComplete)
    {
        if (settings == null)
        {
            Debug.LogError("TerrainSplatMapSettings missing.");
            yield break;
        }

        ThreadSafeSettings tSettings = new ThreadSafeSettings
        {
            resolution = Mathf.Max(8, settings.SplatMapResolution),
            biomeBlendRadius = settings.BiomeBlendRadius,
            biomeBlendSampleRadius = settings.BiomeBlendSampleRadius,
            waterLevel = settings.WaterLevel,
            fullSandHeightAboveWater = settings.FullSandHeightAboveWater,
            sandFadeOutHeightAboveWater = settings.SandFadeOutHeightAboveWater,
            shorelineNoiseHeight = settings.ShorelineNoiseHeight,
            shorelineNoiseScale = settings.ShorelineNoiseScale,
            useHeightGatedRiverSand = settings.UseHeightGatedRiverSand,
            riverFullSandHeightAboveWater = settings.RiverFullSandHeightAboveWater,
            riverSandFadeOutHeightAboveWater = settings.RiverSandFadeOutHeightAboveWater,
            riverEdgeNoiseDistance = settings.RiverEdgeNoiseDistance,
            useDarkGrassVariation = settings.UseDarkGrassVariation,
            normalGrassLayerIndex = settings.NormalGrassLayerIndex,
            darkGrassLayerIndex = settings.DarkGrassLayerIndexSafe,
            darkGrassStrength = settings.DarkGrassStrength,
            darkGrassNoiseScale = settings.DarkGrassNoiseScale,
            darkGrassThreshold = settings.DarkGrassThreshold,
            useAltitudeSnow = settings.UseAltitudeSnow,
            snowStartHeight = settings.SnowStartHeight,
            snowFullHeight = settings.SnowFullHeight,
            snowlineNoiseHeight = settings.SnowlineNoiseHeight,
            snowlineNoiseScale = settings.SnowlineNoiseScale,
            snowStrength = settings.SnowStrength,
            snowLayerIndex = settings.SnowLayerIndex,
            useSlopeRock = settings.UseSlopeRock,
            slopeSampleDistance = settings.SlopeSampleDistance,
            sandLayerIndex = settings.SandLayerIndex,
            fallbackBiomeLayerIndex = settings.FallbackBiomeLayerIndex
        };

        int res = tSettings.resolution;
        Color[] pixels0 = new Color[res * res];
        Color[] pixels1 = new Color[res * res];

        Task calcTask = Task.Run(() =>
        {
            float[] weights = new float[8];

            for (int z = 0; z < res; z++)
            {
                for (int x = 0; x < res; x++)
                {
                    float u = res <= 1 ? 0f : x / (float)(res - 1);
                    float v = res <= 1 ? 0f : z / (float)(res - 1);

                    float worldX = cellWorldOrigin.x + u * cellSize;
                    float worldZ = cellWorldOrigin.z + v * cellSize;
                    float worldY = heightLookup(worldX, worldZ);

                    Vector3 worldPosition = new Vector3(worldX, worldY, worldZ);

                    // --- STEP 4: IMPLEMENT MULTI-TIER BLENDING ---
                    BiomeSplatProfile profile = biomeProfileLookup(worldPosition);

                    CalculateBiomeWeightsInPlace(weights, worldPosition, biomeProfileLookup, tSettings);
                    ApplyDarkGrassVariation(weights, worldPosition, tSettings);
                    ApplyAltitudeSnow(weights, worldPosition, tSettings);

                    float sandWeight = CalculateSandWeight(worldPosition, riverDistanceLookup, beachWidth, tSettings);
                    BlendTowardLayerInPlace(weights, tSettings.sandLayerIndex, sandWeight);

                    if (tSettings.useSlopeRock)
                    {
                        float slopeAngle = CalculateSlopeAngle(worldX, worldZ, heightLookup, tSettings);
                        
                        // Add noise to break up perfect math lines
                        float edgeNoise = Mathf.PerlinNoise(worldX * 0.1f, worldZ * 0.1f) * 10f;
                        float noisySlope = slopeAngle + edgeNoise;

                        // 1. Apply Mid-Slope (Mud) over Base
                        if (noisySlope > profile.midStart)
                        {
                            float mudWeight = SmoothStep01(Mathf.InverseLerp(profile.midStart, profile.midEnd, noisySlope));
                            BlendTowardLayerInPlace(weights, profile.midLayer, mudWeight);
                        }

                        // 2. Apply Steep-Slope (Rock) over Mud
                        if (noisySlope > profile.steepStart)
                        {
                            float rockWeight = SmoothStep01(Mathf.InverseLerp(profile.steepStart, profile.steepEnd, noisySlope));
                            BlendTowardLayerInPlace(weights, profile.steepLayer, rockWeight);
                        }
                    }

                    NormalizeWeights(weights, tSettings);

                    int pixelIndex = z * res + x;
                    pixels0[pixelIndex] = new Color(weights[0], weights[1], weights[2], weights[3]);
                    pixels1[pixelIndex] = new Color(weights[4], weights[5], weights[6], weights[7]);
                }
            }
        });

        yield return new WaitUntil(() => calcTask.IsCompleted);

        if (calcTask.IsFaulted)
        {
            Debug.LogError($"Splatmap Thread crashed: {calcTask.Exception}");
            yield break;
        }

        // 4. Create the textures back on the Main Thread
        Texture2D controlMap0 = CreateControlMap($"Control0_{cellWorldOrigin.x}_{cellWorldOrigin.z}", res);
        Texture2D controlMap1 = CreateControlMap($"Control1_{cellWorldOrigin.x}_{cellWorldOrigin.z}", res);

        controlMap0.SetPixels(pixels0);
        controlMap1.SetPixels(pixels1);

        controlMap0.Apply(updateMipmaps: false, makeNoLongerReadable: false);
        controlMap1.Apply(updateMipmaps: false, makeNoLongerReadable: false);

        onComplete?.Invoke(new WorldTerrainSplatmapResult
        {
            controlMap0 = controlMap0,
            controlMap1 = controlMap1
        });
    }

    private Texture2D CreateControlMap(string textureName, int resolution)
    {
        Texture2D texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false, true);
        texture.name = textureName;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        return texture;
    }

    // ==========================================
    // THREAD-SAFE LOGIC METHODS
    // ==========================================

    // --- REPLACED CalculateRockWeight WITH CalculateSlopeAngle ---
    private static float CalculateSlopeAngle(float worldX, float worldZ, Func<float, float, float> heightLookup, ThreadSafeSettings tSettings)
    {
        float d = Mathf.Max(0.01f, tSettings.slopeSampleDistance);
        float hL = heightLookup(worldX - d, worldZ);
        float hR = heightLookup(worldX + d, worldZ);
        float hD = heightLookup(worldX, worldZ - d);
        float hU = heightLookup(worldX, worldZ + d);

        float dhDx = (hR - hL) / (2f * d);
        float dhDz = (hU - hD) / (2f * d);

        Vector3 normal = new Vector3(-dhDx, 1f, -dhDz).normalized;
        return Vector3.Angle(normal, Vector3.up);
    }

    // --- UPDATED TO USE PROFILE'S BASE LAYER ---
    private static void CalculateBiomeWeightsInPlace(float[] weights, Vector3 worldPosition, Func<Vector3, BiomeSplatProfile> biomeProfileLookup, ThreadSafeSettings tSettings)
    {
        ClearWeights(weights);

        int sampleRadius = tSettings.biomeBlendSampleRadius;
        float blendRadius = tSettings.biomeBlendRadius;

        if (sampleRadius <= 0 || blendRadius <= 0f)
        {
            weights[biomeProfileLookup(worldPosition).baseLayer] = 1f;
            return;
        }

        float sampleStep = blendRadius / sampleRadius;

        for (int dz = -sampleRadius; dz <= sampleRadius; dz++)
        {
            for (int dx = -sampleRadius; dx <= sampleRadius; dx++)
            {
                Vector3 samplePosition = worldPosition;
                samplePosition.x += dx * sampleStep;
                samplePosition.z += dz * sampleStep;

                int layerIndex = biomeProfileLookup(samplePosition).baseLayer;
                float distance = new Vector2(dx, dz).magnitude;
                float distanceWeight = 1f / (1f + distance);

                weights[layerIndex] += distanceWeight;
            }
        }
        NormalizeWeights(weights, tSettings);
    }

    private static void ApplyDarkGrassVariation(float[] weights, Vector3 worldPosition, ThreadSafeSettings tSettings)
    {
        if (!tSettings.useDarkGrassVariation) return;

        int normalGrassLayer = Mathf.Clamp(tSettings.normalGrassLayerIndex, 0, 7);
        int darkGrassLayer = Mathf.Clamp(tSettings.darkGrassLayerIndex, 0, 7);

        if (normalGrassLayer == darkGrassLayer) return;

        float normalGrassWeight = weights[normalGrassLayer];
        if (normalGrassWeight <= 0.001f) return;

        float noise = Mathf.PerlinNoise(worldPosition.x * tSettings.darkGrassNoiseScale, worldPosition.z * tSettings.darkGrassNoiseScale);
        if (noise <= tSettings.darkGrassThreshold) return;

        float t = SmoothStep01(Mathf.InverseLerp(tSettings.darkGrassThreshold, 1f, noise));
        float transferAmount = normalGrassWeight * t * tSettings.darkGrassStrength;

        weights[normalGrassLayer] -= transferAmount;
        weights[darkGrassLayer] += transferAmount;
        NormalizeWeights(weights, tSettings);
    }

    private static void ApplyAltitudeSnow(float[] weights, Vector3 worldPosition, ThreadSafeSettings tSettings)
    {
        if (!tSettings.useAltitudeSnow) return;

        float noise = Mathf.PerlinNoise(worldPosition.x * tSettings.snowlineNoiseScale, worldPosition.z * tSettings.snowlineNoiseScale);
        float noisyHeight = worldPosition.y + (noise * 2f - 1f) * tSettings.snowlineNoiseHeight;

        if (noisyHeight <= tSettings.snowStartHeight) return;

        float t = SmoothStep01(Mathf.InverseLerp(tSettings.snowStartHeight, tSettings.snowFullHeight, noisyHeight));
        float snowWeight = Mathf.Clamp01(t * tSettings.snowStrength);

        BlendTowardLayerInPlace(weights, Mathf.Clamp(tSettings.snowLayerIndex, 0, 7), snowWeight);
        NormalizeWeights(weights, tSettings);
    }

    private static float CalculateSandWeight(Vector3 worldPosition, Func<Vector3, float> riverDistanceLookup, float beachWidth, ThreadSafeSettings tSettings)
    {
        float shorelineSandWeight = CalculateShorelineSandWeight(worldPosition, tSettings);
        float riverSandWeight = CalculateRiverBasedSandWeight(worldPosition, riverDistanceLookup, beachWidth, tSettings);
        return Mathf.Max(shorelineSandWeight, riverSandWeight);
    }

    private static float CalculateShorelineSandWeight(Vector3 worldPosition, ThreadSafeSettings tSettings)
    {
        float noise = Mathf.PerlinNoise(worldPosition.x * tSettings.shorelineNoiseScale, worldPosition.z * tSettings.shorelineNoiseScale);
        float noisyHeight = worldPosition.y + (noise * 2f - 1f) * tSettings.shorelineNoiseHeight;

        float fullSandHeight = tSettings.waterLevel + tSettings.fullSandHeightAboveWater;
        float fadeOutHeight = tSettings.waterLevel + tSettings.sandFadeOutHeightAboveWater;

        return CalculateHeightBandWeight(noisyHeight, fullSandHeight, fadeOutHeight);
    }

    private static float CalculateRiverBasedSandWeight(Vector3 worldPosition, Func<Vector3, float> riverDistanceLookup, float beachWidth, ThreadSafeSettings tSettings)
    {
        if (beachWidth <= 0f) return 0f;

        float distanceToRiver = riverDistanceLookup(worldPosition);
        float fullSandWidth = beachWidth * 0.65f;
        float fadeOutWidth = beachWidth * 1.35f;

        float noise = Mathf.PerlinNoise(worldPosition.x * tSettings.shorelineNoiseScale, worldPosition.z * tSettings.shorelineNoiseScale);
        float noisyDistance = distanceToRiver + (noise * 2f - 1f) * tSettings.riverEdgeNoiseDistance;

        float riverDistanceMask = 0f;
        if (noisyDistance <= fullSandWidth) riverDistanceMask = 1f;
        else if (noisyDistance < fadeOutWidth)
        {
            riverDistanceMask = 1f - SmoothStep01(Mathf.InverseLerp(fullSandWidth, fadeOutWidth, noisyDistance));
        }

        if (riverDistanceMask <= 0f || !tSettings.useHeightGatedRiverSand) return riverDistanceMask;

        float fullSandHeight = tSettings.waterLevel + tSettings.riverFullSandHeightAboveWater;
        float fadeOutHeight = tSettings.waterLevel + tSettings.riverSandFadeOutHeightAboveWater;
        float riverHeightGate = CalculateHeightBandWeight(worldPosition.y, fullSandHeight, fadeOutHeight);

        return riverDistanceMask * riverHeightGate;
    }

    private static float CalculateHeightBandWeight(float height, float fullWeightHeight, float zeroWeightHeight)
    {
        if (height <= fullWeightHeight) return 1f;
        if (height >= zeroWeightHeight) return 0f;
        return 1f - SmoothStep01(Mathf.InverseLerp(fullWeightHeight, zeroWeightHeight, height));
    }

    private static void BlendTowardLayerInPlace(float[] weights, int layerIndex, float blendAmount)
    {
        blendAmount = Mathf.Clamp01(blendAmount);
        layerIndex = Mathf.Clamp(layerIndex, 0, 7);
        if (blendAmount <= 0f) return;

        for (int i = 0; i < weights.Length; i++)
        {
            float target = i == layerIndex ? 1f : 0f;
            weights[i] = Mathf.Lerp(weights[i], target, blendAmount);
        }
    }

    private static void NormalizeWeights(float[] weights, ThreadSafeSettings tSettings)
    {
        float total = 0f;
        for (int i = 0; i < weights.Length; i++) total += weights[i];

        if (total <= 0.0001f)
        {
            ClearWeights(weights);
            weights[Mathf.Clamp(tSettings.fallbackBiomeLayerIndex, 0, 7)] = 1f;
            return;
        }

        for (int i = 0; i < weights.Length; i++) weights[i] /= total;
    }

    private static void ClearWeights(float[] weights)
    {
        for (int i = 0; i < weights.Length; i++) weights[i] = 0f;
    }

    private static float SmoothStep01(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }
}
using System;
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

    public WorldTerrainSplatmapResult BuildSplatMaps(
        Vector3 cellWorldOrigin,
        float cellSize,
        WorldGenerationController worldGenerationController,
        Func<Vector3, BiomeData> biomeLookup,
        Func<float, float, float> heightLookup
    )
    {
        if (settings == null)
        {
            Debug.LogError($"{nameof(WorldTerrainSplatmapBuilder)} has no TerrainSplatMapSettings assigned.");
            return default;
        }

        if (worldGenerationController == null)
        {
            Debug.LogError($"{nameof(WorldTerrainSplatmapBuilder)} needs a WorldGenerationController reference.");
            return default;
        }

        if (biomeLookup == null)
        {
            Debug.LogError($"{nameof(WorldTerrainSplatmapBuilder)} needs a biome lookup function.");
            return default;
        }

        if (heightLookup == null)
        {
            Debug.LogError($"{nameof(WorldTerrainSplatmapBuilder)} needs a height lookup function.");
            return default;
        }

        int resolution = Mathf.Max(8, settings.SplatMapResolution);

        Texture2D controlMap0 = CreateControlMap(
            $"Control0_{cellWorldOrigin.x}_{cellWorldOrigin.z}",
            resolution
        );

        Texture2D controlMap1 = CreateControlMap(
            $"Control1_{cellWorldOrigin.x}_{cellWorldOrigin.z}",
            resolution
        );

        Color[] pixels0 = new Color[resolution * resolution];
        Color[] pixels1 = new Color[resolution * resolution];

        float[] weights = new float[8];

        for (int z = 0; z < resolution; z++)
        {
            for (int x = 0; x < resolution; x++)
            {
                float u = resolution <= 1 ? 0f : x / (float)(resolution - 1);
                float v = resolution <= 1 ? 0f : z / (float)(resolution - 1);

                float worldX = cellWorldOrigin.x + u * cellSize;
                float worldZ = cellWorldOrigin.z + v * cellSize;
                float worldY = heightLookup(worldX, worldZ);

                Vector3 worldPosition = new Vector3(worldX, worldY, worldZ);

                CalculateBiomeWeightsInPlace(
                    weights,
                    worldPosition,
                    biomeLookup
                );

                ApplyDarkGrassVariation(weights, worldPosition);
                ApplyAltitudeSnow(weights, worldPosition);

                float sandWeight = CalculateSandWeight(
                    worldPosition,
                    worldGenerationController
                );

                BlendTowardLayerInPlace(
                    weights,
                    settings.SandLayerIndex,
                    sandWeight
                );

                if (settings.UseSlopeRock)
                {
                    float rockWeight = CalculateRockWeight(
                        worldX,
                        worldZ,
                        heightLookup
                    );

                    BlendTowardLayerInPlace(
                        weights,
                        settings.RockLayerIndex,
                        rockWeight
                    );
                }

                NormalizeWeights(weights);

                int pixelIndex = z * resolution + x;

                pixels0[pixelIndex] = new Color(
                    weights[0],
                    weights[1],
                    weights[2],
                    weights[3]
                );

                pixels1[pixelIndex] = new Color(
                    weights[4],
                    weights[5],
                    weights[6],
                    weights[7]
                );
            }
        }

        controlMap0.SetPixels(pixels0);
        controlMap1.SetPixels(pixels1);

        controlMap0.Apply(updateMipmaps: false, makeNoLongerReadable: false);
        controlMap1.Apply(updateMipmaps: false, makeNoLongerReadable: false);

        return new WorldTerrainSplatmapResult
        {
            controlMap0 = controlMap0,
            controlMap1 = controlMap1
        };
    }

    private Texture2D CreateControlMap(string textureName, int resolution)
    {
        Texture2D texture = new Texture2D(
            resolution,
            resolution,
            TextureFormat.RGBA32,
            mipChain: false,
            linear: true
        );

        texture.name = textureName;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        return texture;
    }

    private void CalculateBiomeWeightsInPlace(
        float[] weights,
        Vector3 worldPosition,
        Func<Vector3, BiomeData> biomeLookup
    )
    {
        ClearWeights(weights);

        int sampleRadius = settings.BiomeBlendSampleRadius;
        float blendRadius = settings.BiomeBlendRadius;

        if (sampleRadius <= 0 || blendRadius <= 0f)
        {
            BiomeData biome = biomeLookup(worldPosition);
            int layerIndex = GetBiomeLayerIndex(biome);

            weights[layerIndex] = 1f;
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

                BiomeData biome = biomeLookup(samplePosition);
                int layerIndex = GetBiomeLayerIndex(biome);

                float distance = new Vector2(dx, dz).magnitude;
                float distanceWeight = 1f / (1f + distance);

                weights[layerIndex] += distanceWeight;
            }
        }

        NormalizeWeights(weights);
    }

    private int GetBiomeLayerIndex(BiomeData biome)
    {
        if (biome == null)
        {
            return Mathf.Clamp(settings.FallbackBiomeLayerIndex, 0, 7);
        }

        return Mathf.Clamp(biome.terrainSplatLayerIndex, 0, 7);
    }

    private void ApplyDarkGrassVariation(float[] weights, Vector3 worldPosition)
    {
        if (!settings.UseDarkGrassVariation)
        {
            return;
        }

        int normalGrassLayer = Mathf.Clamp(settings.NormalGrassLayerIndex, 0, 7);
        int darkGrassLayer = Mathf.Clamp(settings.DarkGrassLayerIndex, 0, 7);

        if (normalGrassLayer == darkGrassLayer)
        {
            return;
        }

        float normalGrassWeight = weights[normalGrassLayer];

        if (normalGrassWeight <= 0.001f)
        {
            return;
        }

        float noise = Mathf.PerlinNoise(
            worldPosition.x * settings.DarkGrassNoiseScale,
            worldPosition.z * settings.DarkGrassNoiseScale
        );

        if (noise <= settings.DarkGrassThreshold)
        {
            return;
        }

        float t = Mathf.InverseLerp(
            settings.DarkGrassThreshold,
            1f,
            noise
        );

        t = SmoothStep01(t);

        float transferAmount = normalGrassWeight * t * settings.DarkGrassStrength;

        weights[normalGrassLayer] -= transferAmount;
        weights[darkGrassLayer] += transferAmount;

        NormalizeWeights(weights);
    }

    private void ApplyAltitudeSnow(float[] weights, Vector3 worldPosition)
    {
        if (!settings.UseAltitudeSnow)
        {
            return;
        }

        float noise = Mathf.PerlinNoise(
            worldPosition.x * settings.SnowlineNoiseScale,
            worldPosition.z * settings.SnowlineNoiseScale
        );

        float centeredNoise = noise * 2f - 1f;
        float noisyHeight = worldPosition.y + centeredNoise * settings.SnowlineNoiseHeight;

        if (noisyHeight <= settings.SnowStartHeight)
        {
            return;
        }

        float t = Mathf.InverseLerp(
            settings.SnowStartHeight,
            settings.SnowFullHeight,
            noisyHeight
        );

        t = SmoothStep01(t);

        float snowWeight = Mathf.Clamp01(t * settings.SnowStrength);
        int snowLayer = Mathf.Clamp(settings.SnowLayerIndex, 0, 7);

        BlendTowardLayerInPlace(weights, snowLayer, snowWeight);
        NormalizeWeights(weights);
    }

    private float CalculateSandWeight(
        Vector3 worldPosition,
        WorldGenerationController worldGenerationController
    )
    {
        float shorelineSandWeight = CalculateShorelineSandWeight(worldPosition);

        float riverSandWeight = CalculateRiverBasedSandWeight(
            worldPosition,
            worldGenerationController
        );

        return Mathf.Max(shorelineSandWeight, riverSandWeight);
    }

    private float CalculateShorelineSandWeight(Vector3 worldPosition)
    {
        float noisyHeight = GetNoisyHeight(
            worldPosition,
            settings.ShorelineNoiseHeight,
            settings.ShorelineNoiseScale
        );

        float fullSandHeight = settings.WaterLevel + settings.FullSandHeightAboveWater;
        float fadeOutHeight = settings.WaterLevel + settings.SandFadeOutHeightAboveWater;

        return CalculateHeightBandWeight(
            noisyHeight,
            fullSandHeight,
            fadeOutHeight
        );
    }

    private float CalculateRiverBasedSandWeight(
        Vector3 worldPosition,
        WorldGenerationController worldGenerationController
    )
    {
        if (worldGenerationController == null || !worldGenerationController.GenerateRivers)
        {
            return 0f;
        }

        float riverDistanceMask = CalculateRiverDistanceMask(
            worldPosition,
            worldGenerationController
        );

        if (riverDistanceMask <= 0f)
        {
            return 0f;
        }

        if (!settings.UseHeightGatedRiverSand)
        {
            return riverDistanceMask;
        }

        float riverHeightGate = CalculateRiverHeightGate(worldPosition);

        return riverDistanceMask * riverHeightGate;
    }

    private float CalculateRiverDistanceMask(
        Vector3 worldPosition,
        WorldGenerationController worldGenerationController
    )
    {
        float distanceToRiver = worldGenerationController.GetDistanceToRiverCenter(worldPosition);
        float beachWidth = worldGenerationController.BeachWidth;

        if (beachWidth <= 0f)
        {
            return 0f;
        }

        float fullSandWidth = beachWidth * 0.65f;
        float fadeOutWidth = beachWidth * 1.35f;

        float noise = Mathf.PerlinNoise(
            worldPosition.x * settings.ShorelineNoiseScale,
            worldPosition.z * settings.ShorelineNoiseScale
        );

        float centeredNoise = noise * 2f - 1f;
        float noisyDistance = distanceToRiver + centeredNoise * settings.RiverEdgeNoiseDistance;

        if (noisyDistance <= fullSandWidth)
        {
            return 1f;
        }

        if (noisyDistance >= fadeOutWidth)
        {
            return 0f;
        }

        float t = Mathf.InverseLerp(
            fullSandWidth,
            fadeOutWidth,
            noisyDistance
        );

        return 1f - SmoothStep01(t);
    }

    private float CalculateRiverHeightGate(Vector3 worldPosition)
    {
        float fullSandHeight = settings.WaterLevel + settings.RiverFullSandHeightAboveWater;
        float fadeOutHeight = settings.WaterLevel + settings.RiverSandFadeOutHeightAboveWater;

        return CalculateHeightBandWeight(
            worldPosition.y,
            fullSandHeight,
            fadeOutHeight
        );
    }

    private float CalculateHeightBandWeight(
        float height,
        float fullWeightHeight,
        float zeroWeightHeight
    )
    {
        if (height <= fullWeightHeight)
        {
            return 1f;
        }

        if (height >= zeroWeightHeight)
        {
            return 0f;
        }

        float t = Mathf.InverseLerp(
            fullWeightHeight,
            zeroWeightHeight,
            height
        );

        return 1f - SmoothStep01(t);
    }

    private float GetNoisyHeight(
        Vector3 worldPosition,
        float noiseHeight,
        float noiseScale
    )
    {
        float noise = Mathf.PerlinNoise(
            worldPosition.x * noiseScale,
            worldPosition.z * noiseScale
        );

        float centeredNoise = noise * 2f - 1f;

        return worldPosition.y + centeredNoise * noiseHeight;
    }

    private float CalculateRockWeight(
        float worldX,
        float worldZ,
        Func<float, float, float> heightLookup
    )
    {
        float d = Mathf.Max(0.01f, settings.SlopeSampleDistance);

        float hL = heightLookup(worldX - d, worldZ);
        float hR = heightLookup(worldX + d, worldZ);
        float hD = heightLookup(worldX, worldZ - d);
        float hU = heightLookup(worldX, worldZ + d);

        float dhDx = (hR - hL) / (2f * d);
        float dhDz = (hU - hD) / (2f * d);

        Vector3 normal = new Vector3(-dhDx, 1f, -dhDz).normalized;
        float slopeAngle = Vector3.Angle(normal, Vector3.up);

        if (slopeAngle <= settings.RockSlopeStart)
        {
            return 0f;
        }

        if (slopeAngle >= settings.RockSlopeEnd)
        {
            return 1f;
        }

        float t = Mathf.InverseLerp(
            settings.RockSlopeStart,
            settings.RockSlopeEnd,
            slopeAngle
        );

        return SmoothStep01(t);
    }

    private void BlendTowardLayerInPlace(
        float[] weights,
        int layerIndex,
        float blendAmount
    )
    {
        blendAmount = Mathf.Clamp01(blendAmount);
        layerIndex = Mathf.Clamp(layerIndex, 0, 7);

        if (blendAmount <= 0f)
        {
            return;
        }

        for (int i = 0; i < weights.Length; i++)
        {
            float target = i == layerIndex ? 1f : 0f;
            weights[i] = Mathf.Lerp(weights[i], target, blendAmount);
        }
    }

    private void NormalizeWeights(float[] weights)
    {
        float total = 0f;

        for (int i = 0; i < weights.Length; i++)
        {
            total += weights[i];
        }

        if (total <= 0.0001f)
        {
            ClearWeights(weights);

            int fallback = Mathf.Clamp(settings.FallbackBiomeLayerIndex, 0, 7);
            weights[fallback] = 1f;
            return;
        }

        for (int i = 0; i < weights.Length; i++)
        {
            weights[i] /= total;
        }
    }

    private void ClearWeights(float[] weights)
    {
        for (int i = 0; i < weights.Length; i++)
        {
            weights[i] = 0f;
        }
    }

    private float SmoothStep01(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }
}
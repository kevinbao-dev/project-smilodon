using UnityEngine;

public class CustomShaderAtmosphereRenderer : MonoBehaviour, IAtmosphereRenderer
{
    [SerializeField] private Material customSkyboxMaterial;

    public void ApplyState(AtmosphereState state, float sunAngle)
    {
        // Instead of setting RenderSettings, you push the data directly 
        // into your custom shader's exposed properties via Shader.SetGlobalColor or similar.
        customSkyboxMaterial.SetColor("_SkyTint", state.ambientSkyColor);
        customSkyboxMaterial.SetColor("_FogTint", state.fogColor);
        customSkyboxMaterial.SetFloat("_SunRotation", sunAngle);
    }
}
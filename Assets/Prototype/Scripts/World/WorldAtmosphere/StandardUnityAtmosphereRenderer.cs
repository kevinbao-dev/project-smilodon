using UnityEngine;

public class StandardUnityAtmosphereRenderer : MonoBehaviour, IAtmosphereRenderer
{
    [SerializeField] private Light directionalLight;

    public void ApplyState(AtmosphereState state, float sunAngle)
    {
        if (directionalLight != null)
        {
            directionalLight.color = state.sunColor;
            directionalLight.intensity = state.sunIntensity;
            directionalLight.transform.rotation = Quaternion.Euler(sunAngle, -30f, 0f);
        }

        RenderSettings.fog = state.enableFog;
        RenderSettings.fogColor = state.fogColor;
        RenderSettings.fogDensity = state.fogDensity;
        RenderSettings.ambientGroundColor = state.ambientGroundColor;
        RenderSettings.ambientEquatorColor = state.ambientEquatorColor;
        RenderSettings.ambientSkyColor = state.ambientSkyColor;
    }
}
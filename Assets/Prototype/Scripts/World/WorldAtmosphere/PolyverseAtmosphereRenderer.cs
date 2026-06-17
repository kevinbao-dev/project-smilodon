using UnityEngine;

public class PolyverseAtmosphereRenderer : MonoBehaviour, IAtmosphereRenderer
{
    [Header("Lighting")]
    [SerializeField] private Light directionalLight;

    [Header("Polyverse Skies Materials")]
    [Tooltip("Assign the Polyverse Day material here")]
    [SerializeField] private Material skyboxDay;
    [Tooltip("Assign the Polyverse Night material here")]
    [SerializeField] private Material skyboxNight;
    
    private Material instancedSkybox;

    private void Start()
    {
        // Instance the material so we don't permanently modify the source asset in the editor
        if (skyboxDay != null && skyboxNight != null)
        {
            instancedSkybox = new Material(skyboxDay);
            RenderSettings.skybox = instancedSkybox;
        }
    }

    public void ApplyState(AtmosphereState state, float sunAngle)
    {
        // 1. Update Directional Light (Sun/Moon)
        if (directionalLight != null)
        {
            directionalLight.color = state.sunColor;
            directionalLight.intensity = state.sunIntensity;
            
            // Rotate the light based on the angle provided by your controller
            directionalLight.transform.rotation = Quaternion.Euler(sunAngle, -30f, 0f);

            // Push the global vectors required by the Polyverse shaders
            Shader.SetGlobalVector("PolyverseSunDir", directionalLight.transform.forward);
            
            // Assuming the moon is opposite to the sun for the night skybox
            Shader.SetGlobalVector("PolyverseMoonDir", -directionalLight.transform.forward); 
        }

        // 2. Update Unity Environment / Fog (Driven by your Atmosphere Profiles)
        RenderSettings.fog = state.enableFog;
        RenderSettings.fogColor = state.fogColor;
        RenderSettings.fogDensity = state.fogDensity;
        
        RenderSettings.ambientGroundColor = state.ambientGroundColor;
        RenderSettings.ambientEquatorColor = state.ambientEquatorColor;
        RenderSettings.ambientSkyColor = state.ambientSkyColor;

        // 3. Drive Polyverse Skybox Blending
        if (instancedSkybox != null)
        {
            // Convert your 360-degree sun angle into a 0 to 1 float for Polyverse
            float polyverseTimeOfDay = CalculatePolyverseTime(sunAngle);
            
            // Lerp the shader properties between the two Polyverse materials
            instancedSkybox.Lerp(skyboxDay, skyboxNight, polyverseTimeOfDay);
        }
    }

    private float CalculatePolyverseTime(float sunAngle)
    {
        // Normalize the angle just in case
        float normalizedAngle = sunAngle % 360f;
        if (normalizedAngle < 0) normalizedAngle += 360f;

        // Mapping your sunAngle to Polyverse's expected 0 (Day) to 1 (Night)
        // In your controller: 0 = 6AM, 90 = Noon, 180 = 6PM, 270 = Midnight
        // Using a cosine wave creates a smooth, continuous transition between day and night materials.
        float cos = Mathf.Cos((normalizedAngle - 90f) * Mathf.Deg2Rad);
        
        // cos is 1 at Noon, -1 at Midnight.
        // InverseLerp maps 1 -> 0 (Full Day) and -1 -> 1 (Full Night)
        return Mathf.InverseLerp(1f, -1f, cos);
    }
}
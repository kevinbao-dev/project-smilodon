using UnityEngine;

[CreateAssetMenu(fileName = "NewAtmosphereProfile", menuName = "World/Atmosphere Profile")]
public class AtmosphereProfile : ScriptableObject
{
    [Header("Lighting")]
    public Color sunColor = Color.white;
    public float sunIntensity = 1f;
    
    [Header("Environment")]
    public Color ambientGroundColor = Color.black;
    public Color ambientEquatorColor = Color.gray;
    public Color ambientSkyColor = Color.cyan;
    
    [Header("Fog")]
    public bool enableFog = true;
    public Color fogColor = Color.gray;
    public float fogDensity = 0.01f;

    [Header("Weather (Optional)")]
    [Tooltip("Target volume for rain audio, wind intensity, etc.")]
    public float precipitationIntensity = 0f; 
}
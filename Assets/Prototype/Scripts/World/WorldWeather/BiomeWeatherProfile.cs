using UnityEngine;

[CreateAssetMenu(fileName = "NewBiomeWeatherProfile", menuName = "World/Biome Weather Profile")]
public class BiomeWeatherProfile : ScriptableObject
{
    [System.Serializable]
    public struct WeatherMapping
    {
        public GlobalWeatherState globalState;
        
        [Header("Local Reality")]
        public WeatherEffectType localEffectType;
        
        [Tooltip("The atmosphere profile to override the time-of-day profile (e.g., make it darker/foggier).")]
        public AtmosphereProfile atmosphereOverride;
        
        [Tooltip("The particle system to play (Rain, Snow, etc.)")]
        public GameObject weatherParticlePrefab;
    }

    [SerializeField] private WeatherMapping[] mappings;

    // Helper to pull the correct local mapping for the global state
    public WeatherMapping GetMappingForState(GlobalWeatherState state)
    {
        foreach (var map in mappings)
        {
            if (map.globalState == state) return map;
        }
        
        // Default fallback
        return new WeatherMapping { globalState = state, localEffectType = WeatherEffectType.None };
    }
}
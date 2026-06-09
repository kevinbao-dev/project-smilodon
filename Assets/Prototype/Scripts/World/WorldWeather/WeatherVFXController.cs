using UnityEngine;
using System.Collections.Generic;

public class WeatherVFXController : MonoBehaviour
{
    [System.Serializable]
    public struct WeatherParticleMapping
    {
        public WeatherEffectType effectType;
        [Tooltip("Ensure 'Play On Awake' and 'Emission' are disabled on the prefab by default.")]
        public ParticleSystem particleSystem;
    }

    [Header("Dependencies")]
    [SerializeField] private WorldWeatherManager weatherManager;

    [Header("VFX Setup")]
    [SerializeField] private List<WeatherParticleMapping> particleMappings;

    private ParticleSystem activeParticles;
    private WeatherEffectType currentEffect = WeatherEffectType.None;

    private void OnEnable()
    {
        if (weatherManager != null)
        {
            weatherManager.OnLocalWeatherResolved += HandleWeatherResolved;
        }
    }

    private void OnDisable()
    {
        if (weatherManager != null)
        {
            weatherManager.OnLocalWeatherResolved -= HandleWeatherResolved;
        }
    }

    private void HandleWeatherResolved(BiomeWeatherProfile.WeatherMapping mapping)
    {
        if (mapping.localEffectType == currentEffect) return;

        // Gracefully shut down the old weather
        if (activeParticles != null)
        {
            var oldEmission = activeParticles.emission;
            oldEmission.enabled = false;
            // We do NOT call Stop() here, otherwise existing particles vanish mid-air
        }

        currentEffect = mapping.localEffectType;
        activeParticles = null;

        if (currentEffect == WeatherEffectType.None) return;

        // Fire up the new weather
        foreach (var map in particleMappings)
        {
            if (map.effectType == currentEffect && map.particleSystem != null)
            {
                activeParticles = map.particleSystem;
                var newEmission = activeParticles.emission;
                newEmission.enabled = true;
                
                if (!activeParticles.isPlaying)
                {
                    activeParticles.Play();
                }
                break;
            }
        }
    }
}
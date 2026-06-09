using UnityEngine;
using System;

public class WorldWeatherManager : MonoBehaviour
{
    [Header("Dependencies")]
    [SerializeField] private WorldTimeManager timeManager;
    [SerializeField] private WorldGenerationController worldGenController;
    [SerializeField] private Transform playerTransform;

    [Header("Weather Logic")]
    [Tooltip("How many in-game hours between weather change rolls?")]
    [SerializeField] private int hoursBetweenWeatherRolls = 4;
    [SerializeField, Range(0f, 1f)] private float chanceToChangeWeather = 0.3f;

    // State
    private GlobalWeatherState currentGlobalState = GlobalWeatherState.Clear;
    private BiomeWeatherProfile currentBiomeProfile;
    private int hoursSinceLastRoll = 0;
    private Vector2Int lastPlayerCell = new Vector2Int(-999, -999);

    // Events
    public event Action<GlobalWeatherState> OnGlobalWeatherChanged;
    
    // Systems like your AtmosphereController or PlayerBuffManager will listen to this one
    public event Action<BiomeWeatherProfile.WeatherMapping> OnLocalWeatherResolved; 

    private void OnEnable()
    {
        if (timeManager != null) timeManager.OnHourChanged += HandleHourChanged;
    }

    private void OnDisable()
    {
        if (timeManager != null) timeManager.OnHourChanged -= HandleHourChanged;
    }

    private void Update()
    {
        // Track player movement to see if they crossed into a new biome
        if (playerTransform != null && worldGenController != null)
        {
            Vector2Int currentCell = worldGenController.GetCellCoord(playerTransform.position);
            if (currentCell != lastPlayerCell)
            {
                lastPlayerCell = currentCell;
                CheckPlayerBiome(currentCell);
            }
        }
    }

    private void HandleHourChanged(int hour)
    {
        hoursSinceLastRoll++;
        if (hoursSinceLastRoll >= hoursBetweenWeatherRolls)
        {
            hoursSinceLastRoll = 0;
            RollForWeatherChange();
        }
    }

    private void RollForWeatherChange()
    {
        if (UnityEngine.Random.value <= chanceToChangeWeather)
        {
            // Simple random pick for now. You could weight this later.
            Array values = Enum.GetValues(typeof(GlobalWeatherState));
            GlobalWeatherState newState = (GlobalWeatherState)values.GetValue(UnityEngine.Random.Range(0, values.Length));
            
            SetGlobalWeather(newState);
        }
    }

    public void SetGlobalWeather(GlobalWeatherState newState)
    {
        if (currentGlobalState == newState) return;

        currentGlobalState = newState;
        OnGlobalWeatherChanged?.Invoke(currentGlobalState);
        
        ResolveLocalWeather();
    }

    private void CheckPlayerBiome(Vector2Int cellCoord)
    {
        // Assuming your biome class has a reference to its BiomeWeatherProfile
        var biome = worldGenController.GetBiomeForCell(cellCoord);
        
        if (biome != null && biome.weatherProfile != null)
        {
            if (currentBiomeProfile != biome.weatherProfile)
            {
                currentBiomeProfile = biome.weatherProfile;
                ResolveLocalWeather(); // Biome changed, so local weather might change
            }
        }
    }

    private void ResolveLocalWeather()
    {
        if (currentBiomeProfile == null) return;

        var localMapping = currentBiomeProfile.GetMappingForState(currentGlobalState);
        OnLocalWeatherResolved?.Invoke(localMapping);
    }
}
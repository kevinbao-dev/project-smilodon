using UnityEngine;
using TMPro;

public class DebugTimeUI : MonoBehaviour
{
    [SerializeField] private WorldTimeManager timeManager;
    [SerializeField] private WorldAtmosphereController atmosphereController;
    [SerializeField] private WorldWeatherManager weatherManager; // NEW DEPENDENCY
    [SerializeField] private TextMeshProUGUI debugText;

    private int currentDay = 1;
    private int currentHour = 8;
    private int currentMinute = 0;
    private string currentProfileName = "Unknown";
    private string currentGlobalWeather = "Clear"; // NEW STATE

    private void OnEnable()
    {
        if (timeManager != null)
        {
            timeManager.OnTimeTicked += UpdateTimeData;
            timeManager.OnDayChanged += UpdateDayData;
        }

        if (atmosphereController != null)
        {
            atmosphereController.OnProfileChanged += UpdateProfileData;
        }

        // NEW: Subscribe to weather
        if (weatherManager != null)
        {
            weatherManager.OnGlobalWeatherChanged += UpdateWeatherData;
        }
    }

    private void OnDisable()
    {
        if (timeManager != null)
        {
            timeManager.OnTimeTicked -= UpdateTimeData;
            timeManager.OnDayChanged -= UpdateDayData;
        }

        if (atmosphereController != null)
        {
            atmosphereController.OnProfileChanged -= UpdateProfileData;
        }

        // NEW: Unsubscribe to weather
        if (weatherManager != null)
        {
            weatherManager.OnGlobalWeatherChanged -= UpdateWeatherData;
        }
    }

    private void UpdateTimeData(int hour, int minute)
    {
        currentHour = hour;
        currentMinute = minute;
        RefreshUI();
    }

    private void UpdateDayData(int day)
    {
        currentDay = day;
        RefreshUI();
    }

    private void UpdateProfileData(string profileName)
    {
        currentProfileName = profileName;
        RefreshUI();
    }

    private void UpdateWeatherData(GlobalWeatherState newState)
    {
        currentGlobalWeather = newState.ToString();
        RefreshUI();
    }

    private void RefreshUI()
    {
        if (debugText == null) return;

        debugText.text = $"Day {currentDay} - {currentHour:D2}:{currentMinute:D2}\n" +
                         $"Profile: {currentProfileName}\n" +
                         $"Weather: {currentGlobalWeather}";
    }

    private void Update()
    {
        if (weatherManager == null) return;

        // Press Z, X, C, V to force a weather state override
        if (Input.GetKeyDown(KeyCode.Z)) weatherManager.SetGlobalWeather(GlobalWeatherState.Clear);
        if (Input.GetKeyDown(KeyCode.X)) weatherManager.SetGlobalWeather(GlobalWeatherState.Overcast);
        if (Input.GetKeyDown(KeyCode.C)) weatherManager.SetGlobalWeather(GlobalWeatherState.Precipitation);
        if (Input.GetKeyDown(KeyCode.V)) weatherManager.SetGlobalWeather(GlobalWeatherState.SevereStorm);
    }
}
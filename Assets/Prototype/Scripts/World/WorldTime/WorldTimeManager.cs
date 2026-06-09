using UnityEngine;
using System;

public class WorldTimeManager : MonoBehaviour
{
    [Header("Time Settings")]
    [Tooltip("How many real-world minutes does a full in-game day take?")]
    [SerializeField] private float realMinutesPerGameDay = 24f;
    [SerializeField] private int startHour = 8;

    [Header("Phase Thresholds (24h format)")]
    [SerializeField] private float morningStartHour = 6f;
    [SerializeField] private float dayStartHour = 8f;
    [SerializeField] private float eveningStartHour = 18f;
    [SerializeField] private float nightStartHour = 20f;

    // State Variables
    private float currentTime; // In hours (0.00 to 24.00)
    private int currentDay = 1;
    private TimePhase currentPhase;
    
    private int lastBroadcastedMinute = -1;
    private int lastBroadcastedHour = -1;

    // === The Heartbeat Events ===
    public event Action<int, int> OnTimeTicked;      // hour, minute
    public event Action<int> OnHourChanged;          // hour
    public event Action<int> OnDayChanged;           // day
    public event Action<TimePhase> OnPhaseChanged;   // phase

    // Getters for other systems to poll if needed
    public float CurrentTime => currentTime;
    public int CurrentDay => currentDay;
    public TimePhase CurrentPhase => currentPhase;

    private void Start()
    {
        currentTime = startHour;
        UpdatePhase(true); // Force initial phase evaluation
    }

    private void Update()
    {
        // Calculate how much in-game time has passed this frame
        // 24 hours / realMinutesPerDay / 60 seconds
        float gameHoursPerRealSecond = 24f / (realMinutesPerGameDay * 60f);
        currentTime += Time.deltaTime * gameHoursPerRealSecond;

        if (currentTime >= 24f)
        {
            currentTime -= 24f;
            currentDay++;
            OnDayChanged?.Invoke(currentDay);
        }

        CheckTimeEvents();
    }

    private void CheckTimeEvents()
    {
        int currentHour = Mathf.FloorToInt(currentTime);
        int currentMinute = Mathf.FloorToInt((currentTime - currentHour) * 60f);

        // Broadcast Minute Tick (Great for continuous UI updates or fine-grained checks)
        if (currentMinute != lastBroadcastedMinute)
        {
            lastBroadcastedMinute = currentMinute;
            OnTimeTicked?.Invoke(currentHour, currentMinute);
        }

        // Broadcast Hour Tick (Great for spawners, weather changes, AI schedules)
        if (currentHour != lastBroadcastedHour)
        {
            lastBroadcastedHour = currentHour;
            OnHourChanged?.Invoke(currentHour);
            UpdatePhase();
        }
    }

    private void UpdatePhase(bool forceInit = false)
    {
        TimePhase newPhase;

        if (currentTime >= morningStartHour && currentTime < dayStartHour)
            newPhase = TimePhase.Morning;
        else if (currentTime >= dayStartHour && currentTime < eveningStartHour)
            newPhase = TimePhase.Day;
        else if (currentTime >= eveningStartHour && currentTime < nightStartHour)
            newPhase = TimePhase.Evening;
        else
            newPhase = TimePhase.Night;

        if (newPhase != currentPhase || forceInit)
        {
            currentPhase = newPhase;
            OnPhaseChanged?.Invoke(currentPhase);
        }
    }

    // Optional: Method to fast-forward time (e.g., sleeping in a bed)
    public void AdvanceTime(float hoursToAdvance)
    {
        currentTime += hoursToAdvance;
        // In a real implementation, you'd want a while loop here to cleanly 
        // trigger the OnHour and OnDay events that were skipped during sleep.
    }

    // --- ADD TO: WorldTimeManager.cs ---

    public TimeSaveData GetSaveData()
    {
        return new TimeSaveData 
        { 
            currentTime = this.currentTime, 
            currentDay = this.currentDay 
        };
    }

    public void LoadSaveData(TimeSaveData saveData)
    {
        if (saveData == null) return;

        currentTime = saveData.currentTime;
        currentDay = saveData.currentDay;

        // Reset broadcast trackers so they are guaranteed to fire on load
        lastBroadcastedHour = -1;
        lastBroadcastedMinute = -1;

        // Force the event cascade immediately
        CheckTimeEvents();
        UpdatePhase(true); 
    }
}
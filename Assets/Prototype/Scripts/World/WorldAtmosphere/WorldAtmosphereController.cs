using UnityEngine;
using System.Collections;
using System;

public class WorldAtmosphereController : MonoBehaviour
{
    [Header("Dependencies")]
    [SerializeField] private WorldTimeManager timeManager;
    
    // We can use a MonoBehaviour that implements the interface, 
    // or use GetComponent<IAtmosphereRenderer>() on awake.
    private IAtmosphereRenderer activeRenderer;

    [Header("Atmosphere Profiles")]
    [SerializeField] private AtmosphereProfile morningProfile;
    [SerializeField] private AtmosphereProfile dayProfile;
    [SerializeField] private AtmosphereProfile eveningProfile;
    [SerializeField] private AtmosphereProfile nightProfile;

    [SerializeField] private float transitionDuration = 10f;
    
    public event Action<string> OnProfileChanged;

    private Coroutine transitionCoroutine;
    private AtmosphereProfile currentProfileTarget;
    private AtmosphereState currentState; // Holds the current exact values
    private float currentSunAngle;

    private void Awake()
    {
        // Grab whatever renderer is attached to this object or child objects
        activeRenderer = GetComponentInChildren<IAtmosphereRenderer>();
    }

    private void OnEnable()
    {
        if (timeManager != null)
        {
            timeManager.OnPhaseChanged += HandlePhaseChanged;
        }
    }

    private void OnDisable()
    {
        if (timeManager != null)
        {
            timeManager.OnPhaseChanged -= HandlePhaseChanged;
        }
    }

    private void Update()
    {
        if (timeManager == null || activeRenderer == null) return;

        // Calculate the sun angle continuously based on the exact float time
        // Subtracting 6 means 6 AM is exactly 0 degrees (sunrise)
        currentSunAngle = Mathf.Lerp(0f, 360f, (timeManager.CurrentTime - 6f) / 24f);

        // If we are NOT currently in the middle of a 10-second atmosphere crossfade, 
        // push the state to the renderer so the rotation updates every frame.
        // (If we ARE transitioning, the coroutine is already calling ApplyState for us)
        if (transitionCoroutine == null)
        {
            activeRenderer.ApplyState(currentState, currentSunAngle);
        }
    }
    
    private void HandlePhaseChanged(TimePhase newPhase)
    {
        AtmosphereProfile nextProfile = GetProfileForPhase(newPhase);

        if (nextProfile != currentProfileTarget)
        {
            // Check if this is the very first time we are setting a profile (e.g. on game load)
            bool isInitialLoad = (currentProfileTarget == null);
            
            currentProfileTarget = nextProfile;
            
            // Notify UI
            OnProfileChanged?.Invoke(nextProfile.name);

            if (transitionCoroutine != null) StopCoroutine(transitionCoroutine);

            if (isInitialLoad)
            {
                // Snap instantly so the player doesn't see a transition when loading the game
                SnapAtmosphere(nextProfile);
            }
            else
            {
                transitionCoroutine = StartCoroutine(TransitionAtmosphere(nextProfile));
            }
        }
    }

    private IEnumerator TransitionAtmosphere(AtmosphereProfile target)
    {
        float elapsed = 0f;
        AtmosphereState startState = currentState; 
        
        // Immediate toggle for bools
        currentState.enableFog = target.enableFog;

        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / transitionDuration);

            // Calculate the blended state
            currentState.sunColor = Color.Lerp(startState.sunColor, target.sunColor, t);
            currentState.sunIntensity = Mathf.Lerp(startState.sunIntensity, target.sunIntensity, t);
            
            currentState.ambientGroundColor = Color.Lerp(startState.ambientGroundColor, target.ambientGroundColor, t); 
            currentState.ambientEquatorColor = Color.Lerp(startState.ambientEquatorColor, target.ambientEquatorColor, t);
            currentState.ambientSkyColor = Color.Lerp(startState.ambientSkyColor, target.ambientSkyColor, t);
            
            currentState.fogColor = Color.Lerp(startState.fogColor, target.fogColor, t);
            currentState.fogDensity = Mathf.Lerp(startState.fogDensity, target.fogDensity, t);

            // Push to the renderer
            activeRenderer?.ApplyState(currentState, currentSunAngle);

            yield return null;
        }
    }

    private void HandleTimeTicked(int currentHour, int currentMinute)
    {
        float timeInHours = currentHour + (currentMinute / 60f);
        currentSunAngle = Mathf.Lerp(0f, 360f, (timeInHours - 6f) / 24f);
        
        // Push the rotation update even if we aren't lerping colors
        activeRenderer?.ApplyState(currentState, currentSunAngle);
    }

    private AtmosphereProfile GetProfileForPhase(TimePhase phase)
    {
        return phase switch
        {
            TimePhase.Morning => morningProfile,
            TimePhase.Day => dayProfile,
            TimePhase.Evening => eveningProfile,
            TimePhase.Night => nightProfile,
            _ => dayProfile
        };
    }

    // --- UPDATE IN: WorldAtmosphereController.cs ---

    // NEW: Expose an event for the UI



    // NEW: Instant snap method
    private void SnapAtmosphere(AtmosphereProfile target)
    {
        currentState.sunColor = target.sunColor;
        currentState.sunIntensity = target.sunIntensity;
        currentState.ambientGroundColor = target.ambientGroundColor;
        currentState.ambientEquatorColor = target.ambientEquatorColor;
        currentState.ambientSkyColor = target.ambientSkyColor;
        currentState.enableFog = target.enableFog;
        currentState.fogColor = target.fogColor;
        currentState.fogDensity = target.fogDensity;

        activeRenderer?.ApplyState(currentState, currentSunAngle);
    }
}
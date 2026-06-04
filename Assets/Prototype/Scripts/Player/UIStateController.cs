using UnityEngine;

public class UIStateController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameStateController gameStateController;

    [Header("UI Roots")]
    [SerializeField] private GameObject gameplayHUDRoot;
    [SerializeField] private GameObject crosshairHUDRoot;
    [SerializeField] private GameObject buildModeHUDRoot;
    [SerializeField] private GameObject inventoryHUDRoot;
    [SerializeField] private GameObject pauseMenuHUDRoot;

    private void OnEnable()
    {
        if (gameStateController != null)
        {
            gameStateController.OnGameStateChanged += HandleGameStateChanged;
        }
    }

    private void OnDisable()
    {
        if (gameStateController != null)
        {
            gameStateController.OnGameStateChanged -= HandleGameStateChanged;
        }
    }

    private void Start()
    {
        if (gameStateController != null)
        {
            ApplyUIForState(gameStateController.CurrentState);
        }
    }

    private void HandleGameStateChanged(GameState prevState, GameState newState)
    { 
        ApplyUIForState(newState);
    }
    
    private void ApplyUIForState(GameState newState)
    {
        HideAll();

        switch (newState)
        {
            case GameState.Playing:
                SetActive(gameplayHUDRoot, true);
                SetActive(crosshairHUDRoot, true);
                break;

            case GameState.BuildMode:
                SetActive(gameplayHUDRoot, true);
                SetActive(buildModeHUDRoot, true);
                break;

            case GameState.BuildCatalog:
                SetActive(gameplayHUDRoot, true);
                SetActive(buildModeHUDRoot, true);
                break;

            case GameState.InventoryOpen:
                SetActive(gameplayHUDRoot, true);
                SetActive(inventoryHUDRoot, true);
                break;

            case GameState.Paused:
                SetActive(pauseMenuHUDRoot, true);
                break;
        }
    }

    private void HideAll()
    {
        SetActive(gameplayHUDRoot, false);
        SetActive(crosshairHUDRoot, false);
        SetActive(buildModeHUDRoot, false);
        SetActive(inventoryHUDRoot, false);
        SetActive(pauseMenuHUDRoot, false);
    }

    private void SetActive(GameObject target, bool isActive)
    {
        if (target != null)
        {
            target.SetActive(isActive);
        }
    }
}
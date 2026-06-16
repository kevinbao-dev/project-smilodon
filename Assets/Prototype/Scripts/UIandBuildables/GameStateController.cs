using System;
using UnityEngine;
using Unity.Cinemachine;
using TMPro;

public class GameStateController : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private CinemachineInputAxisController cameraInputController;
    [SerializeField] private PlayerInputActions playerInputActions;

    [Header("UI")]
    [SerializeField] private PlayerInventoryUI playerInventoryUI;
    [SerializeField] private PauseMenuUI pauseMenuUI;
    [SerializeField] private TMP_Text displayStateText;
    [SerializeField] private WorldMapUI worldMapUI;

    [Header("Player Equipment")]
    [SerializeField] private PlayerEquipment playerEquipment;

    [Header("Saving")]
    [SerializeField] private SaveController saveController;

    public GameState CurrentState { get; private set; } = GameState.Playing;

    public bool IsAttacking { get; private set; }

    public event Action<GameState, GameState> OnGameStateChanged;

    public bool CanSprintAndWalk => CurrentState == GameState.Playing && !IsAttacking;

    public bool CanMove => CurrentState != GameState.Paused;
    public bool CanJump => CurrentState == GameState.Playing && !IsAttacking;

    public bool CanAttack => CurrentState == GameState.Playing;

    public bool CanInteract => CurrentState == GameState.Playing && !IsAttacking;

    public bool CanUseCamera =>
        CurrentState == GameState.Playing ||
        CurrentState == GameState.BuildMode;

    public bool CanUseCameraZoom => CurrentState == GameState.Playing;

    public bool CanUseHotbar => CurrentState == GameState.Playing && !IsAttacking;
    
    public bool IsDodging { get; private set; }

    public void SetDodgingState(bool isDodging)
    {
        IsDodging = isDodging;
    }

    private void Awake()
    {
        if (playerInputActions == null)
        {
            playerInputActions = new PlayerInputActions();
        }
    }

    private void OnEnable()
    {
        playerInputActions.Enable();
    }

    private void OnDisable()
    {
        playerInputActions.Disable();
    }

    private void Update()
    {
        HandleInput();
        UpdateDebugStateText();
    }

    private void HandleInput()
    {
        if (playerInputActions.Player.Inventory.triggered)
        {
            HandleInventoryPressed();
        }

        if (playerInputActions.Player.Escape.triggered)
        {
            HandleEscapePressed();
        }

        if (playerInputActions.Player.Build.triggered)
        {
            HandleBuildPressed();
        }

        if (playerInputActions.Player.RightClick.triggered)
        {
            HandleRightClickPressed();
        }

        if (playerInputActions.Player.Map.triggered)
        {
            HandleMapPressed();
        }
    }

    private void UpdateDebugStateText()
    {
        if (displayStateText == null)
        {
            return;
        }

        displayStateText.text = CurrentState.ToString();
    }

    public void SetState(GameState newGameState)
    {
        if (CurrentState == newGameState)
        {
            return;
        }

        GameState previousGameState = CurrentState;
        CurrentState = newGameState;

        ApplyStateRules(newGameState);

        OnGameStateChanged?.Invoke(previousGameState, newGameState);
    }

    private void ApplyStateRules(GameState gameState)
    {
        bool paused = gameState == GameState.Paused;

        bool cameraActive =
            gameState == GameState.Playing ||
            gameState == GameState.BuildMode;

        bool cursorVisible =
            gameState == GameState.InventoryOpen ||
            gameState == GameState.BuildCatalog ||
            gameState == GameState.Paused;

        Time.timeScale = paused ? 0f : 1f;

        if (cameraInputController != null)
        {
            cameraInputController.enabled = cameraActive;
        }

        Cursor.visible = cursorVisible;
        Cursor.lockState = cursorVisible
            ? CursorLockMode.None
            : CursorLockMode.Locked;
    }

    public void ReturnToGameplay()
    {
        SetState(GameState.Playing);
    }

    public void HandleEscapePressed()
    {
        switch (CurrentState)
        {
            case GameState.InventoryOpen:
                RequestCloseInventory();
                break;

            case GameState.Paused:
                RequestClosePauseMenu();
                break;

            case GameState.Playing:
                RequestOpenPauseMenu();
                break;

            case GameState.BuildMode:
                RequestCloseBuildMode();
                break;

            case GameState.BuildCatalog:
                RequestCloseBuildCatalog();
                break;

            case GameState.MapOpen:
                RequestCloseMap();
                break;
        }
    }

    public void HandleInventoryPressed()
    {
        switch (CurrentState)
        {
            case GameState.InventoryOpen:
                RequestCloseInventory();
                break;

            case GameState.Playing:
                RequestOpenInventory();
                break;
        }
    }

    public void HandleBuildPressed()
    {
        switch (CurrentState)
        {
            case GameState.Playing:
                RequestOpenBuildMode();
                break;

            case GameState.BuildMode:
                RequestCloseBuildMode();
                break;

            case GameState.BuildCatalog:
                RequestCloseBuildCatalog();
                break;
        }
    }

    public void HandleMapPressed()
    {
        switch (CurrentState)
        {
            case GameState.Playing:
                RequestOpenMap();
                break;

            case GameState.MapOpen:
                RequestCloseMap();
                break;
        }
    }

    public void HandleRightClickPressed()
    {
        switch (CurrentState)
        {
            case GameState.BuildMode:
                RequestOpenBuildCatalog();
                break;

            case GameState.BuildCatalog:
                RequestCloseBuildCatalog();
                break;
        }
    }

    public void RequestOpenInventory()
    {
        if (CurrentState != GameState.Playing)
        {
            return;
        }

        if (playerInventoryUI != null)
        {
            playerInventoryUI.OpenInventory();
        }

        SetState(GameState.InventoryOpen);
    }

    public void RequestCloseInventory()
    {
        if (CurrentState != GameState.InventoryOpen)
        {
            return;
        }

        if (playerInventoryUI != null)
        {
            playerInventoryUI.CloseInventory();
        }

        ReturnToGameplay();
    }

    public void RequestOpenPauseMenu()
    {
        if (CurrentState != GameState.Playing)
        {
            return;
        }

        if (pauseMenuUI != null)
        {
            pauseMenuUI.OpenPauseMenu();
        }

        SetState(GameState.Paused);
    }

    public void RequestClosePauseMenu()
    {
        if (CurrentState != GameState.Paused)
        {
            return;
        }

        if (pauseMenuUI != null)
        {
            pauseMenuUI.ClosePauseMenu();
        }

        ReturnToGameplay();
    }

    public void RequestOpenMap()
    {
        if (CurrentState != GameState.Playing)
        {
            return;
        }

        if (worldMapUI != null)
        {
            worldMapUI.OpenMap();
        }

        SetState(GameState.MapOpen);
    }

    public void RequestCloseMap()
    {
        if (CurrentState != GameState.MapOpen)
        {
            return;
        }

        if (worldMapUI != null)
        {
            worldMapUI.CloseMap();
        }

        ReturnToGameplay();
    }

    public void RequestOpenBuildMode()
    {
        if (CurrentState != GameState.Playing)
        {
            return;
        }

        SetBuildModeVisualsEnabled(true);
        SetState(GameState.BuildMode);
    }

    public void RequestCloseBuildMode()
    {
        if (CurrentState != GameState.BuildMode)
        {
            return;
        }

        SetBuildModeVisualsEnabled(false);
        ReturnToGameplay();
    }

    public void RequestOpenBuildCatalog()
    {
        if (CurrentState != GameState.BuildMode)
        {
            return;
        }

        SetState(GameState.BuildCatalog);
    }

    public void RequestCloseBuildCatalog()
    {
        if (CurrentState != GameState.BuildCatalog)
        {
            return;
        }

        SetState(GameState.BuildMode);
    }

    private void SetBuildModeVisualsEnabled(bool enabled)
    {
        if (playerInventoryUI != null)
        {
            playerInventoryUI.SetHotbarEnabled(!enabled);
        }

        if (playerEquipment != null)
        {
            playerEquipment.SetBuildToolEnabled(enabled);
        }
    }

    public void RequestSaveGame()
    {
        if (CurrentState != GameState.Paused)
        {
            return;
        }

        if (saveController == null)
        {
            ShowStatusFeedback("Save failed");
            return;
        }

        bool success = saveController.SaveGame();

        ShowStatusFeedback(success ? "Saved successfully" : "Save failed");
    }

    public void SetAttackingState(bool isAttacking)
    {
        IsAttacking = isAttacking;
    }

    private void ShowStatusFeedback(string message)
    {
        if (FeedbackManager.Instance == null)
        {
            return;
        }

        FeedbackManager.Instance.ShowStatusMessage(message);
    }
}
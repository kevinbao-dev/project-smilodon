using System;
using UnityEngine;
using Unity.Cinemachine;
using TMPro;

public class GameStateController : MonoBehaviour
{
    [SerializeField] private CinemachineInputAxisController cameraInputController;
    [SerializeField] private PlayerInputActions playerInputActions;
    [SerializeField] private PlayerInventoryUI playerInventoryUI;
    [SerializeField] private PlayerEquipment playerEquipment;
    [SerializeField] private PauseMenuUI pauseMenuUI;
    [SerializeField] private TMP_Text displayStateText;
    [SerializeField] private SaveController saveController;

    public GameState CurrentState { get; private set; } = GameState.Playing;
    public event Action<string> OnStatusShowMessageRequested;
    public event Action OnStatusHideRequested;
    public static event Action<string> OnFeedbackMessageRequested;

    public event Action<GameState, GameState> OnGameStateChanged;
    public bool CanSprintAndWalk =>
        CurrentState == GameState.Playing;
    public bool CanMove =>
        CurrentState != GameState.Paused;
    
    public bool CanAttack =>
        CurrentState == GameState.Playing;

    public bool CanInteract =>
        CurrentState == GameState.Playing;
    
    public bool CanUseCamera =>
        CurrentState == GameState.Playing || 
        CurrentState == GameState.BuildMode;

    public bool CanUseCameraZoom =>
        CurrentState == GameState.Playing;

    public bool CanUseHotbar =>
        CurrentState == GameState.Playing;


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
        if (playerInputActions.Player.Inventory.triggered) HandleInventoryPressed();
        if (playerInputActions.Player.Escape.triggered) HandleEscapePressed();
        if (playerInputActions.Player.Build.triggered) HandleBuildPressed();
        if (playerInputActions.Player.RightClick.triggered) HandleRightClickPressed();

        displayStateText.text = CurrentState.ToString();
    }
        public void SetState(GameState newGameState)
    {
        if (CurrentState == newGameState) return;

        GameState prevGameState = CurrentState;
        CurrentState = newGameState;

        ApplyStateRules(newGameState);

        OnGameStateChanged?.Invoke(prevGameState, newGameState);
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

    public void BroadcastFeedbackMessage(string message)
    {
        OnFeedbackMessageRequested?.Invoke(message);
    }

    public void BroadcastStatusMessage(string message)
    {
        OnStatusShowMessageRequested?.Invoke(message);
    }
    public void BroadcastHideStatusMessage()
    {
        OnStatusHideRequested?.Invoke();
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
                pauseMenuUI.ClosePauseMenu();
                ReturnToGameplay();
                break;
            case GameState.Playing:
                pauseMenuUI.OpenPauseMenu();
                SetState(GameState.Paused);
                break;
            case GameState.BuildMode:
                RequestCloseBuildMode();
                playerInventoryUI.SetHotbarEnabled(true);
                playerEquipment.SetBuildToolEnabled(false);
                break;
            case GameState.BuildCatalog:
                RequestCloseBuildCatalog();
                break;
            case GameState.MapOpen:
                //TODO: CloseMap
                ReturnToGameplay();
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
        switch(CurrentState)
        {
            case GameState.Playing:
                RequestOpenBuildMode();
                playerInventoryUI.SetHotbarEnabled(false);
                playerEquipment.SetBuildToolEnabled(true);
                break;
            case GameState.BuildMode:
                RequestCloseBuildMode();
                playerInventoryUI.SetHotbarEnabled(true);
                playerEquipment.SetBuildToolEnabled(false);
                break;
            case GameState.BuildCatalog:
                RequestCloseBuildCatalog();
                break;
        }
    }
    public void HandleRightClickPressed()
    {
        switch(CurrentState)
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
        if (CurrentState != GameState.Playing) return;

        playerInventoryUI.OpenInventory();
        SetState(GameState.InventoryOpen);
    }

    public void RequestCloseInventory()
    {
        playerInventoryUI.CloseInventory();
        ReturnToGameplay();
    }
    public void RequestOpenBuildMode()
    {
        if (CurrentState != GameState.Playing) return;
        SetState(GameState.BuildMode);
    }

    public void RequestCloseBuildMode()
    {
        if (CurrentState != GameState.BuildMode) return;
        ReturnToGameplay();
    }
    public void RequestOpenBuildCatalog()
    {
        if (CurrentState != GameState.BuildMode) return;
        SetState(GameState.BuildCatalog);
    }

    public void RequestCloseBuildCatalog()
    {
        if (CurrentState != GameState.BuildCatalog) return;
        SetState(GameState.BuildMode);
    }

    public void RequestSaveGame()
    {
        //TODO: change this eventually / rethink - might need autosave
        if (CurrentState != GameState.Paused) return;
        if (saveController == null) return;

        bool success = saveController.SaveGame();
        BroadcastFeedbackMessage(success ? "Saved successfully" : "Save failed");
    }
}

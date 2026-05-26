using System;
using UnityEngine;
using Unity.Cinemachine;

public class GameStateController : MonoBehaviour
{
    [SerializeField] private CinemachineInputAxisController cameraInputController;
    [SerializeField] private PlayerInputActions playerInputActions;
    [SerializeField] private PlayerInventoryUI playerInventoryUI;

    public GameState CurrentState { get; private set; } = GameState.Playing;

    public event Action<GameState, GameState> OnGameStateChanged;

    public bool IsGameplayBlocked =>
        CurrentState != GameState.Playing;

    public bool IsPaused =>
        CurrentState == GameState.Paused;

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
        bool gameplayActive = gameState == GameState.Playing;
        bool paused = gameState == GameState.Paused;

        Time.timeScale = paused ? 0f : 1f;

        if (cameraInputController != null)
        {
            cameraInputController.enabled = gameplayActive;
        }

        Cursor.visible = !gameplayActive;
        Cursor.lockState = gameplayActive
            ? CursorLockMode.Locked
            : CursorLockMode.None;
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
                playerInventoryUI.CloseInventory();
                ReturnToGameplay();
                break;
            case GameState.Paused:
                ReturnToGameplay();
                break;
            case GameState.Building:
                //TODO: CloseBuildingMenu
                ReturnToGameplay();
                break;
            case GameState.MapOpen:
                //TODO: CloseMap
                ReturnToGameplay();
                break;
            case GameState.Playing:
                SetState(GameState.Paused);
                break;
        }
    }

    public void HandleInventoryPressed()
    {
        switch (CurrentState)
        {
            case GameState.InventoryOpen:
                playerInventoryUI.CloseInventory();
                ReturnToGameplay();
                break;  
            case GameState.Playing:
                playerInventoryUI.OpenInventory();
                SetState(GameState.InventoryOpen);
                break;
        }
    }
    
    public void CloseInventoryAndReturnToGameplay()
    {
        playerInventoryUI.CloseInventory();
        SetState(GameState.Playing);
    }
}
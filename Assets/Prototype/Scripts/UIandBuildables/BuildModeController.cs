using UnityEngine;
using System;

public class BuildModeController : MonoBehaviour
{
    [SerializeField] GameStateController gameStateController;
    [SerializeField] BuildPlacementController placementController;
    [SerializeField] private GameObject buildControlsRoot;
    [SerializeField] private GameObject buildCatalogRoot;
    private BuildableData selectedBuildable;
    public static Action<string> OnStatusShowMessageRequested;
    public static Action<bool> OnStatusHideMessageRequested;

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
        if (buildControlsRoot != null)
        {
            buildControlsRoot.SetActive(false);
        }

        if (buildCatalogRoot != null)
        {
            buildCatalogRoot.SetActive(false);
        }
    }
    private void HandleGameStateChanged(GameState prevState, GameState currentState)
    {
        if (currentState == GameState.BuildMode)
        {
            EnterBuildMode();
        }
        else if (prevState == GameState.BuildMode  && currentState != GameState.BuildCatalog)
        {
            ExitBuildMode();
        }

        if (currentState == GameState.BuildCatalog)
        {
            EnterBuildCatalog();
        }
        else if (prevState == GameState.BuildCatalog)
        {
            ExitBuildCatalog();
        }
    }

    private void EnterBuildMode()
    {
        if (buildControlsRoot != null)
        {
            buildControlsRoot.SetActive(true);
        }

        if (buildCatalogRoot != null)
        {
            buildCatalogRoot.SetActive(false);
        }

        if (placementController != null)
        {
            placementController.SetBuildModeEnabled(true);
        }

        gameStateController.BroadcastStatusMessage("Build mode");
    }

    private void ExitBuildMode()
    {
        if (buildControlsRoot != null)
        {
            buildControlsRoot.SetActive(false);
        }

        if (placementController != null)
            placementController.SetBuildModeEnabled(false);

        gameStateController.BroadcastHideStatusMessage();
    }

    private void EnterBuildCatalog()
    {
        if (buildCatalogRoot != null)
        {
            buildCatalogRoot.SetActive(true);
        } 

        if (buildControlsRoot != null)
        {
            buildControlsRoot.SetActive(false);
        }

        if (placementController != null)
        {
            placementController.SetBuildModeEnabled(false);
        }

        
        gameStateController.BroadcastHideStatusMessage();
    }

    private void ExitBuildCatalog()
    {
        if (buildCatalogRoot != null)
        {
            buildCatalogRoot.SetActive(false);
        }

        if (buildControlsRoot != null)
        {
            buildControlsRoot.SetActive(true);
        }

        if (placementController != null)
        {
            placementController.SetBuildModeEnabled(true);
        }

        gameStateController.BroadcastStatusMessage("Build mode");
    }

    public void SelectBuildable(BuildableData buildable)
    {
        selectedBuildable = buildable;

        if (placementController != null)
        {
            placementController.SetSelectedBuildable(selectedBuildable);
            return;
        }

        // TODO: CreatePlacementPreview(selectedBuildable)
    }
}
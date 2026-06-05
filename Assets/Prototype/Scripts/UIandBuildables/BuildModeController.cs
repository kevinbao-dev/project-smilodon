using UnityEngine;

public class BuildModeController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameStateController gameStateController;
    [SerializeField] private BuildPlacementController placementController;

    [Header("UI Roots")]
    [SerializeField] private GameObject buildControlsRoot;
    [SerializeField] private GameObject buildCatalogRoot;

    private BuildableData selectedBuildable;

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
        SetBuildControlsVisible(false);
        SetBuildCatalogVisible(false);
        SetPlacementEnabled(false);
    }

    private void HandleGameStateChanged(GameState previousState, GameState currentState)
    {
        if (currentState == GameState.BuildMode)
        {
            EnterBuildMode();
            return;
        }

        if (currentState == GameState.BuildCatalog)
        {
            EnterBuildCatalog();
            return;
        }

        if (previousState == GameState.BuildMode || previousState == GameState.BuildCatalog)
        {
            ExitBuildModeCompletely();
        }
    }

    private void EnterBuildMode()
    {
        SetBuildControlsVisible(true);
        SetBuildCatalogVisible(false);
        SetPlacementEnabled(true);

        ShowBuildStatus();
    }

    private void EnterBuildCatalog()
    {
        SetBuildControlsVisible(false);
        SetBuildCatalogVisible(true);
        SetPlacementEnabled(false);

        HideBuildStatus();
    }

    private void ExitBuildModeCompletely()
    {
        SetBuildControlsVisible(false);
        SetBuildCatalogVisible(false);
        SetPlacementEnabled(false);

        HideBuildStatus();
    }

    public void SelectBuildable(BuildableData buildable)
    {
        selectedBuildable = buildable;

        if (placementController != null)
        {
            placementController.SetSelectedBuildable(selectedBuildable);
        }

        if (selectedBuildable != null)
        {
            ShowSelectedBuildableFeedback(selectedBuildable);
        }
    }

    private void SetBuildControlsVisible(bool visible)
    {
        if (buildControlsRoot != null)
        {
            buildControlsRoot.SetActive(visible);
        }
    }

    private void SetBuildCatalogVisible(bool visible)
    {
        if (buildCatalogRoot != null)
        {
            buildCatalogRoot.SetActive(visible);
        }
    }

    private void SetPlacementEnabled(bool enabled)
    {
        if (placementController != null)
        {
            placementController.SetBuildModeEnabled(enabled);
        }
    }

    private void ShowBuildStatus()
    {
        if (FeedbackManager.Instance == null)
        {
            return;
        }

        FeedbackManager.Instance.ShowStatusMessage("Build mode");
    }

    private void HideBuildStatus()
    {
        if (FeedbackManager.Instance == null)
        {
            return;
        }

        FeedbackManager.Instance.HideStatusMessage();
    }

    private void ShowSelectedBuildableFeedback(BuildableData buildable)
    {
        if (FeedbackManager.Instance == null)
        {
            return;
        }

        FeedbackManager.Instance.ShowStatusMessage($"Selected: {buildable.displayName}");
    }
}
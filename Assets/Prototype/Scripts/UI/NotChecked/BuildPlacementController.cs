using UnityEngine;
using UnityEngine.InputSystem;

public class BuildPlacementController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private LayerMask placementLayers;
    [SerializeField] private Transform previewParent;
    [SerializeField] private BuildableDisplayUI selectedBuildableDisplay;
    [SerializeField] private GameStateController gameStateController;
    [SerializeField] private GameObject selectedBuildableDisplayRoot;

    [Header("Placement")]
    [SerializeField] private float maxPlacementDistance = 10f;
    [SerializeField] private Material validPlacementMaterial;
    [SerializeField] private Material invalidPlacementMaterial;

    private PlayerInputActions playerInputActions;

    private BuildableData selectedBuildable;
    private GameObject currentPreviewObject;

    private bool canPlaceCurrentPosition;
    private bool isBuildMode;

    private void Awake()
    {
        playerInputActions = new PlayerInputActions();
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
        if (!isBuildMode) return;
        if (selectedBuildable == null) return;
        if (currentPreviewObject == null) return;

        UpdatePreviewPosition();
        HandlePlacementInput();
    }

    public void SetBuildModeEnabled(bool enabled)
    {
        isBuildMode = enabled;

        if (!enabled)
        {
            ClearPreview();
        }
    }

    public void SetSelectedBuildable(BuildableData buildable)
    {
        selectedBuildable = buildable;

        bool hasBuildable = selectedBuildable != null;

        if (selectedBuildableDisplayRoot != null)
        {
            selectedBuildableDisplayRoot.SetActive(hasBuildable);
        }

        if (selectedBuildableDisplay != null)
        {
            if (hasBuildable)
                selectedBuildableDisplay.SetBuildable(selectedBuildable);
            else
                selectedBuildableDisplay.Clear();
        }

        if (hasBuildable)
        {
            CreatePlacementPreview();
        }
        else
        {
            ClearPreview();
        }
    }

    private void CreatePlacementPreview()
    {
        ClearPreview();

        if (selectedBuildable == null) return;
        if (selectedBuildable.buildablePrefab == null) return;

        currentPreviewObject = Instantiate(
            selectedBuildable.buildablePrefab,
            previewParent
        );

        DisablePreviewColliders(currentPreviewObject);
        SetPreviewMaterial(validPlacementMaterial);
    }

    private void ClearPreview()
    {
        if (currentPreviewObject != null)
        {
            Destroy(currentPreviewObject);
            currentPreviewObject = null;
        }
    }

    private void UpdatePreviewPosition()
    {
        Ray ray = playerCamera.ScreenPointToRay(Mouse.current.position.ReadValue());

        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            maxPlacementDistance,
            placementLayers
        ))
        {
            currentPreviewObject.transform.position = hit.point;

            canPlaceCurrentPosition = ValidatePlacement(hit.point);

            SetPreviewMaterial(
                canPlaceCurrentPosition
                    ? validPlacementMaterial
                    : invalidPlacementMaterial
            );
        }
    }

    private bool ValidatePlacement(Vector3 targetPosition)
    {
        // Placeholder logic for now
        return true;
    }

    private void HandlePlacementInput()
    {
        if (playerInputActions.Player.LeftClick.triggered)
        {
            TryPlaceObject();
        }

        if (playerInputActions.Player.RightClick.triggered)
        {
            CancelPlacement();
        }

        if (playerInputActions.Player.Zoom.triggered)
        {
            RotatePreview();
        }
    }

    private void TryPlaceObject()
    {
        if (!canPlaceCurrentPosition) return;
        if (selectedBuildable == null) return;

        Instantiate(
            selectedBuildable.buildablePrefab,
            currentPreviewObject.transform.position,
            currentPreviewObject.transform.rotation
        );
    }

    private void CancelPlacement()
    {
        SetSelectedBuildable(null);
        gameStateController.RequestCloseBuildMode();
    }
    private void RotatePreview()
    {
        if (currentPreviewObject == null) return;

        currentPreviewObject.transform.Rotate(0f, 90f, 0f);
    }

    private void DisablePreviewColliders(GameObject targetObject)
    {
        Collider[] colliders = targetObject.GetComponentsInChildren<Collider>();

        foreach (Collider collider in colliders)
        {
            collider.enabled = false;
        }
    }

    private void SetPreviewMaterial(Material material)
    {
        if (currentPreviewObject == null) return;
        if (material == null) return;

        Renderer[] renderers = currentPreviewObject.GetComponentsInChildren<Renderer>();

        foreach (Renderer renderer in renderers)
        {
            renderer.material = material;
        }
    }
}
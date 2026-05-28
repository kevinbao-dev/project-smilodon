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
    [SerializeField] private PlayerInventory playerInventory;

    [Header("Placement")]
    [SerializeField] private float maxPlacementDistance = 10f;
    [SerializeField] private Material validPlacementMaterial;
    [SerializeField] private Material invalidPlacementMaterial;
    [SerializeField] private float rotationSpeed = 90f;

    [Header("Validation")]
    [SerializeField] private LayerMask buildableOverlapLayers;
    [SerializeField] private Vector3 overlapBoxHalfExtents = new Vector3(0.5f, 0.5f, 0.5f);
    [SerializeField] private float overlapCheckYOffset = 0.5f;

    [Header("Preview Positioning")]
    [SerializeField] private float previewSurfaceOffset = 0.5f;

    [Header("Placement Feedback / VFX")]
    [SerializeField] private GameObject placementEffectPrefab;

    [Header("Snapping Logic")]
    [SerializeField] private bool snappingEnabled = true;
    [SerializeField] private float snapRadius = 1.5f;
    [SerializeField] private LayerMask snapPointLayers;
    [SerializeField] private float snapOutwardOffset = 1.0f;


    private PlayerInputActions playerInputActions;

    private BuildableData selectedBuildable;
    private GameObject currentPreviewObject;
    private BuildSnapPoint currentTargetSnapPoint;
    private BuildSnapPoint currentPreviewSnapPoint;

    private bool canPlaceCurrentPosition;
    private bool isBuildMode;
    private float currentRotationY;
    private bool previewVisible = true;

    private void Awake()
    {
        playerInputActions = new PlayerInputActions();
    }

    private void Start()
    {
        SetSelectedBuildable(null);
    }

    private void OnEnable()
    {
        playerInputActions.Enable();

        if (playerInventory != null)
        {
            playerInventory.OnInventoryUpdated += HandleInventoryUpdated;
        }
    }

    private void OnDisable()
    {
        playerInputActions.Disable();

        if (playerInventory != null)
        {
            playerInventory.OnInventoryUpdated -= HandleInventoryUpdated;
        }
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

            if (selectedBuildableDisplayRoot != null)
            {
                selectedBuildableDisplayRoot.SetActive(false);
            }

            return;
        }

        RefreshSelectedBuildableDisplay();
        if (selectedBuildable != null && currentPreviewObject == null)
        {
            CreatePlacementPreview();
        }
    }

    private void RefreshSelectedBuildableDisplay()
    {
        bool hasBuildable = selectedBuildable != null;
        
        if (selectedBuildableDisplayRoot != null)
        {
            selectedBuildableDisplayRoot.SetActive(hasBuildable);
        }

        if (selectedBuildableDisplay != null)
        {
            if (hasBuildable)
            {
                selectedBuildableDisplay.SetBuildable(selectedBuildable);
                
            }
            else
            {
                selectedBuildableDisplay.Clear();
            }
        }
    }

    private void HandleInventoryUpdated()
    {
        if (!isBuildMode) return;
        if (selectedBuildable == null)
        {
            return;
        }
        RefreshSelectedBuildableDisplay();
    }

    public void SetSelectedBuildable(BuildableData buildable)
    {
        selectedBuildable = buildable;

        RefreshSelectedBuildableDisplay();

        if (selectedBuildable!= null && isBuildMode)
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
        if (selectedBuildable.placedPrefab == null) return;

        currentPreviewObject = Instantiate(
            selectedBuildable.placedPrefab,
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
        Ray ray = playerCamera.ScreenPointToRay(
            Mouse.current.position.ReadValue()
        );

        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            maxPlacementDistance,
            placementLayers
        ))
        {
            SetPreviewVisible(true);

            Vector3 previewPosition = hit.point + hit.normal * previewSurfaceOffset;
            Quaternion previewRotation = Quaternion.Euler(selectedBuildable.previewRotationOffset)* Quaternion.Euler(0f, currentRotationY, 0f);

            if (
                snappingEnabled &&
                TryGetSnapTransform(
                    previewPosition,
                    out Vector3 snappedPosition,
                    out Quaternion snappedRotation
                )
            )
            {
                previewPosition = snappedPosition;
                previewRotation = snappedRotation;
            }

            currentPreviewObject.transform.position = previewPosition;
            currentPreviewObject.transform.rotation = previewRotation;

            canPlaceCurrentPosition = ValidatePlacement(previewPosition);

            SetPreviewMaterial(
                canPlaceCurrentPosition
                    ? validPlacementMaterial
                    : invalidPlacementMaterial
            );
        }
        else
        {
            SetPreviewVisible(false);
        }
    }

    private void SetPreviewVisible(bool visible)
    {
        if (currentPreviewObject == null) return;
        if (previewVisible == visible) return;

        previewVisible = visible;

        Renderer[] renderers = currentPreviewObject.GetComponentsInChildren<Renderer>();

        foreach (Renderer renderer in renderers)
        {
            renderer.enabled = visible;
        }
    }

    private bool ValidatePlacement(Vector3 targetPosition)
    {
        if (!previewVisible) return false;
        if (selectedBuildable == null) return false;
        if (currentPreviewObject == null) return false;

        if (IsOverlappingBuildable(targetPosition))
        {
            return false;
        }

        return true;
    }

    private Vector3 GetOverlapBoxHalfExtents()
    {
        return selectedBuildable != null
            ? selectedBuildable.overlapBoxHalfExtents
            : overlapBoxHalfExtents;
    }

    private float GetOverlapCheckYOffset()
    {
        return selectedBuildable != null
            ? selectedBuildable.overlapCheckYOffset
            : overlapCheckYOffset;
    }

    private float GetSnapOutwardOffset()
    {
        return selectedBuildable != null
            ? selectedBuildable.snapOutwardOffset
            : snapOutwardOffset;
    }
    private bool TryGetSnapTransform(Vector3 targetPosition, out Vector3 snappedPosition, out Quaternion snappedRotation)
    {   
        currentTargetSnapPoint = null;
        currentPreviewSnapPoint = null;
        snappedPosition = targetPosition;
        snappedRotation = Quaternion.Euler(selectedBuildable.previewRotationOffset) * Quaternion.Euler(0f, currentRotationY, 0f);

        Collider[] hits = Physics.OverlapSphere(
            targetPosition,
            snapRadius,
            snapPointLayers
        );

        BuildSnapPoint[] previewSnapPoints = currentPreviewObject.GetComponentsInChildren<BuildSnapPoint>();

        foreach (Collider hit in hits)
        {
            BuildSnapPoint targetSnapPoint = hit.GetComponentInParent<BuildSnapPoint>();
            if (targetSnapPoint == null) continue;
            if (targetSnapPoint.IsOccupied) continue;

            foreach (BuildSnapPoint previewSnapPoint in previewSnapPoints)
            {
                //TODO: think about compatibility between snapping points
                if (previewSnapPoint.snapType != targetSnapPoint.snapType)
                {
                    continue;
                }

                Vector3 previewForward = previewSnapPoint.transform.forward;
                Vector3 targetForward = targetSnapPoint.transform.forward;

                float alignment = Vector3.Dot(
                    previewForward,
                    targetForward
                );

                if (alignment > -0.9f) continue;

                Quaternion rotationDelta =
                    targetSnapPoint.transform.rotation *
                    Quaternion.Inverse(previewSnapPoint.transform.rotation);

                snappedRotation =
                    rotationDelta * currentPreviewObject.transform.rotation;

                Vector3 previewSocketLocalOffset =
                    currentPreviewObject.transform.InverseTransformPoint(
                        previewSnapPoint.transform.position
                    );

                snappedPosition =
                    targetSnapPoint.transform.position -
                    (snappedRotation * previewSocketLocalOffset);
                
                snappedPosition += targetSnapPoint.transform.forward * GetSnapOutwardOffset();

                currentTargetSnapPoint = targetSnapPoint;
                currentPreviewSnapPoint = previewSnapPoint;
                return true;
                    
            }
        }

        return false;
    }

    

    private bool IsOverlappingBuildable(Vector3 targetPosition)
    {
        Vector3 checkCenter = targetPosition + Vector3.up * GetOverlapCheckYOffset();

        Collider[] hits = Physics.OverlapBox(
            checkCenter,
            GetOverlapBoxHalfExtents(),
            currentPreviewObject.transform.rotation,
            buildableOverlapLayers
        );

        return hits.Length > 0;
    }

    //TODO: Remove
    private void OnDrawGizmosSelected()
    {
        if (currentPreviewObject == null) return;

        Gizmos.color = Color.red;
        Matrix4x4 oldMatrix = Gizmos.matrix;
        Gizmos.matrix = Matrix4x4.TRS(
            currentPreviewObject.transform.position + Vector3.up * GetOverlapCheckYOffset(),
            currentPreviewObject.transform.rotation,
            Vector3.one
        );

        Gizmos.DrawWireCube(Vector3.zero, GetOverlapBoxHalfExtents() * 2f);
        Gizmos.matrix = oldMatrix;
    }

    private void HandlePlacementInput()
    {
        if (playerInputActions.Player.LeftClick.triggered)
        {
            TryPlaceObject();
        }

        HandleRotationInput();
    }

    private void HandleRotationInput()
    {
        if (currentPreviewObject == null) return;

        float rotateInput = playerInputActions.Player.Rotate.ReadValue<float>();

        if (Mathf.Abs(rotateInput) < 0.01f) return;

        currentRotationY += rotateInput * rotationSpeed * Time.deltaTime;

        currentPreviewObject.transform.rotation = Quaternion.Euler(0f, currentRotationY, 0f);
    }

    private void TryPlaceObject()
    {
        if (!canPlaceCurrentPosition){
            gameStateController.BroadcastFeedbackMessage("Invalid build location");
            return;
        }
        if (selectedBuildable == null) return;

        if (!playerInventory.HasItems(selectedBuildable.costs))
        {
            gameStateController.BroadcastFeedbackMessage("Invalid build location");
            return;
        }

        playerInventory.ConsumeItems(selectedBuildable.costs);

        GameObject placedObject = Instantiate(
            selectedBuildable.placedPrefab,
            currentPreviewObject.transform.position,
            currentPreviewObject.transform.rotation
        );

        MarkConnectedSnapPointsOccupied(placedObject);
        ReconcileOccupiedSnapPoints(placedObject);

        if (placementEffectPrefab != null)
        {
            GameObject effect = Instantiate(
                placementEffectPrefab,
                placedObject.transform.position,
                Quaternion.identity
            );
            Destroy(effect, 1.5f);
        }

    }

    private void ReconcileOccupiedSnapPoints(GameObject placedObject)
    {
        BuildSnapPoint[] placedSnapPoints =
            placedObject.GetComponentsInChildren<BuildSnapPoint>();

        foreach (BuildSnapPoint placedSnapPoint in placedSnapPoints)
        {
            if (placedSnapPoint.IsOccupied) continue;

            Collider[] nearbyColliders = Physics.OverlapSphere(
                placedSnapPoint.transform.position,
                0.15f,
                snapPointLayers
            );

            foreach (Collider collider in nearbyColliders)
            {
                BuildSnapPoint otherSnapPoint =
                    collider.GetComponentInParent<BuildSnapPoint>();

                if (otherSnapPoint == null) continue;
                if (otherSnapPoint == placedSnapPoint) continue;
                if (otherSnapPoint.IsOccupied) continue;

                if (otherSnapPoint.snapType != placedSnapPoint.snapType)
                {
                    continue;
                }

                float alignment = Vector3.Dot(
                    placedSnapPoint.transform.forward,
                    otherSnapPoint.transform.forward
                );

                if (alignment > -0.9f)
                {
                    continue;
                }

                placedSnapPoint.SetOccupied(true);
                otherSnapPoint.SetOccupied(true);
                break;
            }
        }
    }

    private void MarkConnectedSnapPointsOccupied(GameObject placedObject)
    {
        if (currentTargetSnapPoint == null) return;
        if (currentPreviewSnapPoint == null) return;

        currentTargetSnapPoint.SetOccupied(true);

        BuildSnapPoint[] placedSnapPoints =
            placedObject.GetComponentsInChildren<BuildSnapPoint>();

        foreach (BuildSnapPoint placedSnapPoint in placedSnapPoints)
        {
            if (placedSnapPoint.snapType != currentPreviewSnapPoint.snapType)
            {
                continue;
            }

            float distance = Vector3.Distance(
                placedSnapPoint.transform.position,
                currentTargetSnapPoint.transform.position
            );

            if (distance < 0.25f)
            {
                placedSnapPoint.SetOccupied(true);
                break;
            }
        }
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
using UnityEngine;
using UnityEngine.InputSystem;

public class BuildPlacementController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private LayerMask placementLayers;
    [SerializeField] private Transform previewParent;
    [SerializeField] private BuildableDisplayUI selectedBuildableDisplay;
    [SerializeField] private WorldBuildableManager worldBuildableManager;
    [SerializeField] private GameObject selectedBuildableDisplayRoot;
    [SerializeField] private PlayerInventory playerInventory;
    [SerializeField] private BuildableDestructionController buildableDestructionController;
    [SerializeField] private Transform buildableParent;

    [Header("Placement")]
    [SerializeField] private float maxPlacementDistance = 10f;
    [SerializeField] private Material validPlacementMaterial;
    [SerializeField] private Material invalidPlacementMaterial;
    [SerializeField] private float rotationSpeed = 90f;

    [Header("Validation")]
    [SerializeField] private LayerMask buildableOverlapLayers;
    [SerializeField] private Vector3 overlapBoxHalfExtents = new(0.5f, 0.5f, 0.5f);
    [SerializeField] private float overlapCheckYOffset = 0.5f;

    [Header("Placement Feedback / VFX")]
    [SerializeField] private GameObject placementEffectPrefab;
    [SerializeField] private float defaultPreviewSurfaceOffset = 0.5f;

    [Header("Soft Snapping")]
    [SerializeField] private bool softSnappingEnabled = true;
    [SerializeField] private float assistRadius = 1.5f;
    [SerializeField] private float assistStrength = 1.0f;
    [SerializeField] private LayerMask assistPointLayers;

    private PlayerInputActions playerInputActions;

    private BuildableData selectedBuildable;
    private PlacedBuildable selectedPlacedBuildable;
    private GameObject currentPreviewObject;

    private bool canPlaceCurrentPosition;
    private bool isBuildMode;
    private float currentRotationY;
    private bool previewVisible = true;

    private void Awake()
    {
        playerInputActions = new PlayerInputActions();

        if (buildableDestructionController == null)
        {
            buildableDestructionController =
                FindAnyObjectByType<BuildableDestructionController>();
        }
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
        if (!isBuildMode)
        {
            return;
        }

        UpdateDestroySelection();

        if (playerInputActions.Player.MiddleClick.triggered)
        {
            TryDestroySelectedBuildable();
        }

        if (selectedBuildable == null)
        {
            return;
        }

        if (currentPreviewObject == null)
        {
            return;
        }

        UpdatePreviewPosition();
        HandlePlacementInput();
    }

    public void SetBuildModeEnabled(bool enabled)
    {
        isBuildMode = enabled;

        if (!enabled)
        {
            ClearPreview();
            SetSelectedBuildableDisplayVisible(false);
            return;
        }

        RefreshSelectedBuildableDisplay();

        if (selectedBuildable != null && currentPreviewObject == null)
        {
            CreatePlacementPreview();
        }
    }

    public void SetSelectedBuildable(BuildableData buildable)
    {
        selectedBuildable = buildable;

        RefreshSelectedBuildableDisplay();

        if (selectedBuildable != null && isBuildMode)
        {
            CreatePlacementPreview();
        }
        else
        {
            ClearPreview();
        }
    }

    private void UpdateDestroySelection()
    {
        selectedPlacedBuildable = null;

        if (playerCamera == null)
        {
            return;
        }

        Ray ray = playerCamera.ScreenPointToRay(
            Mouse.current.position.ReadValue()
        );

        if (!Physics.Raycast(ray, out RaycastHit hit, maxPlacementDistance))
        {
            return;
        }

        selectedPlacedBuildable =
            hit.collider.GetComponentInParent<PlacedBuildable>();
    }

    private void RefreshSelectedBuildableDisplay()
    {
        bool hasBuildable = selectedBuildable != null;

        SetSelectedBuildableDisplayVisible(hasBuildable);

        if (selectedBuildableDisplay == null)
        {
            return;
        }

        if (hasBuildable)
        {
            selectedBuildableDisplay.SetBuildable(selectedBuildable);
        }
        else
        {
            selectedBuildableDisplay.Clear();
        }
    }

    private void SetSelectedBuildableDisplayVisible(bool visible)
    {
        if (selectedBuildableDisplayRoot != null)
        {
            selectedBuildableDisplayRoot.SetActive(visible);
        }
    }

    private void HandleInventoryUpdated()
    {
        if (!isBuildMode)
        {
            return;
        }

        if (selectedBuildable == null)
        {
            return;
        }

        RefreshSelectedBuildableDisplay();
    }

    private void CreatePlacementPreview()
    {
        ClearPreview();

        if (selectedBuildable == null)
        {
            return;
        }

        if (selectedBuildable.buildablePrefab == null)
        {
            return;
        }

        currentPreviewObject = Instantiate(
            selectedBuildable.buildablePrefab,
            previewParent
        );

        DisablePreviewColliders(currentPreviewObject);
        SetPreviewMaterial(validPlacementMaterial);
    }

    private void ClearPreview()
    {
        if (currentPreviewObject == null)
        {
            return;
        }

        Destroy(currentPreviewObject);
        currentPreviewObject = null;
    }

    private float GetPreviewSurfaceOffset()
    {
        return selectedBuildable != null
            ? selectedBuildable.previewSurfaceOffset
            : defaultPreviewSurfaceOffset;
    }

    private void UpdatePreviewPosition()
    {
        if (playerCamera == null)
        {
            SetPreviewVisible(false);
            canPlaceCurrentPosition = false;
            return;
        }

        Ray ray = playerCamera.ScreenPointToRay(
            Mouse.current.position.ReadValue()
        );

        bool hitPlacementSurface = Physics.Raycast(
            ray,
            out RaycastHit hit,
            maxPlacementDistance,
            placementLayers
        );

        if (!hitPlacementSurface)
        {
            SetPreviewVisible(false);
            canPlaceCurrentPosition = false;
            return;
        }

        SetPreviewVisible(true);

        Vector3 previewPosition =
            hit.point + hit.normal * GetPreviewSurfaceOffset();

        Quaternion previewRotation = GetBasePreviewRotation();

        currentPreviewObject.transform.position = previewPosition;
        currentPreviewObject.transform.rotation = previewRotation;

        bool freePlacementEnabled =
            playerInputActions.Player.Sprint.IsPressed() ||
            !selectedBuildable.isSnappable;

        if (softSnappingEnabled && !freePlacementEnabled)
        {
            TryApplySoftSnapping(
                previewPosition,
                previewRotation,
                out previewPosition,
                out previewRotation
            );
        }

        currentPreviewObject.transform.position = previewPosition;
        currentPreviewObject.transform.rotation = previewRotation;

        canPlaceCurrentPosition = ValidatePlacement(previewPosition);

        bool hasResources =
            playerInventory != null &&
            playerInventory.HasItems(selectedBuildable.costs);

        Material placementMaterial =
            canPlaceCurrentPosition && hasResources
                ? validPlacementMaterial
                : invalidPlacementMaterial;

        SetPreviewMaterial(placementMaterial);
    }

    private void SetPreviewVisible(bool visible)
    {
        if (currentPreviewObject == null)
        {
            return;
        }

        if (previewVisible == visible)
        {
            return;
        }

        previewVisible = visible;

        Renderer[] renderers =
            currentPreviewObject.GetComponentsInChildren<Renderer>();

        foreach (Renderer renderer in renderers)
        {
            renderer.enabled = visible;
        }
    }

    private bool ValidatePlacement(Vector3 targetPosition)
    {
        if (!previewVisible)
        {
            return false;
        }

        if (selectedBuildable == null)
        {
            return false;
        }

        if (currentPreviewObject == null)
        {
            return false;
        }

        return !IsOverlappingBuildable(targetPosition);
    }

    private Quaternion GetBasePreviewRotation()
    {
        if (selectedBuildable == null)
        {
            return Quaternion.Euler(0f, currentRotationY, 0f);
        }

        return Quaternion.Euler(selectedBuildable.previewRotationOffset) *
               Quaternion.Euler(0f, currentRotationY, 0f);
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

    private bool TryApplySoftSnapping(
        Vector3 freePosition,
        Quaternion freeRotation,
        out Vector3 assistedPosition,
        out Quaternion assistedRotation
    )
    {
        assistedPosition = freePosition;
        assistedRotation = freeRotation;

        if (currentPreviewObject == null)
        {
            return false;
        }

        BuildSnapPoint[] previewSnapPoints =
            currentPreviewObject.GetComponentsInChildren<BuildSnapPoint>();

        float bestDistance = Mathf.Infinity;
        Vector3 bestPosition = freePosition;
        Quaternion bestRotation = freeRotation;
        bool foundAssist = false;

        foreach (BuildSnapPoint previewSnapPoint in previewSnapPoints)
        {
            Collider[] hits = Physics.OverlapSphere(
                previewSnapPoint.transform.position,
                assistRadius,
                assistPointLayers
            );

            foreach (Collider hit in hits)
            {
                BuildSnapPoint targetSnapPoint =
                    hit.GetComponentInParent<BuildSnapPoint>();

                if (targetSnapPoint == null)
                {
                    continue;
                }

                if (!CheckSnapPointsCompatible(
                    previewSnapPoint,
                    targetSnapPoint
                ))
                {
                    continue;
                }

                float distance = Vector3.Distance(
                    previewSnapPoint.transform.position,
                    targetSnapPoint.transform.position
                );

                if (distance >= bestDistance)
                {
                    continue;
                }

                Quaternion rotationDelta =
                    targetSnapPoint.transform.rotation *
                    Quaternion.Inverse(previewSnapPoint.transform.rotation);

                Quaternion candidateRotation =
                    rotationDelta * currentPreviewObject.transform.rotation;

                Vector3 previewSocketOffset =
                    currentPreviewObject.transform.InverseTransformPoint(
                        previewSnapPoint.transform.position
                    );

                Vector3 candidatePosition =
                    targetSnapPoint.transform.position -
                    candidateRotation * previewSocketOffset;

                if (targetSnapPoint.snapType == BuildableSnapType.FloorEdge &&
                    previewSnapPoint.snapType == BuildableSnapType.FloorEdge)
                {
                    candidatePosition +=
                        targetSnapPoint.transform.forward *
                        selectedBuildable.snapOutwardOffset;
                }

                if (IsOverlappingBuildable(candidatePosition))
                {
                    continue;
                }

                bestDistance = distance;
                bestPosition = candidatePosition;
                bestRotation = candidateRotation;
                foundAssist = true;
            }
        }

        if (!foundAssist)
        {
            return false;
        }

        assistedPosition = Vector3.Lerp(
            freePosition,
            bestPosition,
            assistStrength
        );

        assistedRotation = Quaternion.Slerp(
            freeRotation,
            bestRotation,
            assistStrength
        );

        return true;
    }

    private bool CheckSnapPointsCompatible(
        BuildSnapPoint previewSnapPoint,
        BuildSnapPoint targetSnapPoint
    )
    {
        if (previewSnapPoint.snapType == BuildableSnapType.FloorEdge &&
            targetSnapPoint.snapType == BuildableSnapType.FloorEdge)
        {
            return AreOppositeFacing(previewSnapPoint, targetSnapPoint);
        }

        if (previewSnapPoint.snapType == BuildableSnapType.WallBase &&
            targetSnapPoint.snapType == BuildableSnapType.FloorEdge)
        {
            return true;
        }

        if (previewSnapPoint.snapType == BuildableSnapType.FloorEdge &&
            targetSnapPoint.snapType == BuildableSnapType.WallBase)
        {
            return true;
        }

        if (previewSnapPoint.snapType == BuildableSnapType.WallBase &&
            targetSnapPoint.snapType == BuildableSnapType.WallTop)
        {
            return true;
        }

        if (previewSnapPoint.snapType == BuildableSnapType.WallSide &&
            targetSnapPoint.snapType == BuildableSnapType.WallSide)
        {
            return true;
        }

        return false;
    }

    private bool AreOppositeFacing(BuildSnapPoint a, BuildSnapPoint b)
    {
        float alignment = Vector3.Dot(
            a.transform.forward,
            b.transform.forward
        );

        return alignment < -0.9f;
    }

    private bool IsOverlappingBuildable(Vector3 targetPosition)
    {
        if (currentPreviewObject == null)
        {
            return false;
        }

        Vector3 checkCenter =
            targetPosition + Vector3.up * GetOverlapCheckYOffset();

        Collider[] hits = Physics.OverlapBox(
            checkCenter,
            GetOverlapBoxHalfExtents(),
            currentPreviewObject.transform.rotation,
            buildableOverlapLayers
        );

        return hits.Length > 0;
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
        if (currentPreviewObject == null)
        {
            return;
        }

        float rotateInput =
            playerInputActions.Player.Rotate.ReadValue<float>();

        if (Mathf.Abs(rotateInput) < 0.01f)
        {
            return;
        }

        currentRotationY += rotateInput * rotationSpeed * Time.deltaTime;

        currentPreviewObject.transform.rotation = GetBasePreviewRotation();
    }

    private void TryPlaceObject()
    {
        if (!canPlaceCurrentPosition)
        {
            ShowPlacementFeedback("Invalid build location");
            return;
        }

        if (selectedBuildable == null)
        {
            return;
        }

        if (playerInventory == null ||
            !playerInventory.HasItems(selectedBuildable.costs))
        {
            ShowPlacementFeedback("Not enough resources");
            return;
        }

        playerInventory.ConsumeItems(selectedBuildable.costs);

        GameObject placedObject = Instantiate(
            selectedBuildable.buildablePrefab,
            currentPreviewObject.transform.position,
            currentPreviewObject.transform.rotation,
            buildableParent
        );

        PlayPlacementEffect(placedObject.transform.position);

        PlacedBuildable placedBuildable =
            placedObject.GetComponent<PlacedBuildable>();

        if (placedBuildable == null)
        {
            Debug.LogWarning("Placed object has no PlacedBuildable component.");
            return;
        }

        placedBuildable.Initialize(selectedBuildable);

        if (worldBuildableManager != null)
        {
            worldBuildableManager.RegisterBuildable(placedBuildable);
        }
    }

    private void PlayPlacementEffect(Vector3 position)
    {
        if (placementEffectPrefab == null)
        {
            return;
        }

        GameObject effect = Instantiate(
            placementEffectPrefab,
            position,
            Quaternion.identity
        );

        Destroy(effect, 1.5f);
    }

    private void TryDestroySelectedBuildable()
    {
        if (selectedPlacedBuildable == null)
        {
            return;
        }

        if (buildableDestructionController == null)
        {
            buildableDestructionController =
                FindAnyObjectByType<BuildableDestructionController>();
        }

        if (buildableDestructionController == null)
        {
            Debug.LogWarning(
                "Cannot destroy buildable because no BuildableDestructionController was found."
            );

            return;
        }

        buildableDestructionController.DestroyBuildable(
            selectedPlacedBuildable
        );

        selectedPlacedBuildable = null;
    }

    private void ShowPlacementFeedback(string message)
    {
        if (FeedbackManager.Instance == null)
        {
            return;
        }

        FeedbackManager.Instance.ShowStatusMessage(message);
    }

    private void DisablePreviewColliders(GameObject targetObject)
    {
        Collider[] colliders =
            targetObject.GetComponentsInChildren<Collider>();

        foreach (Collider collider in colliders)
        {
            collider.enabled = false;
        }
    }

    private void SetPreviewMaterial(Material material)
    {
        if (currentPreviewObject == null)
        {
            return;
        }

        if (material == null)
        {
            return;
        }

        Renderer[] renderers =
            currentPreviewObject.GetComponentsInChildren<Renderer>();

        foreach (Renderer renderer in renderers)
        {
            renderer.material = material;
        }
    }

    // TODO: Remove or keep only while debugging placement overlap.
    private void OnDrawGizmosSelected()
    {
        if (currentPreviewObject == null)
        {
            return;
        }

        Gizmos.color = Color.red;

        Matrix4x4 oldMatrix = Gizmos.matrix;

        Gizmos.matrix = Matrix4x4.TRS(
            currentPreviewObject.transform.position +
                Vector3.up * GetOverlapCheckYOffset(),
            currentPreviewObject.transform.rotation,
            Vector3.one
        );

        Gizmos.DrawWireCube(
            Vector3.zero,
            GetOverlapBoxHalfExtents() * 2f
        );

        Gizmos.matrix = oldMatrix;
    }
}
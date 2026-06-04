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
    [SerializeField] private WorldBuildableManager worldBuildableManager;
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

    [Header("Placement Feedback / VFX")]
    [SerializeField] private GameObject placementEffectPrefab;
    [SerializeField] private GameObject destroyEffectPrefab;
    [SerializeField] private float defaultPreviewSurfaceOffset = 0.5f;

    [Header("Soft Snapping")]
    [SerializeField] private bool softSnappingEnabled = true;
    [SerializeField] private float assistRadius = 1.5f;
    [SerializeField] private float assistStrength = 1.0f;
    [SerializeField] private LayerMask assistPointLayers;

    [Header("Build Mode Destroy")]
    [SerializeField] private float dropRadius = 1.0f;
    [SerializeField] private int maxStackPerDrop = 1;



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
        
        UpdateDestroySelection();

        if (playerInputActions.Player.MiddleClick.triggered)
        {
            TryDestroySelectedBuildable();
        }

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

    private void UpdateDestroySelection()
    {
        selectedPlacedBuildable = null;

        Ray ray = playerCamera.ScreenPointToRay(Mouse.current.position.ReadValue());

        if (!Physics.Raycast(ray, out RaycastHit hit, maxPlacementDistance))
        {
            return;
        }
        
        selectedPlacedBuildable = hit.collider.GetComponentInParent<PlacedBuildable>();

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

    private float GetPreviewSurfaceOffset()
    {
        return selectedBuildable != null
            ? selectedBuildable.previewSurfaceOffset
            : defaultPreviewSurfaceOffset;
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

            Vector3 previewPosition = hit.point + hit.normal * GetPreviewSurfaceOffset();
            Quaternion previewRotation = GetBasePreviewRotation();

            currentPreviewObject.transform.position = previewPosition;
            currentPreviewObject.transform.rotation = previewRotation;
    
            bool freePlacementEnabled = false;
            if (playerInputActions.Player.Sprint.IsPressed() || !selectedBuildable.isSnappable)
            {
                freePlacementEnabled = true;
            }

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

            SetPreviewMaterial(
                canPlaceCurrentPosition && playerInventory.HasItems(selectedBuildable.costs)
                    ? validPlacementMaterial
                    : invalidPlacementMaterial
            );
        }
        else
        {
            SetPreviewVisible(false);
            canPlaceCurrentPosition = false;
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

    private Quaternion GetBasePreviewRotation()
    {
        if (selectedBuildable == null)
        {
            return Quaternion.Euler(0f, currentRotationY, 0f);
        }
        
        return Quaternion.Euler(selectedBuildable.previewRotationOffset) * Quaternion.Euler(0f, currentRotationY, 0f);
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

                if (targetSnapPoint == null) continue;

                if (!CheckSnapPointsCompatible(previewSnapPoint, targetSnapPoint))
                {
                    continue;
                }

                float distance = Vector3.Distance(
                    previewSnapPoint.transform.position,
                    targetSnapPoint.transform.position
                );

                if (distance >= bestDistance) continue;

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
                    (candidateRotation * previewSocketOffset);

                if (targetSnapPoint.snapType == BuildableSnapType.FloorEdge && previewSnapPoint.snapType == BuildableSnapType.FloorEdge)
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

        if (!foundAssist) return false;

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

    private bool CheckSnapPointsCompatible(BuildSnapPoint previewSnapPoint, BuildSnapPoint targetSnapPoint)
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


    private bool AreSameFacing(BuildSnapPoint a, BuildSnapPoint b)
    {
        float alignment = Vector3.Dot(
            a.transform.forward,
            b.transform.forward
        );

        return alignment > 0.9f;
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

        currentPreviewObject.transform.rotation = GetBasePreviewRotation();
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
            gameStateController.BroadcastFeedbackMessage("Not enough resources");
            return;
        }

        playerInventory.ConsumeItems(selectedBuildable.costs);

        GameObject placedObject = Instantiate(
            selectedBuildable.buildablePrefab,
            currentPreviewObject.transform.position,
            currentPreviewObject.transform.rotation
        );

        if (destroyEffectPrefab != null)
        {
            GameObject effect = Instantiate(
                placementEffectPrefab,
                placedObject.transform.position,
                Quaternion.identity
            );
            Destroy(effect, 1.5f);
        }

        PlacedBuildable placedBuildable = placedObject.GetComponent<PlacedBuildable>();

        if (placedBuildable != null)
        {
            placedBuildable.buildableData = selectedBuildable;
            worldBuildableManager.RegisterBuildable(placedBuildable);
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

    private void TryDestroySelectedBuildable()
    {
        if (selectedPlacedBuildable == null) return;

        DropBuildableCosts(selectedPlacedBuildable);
        //TODO: drop inventory items if buildable is a container. InventoryContainer = selectedPlacedBuildable.GetComponent<InventoryContainer> etc
        if (destroyEffectPrefab != null)
        {
            GameObject effect = Instantiate(
                destroyEffectPrefab,
                selectedPlacedBuildable.gameObject.transform.position,
                Quaternion.identity
            );
            Destroy(effect, 1.5f);
        }
        
        worldBuildableManager.UnregisterBuildable(selectedPlacedBuildable);
        Destroy(selectedPlacedBuildable.gameObject);
        selectedPlacedBuildable = null;
    }

    private void DropBuildableCosts(PlacedBuildable placedBuildable)
    {
        if (placedBuildable.buildableData == null) return;

        foreach (ItemCost cost in placedBuildable.buildableData.costs)
        {
            DropItems(cost.itemData, cost.quantity, placedBuildable.transform.position);
        }
    }

    //TODO: add vfx on drop
    private void DropItems(ItemData itemToDrop, int quantity, Vector3 centerPosition)
    {
        int remainingItems = quantity;
        while (remainingItems > 0)
        {
            int stackAmount = Mathf.Min(maxStackPerDrop, remainingItems);

            Vector3 randomOffset = new Vector3(
                UnityEngine.Random.Range(-dropRadius, dropRadius),
                0f,
                UnityEngine.Random.Range(-dropRadius, dropRadius)
            );

            Vector3 spawnPosition = centerPosition + randomOffset;
            GameObject droppedObject = Instantiate(
                itemToDrop.droppedPrefab,
                spawnPosition,
                Quaternion.identity
            );

            DroppedInteractable droppedItem = droppedObject.GetComponent<DroppedInteractable>();

            if (droppedItem != null)
            {
                droppedItem.SetItem(itemToDrop, stackAmount);
            }

            remainingItems -= stackAmount;
        }
    }
}
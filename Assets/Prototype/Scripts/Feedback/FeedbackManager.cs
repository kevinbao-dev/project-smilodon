using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class FeedbackManager : MonoBehaviour
{
    public static FeedbackManager Instance { get; private set; }

    [Header("Damage Popup")]
    [SerializeField] private DamagePopup damagePopupPrefab;
    [SerializeField] private RectTransform damagePopupParent;

    [Header("World Popup")]
    [SerializeField] private DamagePopup worldPopupPrefab;
    [SerializeField] private RectTransform worldPopupParent;

    [Header("Status Popup")]
    [SerializeField] private DamagePopup statusPopupPrefab;
    [SerializeField] private RectTransform statusPopupParent;

    [Header("Discovery Popup")]
    [SerializeField] private DamagePopup discoveryPopupPrefab;
    [SerializeField] private RectTransform discoveryPopupParent;

    [Header("World Popup Positioning")]
    [SerializeField] private float worldPopupBlendToCenter = 0.6f;

    [Header("Damage Popup Visibility")]
    [SerializeField] private float maxDamagePopupDistance = 25f;

    [Header("Discovery Queue")]
    [SerializeField] private float discoveryMessageDuration = 2.5f;
    [SerializeField] private float delayBetweenDiscoveryMessages = 0.25f;

    private readonly Queue<string> discoveryQueue = new();

    private Coroutine discoveryQueueCoroutine;
    private DamagePopup activeStatusPopup;
    private Camera mainCamera;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        mainCamera = Camera.main;
    }

    private void OnDisable()
    {
        if (discoveryQueueCoroutine != null)
        {
            StopCoroutine(discoveryQueueCoroutine);
            discoveryQueueCoroutine = null;
        }

        discoveryQueue.Clear();
    }

    public void ShowDamage(Vector3 worldPosition, string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        if (!IsWorldPositionWithinDamagePopupRange(worldPosition))
        {
            return;
        }

        ShowWorldAnchoredPopup(
            damagePopupPrefab,
            damagePopupParent,
            worldPosition,
            message,
            1f
        );
    }

    public void ShowWorldMessage(Vector3 worldPosition, string message)
    {
        ShowWorldAnchoredPopup(
            worldPopupPrefab,
            worldPopupParent,
            worldPosition,
            message,
            worldPopupBlendToCenter
        );
    }

    public void ShowStatusMessage(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        HideStatusMessage();

        activeStatusPopup = ShowScreenPopup(
            statusPopupPrefab,
            statusPopupParent,
            message
        );
    }

    public void HideStatusMessage()
    {
        if (activeStatusPopup == null)
        {
            return;
        }

        Destroy(activeStatusPopup.gameObject);
        activeStatusPopup = null;
    }

    public void ShowDiscoveryMessage(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        discoveryQueue.Enqueue(message);

        if (discoveryQueueCoroutine == null)
        {
            discoveryQueueCoroutine = StartCoroutine(ProcessDiscoveryQueue());
        }
    }

    private IEnumerator ProcessDiscoveryQueue()
    {
        while (discoveryQueue.Count > 0)
        {
            string message = discoveryQueue.Dequeue();

            DamagePopup popup = ShowScreenPopup(
                discoveryPopupPrefab,
                discoveryPopupParent,
                message
            );

            yield return new WaitForSeconds(discoveryMessageDuration);

            if (popup != null)
            {
                Destroy(popup.gameObject);
            }

            if (discoveryQueue.Count > 0)
            {
                yield return new WaitForSeconds(delayBetweenDiscoveryMessages);
            }
        }

        discoveryQueueCoroutine = null;
    }

    private bool IsWorldPositionWithinDamagePopupRange(Vector3 worldPosition)
    {
        Camera camera = GetMainCamera();

        if (camera == null)
        {
            return false;
        }

        float distance = Vector3.Distance(
            camera.transform.position,
            worldPosition
        );

        return distance <= maxDamagePopupDistance;
    }

    private void ShowWorldAnchoredPopup(
        DamagePopup prefab,
        RectTransform parent,
        Vector3 worldPosition,
        string message,
        float blendToWorldPosition
    )
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        if (prefab == null || parent == null)
        {
            return;
        }

        Camera camera = GetMainCamera();

        if (camera == null)
        {
            return;
        }

        Vector3 screenPoint = camera.WorldToScreenPoint(worldPosition);

        if (screenPoint.z < 0f)
        {
            return;
        }

        Vector2 screenPosition = screenPoint;

        Vector2 screenCenter = new(
            Screen.width / 2f,
            Screen.height / 2f
        );

        Vector2 blendedScreenPosition = Vector2.Lerp(
            screenCenter,
            screenPosition,
            blendToWorldPosition
        );

        Camera uiCamera = GetUICamera(parent);

        bool converted = RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parent,
            blendedScreenPosition,
            uiCamera,
            out Vector2 localPoint
        );

        if (!converted)
        {
            return;
        }

        DamagePopup popup = Instantiate(
            prefab,
            parent,
            false
        );

        RectTransform popupRect = popup.GetComponent<RectTransform>();

        if (popupRect != null)
        {
            popupRect.anchoredPosition = localPoint;
        }

        popup.Initialize(message);
    }

    private DamagePopup ShowScreenPopup(
        DamagePopup prefab,
        RectTransform parent,
        string message
    )
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return null;
        }

        if (prefab == null || parent == null)
        {
            return null;
        }

        DamagePopup popup = Instantiate(
            prefab,
            parent,
            false
        );

        popup.Initialize(message);

        return popup;
    }

    private Camera GetMainCamera()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        return mainCamera;
    }

    private Camera GetUICamera(RectTransform parent)
    {
        Canvas canvas = parent.GetComponentInParent<Canvas>();

        if (canvas == null)
        {
            return null;
        }

        if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
        {
            return null;
        }

        return canvas.worldCamera;
    }
}
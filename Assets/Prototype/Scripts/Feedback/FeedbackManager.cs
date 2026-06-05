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
    [SerializeField] private FadeText worldPopupPrefab;
    [SerializeField] private RectTransform worldPopupParent;

    [Header("Status Popup")]
    [SerializeField] private FadeText statusPopupPrefab;
    [SerializeField] private RectTransform statusPopupParent;

    [Header("Discovery Popup")]
    [SerializeField] private FadeText discoveryPopupPrefab;
    [SerializeField] private RectTransform discoveryPopupParent;

    [Header("World Popup Positioning")]
    [SerializeField] private float worldPopupBlendToCenter = 0.6f;

    [Header("Damage Popup Visibility")]
    [SerializeField] private float maxDamagePopupDistance = 25f;

    [Header("Discovery Queue")]
    [SerializeField] private float delayBetweenDiscoveryMessages = 0.25f;

    private readonly Queue<string> discoveryQueue = new();

    private Coroutine discoveryQueueCoroutine;
    private FadeText activeStatusPopup;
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

        ShowWorldAnchoredDamagePopup(
            damagePopupPrefab,
            damagePopupParent,
            worldPosition,
            message,
            1f
        );
    }

    public void ShowWorldMessage(Vector3 worldPosition, string message)
    {
        ShowWorldAnchoredFadeText(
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
        //TODO: Decide what is a status that needs to stay

        activeStatusPopup = ShowScreenFadeText(
            statusPopupPrefab,
            statusPopupParent,
            message,
            autoFade: false,
            destroyAfterFade: false
        );

    }

    public void HideStatusMessage()
    {
        if (activeStatusPopup == null)
        {
            return;
        }

        activeStatusPopup.HideImmediate();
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

            FadeText popup = ShowScreenFadeText(
                discoveryPopupPrefab,
                discoveryPopupParent,
                message,
                autoFade: true,
                destroyAfterFade: true
            );

            if (popup != null)
            {
                yield return new WaitForSeconds(popup.TotalDuration);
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

    private void ShowWorldAnchoredDamagePopup(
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

        if (!TryGetLocalPointFromWorldPosition(
            parent,
            worldPosition,
            blendToWorldPosition,
            out Vector2 localPoint
        ))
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

    private void ShowWorldAnchoredFadeText(
        FadeText prefab,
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

        if (!TryGetLocalPointFromWorldPosition(
            parent,
            worldPosition,
            blendToWorldPosition,
            out Vector2 localPoint
        ))
        {
            return;
        }

        FadeText popup = Instantiate(
            prefab,
            parent,
            false
        );

        RectTransform popupRect = popup.GetComponent<RectTransform>();

        if (popupRect != null)
        {
            popupRect.anchoredPosition = localPoint;
        }

        popup.Show(
            message,
            autoFade: true,
            destroyAfterFade: true
        );
    }

    private FadeText ShowScreenFadeText(
        FadeText prefab,
        RectTransform parent,
        string message,
        bool autoFade,
        bool destroyAfterFade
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

        FadeText popup = Instantiate(
            prefab,
            parent,
            false
        );

        popup.Show(
            message,
            autoFade,
            destroyAfterFade
        );

        return popup;
    }

    private bool TryGetLocalPointFromWorldPosition(
        RectTransform parent,
        Vector3 worldPosition,
        float blendToWorldPosition,
        out Vector2 localPoint
    )
    {
        localPoint = Vector2.zero;

        Camera camera = GetMainCamera();

        if (camera == null)
        {
            return false;
        }

        Vector3 screenPoint = camera.WorldToScreenPoint(worldPosition);

        if (screenPoint.z < 0f)
        {
            return false;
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

        return RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parent,
            blendedScreenPosition,
            uiCamera,
            out localPoint
        );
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
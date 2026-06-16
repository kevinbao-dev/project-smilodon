using UnityEngine;

public class PlayerAimTargetController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private PlayerAction playerAction;
    [SerializeField] private Transform aimTarget;

    [Header("Aim")]
    [SerializeField] private float aimDistance = 50f;
    [SerializeField] private float targetSmoothSpeed = 20f;

    private void Start()
    {
        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        if (playerAction == null)
        {
            playerAction = GetComponent<PlayerAction>();
        }
    }

    private void LateUpdate()
    {
        if (cameraTransform == null || playerAction == null || aimTarget == null)
        {
            return;
        }

        if (!playerAction.IsAimingBow)
        {
            return;
        }

        Vector3 desiredPosition = cameraTransform.position + cameraTransform.forward * aimDistance;

        aimTarget.position = Vector3.Lerp(
            aimTarget.position,
            desiredPosition,
            targetSmoothSpeed * Time.deltaTime
        );
    }
}
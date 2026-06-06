using UnityEngine;

public class CreatureMotor : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CreatureIdentity identity;

    [Header("World Terrain")]
    [SerializeField] private WorldGenerationController worldGenerationController;

    [Header("Grounding")]
    [SerializeField] private bool snapToGround = true;
    [SerializeField] private LayerMask groundLayers;
    [SerializeField] private float groundRayStartHeight = 2f;
    [SerializeField] private float groundRayDistance = 6f;
    [SerializeField] private float groundOffset = 0f;

    [Header("Obstacle Avoidance")]
    [SerializeField] private bool useObstacleAvoidance = true;
    [SerializeField] private LayerMask obstacleLayers;
    [SerializeField] private float obstacleCheckDistance = 1.5f;
    [SerializeField] private float obstacleCheckRadius = 0.35f;
    [SerializeField] private float avoidanceStrength = 1.25f;

    private Vector3 homePosition;
    private Vector3 currentDestination;
    private Vector3 currentVelocity;
    private bool hasDestination;

    public Vector3 HomePosition => homePosition;
    public Vector3 CurrentDestination => currentDestination;
    public bool HasDestination => hasDestination;

    public bool IsMoving => currentVelocity.sqrMagnitude > 0.05f;

    private CreatureData Data => identity != null ? identity.CreatureData : null;

    private void Awake()
    {
        if (worldGenerationController == null)
        {
            worldGenerationController = FindFirstObjectByType<WorldGenerationController>();
        }
        if (identity == null)
        {
            identity = GetComponent<CreatureIdentity>();
        }

        homePosition = transform.position;
    }

    private void Update()
    {
        if (snapToGround)
        {
            SnapToGround();
        }
    }

    public void SetHomePosition(Vector3 position)
    {
        homePosition = position;
    }

    public void WarpToPosition(Vector3 targetPosition)
    {
        Debug.Log($"[CreatureMotor] Warp input position: {targetPosition}");

        transform.position = targetPosition;

        if (worldGenerationController != null)
        {
            Vector3 terrainPosition = worldGenerationController.GetPositionOnTerrain(transform.position);
            Debug.Log($"[CreatureMotor] Terrain position from WorldGen: {terrainPosition}");

            transform.position = terrainPosition + Vector3.up * groundOffset;
            Debug.Log($"[CreatureMotor] Final grounded position: {transform.position}");
        }
        else
        {
            Debug.LogWarning("[CreatureMotor] No WorldGenerationController found. Using fallback position.");
        }

        homePosition = transform.position;
        currentDestination = transform.position;
        hasDestination = false;
        currentVelocity = Vector3.zero;
    }

    public void MoveToward(Vector3 targetPosition, float speed, float stoppingDistance)
    {
        if (Data == null)
        {
            currentVelocity = Vector3.zero;
            return;
        }

        currentDestination = targetPosition;
        hasDestination = true;

        float safeStoppingDistance = Mathf.Max(stoppingDistance, 0.1f);

        Vector3 toTarget = targetPosition - transform.position;
        toTarget.y = 0f;

        if (toTarget.sqrMagnitude <= safeStoppingDistance * safeStoppingDistance)
        {
            Stop();
            return;
        }

        Vector3 desiredDirection = toTarget.normalized;

        if (useObstacleAvoidance)
        {
            desiredDirection = ApplyObstacleAvoidance(desiredDirection);
        }

        FaceDirection(desiredDirection);

        Vector3 movement = desiredDirection * speed * Time.deltaTime;

        transform.position += movement;
        currentVelocity = movement / Mathf.Max(Time.deltaTime, 0.0001f);

        if (snapToGround)
        {
            SnapToGround();
        }
    }

    public void FleeFrom(Vector3 threatPosition, float speed)
    {
        if (Data == null)
        {
            currentVelocity = Vector3.zero;
            return;
        }

        Vector3 awayDirection = transform.position - threatPosition;
        awayDirection.y = 0f;

        if (awayDirection.sqrMagnitude <= 0.01f)
        {
            awayDirection = -transform.forward;
        }

        Vector3 sideways = Vector3.Cross(Vector3.up, awayDirection.normalized);
        float sideAmount = Random.Range(-0.5f, 0.5f);

        Vector3 fleeDirection = (awayDirection.normalized + sideways * sideAmount).normalized;
        Vector3 fleeDestination = transform.position + fleeDirection * Data.fleeDistance;

        MoveToward(fleeDestination, speed, Data.stoppingDistance);
    }

    public void FaceTarget(Vector3 targetPosition)
    {
        if (Data == null)
        {
            return;
        }

        Vector3 direction = targetPosition - transform.position;
        direction.y = 0f;

        FaceDirection(direction);
    }

    private void FaceDirection(Vector3 direction)
    {
        if (Data == null || direction.sqrMagnitude < 0.01f)
        {
            return;
        }

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.01f)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            Data.rotationSpeed * Time.deltaTime
        );
    }

    public bool IsFacingTarget(Vector3 targetPosition)
    {
        if (Data == null)
        {
            return false;
        }

        Vector3 direction = targetPosition - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.01f)
        {
            return true;
        }

        float angle = Vector3.Angle(transform.forward, direction.normalized);
        return angle <= Data.attackAngle;
    }

    public void SetDestination(Vector3 destination)
    {
        currentDestination = destination;
        hasDestination = true;
    }

    public void ClearDestination()
    {
        hasDestination = false;
    }

    public void Stop()
    {
        hasDestination = false;
        currentVelocity = Vector3.zero;
    }

    public Vector3 GetRandomWanderPoint(float radius)
    {
        Vector2 randomCircle = Random.insideUnitCircle * radius;

        Vector3 rawPoint = homePosition + new Vector3(
            randomCircle.x,
            0f,
            randomCircle.y
        );

        if (TryGetGroundedPosition(rawPoint, out Vector3 groundedPoint))
        {
            return groundedPoint;
        }

        return homePosition;
    }

    public bool IsFarFromHome(float leashRange)
    {
        return Vector3.Distance(transform.position, homePosition) > leashRange;
    }

    public bool HasReachedDestination(float reachedDistance)
    {
        if (!hasDestination)
        {
            return true;
        }

        Vector3 toDestination = currentDestination - transform.position;
        toDestination.y = 0f;

        return toDestination.sqrMagnitude <= reachedDistance * reachedDistance;
    }

    private Vector3 ApplyObstacleAvoidance(Vector3 desiredDirection)
    {
        if (desiredDirection.sqrMagnitude <= 0.01f)
        {
            return desiredDirection;
        }

        Vector3 rayOrigin = transform.position + Vector3.up * 0.5f;

        bool blocked = Physics.SphereCast(
            rayOrigin,
            obstacleCheckRadius,
            desiredDirection,
            out RaycastHit hit,
            obstacleCheckDistance,
            obstacleLayers,
            QueryTriggerInteraction.Ignore
        );

        if (!blocked)
        {
            return desiredDirection;
        }

        Vector3 leftDirection = Quaternion.Euler(0f, -45f, 0f) * desiredDirection;
        Vector3 rightDirection = Quaternion.Euler(0f, 45f, 0f) * desiredDirection;

        bool leftBlocked = Physics.SphereCast(
            rayOrigin,
            obstacleCheckRadius,
            leftDirection,
            out RaycastHit leftHit,
            obstacleCheckDistance,
            obstacleLayers,
            QueryTriggerInteraction.Ignore
        );

        bool rightBlocked = Physics.SphereCast(
            rayOrigin,
            obstacleCheckRadius,
            rightDirection,
            out RaycastHit rightHit,
            obstacleCheckDistance,
            obstacleLayers,
            QueryTriggerInteraction.Ignore
        );

        if (!leftBlocked && rightBlocked)
        {
            return leftDirection.normalized;
        }

        if (leftBlocked && !rightBlocked)
        {
            return rightDirection.normalized;
        }

        if (!leftBlocked && !rightBlocked)
        {
            return Random.value < 0.5f
                ? leftDirection.normalized
                : rightDirection.normalized;
        }

        Vector3 awayFromObstacle = Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;

        if (awayFromObstacle.sqrMagnitude <= 0.01f)
        {
            return -desiredDirection;
        }

        Vector3 blendedDirection = Vector3.Lerp(
            desiredDirection,
            awayFromObstacle,
            avoidanceStrength
        );

        blendedDirection.y = 0f;

        if (blendedDirection.sqrMagnitude <= 0.01f)
        {
            return -desiredDirection;
        }

        return blendedDirection.normalized;
    }

    private void SnapToGround()
    {
        if (worldGenerationController != null)
        {
            Vector3 groundedPosition = worldGenerationController.GetPositionOnTerrain(transform.position);
            groundedPosition.y += groundOffset;
            transform.position = groundedPosition;
            return;
        }

        Vector3 rayOrigin = transform.position + Vector3.up * groundRayStartHeight;

        if (!Physics.Raycast(
            rayOrigin,
            Vector3.down,
            out RaycastHit hit,
            groundRayDistance,
            groundLayers,
            QueryTriggerInteraction.Ignore
        ))
        {
            return;
        }

        Vector3 raycastGroundedPosition = transform.position;
        raycastGroundedPosition.y = hit.point.y + groundOffset;
        transform.position = raycastGroundedPosition;
    }

    private bool TryGetGroundedPosition(Vector3 position, out Vector3 groundedPosition)
    {
        groundedPosition = position;

        if (worldGenerationController != null)
        {
            groundedPosition = worldGenerationController.GetPositionOnTerrain(position);
            groundedPosition.y += groundOffset;
            return true;
        }

        Vector3 rayOrigin = position + Vector3.up * groundRayStartHeight;

        if (!Physics.Raycast(
            rayOrigin,
            Vector3.down,
            out RaycastHit hit,
            groundRayDistance,
            groundLayers,
            QueryTriggerInteraction.Ignore
        ))
        {
            return false;
        }

        groundedPosition = hit.point + Vector3.up * groundOffset;
        return true;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (groundRayStartHeight < 0.1f)
        {
            groundRayStartHeight = 0.1f;
        }

        if (groundRayDistance < 0.1f)
        {
            groundRayDistance = 0.1f;
        }

        if (obstacleCheckDistance < 0f)
        {
            obstacleCheckDistance = 0f;
        }

        if (obstacleCheckRadius < 0.01f)
        {
            obstacleCheckRadius = 0.01f;
        }

        if (avoidanceStrength < 0f)
        {
            avoidanceStrength = 0f;
        }
    }
#endif
}
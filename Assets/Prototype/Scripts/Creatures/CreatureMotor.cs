using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class CreatureMotor : MonoBehaviour
{
    [SerializeField] private CreatureIdentity identity;
    [SerializeField] private NavMeshAgent agent;

    private Vector3 homePosition;
    private Vector3 currentDestination;
    private bool hasDestination;

    public Vector3 HomePosition => homePosition;
    public Vector3 CurrentDestination => currentDestination;
    public bool HasDestination => hasDestination;

    public bool IsMoving =>
        agent != null &&
        agent.enabled &&
        agent.isOnNavMesh &&
        agent.velocity.sqrMagnitude > 0.05f;

    private CreatureData Data => identity != null ? identity.CreatureData : null;

    private void Awake()
    {
        if (identity == null)
        {
            identity = GetComponent<CreatureIdentity>();
        }

        if (agent == null)
        {
            agent = GetComponent<NavMeshAgent>();
        }

        homePosition = transform.position;

        if (agent != null)
        {
            agent.updateRotation = false;
            agent.updateUpAxis = true;
        }
    }

    public void SetHomePosition(Vector3 position)
    {
        homePosition = position;
    }

    public bool TryWarpToNavMesh(Vector3 targetPosition, float sampleDistance)
    {
        if (agent == null || !agent.enabled)
        {
            return false;
        }

        if (!NavMesh.SamplePosition(
            targetPosition,
            out NavMeshHit hit,
            sampleDistance,
            NavMesh.AllAreas
        ))
        {
            return false;
        }

        agent.Warp(hit.position);
        transform.position = hit.position;
        homePosition = hit.position;

        return true;
    }

    public void MoveToward(Vector3 targetPosition, float speed, float stoppingDistance)
    {
        if (agent == null || Data == null || !agent.enabled || !agent.isOnNavMesh)
        {
            return;
        }

        agent.speed = speed;

        float safeStoppingDistance = Mathf.Max(stoppingDistance, agent.radius + 0.6f);
        agent.stoppingDistance = safeStoppingDistance;

        agent.isStopped = false;

        if (NavMesh.SamplePosition(targetPosition, out NavMeshHit hit, 3f, NavMesh.AllAreas))
        {
            currentDestination = hit.position;
            hasDestination = true;
            agent.SetDestination(currentDestination);
        }

        FaceDirection(agent.velocity);
    }

    public void FleeFrom(Vector3 threatPosition, float speed)
    {
        if (agent == null || Data == null || !agent.enabled || !agent.isOnNavMesh)
        {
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
        Vector3 rawFleeDestination = transform.position + fleeDirection * Data.fleeDistance;

        MoveToward(rawFleeDestination, speed, Data.stoppingDistance);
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

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }
    }

    public Vector3 GetRandomWanderPoint(float radius)
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
        {
            return homePosition;
        }

        Vector2 randomCircle = Random.insideUnitCircle * radius;

        Vector3 rawPoint = homePosition + new Vector3(
            randomCircle.x,
            0f,
            randomCircle.y
        );

        if (NavMesh.SamplePosition(rawPoint, out NavMeshHit hit, radius, NavMesh.AllAreas))
        {
            return hit.position;
        }

        return homePosition;
    }

    public bool IsFarFromHome(float leashRange)
    {
        return Vector3.Distance(transform.position, homePosition) > leashRange;
    }

    public bool HasReachedDestination(float reachedDistance)
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
        {
            return true;
        }

        if (agent.pathPending)
        {
            return false;
        }

        return agent.remainingDistance <= reachedDistance;
    }
}
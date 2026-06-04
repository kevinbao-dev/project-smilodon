using UnityEngine;
using UnityEngine.AI;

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
        agent.velocity.sqrMagnitude > 0.05f;

    private CreatureData Data => identity != null
        ? identity.CreatureData
        : null;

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

    public void MoveToward(
        Vector3 targetPosition,
        float speed,
        float stoppingDistance
    )
    {
        if (agent == null || Data == null) return;
        if (!agent.enabled) return;

        agent.speed = speed;
        agent.stoppingDistance = stoppingDistance;
        agent.isStopped = false;

        if (NavMesh.SamplePosition(
            targetPosition,
            out NavMeshHit hit,
            3f,
            NavMesh.AllAreas
        ))
        {
            currentDestination = hit.position;
            hasDestination = true;
            agent.SetDestination(currentDestination);
        }

        FaceMovementDirection();
    }

    public void FleeFrom(Vector3 threatPosition, float speed)
    {
        if (agent == null || Data == null) return;
        if (!agent.enabled) return;

        Vector3 awayDirection = transform.position - threatPosition;
        awayDirection.y = 0f;

        if (awayDirection.sqrMagnitude <= 0.01f)
        {
            awayDirection = -transform.forward;
        }

        Vector3 sideways = Vector3.Cross(Vector3.up, awayDirection.normalized);
        float sideAmount = Random.Range(-0.5f, 0.5f);

        Vector3 fleeDirection =
            (awayDirection.normalized + sideways * sideAmount).normalized;

        Vector3 rawFleeDestination =
            transform.position + fleeDirection * Data.fleeDistance;

        MoveToward(
            rawFleeDestination,
            speed,
            Data.stoppingDistance
        );
    }

    public void FaceTarget(Vector3 targetPosition)
    {
        if (Data == null) return;

        Vector3 direction = targetPosition - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.01f) return;

        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            Data.rotationSpeed * Time.deltaTime
        );
    }

    public bool IsFacingTarget(Vector3 targetPosition)
    {
        if (Data == null) return false;

        Vector3 direction = targetPosition - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.01f) return true;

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

        if (agent == null || !agent.enabled) return;

        agent.isStopped = true;
        agent.ResetPath();
    }

    public Vector3 GetRandomWanderPoint(float radius)
    {
        Vector2 randomCircle = Random.insideUnitCircle * radius;

        Vector3 rawPoint = homePosition + new Vector3(
            randomCircle.x,
            0f,
            randomCircle.y
        );

        if (NavMesh.SamplePosition(
            rawPoint,
            out NavMeshHit hit,
            radius,
            NavMesh.AllAreas
        ))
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
        if (agent == null || !agent.enabled) return true;
        if (agent.pathPending) return false;

        return agent.remainingDistance <= reachedDistance;
    }

    private void FaceMovementDirection()
    {
        if (Data == null || agent == null) return;

        Vector3 velocity = agent.velocity;
        velocity.y = 0f;

        if (velocity.sqrMagnitude <= 0.01f) return;

        Quaternion targetRotation = Quaternion.LookRotation(velocity.normalized);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            Data.rotationSpeed * Time.deltaTime
        );
    }
}
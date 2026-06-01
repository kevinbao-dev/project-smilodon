using UnityEngine;

public class EnemyMovement : MonoBehaviour
{
    [SerializeField] private EnemyData enemyData;

    public bool IsMoving { get; private set; }

    public void MoveTo(Vector3 targetPosition)
    {
        IsMoving = true;
        Vector3 direction = targetPosition - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
        {
            return;
        }

        FaceTarget(targetPosition);

        transform.position += direction.normalized * enemyData.moveSpeed * Time.deltaTime;

    }

    public void Stop()
    {
        IsMoving = false;
    }

    public void FaceTarget(Vector3 targetPosition)
    {
        Vector3 direction = targetPosition - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized);
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            enemyData.rotationSpeed * Time.deltaTime
        );
    }

    public bool IsFacingTarget(Vector3 targetPosition)
    {
        Vector3 direction = (targetPosition - transform.position).normalized;
        direction.y = 0f;

        float angle = Vector3.Angle(transform.forward, direction);

        return angle < enemyData.attackAngleMin;
    }
}
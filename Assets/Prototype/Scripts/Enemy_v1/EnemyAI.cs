using UnityEngine;

public class EnemyAI : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private EnemyData enemyData;

    private EnemyMovement enemyMovement;
    private EnemyAction enemyAction;
    private EnemyAnimator enemyAnimator;

    private void Awake()
    {
        enemyMovement = GetComponent<EnemyMovement>();
        enemyAction = GetComponent<EnemyAction>();
        enemyAnimator = GetComponentInChildren<EnemyAnimator>();
    }

    private void Update()
    {
        //TODO: Account for potential enemy on enemy combat. Maybe requires a radius based detection zone - if a player OR compatible enemy enters,
        // we can pathfind to them
        Debug.DrawLine(transform.position, player.position, Color.red);
        Debug.DrawRay(player.position, Vector3.up * 3f, Color.blue);
        float distToPlayer = Vector3.Distance(transform.position, player.position);

        if (distToPlayer <= enemyData.attackRange)
        {
            enemyMovement.Stop();
            enemyAnimator.SetMoving(false);

            if (enemyAction.IsAttacking) return;
            if (enemyMovement.IsFacingTarget(player.position))
            {
                enemyAction.TryAttack();
            }
            else
            {
                enemyMovement.FaceTarget(player.position);
            }

            
        }
        else if (distToPlayer <= enemyData.detectionRange)
        {
            // TODO: EnemyController or other logic to handle alert state, or additional ranges
            if (enemyAction.IsAttacking) return;
            enemyMovement.MoveTo(player.position);
            
        }
        else
        {
            // TODO: EnemyController or other logic to handle patrol state
            enemyMovement.Stop();
        }
            enemyAnimator.SetMoving(enemyMovement.IsMoving);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.blue;
        Gizmos.DrawRay(transform.position + Vector3.up, transform.forward * 2f);
    }
}
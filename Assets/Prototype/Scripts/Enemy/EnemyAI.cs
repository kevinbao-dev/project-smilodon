using UnityEngine;

public class EnemyAI : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private float detectionRange = 10f;
    [SerializeField] private float attackRange = 2f;

    private EnemyMovement movement;
    private EnemyAction action;

    private void Awake()
    {
        movement = GetComponent<EnemyMovement>();
        action = GetComponent<EnemyAction>();
    }

    private void Update()
    {
        float distToPlayer = Vector3.Distance(transform.position, player.position);

        if (distToPlayer <= attackRange)
        {
            movement.Stop();
            action.TryAttack();
        }
        else if (distToPlayer <= detectionRange)
        {
            // TODO: EnemyController or other logic to handle alert state, or additional ranges
            movement.MoveTo(player.position);
        }
        else
        {
            // TODO: EnemyController or other logic to handle patrol state
            movement.Stop();
        }
    }
}
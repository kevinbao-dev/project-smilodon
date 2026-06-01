using UnityEngine;

public class EnemyAnimationEventRelay : MonoBehaviour
{
    private EnemyAction enemyAction;

    private void Awake()
    {
        enemyAction = GetComponentInParent<EnemyAction>();
    }
    
    public void EnableAttackHitbox()
    {
        enemyAction.EnableAttackHitbox();
    }
    
    public void DisableAttackHitbox()
    {
        enemyAction.DisableAttackHitbox();
    }

    public void EndAttack()
    {
        enemyAction.EndAttack();
    }
}
using UnityEngine;

public class EnemyAction : MonoBehaviour
{
    [SerializeField] private float attackCooldown = 2f;
    private float lastAttackTime;

    public void TryAttack()
    {
        if (Time.time < lastAttackTime + attackCooldown) return;

        lastAttackTime = Time.time;
        Debug.Log("Enemy attacked Player");
    }
}
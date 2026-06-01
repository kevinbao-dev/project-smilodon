using UnityEngine;

public class EnemyAction : MonoBehaviour
{
    [SerializeField] private EnemyAttackHitbox enemyAttackHitbox;
    [SerializeField] private EnemyData enemyData;

    public bool IsAttacking {get; private set; }
    private float lastAttackTime;
    private EnemyAnimator enemyAnimator;

    public void ResetActionState()
    {
        IsAttacking = false;
        lastAttackTime = -enemyData.attackCooldown;

        if (enemyAttackHitbox != null)
            enemyAttackHitbox.DisableAttackHitbox();
    }


    private void Awake()
    {
        enemyAnimator = GetComponent<EnemyAnimator>();
        if (enemyAttackHitbox == null)
        {
            enemyAttackHitbox = GetComponentInChildren<EnemyAttackHitbox>();
        }
    }

    private void Start()
    {   
        enemyAttackHitbox.DisableAttackHitbox();
    }
    
    private void OnEnable()
    {   
        ResetActionState();
        if (enemyAttackHitbox != null)
        {
           enemyAttackHitbox.OnHit += HandleEnemyHit; 
        }
    }

    private void OnDisable()
    {
        if (enemyAttackHitbox != null)
        {
            enemyAttackHitbox.OnHit -= HandleEnemyHit;
        }

    }

    public void TryAttack()
    {
        if (IsAttacking) return;
        if (Time.time < lastAttackTime + enemyData.attackCooldown) return;

        IsAttacking = true;
        lastAttackTime = Time.time;

        enemyAnimator.DoAttack();

    }

    public void EndAttack()
    {
        IsAttacking = false;
    }

    public void EnableAttackHitbox()
    {
        enemyAttackHitbox.EnableAttackHitbox();
    }

    public void DisableAttackHitbox()
    {
        enemyAttackHitbox.DisableAttackHitbox();
    }

    private void HandleEnemyHit(Collider other)
    {
        Debug.Log($"Player hit by enemy: {other.name}");
        // TODO: probably throw an action like PlayerHit or OnPlayerHit etc. and have a new class (PlayerHealth) listen / subscribe to it. do this later.
    }
}
using UnityEngine;

public class EnemyAction : MonoBehaviour
{
    [SerializeField] private EnemyAttackHitbox enemyAttackHitbox;
    [SerializeField] private EnemyData enemyData;

    public bool IsAttacking { get; private set; }

    private float lastAttackTime;
    private EnemyAnimator enemyAnimator;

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
        if (enemyAttackHitbox != null)
        {
            enemyAttackHitbox.DisableAttackHitbox();
        }
    }
    
    private void OnEnable()
    {   
        ResetActionState();

        if (enemyAttackHitbox != null)
        {
            enemyAttackHitbox.OnEnemyHitSomething += HandleEnemyHitSomething; 
        }
    }

    private void OnDisable()
    {
        if (enemyAttackHitbox != null)
        {
            enemyAttackHitbox.OnEnemyHitSomething -= HandleEnemyHitSomething;
        }
    }

    public void ResetActionState()
    {
        IsAttacking = false;

        if (enemyData != null)
        {
            lastAttackTime = -enemyData.attackCooldown;
        }

        if (enemyAttackHitbox != null)
        {
            enemyAttackHitbox.DisableAttackHitbox();
        }
    }

    public void TryAttack()
    {
        if (IsAttacking) return;
        if (enemyData == null) return;

        if (Time.time < lastAttackTime + enemyData.attackCooldown) return;

        IsAttacking = true;
        lastAttackTime = Time.time;

        if (enemyAnimator != null)
        {
            enemyAnimator.DoAttack();
        }
    }

    public void EndAttack()
    {
        IsAttacking = false;
    }

    public void EnableAttackHitbox()
    {
        if (enemyAttackHitbox != null)
        {
            enemyAttackHitbox.EnableAttackHitbox();
        }
    }

    public void DisableAttackHitbox()
    {
        if (enemyAttackHitbox != null)
        {
            enemyAttackHitbox.DisableAttackHitbox();
        }
    }

    private void HandleEnemyHitSomething(Collider other)
    {   
        if (enemyData == null) return;

        IDamageable damageable =
            other.GetComponentInParent<IDamageable>();

        if (damageable == null) return;

        DamageInfo damageInfo = new DamageInfo(
            damage: enemyData.attackDamage,
            attacker: gameObject
        );

        damageable.TakeDamage(damageInfo);
    }
}
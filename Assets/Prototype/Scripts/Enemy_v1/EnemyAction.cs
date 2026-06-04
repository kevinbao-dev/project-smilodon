using UnityEngine;
using System.Collections.Generic;
using System;

public class EnemyAction : MonoBehaviour
{
    [SerializeField] private EnemyAttackHitbox enemyAttackHitbox;
    [SerializeField] private EnemyData enemyData;

    public bool IsAttacking {get; private set; }
    public event Action<int> OnEnemyHitPlayer;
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
           enemyAttackHitbox.OnEnemyHitPlayer += HandleEnemyHitPlayer; 
        }
    }

    private void OnDisable()
    {
        if (enemyAttackHitbox != null)
        {
            enemyAttackHitbox.OnEnemyHitPlayer -= HandleEnemyHitPlayer;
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

    private void HandleEnemyHitPlayer(Collider other)
    {
        PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();

        if (playerHealth == null) return;
        
        DamageInfo damage = new DamageInfo(
            damage: enemyData.attackDamage,
            attacker: gameObject
        );
        playerHealth.TakeDamage(damage);
    }
}
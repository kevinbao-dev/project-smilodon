using UnityEngine;
using System;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "Enemies/Enemy Data")]
public class EnemyData : ScriptableObject
{
    public string enemyName = "Enemy";
    public int maxHealth = 100;

    public float detectionRange = 10f;
    public float attackRange = 1f;

    public float moveSpeed = 3f;
    public float rotationSpeed = 11f;

    public float attackCooldown = 2f;
    public float attackAngleMin = 15f;
    public int attackDamage = 1;

    public GameObject hitVfxPrefab;
    public GameObject deathVfxPrefab;
    public List<ItemDrop> drops;
}
using UnityEngine;

public class EnemyVFX : MonoBehaviour
{
    [SerializeField] private EnemyData enemyData;

    public void PlayHitVFX(Vector3 position)
    {
        if (enemyData.hitVfxPrefab == null) return;

        Instantiate(
            enemyData.hitVfxPrefab,
            position,
            Quaternion.identity
        );
    }

    public void PlayDeathVFX(Vector3 position)
    {
        if (enemyData.deathVfxPrefab == null) return;

        Instantiate(
            enemyData.deathVfxPrefab,
            position,
            Quaternion.identity
        );
    }
}
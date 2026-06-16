using UnityEngine;

public class PlayerRangedController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform arrowSpawnPoint;
    [SerializeField] private Transform cameraTransform;

    public void FireArrow(WeaponData bowData, float currentDrawTime, CreatureIdentity identity)
    {
        // 1. Calculate tension percentage (0.0 to 1.0)
        float drawPercent = Mathf.Clamp01(currentDrawTime / bowData.maxDrawTime);

        // 2. Calculate the speeds and spreads
        float finalArrowSpeed = bowData.maxArrowSpeed * drawPercent;
        float currentSpread = bowData.baseInaccuracy * (1.5f - drawPercent); 

        // 3. Build the randomized trajectory based on camera look direction
        Vector3 aimDirection = cameraTransform.forward;
        
        Quaternion randomSpreadRotation = Quaternion.Euler(
            UnityEngine.Random.Range(-currentSpread, currentSpread),
            UnityEngine.Random.Range(-currentSpread, currentSpread),
            0f
        );

        Vector3 finalShootDirection = randomSpreadRotation * aimDirection;

        // 4. Instantiate and Initialize the Arrow
        GameObject arrowObj = Instantiate(
            bowData.projectilePrefab, 
            arrowSpawnPoint.position, 
            Quaternion.LookRotation(finalShootDirection)
        );

        if (arrowObj.TryGetComponent(out ArrowProjectile arrowProjectile))
        {
            // Pass the bow's base damage down to the arrow, let the arrow do the rest
            arrowProjectile.Initialize(bowData.damage, identity, finalArrowSpeed);
        }
    }
}
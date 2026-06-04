using UnityEngine;

public class CreatureVFX : MonoBehaviour
{
    [SerializeField] private CreatureIdentity identity;

    private CreatureData Data => identity != null
        ? identity.CreatureData
        : null;

    private void Awake()
    {
        if (identity == null)
        {
            identity = GetComponent<CreatureIdentity>();
        }
    }

    public void PlayHitVFX(Vector3 position)
    {
        if (Data == null || Data.hitVfxPrefab == null) return;

        Instantiate(
            Data.hitVfxPrefab,
            position,
            Quaternion.identity
        );
    }

    public void PlayDeathVFX(Vector3 position)
    {
        if (Data == null || Data.deathVfxPrefab == null) return;

        Instantiate(
            Data.deathVfxPrefab,
            position,
            Quaternion.identity
        );
    }
}
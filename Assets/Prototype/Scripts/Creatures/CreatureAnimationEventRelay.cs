using UnityEngine;

public class CreatureAnimationEventRelay : MonoBehaviour
{
    private CreatureCombat creatureCombat;

    private void Awake()
    {
        creatureCombat = GetComponentInParent<CreatureCombat>();
    }

    public void EnableAttackHitbox()
    {
        if (creatureCombat == null) return;

        creatureCombat.EnableAttackHitbox();
    }

    public void DisableAttackHitbox()
    {
        if (creatureCombat == null) return;

        creatureCombat.DisableAttackHitbox();
    }

    public void EndAttack()
    {
        if (creatureCombat == null) return;

        creatureCombat.EndAttack();
    }
}
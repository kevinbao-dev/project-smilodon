using UnityEngine;

public class AnimationEventRelay : MonoBehaviour
{
    [SerializeField] private PlayerAction playerAction;
    public void EnableAttackHitbox()
    {
        playerAction.EnableAttackHitbox();
    }

    public void DisableAttackHitbox()
    {
        playerAction.DisableAttackHitbox();
    }

    public void EndAttack()
    {
        playerAction.EndAttack();
    }
}

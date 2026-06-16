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

    public void OpenComboWindow()
    {
        Debug.Log("===> ANIM EVENT: OpenComboWindow Fired!");
        playerAction.OpenComboWindow();
    }

    public void EndAttack()
    {
        Debug.Log("===> ANIM EVENT: EndAttack Fired!");
        playerAction.EndAttack();
    }

    public void EndBowPose()
    {
        playerAction.EndBowPose();
    }
}
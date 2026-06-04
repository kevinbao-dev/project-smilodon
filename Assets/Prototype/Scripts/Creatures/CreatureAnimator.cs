using UnityEngine;

public class CreatureAnimator : MonoBehaviour
{
    [SerializeField] private Animator animator;

    private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");
    private static readonly int IsAlertHash = Animator.StringToHash("IsAlert");
    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private static readonly int HitHash = Animator.StringToHash("Hit");
    private static readonly int DieHash = Animator.StringToHash("Die");

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
    }

    public void SetMoveSpeed(float speed)
    {
        if (animator == null) return;

        animator.SetFloat(MoveSpeedHash, speed);
    }

    public void SetAlert(bool isAlert)
    {
        if (animator == null) return;

        animator.SetBool(IsAlertHash, isAlert);
    }

    public void DoAttack()
    {
        if (animator == null) return;

        animator.SetTrigger(AttackHash);
    }

    public void DoHit()
    {
        if (animator == null) return;

        animator.SetTrigger(HitHash);
    }

    public void DoDeath()
    {
        if (animator == null) return;

        animator.SetTrigger(DieHash);
    }
}
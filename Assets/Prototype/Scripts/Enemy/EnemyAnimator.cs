using UnityEngine;

public class EnemyAnimator : MonoBehaviour
{
    [SerializeField] private Animator animator;
    
    private static readonly int IsMoving = Animator.StringToHash("IsMoving");
    private static readonly int Attack = Animator.StringToHash("Attack");

    public void SetMoving(bool isMoving)
    {
        animator.SetBool(IsMoving, isMoving);
    }

    public void DoAttack()
    {
        animator.SetTrigger(Attack);
    }
}
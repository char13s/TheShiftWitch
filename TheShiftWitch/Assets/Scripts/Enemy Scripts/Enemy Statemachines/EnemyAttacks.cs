using UnityEngine;

public class EnemyAttacks : StateMachineBehaviour
{
    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex) {
        animator.applyRootMotion=true;
    }
    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex) {
        animator.applyRootMotion = false;
        animator.gameObject.GetComponent<EnemyAnimEvents>().DeactivateHitbox();
    }
}

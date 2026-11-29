using UnityEngine;

public class EnemyAttackSlotBehaviour : StateMachineBehaviour
{
    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex) {
        int id = animator.gameObject.GetInstanceID();
        EnemyAttackCoordinator.TryClaimSlot(id);
    }

    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex) {
        int id = animator.gameObject.GetInstanceID();
        EnemyAttackCoordinator.ReleaseSlot(id);
    }
}
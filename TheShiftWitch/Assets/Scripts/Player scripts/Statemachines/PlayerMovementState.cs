using UnityEngine;
using UnityEngine.Events;

public class PlayerMovementState : StateMachineBehaviour
{
    
    [SerializeField] private float moveSpeed = 8f;
    [SerializeField] private bool forward = true;
    [SerializeField] private float moveOn = 0.1f;
    [SerializeField] private float moveOff = 0.6f;

    // Default ease-out (fast burst -> crisp stop) so dodges & attack steps don't slide
    [SerializeField]
    private AnimationCurve speedCurve = new AnimationCurve(
        new Keyframe(0f, 1f),
        new Keyframe(1f, 0.15f)
    );

    [SerializeField] private bool lockDirectionOnEnter = true;
    [SerializeField] private bool applyGravity = true;
    [SerializeField] private float gravity = -20f;

    private Player player;
    private Vector3 lockedDir;
    private float verticalVelocity;

    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex) {
        if (player == null)
            player = Player.GetPlayer();

        if (player == null) return;

        // Lock direction at state entry for dodges/lunges so mid-roll stick nudges don't warp/slide you
        if (lockDirectionOnEnter) {
            lockedDir = forward ? player.transform.forward : player.transform.right;
            lockedDir.y = 0f;
            if (lockedDir.sqrMagnitude > 0.001f)
                lockedDir.Normalize();
        }

        if (player.CharCon != null && player.CharCon.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;
    }

    public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex) {
        if (player == null || player.CharCon == null) return;

        float t = stateInfo.normalizedTime;
        Vector3 horizontalMove = Vector3.zero;

        if (t > moveOn && t < moveOff) {
            float windowDuration = Mathf.Max(0.0001f, moveOff - moveOn);
            float normalizedWindowProgress = Mathf.Clamp01((t - moveOn) / windowDuration);
            float curveMult = speedCurve != null ? speedCurve.Evaluate(normalizedWindowProgress) : 1f;

            Vector3 dir;
            if (lockDirectionOnEnter && lockedDir.sqrMagnitude > 0.001f) {
                dir = lockedDir;
            }
            else {
                dir = forward ? player.transform.forward : player.transform.right;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.001f) dir.Normalize();
            }

            horizontalMove = dir * (moveSpeed * curveMult);
        }

        if (applyGravity) {
            if (player.CharCon.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f;
            else
                verticalVelocity += gravity * Time.deltaTime;
        }

        Vector3 finalMove = horizontalMove + Vector3.up * verticalVelocity;
        player.CharCon.Move(finalMove * Time.deltaTime);
    }
}
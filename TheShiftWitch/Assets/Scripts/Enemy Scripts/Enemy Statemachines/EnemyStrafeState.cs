using UnityEngine;

public class EnemyStrafeState : StateMachineBehaviour
{
    [SerializeField] private float strafeSpeed = 3.5f;
    [SerializeField] private float preferredDistance = 2.6f;
    [SerializeField] private float radialCorrectionStrength = 1.5f;
    [SerializeField] private float turnSpeed = 12f;
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float start = 0f;
    [SerializeField] private float finish = 1f;
    [SerializeField] private bool loop = true;
    [SerializeField] private bool facePlayer = true;

    private CharacterController controller;
    private Transform player;
    private int strafeDir = 1;
    private float verticalVelocity;

    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex) {
        if (controller == null)
            controller = animator.GetComponent<CharacterController>();

        if (player == null) {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) player = playerObj.transform;
        }

        // Pick clockwise (1) or counter-clockwise (-1) once when entering Strafe
        strafeDir = Random.value < 0.5f ? -1 : 1;
    }

    public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex) {
        if (controller == null || player == null) return;

        float progress = loop ? (stateInfo.normalizedTime % 1f) : stateInfo.normalizedTime;
        bool inActiveWindow = progress >= start && (loop || progress <= finish);
        if (!inActiveWindow) return;

        Transform enemyTransform = animator.transform;

        Vector3 toEnemy = enemyTransform.position - player.position;
        toEnemy.y = 0f;
        float distance = toEnemy.magnitude;

        Vector3 radialDir = distance > 0.001f ? (toEnemy / distance) : -enemyTransform.forward;
        Vector3 tangentDir = Vector3.Cross(Vector3.up, radialDir) * strafeDir;

        // Gentle inward/outward nudge so they orbit smoothly around preferredDistance
        float rangeError = distance - preferredDistance;
        Vector3 radialCorrection = -radialDir * Mathf.Clamp(rangeError * radialCorrectionStrength, -1f, 1f);

        Vector3 horizontalMove = (tangentDir + radialCorrection).normalized * strafeSpeed;

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;
        else
            verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = horizontalMove + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);

        if (facePlayer) {
            Vector3 lookDir = -radialDir;
            if (lookDir.sqrMagnitude > 0.001f) {
                Quaternion targetRot = Quaternion.LookRotation(lookDir);
                enemyTransform.rotation = Quaternion.Slerp(enemyTransform.rotation, targetRot, turnSpeed * Time.deltaTime);
            }
        }
    }
}
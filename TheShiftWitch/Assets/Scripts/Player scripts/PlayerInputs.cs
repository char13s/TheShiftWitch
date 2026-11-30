using Unity.VisualScripting;
using UnityEditor.ShaderGraph;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class PlayerInputs : MonoBehaviour
{
    public static event UnityAction onPause;
    Animator animator;
    private PlayerInput map;
    CharacterController charcon;
    Interactable currentInteractable;
    Vector2 moveInput;
    private void OnEnable() {
        FinisherTimelineTrigger.freezeControls += SwitchMaps;
        Interactable.sendThis += (interactable) => { currentInteractable = interactable; print("interactable found"); };
    }
    private void OnDisable() {
        FinisherTimelineTrigger.freezeControls -= SwitchMaps;
        Interactable.sendThis -= (interactable) => { currentInteractable = interactable; print("interactable lost"); };
    }
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        charcon=GetComponent<CharacterController>();
        map = GetComponent<PlayerInput>();
        animator = GetComponent<Animator>();
    }
    private void OnMove(InputValue input) {
        moveInput=input.Get<Vector2>();
    }
    public void OnJump(InputValue value) {
        animator.Play("Jump");
    }
    private void OnLightAttack() { 
        animator.SetTrigger("LightAttack");
    }
    private void OnParry() {
        animator.Play("Parry");
    }
    private void OnDodge() {
        Vector3 dodgeDir = GetDesiredDodgeDirection();

        // Snap facing immediately so the character doesn't wait to turn first
        if (dodgeDir.sqrMagnitude > 0.001f) {
            transform.rotation = Quaternion.LookRotation(dodgeDir);
        }
        animator.Play("Dodge");
    }
    private void OnDevour() {
        animator.SetTrigger("Devour");
    }
    private void OnPause() { 
        onPause?.Invoke();
    }
    private void OnInteract() {
        print("interactable touched");
        if (currentInteractable != null) {
            currentInteractable.Interact();
        }
    }
    private void SwitchMaps(int val) {
        charcon.Move(Vector3.zero);
        ////charcon.enabled = false;
        //map.DeactivateInput();
        ////mapping = val;
        //switch (val) {
        //    case 0: map.SwitchCurrentActionMap("Player"); break;
        //    case 1: map.SwitchCurrentActionMap("UI"); break;
        //    case 2: map.SwitchCurrentActionMap("Timeline"); break;
        //    case 3: map.SwitchCurrentActionMap("Dialogue Controls"); break;
        //    case 4: map.SwitchCurrentActionMap("TimelineControls"); break;
        //    case 5: map.SwitchCurrentActionMap("BatControls"); break;
        //    case 6: map.SwitchCurrentActionMap("RewardCanvasControls"); break;
        //    case 7: map.SwitchCurrentActionMap("QTE Controls"); break;
        //    case 99: map.SwitchCurrentActionMap("EmptyControls"); break;
        //}
        //print("Map switched");
        ////controls = val;
    }
    public Vector3 GetDesiredDodgeDirection() {
        // Read your movement stick/WASD input (x = horizontal/strafe, z = vertical/forward)
        Vector2 input = moveInput;

        Transform cam = Camera.main != null ? Camera.main.transform : transform;
        Vector3 camForward = cam.forward;
        Vector3 camRight = cam.right;
        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();

        Vector3 desiredDir = camForward * input.y + camRight * input.x;

        // If stick is neutral, fall back to current facing direction instead of waiting
        if (desiredDir.sqrMagnitude < 0.001f) {
            desiredDir = transform.forward;
            desiredDir.y = 0f;
        }

        return desiredDir.normalized;
    }
}

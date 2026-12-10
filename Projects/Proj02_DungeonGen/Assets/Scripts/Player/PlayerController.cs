using UnityEngine;
using UnityEngine.InputSystem;
public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 6f;
    public float rotationSpeed = 12f;
    public float gravity = -20f;

    private CharacterController controller;
    private Animator animator;
    private Transform cameraTransform;
    private float verticalVelocity;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();
        if (Camera.main != null) cameraTransform = Camera.main.transform;
    }

    private void Update()
    {
        Vector2 rawInput = ReadMovementInput();
        Vector3 input = new Vector3(rawInput.x, 0f, rawInput.y).normalized;

        Vector3 moveDir = Vector3.zero;
        if (input.sqrMagnitude >= 0.01f)
        {
            Vector3 camForward = cameraTransform != null
                ? Vector3.Scale(cameraTransform.forward, new Vector3(1f, 0f, 1f)).normalized
                : Vector3.forward;
            Vector3 camRight = cameraTransform != null ? cameraTransform.right : Vector3.right;

            moveDir = (camForward * input.z + camRight * input.x).normalized;

            Quaternion targetRot = Quaternion.LookRotation(moveDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;
        else
            verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = (moveDir * moveSpeed) + (Vector3.up * verticalVelocity);
        controller.Move(velocity * Time.deltaTime);

        if (animator != null)
            animator.SetFloat("Speed", moveDir.magnitude * moveSpeed);
    }

    private Vector2 ReadMovementInput()
    {
        Vector2 move = Vector2.zero;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) move.x -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) move.x += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) move.y -= 1f;
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) move.y += 1f;
        }

        if (Gamepad.current != null && move == Vector2.zero)
        {
            move = Gamepad.current.leftStick.ReadValue();
        }

        return move;
    }

    public void TeleportTo(Vector3 worldPos)
    {
        controller.enabled = false;
        transform.position = worldPos;
        verticalVelocity = 0f;
        controller.enabled = true;
    }
}
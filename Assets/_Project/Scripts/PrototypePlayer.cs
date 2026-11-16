using UnityEngine;
using UnityEngine.InputSystem;

public class PrototypePlayer : MonoBehaviour
{
    public Camera playerCamera;
    public float walkSpeed = 6f;
    public float sprintSpeed = 10f;
    public float jumpHeight = 2f;
    public float gravity = -25f;
    public float mouseSensitivity = 0.08f;
    public float impulseDamping = 8f;

    private CharacterController controller;
    private Vector3 verticalVelocity;
    private Vector3 impulse;
    private float cameraPitch;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        Look();
        Move();

        if (Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            bool lockCursor = Cursor.visible;
            Cursor.visible = !lockCursor;
            Cursor.lockState = lockCursor
                ? CursorLockMode.Locked
                : CursorLockMode.None;
        }
    }

    private void Look()
    {
        if (playerCamera == null || Mouse.current == null)
            return;

        if (Cursor.visible)
        {
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                Cursor.visible = false;
                Cursor.lockState = CursorLockMode.Locked;
            }

            return;
        }

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();
        float mouseX = mouseDelta.x * mouseSensitivity;
        float mouseY = mouseDelta.y * mouseSensitivity;

        transform.Rotate(Vector3.up * mouseX);

        cameraPitch -= mouseY;
        cameraPitch = Mathf.Clamp(cameraPitch, -85f, 85f);

        playerCamera.transform.localRotation =
            Quaternion.Euler(cameraPitch, 0f, 0f);
    }

    private void Move()
    {
        bool grounded = controller.isGrounded;

        if (grounded && verticalVelocity.y < 0f)
            verticalVelocity.y = -2f;

        Vector2 input = Vector2.zero;
        Keyboard keyboard = Keyboard.current;

        if (keyboard != null)
        {
            input.x =
                (keyboard.dKey.isPressed ? 1f : 0f) -
                (keyboard.aKey.isPressed ? 1f : 0f);

            input.y =
                (keyboard.wKey.isPressed ? 1f : 0f) -
                (keyboard.sKey.isPressed ? 1f : 0f);
        }

        Vector3 direction =
            transform.right * input.x +
            transform.forward * input.y;

        direction = Vector3.ClampMagnitude(direction, 1f);

        bool sprinting = keyboard != null &&
            (keyboard.leftShiftKey.isPressed ||
             keyboard.rightShiftKey.isPressed);

        float speed = sprinting
            ? sprintSpeed
            : walkSpeed;

        if (keyboard != null &&
            keyboard.spaceKey.wasPressedThisFrame &&
            grounded)
        {
            verticalVelocity.y =
                Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        verticalVelocity.y += gravity * Time.deltaTime;

        impulse = Vector3.MoveTowards(
            impulse,
            Vector3.zero,
            impulseDamping * Time.deltaTime
        );

        Vector3 movement =
            direction * speed +
            verticalVelocity +
            impulse;

        controller.Move(movement * Time.deltaTime);
    }

    public void AddImpulse(Vector3 force)
    {
        impulse += force;
    }

    public void ResetMotion()
    {
        verticalVelocity = Vector3.zero;
        impulse = Vector3.zero;
    }
}

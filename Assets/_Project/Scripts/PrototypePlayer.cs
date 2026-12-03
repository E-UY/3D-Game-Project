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

    [Header("Camera feel")]
    public float baseFov = 90f;
    public float sprintFov = 100f;
    public float launchFov = 110f;
    public float fovLerpSpeed = 8f;
    public float kickRecoverSpeed = 25f;
    public float headBobAmount = 0.05f;
    public float headBobFrequency = 9f;

    private CharacterController controller;
    private Vector3 verticalVelocity;
    private Vector3 impulse;
    private float cameraPitch;

    private float cameraKick;
    private float bobTimer;
    private Vector3 cameraRestPosition;
    private bool isSprinting;
    private bool isMoving;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Start()
    {
        if (playerCamera != null)
        {
            cameraRestPosition = playerCamera.transform.localPosition;
            baseFov = playerCamera.fieldOfView;
        }
    }

    private void Update()
    {
        // Pause / main menu / win screen / photo mode own the mouse while open.
        if (GameMenu.IsOpen || PhotoMode.Active || PhotoMode.ToggledThisFrame)
            return;

        Look();
        Move();
        UpdateCameraFeel();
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

        isMoving = grounded && direction.sqrMagnitude > 0.01f;
        isSprinting = sprinting && isMoving;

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

    // Camera movement beyond basic mouse look:
    // recoil kick, head bob while walking, FOV punch when sprinting/launching.
    private void UpdateCameraFeel()
    {
        if (playerCamera == null)
            return;

        cameraKick = Mathf.MoveTowards(
            cameraKick, 0f, kickRecoverSpeed * Time.deltaTime);

        playerCamera.transform.localRotation =
            Quaternion.Euler(cameraPitch - cameraKick, 0f, 0f);

        Vector3 bobOffset = Vector3.zero;

        if (isMoving)
        {
            bobTimer += Time.deltaTime * headBobFrequency *
                (isSprinting ? 1.4f : 1f);

            bobOffset = new Vector3(
                Mathf.Cos(bobTimer * 0.5f) * headBobAmount * 0.5f,
                Mathf.Sin(bobTimer) * headBobAmount,
                0f);
        }
        else
        {
            bobTimer = 0f;
        }

        playerCamera.transform.localPosition = Vector3.Lerp(
            playerCamera.transform.localPosition,
            cameraRestPosition + bobOffset,
            12f * Time.deltaTime);

        float targetFov = baseFov;

        if (impulse.magnitude > 6f)
            targetFov = launchFov;
        else if (isSprinting)
            targetFov = sprintFov;

        playerCamera.fieldOfView = Mathf.Lerp(
            playerCamera.fieldOfView,
            targetFov,
            fovLerpSpeed * Time.deltaTime);
    }

    public void AddImpulse(Vector3 force)
    {
        impulse += force;
    }

    public void AddCameraKick(float degrees)
    {
        cameraKick += degrees;
    }

    public void ResetMotion()
    {
        verticalVelocity = Vector3.zero;
        impulse = Vector3.zero;
    }
}

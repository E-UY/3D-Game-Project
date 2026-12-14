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

    [Header("Double jump")]
    public int maxAirJumps = 1;            // extra jumps allowed in the air
    public float doubleJumpHeight = 1.8f;  // height of an air jump
    public float lateJumpTime = 0.15f;     // a jump this late after running off an edge still counts as a floor jump

    [Header("Dash (Left Ctrl)")]
    public float dashSpeed = 20f;          // burst speed in m/s
    public float dashDuration = 0.16f;     // seconds the burst is held at full speed
    public int maxDashCharges = 2;
    public float dashRechargeTime = 1.4f;  // seconds to regain one charge
    public float dashCooldown = 0.25f;     // minimum time between two dashes
    public float dashGravityScale = 0.1f;  // gravity multiplier while dashing (air dashes glide)
    public float dashFov = 112f;

    [Header("Momentum / bunny hop")]
    public float bhopWindow = 0.12f;       // seconds after landing (or dash end) before ground friction starts
    public float jumpBuffer = 0.15f;       // jump pressed this early before landing still counts
    public float bhopRetention = 0.92f;    // share of momentum kept by a well-timed hop
    public float groundFriction = 120f;    // m/s^2 removed from momentum on the ground
    public float airDrag = 1.5f;           // m/s^2 removed from momentum in the air
    public float maxMomentum = 34f;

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
    private bool hasSprintSpeed;
    private bool isMoving;

    // Dash / momentum state. 'momentum' is horizontal velocity carried on top of
    // normal walking; it is separate from 'impulse' so shotgun launches are unchanged.
    private Vector3 momentum;
    private float dashTimer;
    private float dashCooldownTimer;
    private int dashCharges;
    private float dashRecharge;
    private float groundedTime;
    private float jumpBufferTimer;
    private int airJumpsLeft;
    private float timeOffFloor;
    private bool jumpedOffFloor;
    private bool wasGrounded;

    public int DashCharges => dashCharges;
    public int MaxDashCharges => maxDashCharges;
    // 0..1 progress towards the next charge (1 when all charges are full).
    public float DashRechargeProgress =>
        dashCharges >= maxDashCharges ? 1f : Mathf.Clamp01(dashRecharge / dashRechargeTime);

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        dashCharges = maxDashCharges;
        airJumpsLeft = maxAirJumps;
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
        float dt = Time.deltaTime;

        if (grounded && verticalVelocity.y < 0f)
            verticalVelocity.y = -2f;

        // Just landed: the bunny-hop window starts now.
        if (grounded && !wasGrounded)
            groundedTime = 0f;

        if (grounded)
        {
            airJumpsLeft = maxAirJumps;
            timeOffFloor = 0f;
            jumpedOffFloor = false;
        }
        else
        {
            timeOffFloor += dt;
        }

        // Just ran off an edge: a slightly late jump must not use up the double jump.
        bool canFloorJump = grounded ||
            (!jumpedOffFloor && timeOffFloor <= lateJumpTime);

        wasGrounded = grounded;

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

        // Letting go of Shift only slows the player on the floor.
        // In the air, a sprint jump keeps its speed until landing.
        if (grounded || sprinting)
            hasSprintSpeed = sprinting;

        float speed = hasSprintSpeed
            ? sprintSpeed
            : walkSpeed;

        // ----- Dash charges -----
        dashCooldownTimer -= dt;

        if (dashCharges < maxDashCharges)
        {
            dashRecharge += dt;

            if (dashRecharge >= dashRechargeTime)
            {
                dashCharges++;
                dashRecharge = 0f;
            }
        }
        else
        {
            dashRecharge = 0f;
        }

        if (keyboard != null)
        {
            if (keyboard.spaceKey.wasPressedThisFrame)
                jumpBufferTimer = jumpBuffer;

            if (keyboard.leftCtrlKey.wasPressedThisFrame)
                TryDash(direction, grounded);
        }

        jumpBufferTimer -= dt;

        // ----- Jump (buffered, so pressing slightly before landing still hops) -----
        if (jumpBufferTimer > 0f && canFloorJump)
        {
            jumpedOffFloor = true;

            verticalVelocity.y =
                Mathf.Sqrt(jumpHeight * -2f * gravity);

            jumpBufferTimer = 0f;

            // Jumping ends the dash hold but keeps the speed. A hop inside the
            // window costs a little momentum; hopping late means friction has
            // already eaten it.
            dashTimer = 0f;

            if (groundedTime <= bhopWindow)
                momentum *= bhopRetention;
        }
        // ----- Double jump -----
        // Pressing jump in the air spends an air jump and keeps all momentum.
        // Right above the ground the press is left in the buffer instead, so
        // it becomes a bunny hop on landing rather than a wasted double jump.
        else if (jumpBufferTimer > 0f && !grounded &&
                 airJumpsLeft > 0 && !NearGround())
        {
            verticalVelocity.y =
                Mathf.Sqrt(doubleJumpHeight * -2f * gravity);

            airJumpsLeft--;
            jumpBufferTimer = 0f;
            dashTimer = 0f;
        }

        // ----- Momentum decay -----
        if (dashTimer > 0f)
        {
            dashTimer -= dt;
        }
        else if (grounded)
        {
            groundedTime += dt;

            if (groundedTime > bhopWindow)
            {
                momentum = Vector3.MoveTowards(
                    momentum, Vector3.zero, groundFriction * dt);
            }
        }
        else
        {
            momentum = Vector3.MoveTowards(
                momentum, Vector3.zero, airDrag * dt);
        }

        momentum = Vector3.ClampMagnitude(momentum, maxMomentum);

        float gravityNow = dashTimer > 0f
            ? gravity * dashGravityScale
            : gravity;

        verticalVelocity.y += gravityNow * dt;

        impulse = Vector3.MoveTowards(
            impulse,
            Vector3.zero,
            impulseDamping * dt
        );

        Vector3 movement =
            direction * speed +
            momentum +
            verticalVelocity +
            impulse;

        controller.Move(movement * dt);
    }

    // True when the ground is close enough that a jump press should wait for
    // the landing (bunny hop) instead of triggering a double jump.
    private bool NearGround()
    {
        float reach = Mathf.Max(0.3f, -verticalVelocity.y * jumpBuffer);
        Bounds bounds = controller.bounds;

        return Physics.Raycast(
            bounds.center,
            Vector3.down,
            bounds.extents.y + reach,
            ~0,
            QueryTriggerInteraction.Ignore);
    }

    private void TryDash(Vector3 direction, bool grounded)
    {
        if (dashCharges <= 0 || dashCooldownTimer > 0f)
            return;

        // Dash where you are steering; with no input, dash straight ahead.
        Vector3 dashDirection = direction.sqrMagnitude > 0.01f
            ? direction.normalized
            : transform.forward;

        momentum = dashDirection * dashSpeed;
        dashTimer = dashDuration;
        dashCooldownTimer = dashCooldown;
        groundedTime = 0f;

        if (dashCharges == maxDashCharges)
            dashRecharge = 0f;

        dashCharges--;

        // Air dashes cancel the fall so they carry you across gaps.
        if (!grounded && verticalVelocity.y < 0f)
            verticalVelocity.y = 0f;

        // Instant FOV punch; UpdateCameraFeel eases it back.
        if (playerCamera != null)
        {
            playerCamera.fieldOfView =
                Mathf.Max(playerCamera.fieldOfView, dashFov);
        }
    }

    // Sliding along a wall keeps the along-wall speed instead of stopping dead.
    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (Mathf.Abs(hit.normal.y) < 0.3f)
        {
            Vector3 flat = new Vector3(hit.normal.x, 0f, hit.normal.z);
            if (flat.sqrMagnitude > 0.0001f)
                momentum = Vector3.ProjectOnPlane(momentum, flat.normalized);
        }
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

        if (dashTimer > 0f)
            targetFov = dashFov;
        else if (impulse.magnitude > 6f || momentum.magnitude > 14f)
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
        momentum = Vector3.zero;
        hasSprintSpeed = false;
        dashTimer = 0f;
        dashCooldownTimer = 0f;
        dashCharges = maxDashCharges;
        dashRecharge = 0f;
        jumpBufferTimer = 0f;
        airJumpsLeft = maxAirJumps;
    }
}

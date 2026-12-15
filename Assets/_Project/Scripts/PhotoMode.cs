using UnityEngine;
using UnityEngine.InputSystem;

// Photo mode: press P to freeze the game and fly the camera around freely.
// Press P again to snap back to the player and resume.
//
// Controls while active:
//   WASD      fly
//   Mouse     look
//   Space     up
//   Ctrl      down
//   Shift     fly faster
//   H         hide/show the on-screen hint (for clean screenshots)
//
// Change toggleKey in the Inspector to use a different key.
public class PhotoMode : MonoBehaviour
{
    public static PhotoMode Instance { get; private set; }

    // True while photo mode is on. Player, weapon and pause menu check this.
    public static bool Active => Instance != null && Instance.active;

    public Key toggleKey = Key.P;
    public Camera playerCamera;
    public GameObject weapon;     // hidden while flying so it doesn't float in shots
    public GameObject hudCanvas;  // hidden for clean shots

    public float flySpeed = 8f;
    public float fastMultiplier = 3f;
    public float lookSensitivity = 0.08f;

    private bool active;
    private int toggledFrame = -1;

    private Transform originalParent;
    private Vector3 originalLocalPosition;
    private Quaternion originalLocalRotation;
    private float savedTimeScale = 1f;

    private float yaw;
    private float pitch;

    private GameObject hintObject;

    private void Awake()
    {
        Instance = this;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        if (keyboard[toggleKey].wasPressedThisFrame)
        {
            if (active)
                Exit();
            else if (!GameMenu.IsOpen) // only from normal gameplay, never over a menu
                Enter();

            return;
        }

        if (!active)
            return;

        if (keyboard.hKey.wasPressedThisFrame && hintObject != null)
            hintObject.SetActive(!hintObject.activeSelf);

        Fly(keyboard);
    }

    // True on the frame photo mode was toggled, so the same key press
    // doesn't also count as gameplay input.
    public static bool ToggledThisFrame =>
        Instance != null && Instance.toggledFrame == Time.frameCount;

    private void Enter()
    {
        if (playerCamera == null)
            return;

        active = true;
        toggledFrame = Time.frameCount;

        // Freeze enemies, laser gates (animation clips) and the run timer.
        savedTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        GameAudio.SetPaused(true);

        Transform cam = playerCamera.transform;
        originalParent = cam.parent;
        originalLocalPosition = cam.localPosition;
        originalLocalRotation = cam.localRotation;

        // Detach but keep the current view, so the shot starts where you were looking.
        cam.SetParent(null, true);

        Vector3 euler = cam.rotation.eulerAngles;
        yaw = euler.y;
        pitch = euler.x > 180f ? euler.x - 360f : euler.x;

        SetVisible(weapon, false);
        SetVisible(hudCanvas, false);
        SetVisible(hintObject, true);

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    private void Exit()
    {
        active = false;
        toggledFrame = Time.frameCount;

        Transform cam = playerCamera.transform;
        cam.SetParent(originalParent, false);
        cam.localPosition = originalLocalPosition;
        cam.localRotation = originalLocalRotation;

        SetVisible(weapon, true);
        SetVisible(hudCanvas, true);
        SetVisible(hintObject, false);

        Time.timeScale = savedTimeScale;
        GameAudio.SetPaused(false);
    }

    private void Fly(Keyboard keyboard)
    {
        Transform cam = playerCamera.transform;

        // Game time is frozen, so movement uses real (unscaled) time.
        float dt = Time.unscaledDeltaTime;

        if (Mouse.current != null)
        {
            Vector2 delta = Mouse.current.delta.ReadValue();
            yaw += delta.x * lookSensitivity;
            pitch -= delta.y * lookSensitivity;
            pitch = Mathf.Clamp(pitch, -89f, 89f);
        }

        cam.rotation = Quaternion.Euler(pitch, yaw, 0f);

        Vector3 move = Vector3.zero;

        if (keyboard.wKey.isPressed) move += cam.forward;
        if (keyboard.sKey.isPressed) move -= cam.forward;
        if (keyboard.dKey.isPressed) move += cam.right;
        if (keyboard.aKey.isPressed) move -= cam.right;
        if (keyboard.spaceKey.isPressed) move += Vector3.up;
        if (keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed)
            move -= Vector3.up;

        float speed = flySpeed;

        if (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed)
            speed *= fastMultiplier;

        cam.position += Vector3.ClampMagnitude(move, 1f) * speed * dt;
    }

    // Called by the bootstrap: a small hint label on its own canvas.
    public void SetHint(GameObject hint)
    {
        hintObject = hint;
        SetVisible(hintObject, false);
    }

    private static void SetVisible(GameObject target, bool visible)
    {
        if (target != null)
            target.SetActive(visible);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}

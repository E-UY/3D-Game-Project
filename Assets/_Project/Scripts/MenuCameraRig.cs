using System.Collections.Generic;
using UnityEngine;

// Cinematic backdrop for the landing page.
//
// While the main menu is up, a second camera glides along a looping spline
// through the real level (low and fast through the corridor and arena, then
// high above it on the way back). The moment the game leaves the main menu,
// control returns to the player camera.
//
// The world is frozen (timeScale 0) in menus, so this runs on unscaled time.
// The player camera, its weapon and the HUD are hidden while the rig is active.
public class MenuCameraRig : MonoBehaviour
{
    public Camera playerCamera;
    public GameObject hudCanvas;

    public float speed = 4f;         // metres per second along the path
    public float lookAhead = 7f;     // metres ahead of the camera to aim at
    public float fieldOfView = 68f;
    public float turnSharpness = 2.5f;

    // Closed loop of control points. Kept clear of the level geometry.
    // Forward leg is low and close; return leg is high above the walls.
    private static readonly Vector3[] ControlPoints =
    {
        new Vector3(-9f, 3.0f, -17f),
        new Vector3(-4f, 2.2f, -5f),
        new Vector3(5f, 2.4f, 6f),
        new Vector3(4.5f, 4.2f, 14f),
        new Vector3(-1f, 6.8f, 21f),
        new Vector3(0f, 5.5f, 33.5f),
        new Vector3(-5f, 3.2f, 41f),
        new Vector3(4.5f, 3.0f, 46f),
        new Vector3(0f, 4.5f, 51f),
        new Vector3(10f, 6.0f, 52f),
        new Vector3(9f, 8.5f, 36f),
        new Vector3(6f, 9.5f, 14f),
        new Vector3(-8f, 7.0f, -4f),
        new Vector3(-12f, 4.5f, -16.5f)
    };

    private const int SamplesPerSegment = 48;

    private Camera menuCamera;
    private Vector3[] samples;
    private float[] cumulative;
    private float totalLength;
    private float distance;
    private bool initialised;
    private int lastMode = -1; // -1 unknown, 0 gameplay, 1 menu

    private void Start()
    {
        if (playerCamera == null)
        {
            Destroy(gameObject);
            return;
        }

        BuildPath();
        BuildCamera();
        initialised = true;

        ApplyMode(IsMainMenu());

        if (IsMainMenu())
            SnapToPath();
    }

    private void LateUpdate()
    {
        if (!initialised)
            return;

        bool menu = IsMainMenu();
        ApplyMode(menu);

        if (menu)
            Fly(Time.unscaledDeltaTime);
    }

    private static bool IsMainMenu()
    {
        return GameMenu.Instance != null &&
               GameMenu.Instance.CurrentState == GameMenu.State.MainMenu;
    }

    // Only acts when the mode actually changes, so it never fights PhotoMode
    // (which also hides the HUD) while playing.
    private void ApplyMode(bool menu)
    {
        int mode = menu ? 1 : 0;

        if (mode == lastMode)
            return;

        lastMode = mode;

        menuCamera.enabled = menu;

        if (playerCamera != null)
            playerCamera.enabled = !menu;

        if (hudCanvas != null)
            hudCanvas.SetActive(!menu);
    }

    private void BuildCamera()
    {
        GameObject cameraObject = new GameObject("MenuCamera");
        cameraObject.transform.SetParent(transform, false);

        menuCamera = cameraObject.AddComponent<Camera>();
        menuCamera.clearFlags = CameraClearFlags.SolidColor;
        menuCamera.backgroundColor = new Color(0.01f, 0.01f, 0.03f);
        menuCamera.fieldOfView = fieldOfView;
        menuCamera.nearClipPlane = 0.1f;
        menuCamera.enabled = false;

        // No AudioListener on purpose: the player camera keeps the only one.
    }

    // ---------- Path ----------

    // Samples a closed Catmull-Rom spline into a dense polyline, then stores
    // cumulative arc length so the camera moves at constant speed.
    private void BuildPath()
    {
        int count = ControlPoints.Length;
        List<Vector3> points = new List<Vector3>(count * SamplesPerSegment + 1);

        for (int i = 0; i < count; i++)
        {
            Vector3 p0 = ControlPoints[(i - 1 + count) % count];
            Vector3 p1 = ControlPoints[i];
            Vector3 p2 = ControlPoints[(i + 1) % count];
            Vector3 p3 = ControlPoints[(i + 2) % count];

            for (int s = 0; s < SamplesPerSegment; s++)
                points.Add(CatmullRom(p0, p1, p2, p3, s / (float)SamplesPerSegment));
        }

        // Close the loop.
        points.Add(points[0]);

        samples = points.ToArray();
        cumulative = new float[samples.Length];

        for (int i = 1; i < samples.Length; i++)
        {
            cumulative[i] = cumulative[i - 1] +
                Vector3.Distance(samples[i - 1], samples[i]);
        }

        totalLength = cumulative[cumulative.Length - 1];
    }

    private static Vector3 CatmullRom(
        Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;

        return 0.5f * (
            2f * p1 +
            (-p0 + p2) * t +
            (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
            (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }

    private Vector3 PointAt(float along)
    {
        along = Mathf.Repeat(along, totalLength);

        // Binary search for the segment containing 'along'.
        int low = 0;
        int high = cumulative.Length - 1;

        while (high - low > 1)
        {
            int mid = (low + high) / 2;

            if (cumulative[mid] <= along)
                low = mid;
            else
                high = mid;
        }

        float span = cumulative[high] - cumulative[low];
        float t = span > 0.0001f ? (along - cumulative[low]) / span : 0f;
        return Vector3.Lerp(samples[low], samples[high], t);
    }

    // ---------- Motion ----------

    private void SnapToPath()
    {
        Vector3 position = PointAt(distance);
        Vector3 target = PointAt(distance + lookAhead);
        menuCamera.transform.position = position;
        menuCamera.transform.rotation = AimRotation(position, target);
    }

    private void Fly(float dt)
    {
        distance = Mathf.Repeat(distance + speed * dt, totalLength);

        Vector3 position = PointAt(distance);
        Vector3 target = PointAt(distance + lookAhead);

        // Gentle handheld sway so the shot never feels perfectly rigid.
        float now = Time.unscaledTime;
        position += new Vector3(
            Mathf.Sin(now * 0.7f) * 0.25f,
            Mathf.Sin(now * 0.9f + 1.3f) * 0.18f,
            0f);

        Quaternion desired = AimRotation(position, target);
        float blend = 1f - Mathf.Exp(-turnSharpness * dt);

        Transform cam = menuCamera.transform;
        cam.position = position;
        cam.rotation = Quaternion.Slerp(cam.rotation, desired, blend);
    }

    // Aim along the path, tilted slightly down and with a touch of roll.
    private static Quaternion AimRotation(Vector3 position, Vector3 target)
    {
        Vector3 direction = target - position;

        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector3.forward;

        direction.y *= 0.7f;

        Quaternion look = Quaternion.LookRotation(direction.normalized, Vector3.up);
        float roll = Mathf.Sin(Time.unscaledTime * 0.35f) * 1.5f;
        return look * Quaternion.Euler(0f, 0f, roll);
    }

    private void OnDestroy()
    {
        // Never leave the game without a rendering camera.
        if (playerCamera != null)
            playerCamera.enabled = true;

        if (hudCanvas != null)
            hudCanvas.SetActive(true);
    }
}

using UnityEngine;

// Makes a shooting target look like a floating cyan robot drone.
// Model: "Enemy_EyeDrone" from Quaternius' Sci-Fi Essentials Kit (CC0).
//
// Cyan = good for you: targets give points (magenta stays "danger").
//
// Only the look changes. The target keeps its capsule collider,
// Rigidbody and TargetHealth, so shooting works exactly like before.
// The robot is a separate object that follows the target. When the
// target is destroyed, the robot plays a short "destroyed" animation
// and then removes itself.
public class RobotTarget : MonoBehaviour
{
    private static readonly Color TargetCyan = new Color(0.05f, 0.8f, 1f);

    // Clip names inside the model file.
    private const string Idle = "Rig|Idle";
    private const string LookAround = "Rig|Look";
    private const string Hit = "Rig|Hit";

    private Transform target;           // the invisible capsule we follow
    private Transform player;
    private Transform turner;           // turns the drone toward the player
    private Animation robotAnimation;   // the model's own animations
    private Light hoverLight;
    private float nextLook;
    private bool destroyed;

    public static void Build(GameObject target, Transform player, Material ringMaterial)
    {
        GameObject prefab = Resources.Load<GameObject>("Enemies/EyeDrone");
        if (prefab == null)
            return;   // keep the plain capsule if the model is missing

        target.GetComponent<Renderer>().enabled = false;

        GameObject root = new GameObject(target.name + "_Robot");
        root.transform.SetParent(target.transform.parent, false);
        root.transform.position = target.transform.position;

        RobotTarget robot = root.AddComponent<RobotTarget>();
        robot.target = target.transform;
        robot.player = player;

        // Hover: a Unity animation clip that floats the drone up and down.
        Transform hover = new GameObject("Hover").transform;
        hover.SetParent(root.transform, false);
        AnimationFactory.PlayLooping(hover.gameObject,
            AnimationFactory.CreateSlideClip(target.name + "_Hover",
                new Vector3(0f, 0.15f, 0f), new Vector3(0f, 0.45f, 0f), 1.4f),
            Random.Range(0f, 1.4f));

        robot.turner = new GameObject("Turner").transform;
        robot.turner.SetParent(hover, false);

        GameObject drone = Instantiate(prefab, robot.turner);
        drone.name = "Drone";
        robot.robotAnimation = drone.GetComponentInChildren<Animation>();

        // The eye glow breathes (Unity animation clip on the material glow).
        SkinnedMeshRenderer mesh = drone.GetComponentInChildren<SkinnedMeshRenderer>();
        mesh.updateWhenOffscreen = true;
        AnimationFactory.Glow(mesh.gameObject, 0.6f, 1.6f, 1.6f, Random.Range(0f, 1.6f));

        // Cyan light under the drone, so it lights the floor and reads as floating.
        GameObject lightObject = new GameObject("HoverLight");
        lightObject.transform.SetParent(hover, false);
        lightObject.transform.localPosition = new Vector3(0f, -0.7f, 0f);
        robot.hoverLight = lightObject.AddComponent<Light>();
        robot.hoverLight.type = LightType.Point;
        robot.hoverLight.color = TargetCyan;
        robot.hoverLight.range = 3.5f;
        // "Important": always drawn at full quality, so Unity's limit of
        // 4 full-quality lights per surface can't hide it.
        robot.hoverLight.renderMode = LightRenderMode.ForcePixel;
        AnimationFactory.PlayLooping(lightObject,
            AnimationFactory.CreateLightPulseClip(target.name + "_HoverLight", 1.2f, 2.6f, 1.4f));

        BuildRing(robot.turner, ringMaterial, target.name);

        robot.robotAnimation[Idle].wrapMode = WrapMode.Loop;
        robot.robotAnimation.Play(Idle);
        robot.robotAnimation[Idle].time = Random.Range(0f, 3f);
        robot.nextLook = Time.time + Random.Range(3f, 6f);
    }

    // A hologram target ring around the drone: four arcs and four ticks.
    private static void BuildRing(Transform parent, Material material, string name)
    {
        Transform ring = new GameObject("TargetRing").transform;
        ring.SetParent(parent, false);

        for (int i = 0; i < 4; i++)
        {
            float start = i * 90f + 12f;
            Line(ring, material, 0.035f, Arc(0.9f, start, start + 66f, 16));

            float a = i * 90f * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            Line(ring, material, 0.03f, new[] { dir * 0.95f, dir * 0.72f });
        }

        AnimationFactory.PlayLooping(ring.gameObject, SpinClip(name + "_Ring", 6f));
    }

    // Points along part of a circle, from one angle to another.
    private static Vector3[] Arc(float radius, float from, float to, int steps)
    {
        Vector3[] points = new Vector3[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            float a = Mathf.Lerp(from, to, i / (float)steps) * Mathf.Deg2Rad;
            points[i] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radius;
        }
        return points;
    }

    private static void Line(Transform parent, Material material, float width, Vector3[] points)
    {
        LineRenderer line = new GameObject("Line").AddComponent<LineRenderer>();
        line.transform.SetParent(parent, false);
        line.useWorldSpace = false;
        line.positionCount = points.Length;
        line.SetPositions(points);
        line.widthMultiplier = width;
        line.sharedMaterial = material;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // Turns once around the forward axis every 'seconds'.
    private static AnimationClip SpinClip(string name, float seconds)
    {
        AnimationClip clip = new AnimationClip { name = name, legacy = true, wrapMode = WrapMode.Loop };
        Keyframe[] z = new Keyframe[9];
        Keyframe[] w = new Keyframe[9];
        for (int i = 0; i < 9; i++)
        {
            float t = seconds * i / 8f;
            float half = i * 45f * 0.5f * Mathf.Deg2Rad;
            z[i] = new Keyframe(t, Mathf.Sin(half));
            w[i] = new Keyframe(t, Mathf.Cos(half));
        }
        clip.SetCurve("", typeof(Transform), "localRotation.x", AnimationCurve.Constant(0f, seconds, 0f));
        clip.SetCurve("", typeof(Transform), "localRotation.y", AnimationCurve.Constant(0f, seconds, 0f));
        clip.SetCurve("", typeof(Transform), "localRotation.z", new AnimationCurve(z));
        clip.SetCurve("", typeof(Transform), "localRotation.w", new AnimationCurve(w));
        return clip;
    }

    private void LateUpdate()
    {
        if (destroyed)
            return;

        // The target was shot down: play the "destroyed" animation once.
        if (target == null)
        {
            PlayDestroyed();
            return;
        }

        // Stay with the target (it moves when a shot pushes it).
        transform.position = target.position;

        // Face the player, smoothly.
        if (player != null)
        {
            Vector3 toPlayer = player.position + Vector3.up * 1.5f - turner.position;
            if (toPlayer.sqrMagnitude > 0.01f)
                turner.rotation = Quaternion.Slerp(turner.rotation,
                    Quaternion.LookRotation(toPlayer), 4f * Time.deltaTime);
        }

        // Every few seconds it looks around.
        if (Time.time > nextLook)
        {
            robotAnimation.CrossFade(LookAround, 0.3f);
            robotAnimation.CrossFadeQueued(Idle, 0.3f);
            nextLook = Time.time + Random.Range(6f, 10f);
        }
    }

    // Jolts (the model's Hit clip), swells, then shrinks away with a
    // bright cyan flash. Both are Unity animation clips.
    private void PlayDestroyed()
    {
        destroyed = true;
        robotAnimation.Play(Hit);

        AnimationClip pop = new AnimationClip { name = name + "_Pop", legacy = true };
        AnimationCurve size = new AnimationCurve(
            new Keyframe(0f, 1f), new Keyframe(0.12f, 1.3f), new Keyframe(0.45f, 0f));
        pop.SetCurve("", typeof(Transform), "localScale.x", size);
        pop.SetCurve("", typeof(Transform), "localScale.y", size);
        pop.SetCurve("", typeof(Transform), "localScale.z", size);
        Animation popAnimation = gameObject.AddComponent<Animation>();
        popAnimation.AddClip(pop, pop.name);
        popAnimation.Play(pop.name);

        AnimationClip flash = new AnimationClip { name = name + "_Flash", legacy = true };
        flash.SetCurve("", typeof(Light), "m_Intensity", new AnimationCurve(
            new Keyframe(0f, 2f), new Keyframe(0.06f, 12f), new Keyframe(0.45f, 0f)));
        Animation lightAnimation = hoverLight.GetComponent<Animation>();
        lightAnimation.AddClip(flash, flash.name);
        lightAnimation.Play(flash.name);

        Destroy(gameObject, 0.5f);
    }
}

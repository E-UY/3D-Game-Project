using UnityEngine;

// Makes the chaser look like a magenta spider robot.
// Model: "Enemy_QuadShell" from Quaternius' Sci-Fi Essentials Kit (CC0).
//
// Magenta = danger: the chaser is the one thing that hurts you.
//
// Only the look changes. The chaser keeps its CharacterController,
// ChaserEnemy and TargetHealth, so it moves and fights like before.
// The robot is a separate object that follows the chaser and picks
// the model's own animation from what the chaser is doing:
// running, attacking, standing still, or destroyed.
public class RobotChaser : MonoBehaviour
{
    // Clip names inside the model file.
    private const string Idle = "Rig|Idle";
    private const string Run = "Rig|Run";
    private const string Attack = "Rig|Attack";
    private const string LookAround = "Rig|Look";
    private const string TurnOff = "Rig|TurnOff";

    private static readonly Color DangerMagenta = new Color(1f, 0.08f, 0.55f);

    private const float Size = 0.6f;        // the model is almost 3 m wide; this makes it about 1.7 m
    private const float RunSpeed = 3.2f;     // ChaserEnemy's speed, where Run plays at normal speed

    private Transform chaser;           // the invisible capsule we follow
    private ChaserEnemy logic;
    private Transform player;
    private Animation robotAnimation;   // the model's own animations
    private Animation attackFlash;      // a magenta flash each time it strikes
    private Vector3 lastPosition;
    private float speed;
    private float nextAttack;
    private float nextLook;
    private float feetHeight;           // where the floor is, below our center
    private bool destroyed;

    public static void Build(GameObject chaser, Transform player)
    {
        GameObject prefab = Resources.Load<GameObject>("Enemies/SpiderChaser");
        if (prefab == null)
            return;   // keep the plain capsule if the model is missing

        chaser.GetComponent<Renderer>().enabled = false;

        GameObject root = new GameObject("ChaserRobot");
        root.transform.SetParent(chaser.transform.parent, false);
        root.transform.SetPositionAndRotation(chaser.transform.position, chaser.transform.rotation);

        RobotChaser robot = root.AddComponent<RobotChaser>();
        robot.chaser = chaser.transform;
        robot.logic = chaser.GetComponent<ChaserEnemy>();
        robot.player = player;
        robot.lastPosition = chaser.transform.position;

        // The capsule's center is 1 m above its feet; the model's feet are at its origin.
        CharacterController body = chaser.GetComponent<CharacterController>();
        float feet = body.center.y - body.height / 2f - body.skinWidth;
        robot.feetHeight = feet;

        GameObject spider = Instantiate(prefab, root.transform);
        spider.name = "Spider";
        spider.transform.localPosition = new Vector3(0f, feet, 0f);
        spider.transform.localScale = Vector3.one * Size;

        // The magenta parts breathe (Unity animation clip on the material glow).
        foreach (SkinnedMeshRenderer mesh in spider.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            mesh.updateWhenOffscreen = true;
            AnimationFactory.Glow(mesh.gameObject, 0.5f, 1.5f, 0.9f);
        }

        // Danger glow on the floor. The chaser's own light sits at its middle,
        // right above the spider's back, and turned the whole shell pink.
        // We switch it off and put a light INSIDE the spider's body: the
        // shell faces away from it and stays dark, but the floor glows.
        Light chaserLight = chaser.GetComponent<Light>();
        if (chaserLight != null)
            chaserLight.enabled = false;

        GameObject glowObject = new GameObject("DangerGlow");
        glowObject.transform.SetParent(root.transform, false);
        glowObject.transform.localPosition = new Vector3(0f, feet + 0.55f, 0f);   // inside the body
        Light glow = glowObject.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = DangerMagenta;
        glow.range = 8f;
        glow.intensity = 4f;
        // "Important": always drawn at full quality. Without this, Unity's
        // limit of 4 full-quality lights per surface dropped it when many
        // other lights were in view, and the floor glow vanished.
        glow.renderMode = LightRenderMode.ForcePixel;

        // Attack flash: dark until it strikes, then a quick magenta burst
        // on the floor in front of it.
        GameObject flashObject = new GameObject("AttackFlash");
        flashObject.transform.SetParent(root.transform, false);
        flashObject.transform.localPosition = new Vector3(0f, feet + 0.2f, 1f);
        Light flash = flashObject.AddComponent<Light>();
        flash.type = LightType.Point;
        flash.color = DangerMagenta;
        flash.range = 5f;
        flash.intensity = 0f;
        flash.renderMode = LightRenderMode.ForcePixel;
        AnimationClip strike = new AnimationClip { name = "Chaser_Strike", legacy = true };
        strike.SetCurve("", typeof(Light), "m_Intensity", new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.05f, 9f), new Keyframe(0.3f, 0f)));
        robot.attackFlash = flashObject.AddComponent<Animation>();
        robot.attackFlash.AddClip(strike, strike.name);
        robot.attackFlash.clip = strike;
        robot.attackFlash.playAutomatically = false;

        robot.robotAnimation = spider.GetComponentInChildren<Animation>();
        robot.robotAnimation[Idle].wrapMode = WrapMode.Loop;
        robot.robotAnimation[Run].wrapMode = WrapMode.Loop;
        robot.robotAnimation[TurnOff].wrapMode = WrapMode.ClampForever;
        robot.robotAnimation.Play(Idle);
        robot.nextLook = Time.time + 2f;
    }

    private void LateUpdate()
    {
        if (destroyed)
            return;

        // The chaser was shot down: play the "destroyed" animation once.
        if (chaser == null)
        {
            PlayDestroyed();
            return;
        }

        // How fast is the chaser moving along the floor?
        Vector3 moved = chaser.position - lastPosition;
        moved.y = 0f;
        lastPosition = chaser.position;
        if (Time.deltaTime > 0f)
            speed = Mathf.Lerp(speed, moved.magnitude / Time.deltaTime, 10f * Time.deltaTime);

        // Stay with the chaser and turn smoothly the way it faces.
        transform.position = chaser.position;
        transform.rotation = Quaternion.Slerp(transform.rotation, chaser.rotation, 10f * Time.deltaTime);

        PickAnimation();
    }

    private void PickAnimation()
    {
        bool chasing = logic != null && logic.enabled && player != null;
        Vector3 toPlayer = player != null ? player.position - chaser.position : Vector3.zero;
        toPlayer.y = 0f;

        if (chasing && toPlayer.magnitude <= logic.attackDistance + 0.2f)
        {
            // Close enough to hit you: strike once per attack cooldown.
            if (Time.time >= nextAttack)
            {
                robotAnimation.Stop(Attack);
                robotAnimation.CrossFade(Attack, 0.05f);
                attackFlash.Stop();
                attackFlash.Play();
                nextAttack = Time.time + logic.attackCooldown;
            }
            else if (!robotAnimation.IsPlaying(Attack))
            {
                robotAnimation.CrossFade(Idle, 0.15f);
            }
        }
        else if (speed > 0.5f)
        {
            // Running: legs go faster when it moves faster.
            robotAnimation[Run].speed = Mathf.Clamp(speed / RunSpeed, 0.6f, 1.6f);
            robotAnimation.CrossFade(Run, 0.15f);
        }
        else if (!robotAnimation.IsPlaying(LookAround))
        {
            // Standing still (for example stopped at an edge): idle, and look around now and then.
            if (Time.time > nextLook)
            {
                robotAnimation.CrossFade(LookAround, 0.3f);
                nextLook = Time.time + Random.Range(5f, 8f);
            }
            else
            {
                robotAnimation.CrossFade(Idle, 0.25f);
            }
        }
    }

    // Powers down (the model's TurnOff clip) with a magenta flash,
    // then shrinks away. All of it is Unity animation clips.
    private void PlayDestroyed()
    {
        destroyed = true;
        robotAnimation.CrossFade(TurnOff, 0.05f);

        AnimationClip shrink = new AnimationClip { name = "Chaser_Shrink", legacy = true };
        AnimationCurve size = new AnimationCurve(
            new Keyframe(0f, 1f), new Keyframe(0.9f, 1f), new Keyframe(1.3f, 0f));
        shrink.SetCurve("", typeof(Transform), "localScale.x", size);
        shrink.SetCurve("", typeof(Transform), "localScale.y", size);
        shrink.SetCurve("", typeof(Transform), "localScale.z", size);
        Animation shrinkAnimation = gameObject.AddComponent<Animation>();
        shrinkAnimation.AddClip(shrink, shrink.name);
        shrinkAnimation.Play(shrink.name);

        GameObject flashObject = new GameObject("DestroyFlash");
        flashObject.transform.SetParent(transform, false);
        flashObject.transform.localPosition = new Vector3(0f, feetHeight + 0.2f, 0f);
        Light flash = flashObject.AddComponent<Light>();
        flash.type = LightType.Point;
        flash.color = DangerMagenta;
        flash.range = 7f;
        flash.renderMode = LightRenderMode.ForcePixel;
        AnimationClip flashClip = new AnimationClip { name = "Chaser_Flash", legacy = true };
        flashClip.SetCurve("", typeof(Light), "m_Intensity", new AnimationCurve(
            new Keyframe(0f, 10f), new Keyframe(0.5f, 2f), new Keyframe(1.3f, 0f)));
        Animation flashAnimation = flashObject.AddComponent<Animation>();
        flashAnimation.AddClip(flashClip, flashClip.name);
        flashAnimation.Play(flashClip.name);

        Destroy(gameObject, 1.4f);
    }
}

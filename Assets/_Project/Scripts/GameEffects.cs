using UnityEngine;

// Muzzle flash and hit particles, built in code with Unity's ParticleSystem.
//
//   MuzzleFlash()        - bright burst + quick light flash at the shotgun barrel
//   HitSparks(point, n)  - sparks where a shot lands (orange on walls, cyan on targets)
//   DeathBurst(point)    - bigger cyan burst when a target is destroyed
//
// Particles use game time, so they freeze in pause and photo mode.
public class GameEffects : MonoBehaviour
{
    public static GameEffects Instance { get; private set; }

    public Transform muzzle;           // set by the bootstrap
    public float flashDuration = 0.05f;

    private ParticleSystem muzzleParticles;
    private ParticleSystem hitParticles;
    private Light muzzleLight;
    private float flashTimer;
    private Material particleMaterial;

    private static readonly Color SparkColor = new Color(1f, 0.6f, 0.15f);
    private static readonly Color TargetColor = new Color(0.05f, 0.8f, 1f);

    private void Awake()
    {
        Instance = this;
        particleMaterial = MakeParticleMaterial();
    }

    // Called by the bootstrap once the weapon exists.
    public void Setup(Transform muzzlePoint)
    {
        muzzle = muzzlePoint;

        muzzleParticles = CreateSystem(
            "MuzzleParticles",
            muzzle,
            lifetime: 0.08f,
            speed: 6f,
            size: 0.12f,
            gravity: 0f,
            coneAngle: 18f
        );

        hitParticles = CreateSystem(
            "HitParticles",
            transform,
            lifetime: 0.45f,
            speed: 7f,
            size: 0.08f,
            gravity: 1.2f,
            coneAngle: 60f
        );

        GameObject lightObject = new GameObject("MuzzleLight");
        lightObject.transform.SetParent(muzzle, false);
        muzzleLight = lightObject.AddComponent<Light>();
        muzzleLight.type = LightType.Point;
        muzzleLight.color = new Color(1f, 0.75f, 0.4f);
        muzzleLight.range = 6f;
        muzzleLight.intensity = 6f;
        muzzleLight.enabled = false;
    }

    private void Update()
    {
        if (muzzleLight == null || !muzzleLight.enabled)
            return;

        flashTimer -= Time.deltaTime;

        if (flashTimer <= 0f)
            muzzleLight.enabled = false;
    }

    // ---------- Effects ----------

    public void MuzzleFlash()
    {
        if (muzzleParticles == null)
            return;

        Emit(muzzleParticles, muzzle.position, muzzle.forward, 14,
            new Color(1f, 0.85f, 0.5f));

        muzzleLight.enabled = true;
        flashTimer = flashDuration;
    }

    public void HitSparks(Vector3 point, Vector3 surfaceNormal, bool hitTarget)
    {
        if (hitParticles == null)
            return;

        Emit(hitParticles, point, surfaceNormal, hitTarget ? 18 : 12,
            hitTarget ? TargetColor : SparkColor);
    }

    public void DeathBurst(Vector3 point)
    {
        if (hitParticles == null)
            return;

        // Two overlapping bursts for a fuller "pop".
        Emit(hitParticles, point, Vector3.up, 30, TargetColor);
        Emit(hitParticles, point, Vector3.down, 20, new Color(0.8f, 0.97f, 1f));
    }

    // ---------- Building ----------

    private void Emit(
        ParticleSystem system,
        Vector3 position,
        Vector3 direction,
        int count,
        Color color)
    {
        Transform t = system.transform;
        t.position = position;

        if (direction.sqrMagnitude > 0.001f)
            t.rotation = Quaternion.LookRotation(direction);

        ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams();
        emitParams.startColor = color;
        emitParams.applyShapeToPosition = true;
        system.Emit(emitParams, count);
    }

    private ParticleSystem CreateSystem(
        string name,
        Transform parent,
        float lifetime,
        float speed,
        float size,
        float gravity,
        float coneAngle)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);

        ParticleSystem system = go.AddComponent<ParticleSystem>();

        // A new ParticleSystem starts playing immediately; stop it before
        // changing settings like duration, which can't change while playing.
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = system.main;
        main.duration = 1f;
        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.6f, lifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 300;

        // Bursts only come from Emit() calls, never on their own.
        ParticleSystem.EmissionModule emission = system.emission;
        emission.rateOverTime = 0f;

        ParticleSystem.ShapeModule shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = coneAngle;
        shape.radius = 0.02f;

        // Shrink and fade out over each particle's life.
        ParticleSystem.SizeOverLifetimeModule sizeOverLife = system.sizeOverLifetime;
        sizeOverLife.enabled = true;
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(
            1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = particleMaterial;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;

        system.Play();
        return system;
    }

    private static Material MakeParticleMaterial()
    {
        // Sprites/Default is always included in builds, tints by particle
        // color, and needs no texture, so it's the safest choice here.
        Shader shader = Shader.Find("Sprites/Default");

        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");

        if (shader == null)
            shader = Shader.Find("Hidden/InternalErrorShader");

        Material material = new Material(shader);
        material.name = "ParticleMaterial";
        return material;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}

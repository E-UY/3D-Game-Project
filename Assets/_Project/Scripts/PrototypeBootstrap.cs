using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public class PrototypeBootstrap : MonoBehaviour
{
    public bool buildOnAwake = true;

    private Transform world;
    private Material floorMaterial;
    private Material wallMaterial;
    private Material platformMaterial;
    private Material accentMaterial;
    private Material magentaMaterial;
    private Material enemyMaterial;
    private Material playerMaterial;
    private Material weaponMaterial;
    private Material goalMaterial;
    private Material railMaterial;
    private Material railLightMaterial;
    private PrototypePlayer playerController;
    private PlayerHealth playerHealth;
    private GameObject weaponObject;
    private GameObject hudCanvasObject;
    private Transform muzzlePoint;
    private int laserGateCount;

    private void Awake()
    {
        if (buildOnAwake)
            Build();
    }

    public void Build()
    {
        if (GameObject.Find("VectorRunWorld") != null)
            return;

        world = new GameObject("VectorRunWorld").transform;
        ConfigureRendering();
        CreateMaterials();

        BuildEnvironment();
        BuildPlayer();
        BuildAudioAndEffects();
        BuildEnemies();
        BuildGoal();
        BuildObstacles();

        // Crossing the gap with recoil instead of a dash earns a bonus.
        world.gameObject.AddComponent<GapBonus>().player = playerController;

        // Start pad, arrows and floor edges. Looks only.
        LevelDecor.Build(
            world,
            accentMaterial,
            MakeMaterial("Edge", new Color(0.45f, 0.5f, 0.65f), 0.6f)
        );

        // The exit door slides open when you walk up to it (Animator + clips).
        ExitDoor.Build(world, playerController.transform, wallMaterial, goalMaterial, accentMaterial);

        // A soft glow around the lasers, pillars, arrows and moon.
        world.gameObject.AddComponent<GlowEffect>();

        // The music manager loads the supplied track from Resources and
        // starts it after the runtime-built scene is ready.
        world.gameObject.AddComponent<MusicManager>();

        BuildHud();
        BuildMenus();
    }

    private void ConfigureRendering()
    {
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.015f, 0.02f, 0.06f);
        RenderSettings.fogDensity = 0.008f;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.3f, 0.28f, 0.42f);

        GameObject sunObject = new GameObject("Moonlight");
        Light sun = sunObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.2f;
        sun.color = new Color(0.55f, 0.7f, 1f);
        sun.transform.rotation = Quaternion.Euler(24f, -160f, 0f);
        sun.transform.SetParent(world);

        // Stars, and a moon where this light comes from.
        NightSky.Build(world, sun);

        // The moon is ahead of the player, so this soft light from behind
        // keeps the near side of the blocks from going black.
        GameObject fillObject = new GameObject("FillLight");
        Light fill = fillObject.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = 0.8f;
        fill.color = new Color(0.5f, 0.5f, 0.9f);
        fill.transform.rotation = Quaternion.Euler(20f, 30f, 0f);
        fill.transform.SetParent(world);

        Light gapLight = CreatePointLight(
            "CyanLight",
            new Vector3(0f, 7f, 31f),
            new Color(0.05f, 0.7f, 1f),
            8f,
            2f
        );

        // The gap edge pulses: "jump from here".
        AnimationFactory.PlayLooping(gapLight.gameObject, AnimationFactory.CreateLightPulseClip("GapLightPulse", 1f, 3f, 1.2f));

        // Spotlight #3: marks the extraction zone so players know where to go.
        CreateSpotLight(
            "ExtractionSpot",
            new Vector3(0f, 15f, 57.5f),
            new Vector3(0f, 3f, 61.5f),
            new Color(1f, 0.75f, 0.2f),
            25f,
            45f,
            6f
        );

        AnimationFactory.PlayLooping(GameObject.Find("ExtractionSpot"), AnimationFactory.CreateLightPulseClip("ExitLightPulse", 5f, 8f, 1.8f));
    }

    private void CreateSpotLight(
        string name,
        Vector3 position,
        Vector3 lookAt,
        Color color,
        float range,
        float angle,
        float intensity)
    {
        GameObject lightObject = new GameObject(name);
        lightObject.transform.SetParent(world);
        lightObject.transform.position = position;
        lightObject.transform.LookAt(lookAt);

        Light spot = lightObject.AddComponent<Light>();
        spot.type = LightType.Spot;
        spot.color = color;
        spot.range = range;
        spot.spotAngle = angle;
        spot.intensity = intensity;
        spot.shadows = LightShadows.Soft;
    }

    private Light CreatePointLight(
        string name,
        Vector3 position,
        Color color,
        float range,
        float intensity)
    {
        GameObject lightObject = new GameObject(name);
        lightObject.transform.SetParent(world);
        lightObject.transform.position = position;

        Light point = lightObject.AddComponent<Light>();
        point.type = LightType.Point;
        point.color = color;
        point.range = range;
        point.intensity = intensity;
        return point;
    }

    private void CreateMaterials()
    {
        floorMaterial = LoadMaterial("FloorPanels");

        wallMaterial = LoadMaterial("WallPanels");

        platformMaterial = LoadMaterial("WallPanels");

        accentMaterial = MakeMaterial(
            "CyanAccent",
            new Color(0.02f, 0.75f, 1f),
            3f
        );

        magentaMaterial = MakeMaterial(
            "MagentaAccent",
            new Color(1f, 0.08f, 0.55f),
            3f
        );

        enemyMaterial = MakeMaterial(
            "Enemy",
            new Color(1f, 0.06f, 0.22f),
            1.5f
        );

        playerMaterial = MakeMaterial(
            "Player",
            new Color(0.5f, 0.6f, 1f)
        );

        weaponMaterial = MakeMaterial(
            "Weapon",
            new Color(0.03f, 0.03f, 0.04f)
        );

        goalMaterial = MakeMaterial(
            "Goal",
            new Color(1f, 0.65f, 0.05f),
            2f
        );

        railMaterial = MakeMaterial(
            "Rail",
            new Color(0.03f, 0.035f, 0.05f)
        );

        // Soft magenta: the rail shows where the danger moves.
        railLightMaterial = MakeMaterial(
            "RailLight",
            new Color(1f, 0.08f, 0.55f),
            0.8f
        );
    }

    // Gets a material file from Assets/_Project/Resources/Materials.
    private Material LoadMaterial(string fileName)
    {
        return Resources.Load<Material>("Materials/" + fileName);
    }

    private Material MakeMaterial(
        string materialName,
        Color color,
        float emissionStrength = 0f)
    {
        Shader shader = null;

        if (GraphicsSettings.currentRenderPipeline != null)
            shader = Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
            shader = Shader.Find("Standard");

        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
            shader = Shader.Find("Sprites/Default");

        if (shader == null)
            shader = Shader.Find("Hidden/InternalErrorShader");

        Material material = new Material(shader);
        material.name = materialName;

        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);

        if (material.HasProperty("_Color"))
            material.SetColor("_Color", color);

        if (emissionStrength > 0f &&
            material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor(
                "_EmissionColor",
                color * emissionStrength
            );
        }

        return material;
    }

    private void BuildEnvironment()
    {
        CreatePanelBlock(
            "StartFloor",
            new Vector3(0f, -0.5f, -11f),
            new Vector3(18f, 1f, 18f),
            floorMaterial
        );

        CreatePanelBlock(
            "MovementCorridor",
            new Vector3(0f, -0.5f, 2f),
            new Vector3(18f, 1f, 8f),
            floorMaterial
        );

        CreatePanelBlock(
            "CombatArena",
            new Vector3(0f, -0.5f, 20f),
            new Vector3(30f, 1f, 24f),
            floorMaterial
        );

        CreatePanelBlock(
            "ExitPlatform",
            new Vector3(0f, 2.5f, 58.25f),
            new Vector3(20f, 1f, 14.5f),
            floorMaterial
        );

        CreatePanelBlock(
            "LeftBoundary",
            new Vector3(-16f, 3f, 4.5f),
            new Vector3(1f, 7f, 49f),
            wallMaterial
        );

        CreatePanelBlock(
            "RightBoundary",
            new Vector3(16f, 3f, 4.5f),
            new Vector3(1f, 7f, 49f),
            wallMaterial
        );

        CreatePanelBlock(
            "LowPlatform",
            new Vector3(-8f, 1.5f, 17f),
            new Vector3(6f, 3f, 6f),
            platformMaterial
        );

        CreatePanelBlock(
            "HighPlatform",
            new Vector3(8f, 3f, 24f),
            new Vector3(6f, 6f, 6f),
            platformMaterial
        );

        CreatePanelBlock(
            "RaisedPlatform",
            new Vector3(0f, 1.5f, 29.5f),
            new Vector3(30f, 3f, 5f),
            platformMaterial
        );

        // The way up to the raised platform.
        CreateRamp(
            "ArenaRamp",
            new Vector3(0f, 0f, 20f),
            5f,
            3f,
            7f,
            platformMaterial
        );

        GameObject takeoffEdge = CreateBlock(
            "BlastJumpStart",
            new Vector3(0f, 3f, 31.7f),
            new Vector3(8f, 0.1f, 0.6f),
            accentMaterial
        );

        GameObject landingEdge = CreateBlock(
            "BlastJumpLanding",
            new Vector3(0f, 3.12f, 51.8f),
            new Vector3(8f, 0.25f, 1.2f),
            accentMaterial
        );

        // The takeoff and landing edges pulse together with the gap light.
        AnimationFactory.Glow(takeoffEdge, 0.6f, 1.5f, 1.2f);
        AnimationFactory.Glow(landingEdge, 0.6f, 1.5f, 1.2f);

        CreatePanelBlock(
            "ExitTower",
            new Vector3(0f, 6f, 65f),
            new Vector3(8f, 6f, 1f),
            wallMaterial
        );

        CreatePillar(
            "CyanPillar",
            new Vector3(-11f, 0f, 24f),
            LoadMaterial("GlowCyan"),
            new Color(0.05f, 0.7f, 1f)
        );

        CreatePillar(
            "MagentaPillar",
            new Vector3(11f, 0f, 16f),
            LoadMaterial("GlowMagenta"),
            new Color(1f, 0.08f, 0.8f)
        );
    }

    // A gray post with a wider cap, and a glowing strip down the corner
    // that faces the player.
    private void CreatePillar(
        string objectName,
        Vector3 floorPosition,
        Material glow,
        Color lightColor)
    {
        Material gray = LoadMaterial("PillarGray");

        CreateBlock(
            objectName,
            floorPosition + new Vector3(0f, 2.5f, 0f),
            new Vector3(1.5f, 5f, 1.5f),
            gray
        );

        CreateBlock(
            objectName + "_Cap",
            floorPosition + new Vector3(0f, 5.5f, 0f),
            new Vector3(1.9f, 1f, 1.9f),
            gray
        );

        // -1 or 1: the side that faces the middle of the arena.
        float inward = floorPosition.x > 0f ? -1f : 1f;

        GameObject strip = CreateBlock(
            objectName + "_Glow",
            floorPosition + new Vector3(0.5f * inward, 2.6f, -0.5f),
            new Vector3(0.6f, 4.8f, 0.6f),
            glow
        );
        Destroy(strip.GetComponent<Collider>());

        // The strip and its light slowly breathe.
        AnimationFactory.Glow(strip, 0.6f, 1.4f, 2.6f);

        Light light = CreatePointLight(
            objectName + "_Light",
            floorPosition + new Vector3(1.4f * inward, 2f, -1.4f),
            lightColor,
            7f,
            2.5f
        );

        // Without this, Unity may skip this light when many are near.
        light.renderMode = LightRenderMode.ForcePixel;

        AnimationFactory.PlayLooping(light.gameObject, AnimationFactory.CreateLightPulseClip(objectName + "_Breathe", 1.5f, 3.5f, 2.6f));
    }

    // A block with a panel texture.
    private GameObject CreatePanelBlock(
        string objectName,
        Vector3 position,
        Vector3 scale,
        Material material)
    {
        GameObject block = CreateBlock(objectName, position, scale, material);
        PanelTexture.Fit(block);
        return block;
    }

    private GameObject CreateBlock(
        string objectName,
        Vector3 position,
        Vector3 scale,
        Material material)
    {
        GameObject block = GameObject.CreatePrimitive(
            PrimitiveType.Cube
        );

        block.name = objectName;
        block.transform.SetParent(world);
        block.transform.position = position;
        block.transform.localScale = scale;

        Renderer renderer = block.GetComponent<Renderer>();
        renderer.sharedMaterial = material;

        return block;
    }

    // A solid ramp: starts flat on the floor and rises toward +z.
    private GameObject CreateRamp(
        string objectName,
        Vector3 bottomCenter,
        float width,
        float height,
        float length,
        Material material)
    {
        float x = width / 2f;

        Vector3 frontLeft = new Vector3(-x, 0f, 0f);
        Vector3 frontRight = new Vector3(x, 0f, 0f);
        Vector3 backLeft = new Vector3(-x, 0f, length);
        Vector3 backRight = new Vector3(x, 0f, length);
        Vector3 topLeft = new Vector3(-x, height, length);
        Vector3 topRight = new Vector3(x, height, length);

        // Each side has its own corners, so the edges look sharp.
        Mesh mesh = new Mesh();
        mesh.name = objectName;
        mesh.vertices = new[]
        {
            frontLeft, topLeft, topRight, frontRight,   // slope
            backRight, topRight, topLeft, backLeft,     // back
            frontLeft, frontRight, backRight, backLeft, // bottom
            frontLeft, backLeft, topLeft,               // left side
            frontRight, topRight, backRight             // right side
        };
        mesh.triangles = new[]
        {
            0, 1, 2, 0, 2, 3,
            4, 5, 6, 4, 6, 7,
            8, 9, 10, 8, 10, 11,
            12, 13, 14,
            15, 16, 17
        };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        GameObject ramp = new GameObject(objectName);
        ramp.transform.SetParent(world);
        ramp.transform.position = bottomCenter;
        ramp.AddComponent<MeshFilter>().sharedMesh = mesh;
        ramp.AddComponent<MeshRenderer>().sharedMaterial = material;
        PanelTexture.Fit(ramp);

        MeshCollider collider = ramp.AddComponent<MeshCollider>();
        collider.convex = true;
        collider.sharedMesh = mesh;

        return ramp;
    }

    private void BuildPlayer()
    {
        GameObject player = new GameObject("Player");
        player.tag = "Player";
        player.transform.SetParent(world);
        player.transform.position = new Vector3(0f, 1.1f, -16f);

        CharacterController controller =
            player.AddComponent<CharacterController>();

        controller.height = 1.8f;
        controller.radius = 0.35f;
        controller.center = new Vector3(0f, 0.9f, 0f);
        controller.stepOffset = 0.35f;

        playerController = player.AddComponent<PrototypePlayer>();

        // One dash, then a 3 second cooldown.
        playerController.maxDashCharges = 1;
        playerController.dashRechargeTime = 3f;
        playerController.airDrag = 120f; // dash speed fades fast in the air too
        playerController.ResetMotion();  // start with 1 dash ready, not 2

        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.transform.SetParent(player.transform);
        cameraObject.transform.localPosition = new Vector3(
            0f,
            1.55f,
            0f
        );

        Camera playerCamera = cameraObject.AddComponent<Camera>();
        playerCamera.tag = "MainCamera";
        playerCamera.clearFlags = CameraClearFlags.SolidColor;
        playerCamera.fieldOfView = 90f;
        playerCamera.nearClipPlane = 0.05f;
        playerCamera.backgroundColor = new Color(
            0.01f,
            0.01f,
            0.03f
        );

        cameraObject.AddComponent<AudioListener>();
        playerController.playerCamera = playerCamera;

        playerHealth = player.AddComponent<PlayerHealth>();
        playerHealth.respawnPoint = player.transform.position;

        GameObject weapon = new GameObject("Impulse Shotgun");
        weapon.transform.SetParent(cameraObject.transform);
        weapon.transform.localPosition = new Vector3(
            0.35f,
            -0.28f,
            0.55f
        );

        ImpulseShotgun shotgun = weapon.AddComponent<ImpulseShotgun>();
        shotgun.playerCamera = playerCamera;
        shotgun.player = playerController;
        shotgun.recoil = weapon.AddComponent<WeaponRecoil>();
        weaponObject = weapon;

        BuildWeaponModel(weapon.transform);

        // Front of the barrel: where the muzzle flash comes out.
        GameObject muzzle = new GameObject("Muzzle");
        muzzle.transform.SetParent(weapon.transform, false);
        muzzle.transform.localPosition = FindMuzzlePosition(weapon.transform);
        muzzlePoint = muzzle.transform;
    }

    // Measures the gun model and returns the tip of the barrel (the front-most
    // point, centered), in the weapon's local space. Works for whatever model
    // BuildWeaponModel loaded, so swapping the gun keeps the flash in place.
    private static Vector3 FindMuzzlePosition(Transform weapon)
    {
        Renderer[] renderers = weapon.GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
            return new Vector3(0f, 0f, 0.36f);

        Vector3 min = Vector3.one * float.MaxValue;
        Vector3 max = Vector3.one * float.MinValue;

        foreach (Renderer r in renderers)
        {
            Bounds b = r.bounds;

            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = new Vector3(
                    (i & 1) == 0 ? b.min.x : b.max.x,
                    (i & 2) == 0 ? b.min.y : b.max.y,
                    (i & 4) == 0 ? b.min.z : b.max.z);

                Vector3 local = weapon.InverseTransformPoint(corner);
                min = Vector3.Min(min, local);
                max = Vector3.Max(max, local);
            }
        }

        return new Vector3((min.x + max.x) * 0.5f, (min.y + max.y) * 0.5f, max.z);
    }

    // The gun the player sees. To move or turn it, open the prefab in
    // Assets/_Project/Resources/Weapons.
    private void BuildWeaponModel(Transform weapon)
    {
        GameObject model = Resources.Load<GameObject>("Weapons/NeonShotgun");

        if (model != null)
        {
            Instantiate(model, weapon, false);
            return;
        }

        // Backup: a plain box, in case the gun files are missing.
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = "ShotgunBody";
        box.transform.SetParent(weapon, false);
        box.transform.localScale = new Vector3(0.18f, 0.18f, 0.65f);
        box.GetComponent<Renderer>().sharedMaterial = weaponMaterial;
        Destroy(box.GetComponent<Collider>());
    }

    private void BuildEnemies()
    {
        CreateTarget(
            "Target_Left",
            new Vector3(-7f, 4.2f, 17f),
            35f
        );

        CreateTarget(
            "Target_Right",
            new Vector3(7f, 1f, 18f),
            35f
        );

        CreateTarget(
            "Target_High",
            new Vector3(8f, 7.2f, 24f),
            50f
        );

        GameObject chaser = GameObject.CreatePrimitive(
            PrimitiveType.Capsule
        );

        chaser.name = "ChaserEnemy";
        chaser.transform.SetParent(world);
        chaser.transform.position = new Vector3(
            0f,
            1.1f,
            17f
        );
        chaser.GetComponent<Renderer>().sharedMaterial =
            enemyMaterial;

        // Replace the capsule collider with a CharacterController
        // so the chaser walks on floors and stops at walls.
        DestroyImmediate(chaser.GetComponent<Collider>());
        CharacterController chaserController =
            chaser.AddComponent<CharacterController>();
        chaserController.height = 2f;
        chaserController.radius = 0.5f;
        chaserController.center = Vector3.zero;

        TargetHealth chaserHealth =
            chaser.AddComponent<TargetHealth>();
        chaserHealth.maxHealth = 80f;

        ChaserEnemy chaserLogic =
            chaser.AddComponent<ChaserEnemy>();
        chaserLogic.target = playerController.transform;
        chaserLogic.playerHealth = playerHealth;

        // Magenta light = it can hurt you. It moves with the chaser.
        Light chaserLight = chaser.AddComponent<Light>();
        chaserLight.type = LightType.Point;
        chaserLight.color = new Color(1f, 0.08f, 0.55f);
        chaserLight.range = 8f;
        chaserLight.intensity = 4f;

        RobotChaser.Build(chaser, playerController.transform);
    }


    private void CreateTarget(
        string objectName,
        Vector3 position,
        float healthAmount)
    {
        GameObject target = GameObject.CreatePrimitive(
            PrimitiveType.Capsule
        );

        target.name = objectName;
        target.transform.SetParent(world);
        target.transform.position = position;
        target.transform.localScale = Vector3.one * 1.1f;
        target.GetComponent<Renderer>().sharedMaterial =
            enemyMaterial;

        Rigidbody body = target.AddComponent<Rigidbody>();
        body.mass = 2f;
        body.constraints = RigidbodyConstraints.FreezeRotation;

        TargetHealth health = target.AddComponent<TargetHealth>();
        health.maxHealth = healthAmount;
        health.body = body;

        RobotTarget.Build(target, playerController.transform, LoadMaterial("GlowCyan"));
    }

    private void BuildGoal()
    {
        GameObject goal = CreateBlock(
            "ExtractionZone",
            new Vector3(0f, 4.5f, 61.5f),
            new Vector3(10f, 3f, 1f),
            goalMaterial
        );

        BoxCollider collider = goal.GetComponent<BoxCollider>();
        collider.isTrigger = true;

        // Hide the solid block. LevelDecor draws a doorway here instead.
        goal.GetComponent<Renderer>().enabled = false;

        goal.AddComponent<GoalTrigger>();
    }

    private void BuildAudioAndEffects()
    {
        GameObject audioObject = new GameObject("GameAudio");
        audioObject.transform.SetParent(world);
        audioObject.AddComponent<GameAudio>();

        GameObject effectsObject = new GameObject("GameEffects");
        effectsObject.transform.SetParent(world);
        GameEffects effects = effectsObject.AddComponent<GameEffects>();
        effects.Setup(muzzlePoint);
    }

    private void BuildObstacles()
    {
        // Laser gate sweeping across the movement corridor.
        CreateLaserGate(
            "LaserGate_Corridor",
            new Vector3(-6.5f, 1.25f, 3f),
            new Vector3(6.5f, 1.25f, 3f),
            2.2f,
            0f
        );

        // Two out-of-sync gates guarding the extraction zone.
        CreateLaserGate(
            "LaserGate_ExitA",
            new Vector3(-7f, 4.25f, 55f),
            new Vector3(7f, 4.25f, 55f),
            1.8f,
            0f
        );

        CreateLaserGate(
            "LaserGate_ExitB",
            new Vector3(7f, 4.25f, 58.5f),
            new Vector3(-7f, 4.25f, 58.5f),
            1.5f,
            0.7f
        );

        // Floating beacon above the goal (animated bob + pulse).
        GameObject beacon = GameObject.CreatePrimitive(PrimitiveType.Cube);
        beacon.name = "ExtractionBeacon";
        beacon.transform.SetParent(world);
        beacon.transform.position = new Vector3(0f, 8f, 61.5f);
        beacon.transform.rotation = Quaternion.Euler(45f, 0f, 45f);
        beacon.transform.localScale = Vector3.one * 1.2f;
        beacon.GetComponent<Renderer>().sharedMaterial = goalMaterial;
        beacon.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        Destroy(beacon.GetComponent<Collider>());

        AnimationFactory.PlayLooping(
            beacon,
            AnimationFactory.CreateBobPulseClip(
                "BeaconBob",
                beacon.transform.localPosition,
                beacon.transform.localScale,
                0.6f,
                0.25f,
                1.2f
            )
        );
    }

    private void CreateLaserGate(
        string objectName,
        Vector3 from,
        Vector3 to,
        float secondsOneWay,
        float startOffset)
    {
        GameObject gate = CreateBlock(
            objectName,
            from,
            new Vector3(4f, 2.5f, 0.3f),
            magentaMaterial
        );

        gate.GetComponent<BoxCollider>().isTrigger = true;
        gate.AddComponent<Rigidbody>();
        gate.AddComponent<LaserGate>();

        // The box only does the hurting. What the player sees is built here:
        // two posts with glowing beams, on a rail in the floor.
        gate.GetComponent<Renderer>().enabled = false;
        LaserGateLook.BuildGate(gate.transform, LoadMaterial("PillarGray"), railMaterial, LoadMaterial("GlowMagenta"));
        LaserGateLook.BuildRail(world, objectName, from, to, gate.transform.localScale.y, railMaterial, railLightMaterial);

        // A little glow that travels with the gate.
        GameObject glow = new GameObject(objectName + "_Glow");
        glow.transform.SetParent(gate.transform, false);
        Light light = glow.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.08f, 0.55f);
        light.range = 5f;
        light.intensity = 3f;

        // The glow flickers together with the beams.
        AnimationFactory.PlayLooping(glow, AnimationFactory.CreateLightPulseClip(objectName + "_Flicker", 2f, 4f, 0.22f));

        // Each gate hums at a slightly different pitch so they're easy to tell apart.
        if (GameAudio.Instance != null)
            GameAudio.Instance.AttachLaserHum(gate, 0.92f + 0.08f * laserGateCount);

        laserGateCount++;

        AnimationFactory.PlayLooping(
            gate,
            AnimationFactory.CreateSlideClip(
                objectName + "_Slide",
                gate.transform.localPosition,
                gate.transform.localPosition + (to - from),
                secondsOneWay
            ),
            startOffset
        );
    }

    private void BuildMenus()
    {
        GameObject canvasObject = new GameObject("Menus");
        canvasObject.transform.SetParent(world);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10; // draw above the HUD

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);

        canvasObject.AddComponent<GraphicRaycaster>();
        canvasObject.AddComponent<GameMenu>();

        BuildPhotoMode(canvasObject.transform);
        BuildMenuBackdrop();
    }

    // Cinematic flythrough of the level behind the landing page.
    private void BuildMenuBackdrop()
    {
        GameObject rigObject = new GameObject("MenuCameraRig");
        rigObject.transform.SetParent(world);

        MenuCameraRig rig = rigObject.AddComponent<MenuCameraRig>();
        rig.playerCamera = playerController.playerCamera;
        rig.hudCanvas = hudCanvasObject;
    }

    private void BuildPhotoMode(Transform menuCanvas)
    {
        GameObject photoObject = new GameObject("PhotoMode");
        photoObject.transform.SetParent(world);

        PhotoMode photoMode = photoObject.AddComponent<PhotoMode>();
        photoMode.playerCamera = playerController.playerCamera;
        photoMode.weapon = weaponObject;
        photoMode.hudCanvas = hudCanvasObject;

        Text hint = CreateText(
            menuCanvas,
            "PhotoModeHint",
            "PHOTO MODE   WASD fly  |  Mouse look  |  Space up  |  Ctrl down  |  Shift fast  |  H hide  |  P exit",
            Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"),
            16,
            TextAnchor.UpperCenter,
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -16f),
            new Vector2(1200f, 30f),
            new Color(0.4f, 0.9f, 1f)
        );
        hint.raycastTarget = false;

        photoMode.SetHint(hint.gameObject);
    }

    private void BuildHud()
    {
        GameObject canvasObject = new GameObject("HUD");
        canvasObject.transform.SetParent(world);
        hudCanvasObject = canvasObject;

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);

        canvasObject.AddComponent<GraphicRaycaster>();

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        Text crosshair = CreateText(
            canvasObject.transform,
            "Crosshair",
            "+",
            font,
            28,
            TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(80f, 80f),
            Color.white
        );

        Text status = CreateText(
            canvasObject.transform,
            "Status",
            "VECTOR//RUN  |  HP 100",
            font,
            20,
            TextAnchor.UpperLeft,
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(24f, -22f),
            new Vector2(600f, 40f),
            Color.white
        );

        Text instructions = CreateText(
            canvasObject.transform,
            "Instructions",
            "WASD move  |  Shift sprint  |  Ctrl dash  |  Space jump  |  LMB impulse shot  |  Esc pause  |  P photo",
            font,
            16,
            TextAnchor.UpperLeft,
            new Vector2(0f, 0f),
            new Vector2(0f, 0f),
            new Vector2(0f, 0f),
            new Vector2(24f, 24f),
            new Vector2(900f, 40f),
            new Color(0.7f, 0.8f, 1f)
        );

        Text dash = CreateText(
            canvasObject.transform,
            "Dash",
            "DASH",
            font,
            22,
            TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(0f, 64f),
            new Vector2(400f, 36f),
            Color.white
        );

        Text message = CreateText(
            canvasObject.transform,
            "Message",
            "Reach the extraction zone.",
            font,
            24,
            TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.72f),
            new Vector2(0.5f, 0.72f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(800f, 60f),
            new Color(1f, 0.72f, 0.2f)
        );

        PrototypeHUD hud = canvasObject.AddComponent<PrototypeHUD>();
        hud.healthText = status;
        hud.messageText = message;
        hud.crosshair = crosshair;
        hud.dashText = dash;
        hud.SetPlayer(playerController);

        hud.SetPlayerHealth(playerHealth);
    }

    private Text CreateText(
        Transform parent,
        string objectName,
        string content,
        Font font,
        int fontSize,
        TextAnchor alignment,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPosition,
        Vector2 sizeDelta,
        Color color)
    {
        GameObject textObject = new GameObject(objectName);
        textObject.transform.SetParent(parent, false);

        Text text = textObject.AddComponent<Text>();
        text.text = content;
        text.font = font;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = color;

        RectTransform rect = text.rectTransform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;

        return text;
    }
}

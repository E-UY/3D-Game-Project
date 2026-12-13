using UnityEngine;

// Looks only: start pad, route arrows, ramp lines, exit frame, and floor edges.
// Nothing here has a collider, so it never changes how the game plays.
//
// Color rule: cyan = go here, yellow = finish, white = edge of a floor.
public static class LevelDecor
{
    private static Transform parent;

    public static void Build(
        Transform world,
        Material cyan,
        Material yellow,
        Material white)
    {
        parent = new GameObject("LevelDecor").transform;
        parent.SetParent(world);

        BuildStartPad(cyan);
        BuildRouteArrows(cyan);
        AddRampEdges(cyan);
        BuildExitFrame(yellow);
        BuildEdges(white);
    }

    // A cyan square on the floor where the run begins.
    private static void BuildStartPad(Material cyan)
    {
        AddBar("StartPad_Back", new Vector3(0f, 0.03f, -18.5f), new Vector3(5f, 0.06f, 0.2f), cyan);
        AddBar("StartPad_Front", new Vector3(0f, 0.03f, -13.5f), new Vector3(5f, 0.06f, 0.2f), cyan);
        AddBar("StartPad_Left", new Vector3(-2.5f, 0.03f, -16f), new Vector3(0.2f, 0.06f, 5.2f), cyan);
        AddBar("StartPad_Right", new Vector3(2.5f, 0.03f, -16f), new Vector3(0.2f, 0.06f, 5.2f), cyan);
    }

    // Arrows on the floor from the start to the finish.
    // The last number tips the arrow so it lies flat on the ramp.
    private static void BuildRouteArrows(Material cyan)
    {
        Transform[] arrows =
        {
            AddArrow(new Vector3(0f, 0.03f, -11f), 0f, cyan),
            AddArrow(new Vector3(0f, 0.03f, -5f), 0f, cyan),
            AddArrow(new Vector3(0f, 0.03f, 10f), 0f, cyan),
            AddArrow(new Vector3(0f, 0.03f, 16f), 0f, cyan),
            AddArrow(new Vector3(0f, RampHeight(22f) + 0.03f, 22f), RampAngle, cyan),
            AddArrow(new Vector3(0f, RampHeight(25f) + 0.03f, 25f), RampAngle, cyan),
            AddArrow(new Vector3(0f, 3.03f, 29f), 0f, cyan),
            AddArrow(new Vector3(0f, 3.03f, 53.4f), 0f, cyan),
            AddArrow(new Vector3(0f, 3.03f, 56.7f), 0f, cyan)
        };

        // The arrows light up one after another, from the start to the exit.
        for (int i = 0; i < arrows.Length; i++)
        {
            foreach (Transform bar in arrows[i])
                AnimationFactory.Glow(bar.gameObject, 0.25f, 2.2f, 2.4f, -i * 0.16f, true);
        }
    }

    // The ramp in PrototypeBootstrap starts at z 20 and rises 3 over a length of 7.
    private static readonly float RampAngle = -Mathf.Atan2(3f, 7f) * Mathf.Rad2Deg;

    private static float RampHeight(float z)
    {
        return (z - 20f) * 3f / 7f;
    }

    // A yellow doorway around the finish.
    private static void BuildExitFrame(Material yellow)
    {
        Transform[] frame =
        {
            AddBar("ExitFrame_Left", new Vector3(-5.2f, 4.8f, 61.5f), new Vector3(0.4f, 3.6f, 0.4f), yellow),
            AddBar("ExitFrame_Right", new Vector3(5.2f, 4.8f, 61.5f), new Vector3(0.4f, 3.6f, 0.4f), yellow),
            AddBar("ExitFrame_Top", new Vector3(0f, 6.4f, 61.5f), new Vector3(10f, 0.4f, 0.4f), yellow),
            AddBar("ExitFrame_Floor", new Vector3(0f, 3.03f, 61.5f), new Vector3(10f, 0.06f, 0.4f), yellow)
        };

        // The doorway slowly glows brighter and dimmer, calling the player.
        foreach (Transform bar in frame)
            AnimationFactory.Glow(bar.gameObject, 0.7f, 1.6f, 1.8f);
    }

    // Thin lines on the floor edges, so the player sees where they could fall.
    // Positions and sizes match the blocks in PrototypeBootstrap.
    private static void BuildEdges(Material white)
    {
        AddOutline("StartFloor", new Vector3(0f, -0.5f, -7f), new Vector3(18f, 1f, 26f), white);
        AddOutline("CombatArena", new Vector3(0f, -0.5f, 20f), new Vector3(30f, 1f, 24f), white);
        AddOutline("ExitPlatform", new Vector3(0f, 2.5f, 58.25f), new Vector3(20f, 1f, 14.5f), white);
    }

    // Four lines around the top of a block and one down each corner.
    private static void AddOutline(
        string blockName,
        Vector3 center,
        Vector3 size,
        Material material)
    {
        const float width = 0.08f;

        Transform outline = new GameObject(blockName + "_Edges").transform;
        outline.SetParent(parent);

        float x = size.x / 2f;
        float y = size.y / 2f;
        float z = size.z / 2f;

        foreach (float side in new[] { -1f, 1f })
        {
            AddBar("Top", new Vector3(0f, y, z * side), new Vector3(size.x + width, width, width), material, outline);
            AddBar("Top", new Vector3(x * side, y, 0f), new Vector3(width, width, size.z + width), material, outline);
            AddBar("Corner", new Vector3(x * side, 0f, z), new Vector3(width, size.y, width), material, outline);
            AddBar("Corner", new Vector3(x * side, 0f, -z), new Vector3(width, size.y, width), material, outline);
        }

        outline.position = center;
    }

    // A cyan line up each side of the ramp.
    private static void AddRampEdges(Material cyan)
    {
        float length = new Vector2(7f, 3f).magnitude;

        foreach (float x in new[] { -2.5f, 2.5f })
        {
            Transform line = AddBar("Ramp_Edge", new Vector3(x, 1.5f, 23.5f), new Vector3(0.15f, 0.08f, length), cyan);
            line.rotation = Quaternion.Euler(RampAngle, 0f, 0f);
        }
    }

    // Two bars that meet in a point, like this: ^
    private static Transform AddArrow(Vector3 position, float tilt, Material material)
    {
        Transform arrow = new GameObject("RouteArrow").transform;
        arrow.SetParent(parent);

        Vector3 size = new Vector3(0.25f, 0.06f, 1.6f);
        Transform left = AddBar("Left", new Vector3(-0.5f, 0f, 0f), size, material, arrow);
        Transform right = AddBar("Right", new Vector3(0.5f, 0f, 0f), size, material, arrow);
        left.localRotation = Quaternion.Euler(0f, 45f, 0f);
        right.localRotation = Quaternion.Euler(0f, -45f, 0f);

        arrow.position = position;
        arrow.rotation = Quaternion.Euler(tilt, 0f, 0f);
        return arrow;
    }

    private static Transform AddBar(
        string barName,
        Vector3 position,
        Vector3 size,
        Material material,
        Transform group = null)
    {
        GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bar.name = barName;
        bar.transform.SetParent(group != null ? group : parent);
        bar.transform.localPosition = position;
        bar.transform.localScale = size;

        Renderer renderer = bar.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // No collider: the player walks and shoots straight through it.
        Object.DestroyImmediate(bar.GetComponent<Collider>());

        return bar.transform;
    }
}

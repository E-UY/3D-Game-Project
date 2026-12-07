using UnityEngine;

// Looks only: start pad, route arrows, exit frame, and platform edges.
// Nothing here has a collider, so it never changes how the game plays.
//
// Color rule: cyan = go here, yellow = finish, white = edge of a block.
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
    // The last number turns the arrow: 0 = forward, minus = left, plus = right.
    private static void BuildRouteArrows(Material cyan)
    {
        AddArrow(new Vector3(0f, 0.03f, -11f), 0f, cyan);
        AddArrow(new Vector3(0f, 0.03f, -5f), 0f, cyan);
        AddArrow(new Vector3(3f, 0.03f, 9.5f), 0f, cyan);
        AddArrow(new Vector3(2.5f, 0.03f, 17f), -45f, cyan);
        AddArrow(new Vector3(-5f, 0.03f, 24f), 0f, cyan);
        AddArrow(new Vector3(-5f, 0.03f, 29f), 45f, cyan);
        AddArrow(new Vector3(0f, 0.03f, 53.4f), 0f, cyan);
        AddArrow(new Vector3(0f, 0.03f, 56.7f), 0f, cyan);
    }

    // A yellow doorway around the finish.
    private static void BuildExitFrame(Material yellow)
    {
        AddBar("ExitFrame_Left", new Vector3(-5.2f, 1.8f, 61.5f), new Vector3(0.4f, 3.6f, 0.4f), yellow);
        AddBar("ExitFrame_Right", new Vector3(5.2f, 1.8f, 61.5f), new Vector3(0.4f, 3.6f, 0.4f), yellow);
        AddBar("ExitFrame_Top", new Vector3(0f, 3.4f, 61.5f), new Vector3(10f, 0.4f, 0.4f), yellow);
        AddBar("ExitFrame_Floor", new Vector3(0f, 0.03f, 61.5f), new Vector3(10f, 0.06f, 0.4f), yellow);
    }

    // Thin lines on the blocks so their shape shows in the dark.
    // Positions and sizes match the blocks in PrototypeBootstrap.
    private static void BuildEdges(Material white)
    {
        AddOutline("LowPlatform", new Vector3(-8f, 1.5f, 17f), new Vector3(6f, 3f, 6f), 0f, white);
        AddOutline("HighPlatform", new Vector3(8f, 3f, 24f), new Vector3(6f, 6f, 6f), 0f, white);
        AddOutline("ArenaCenter", new Vector3(0f, 1.5f, 28f), new Vector3(7f, 3f, 5f), 0f, white);
        AddOutline("ArenaRamp", new Vector3(-3f, 0.4f, 13f), new Vector3(8f, 0.8f, 7f), -15f, white);
        AddOutline("StartFloor", new Vector3(0f, -0.5f, -7f), new Vector3(18f, 1f, 26f), 0f, white);
        AddOutline("CombatArena", new Vector3(0f, -0.5f, 20f), new Vector3(30f, 1f, 24f), 0f, white);
        AddOutline("ExitPlatform", new Vector3(0f, -0.5f, 58.25f), new Vector3(20f, 1f, 14.5f), 0f, white);
        AddOutline("LeftBoundary", new Vector3(-16f, 3f, 4.5f), new Vector3(1f, 7f, 49f), 0f, white);
        AddOutline("RightBoundary", new Vector3(16f, 3f, 4.5f), new Vector3(1f, 7f, 49f), 0f, white);
    }

    // Four lines around the top of a block and one down each corner.
    private static void AddOutline(
        string blockName,
        Vector3 center,
        Vector3 size,
        float tilt,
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
        outline.rotation = Quaternion.Euler(tilt, 0f, 0f);
    }

    // Two bars that meet in a point, like this: ^
    private static void AddArrow(Vector3 position, float turn, Material material)
    {
        Transform arrow = new GameObject("RouteArrow").transform;
        arrow.SetParent(parent);

        Vector3 size = new Vector3(0.25f, 0.06f, 1.6f);
        Transform left = AddBar("Left", new Vector3(-0.5f, 0f, 0f), size, material, arrow);
        Transform right = AddBar("Right", new Vector3(0.5f, 0f, 0f), size, material, arrow);
        left.localRotation = Quaternion.Euler(0f, 45f, 0f);
        right.localRotation = Quaternion.Euler(0f, -45f, 0f);

        arrow.position = position;
        arrow.rotation = Quaternion.Euler(0f, turn, 0f);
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

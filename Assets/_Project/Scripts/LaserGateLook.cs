using UnityEngine;

// Looks only: the laser gate the player sees, and the rail it slides on.
// The gate's invisible box still does the hurting (LaserGate.cs).
public static class LaserGateLook
{
    private const float BeamWidth = 0.055f;
    private static readonly float[] BeamHeights = { 0.45f, 1.0f, 1.55f, 2.1f };

    // The moving part: a sliding base, two posts and four beams.
    public static void BuildGate(Transform gate, Material post, Material dark, Material beam)
    {
        // The gate box is stretched, so undo that and build in meters.
        // y = 0 is the floor under the gate.
        Transform look = new GameObject("Look").transform;
        look.SetParent(gate, false);
        Vector3 size = gate.localScale;
        look.localScale = new Vector3(1f / size.x, 1f / size.y, 1f / size.z);
        look.localPosition = new Vector3(0f, -0.5f, 0f);

        AddBox("SlidingBase", look, new Vector3(0f, 0.08f, 0f), new Vector3(4.6f, 0.16f, 0.8f), dark);

        foreach (float side in new[] { -1f, 1f })
        {
            AddBox("Post", look, new Vector3(2.05f * side, 1.3f, 0f), new Vector3(0.4f, 2.6f, 0.55f), post);
            AddBox("PostCap", look, new Vector3(2.05f * side, 2.65f, 0f), new Vector3(0.55f, 0.15f, 0.7f), post);
            AddBox("PostLight", look, new Vector3(2.05f * side, 1.3f, -0.29f), new Vector3(0.1f, 1.9f, 0.04f), beam);
            AddBox("PostLight", look, new Vector3(2.05f * side, 1.3f, 0.29f), new Vector3(0.1f, 1.9f, 0.04f), beam);

            foreach (float height in BeamHeights)
                AddBox("Emitter", look, new Vector3(1.82f * side, height, 0f), new Vector3(0.08f, 0.16f, 0.16f), beam);
        }

        foreach (float height in BeamHeights)
            AddBox("Beam", look, new Vector3(0f, height, 0f), new Vector3(3.6f, BeamWidth, BeamWidth), beam);
    }

    // The rail in the floor that the gate slides along.
    public static void BuildRail(Transform world, string name, Vector3 from, Vector3 to, float gateHeight, Material dark, Material guide)
    {
        Transform rail = new GameObject(name + "_Rail").transform;
        rail.SetParent(world);

        Vector3 floor = new Vector3((from.x + to.x) / 2f, from.y - gateHeight / 2f, from.z);
        float length = Mathf.Abs(to.x - from.x) + 5f;
        rail.position = floor;

        AddBox("Groove", rail, new Vector3(0f, 0.005f, 0f), new Vector3(length, 0.01f, 0.9f), dark);
        AddBox("EdgeFront", rail, new Vector3(0f, 0.012f, -0.47f), new Vector3(length, 0.02f, 0.04f), guide);
        AddBox("EdgeBack", rail, new Vector3(0f, 0.012f, 0.47f), new Vector3(length, 0.02f, 0.04f), guide);

        // Small guide lights along the rail.
        for (float x = -length / 2f + 0.75f; x < length / 2f; x += 1.5f)
            AddBox("GuideLight", rail, new Vector3(x, 0.015f, 0f), new Vector3(0.25f, 0.02f, 0.12f), guide);
    }

    private static void AddBox(string name, Transform parent, Vector3 position, Vector3 size, Material material)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = position;
        box.transform.localScale = size;
        box.GetComponent<Renderer>().sharedMaterial = material;
        box.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // Looks only: no collider, so it never blocks or hurts anything.
        Object.DestroyImmediate(box.GetComponent<Collider>());
    }
}

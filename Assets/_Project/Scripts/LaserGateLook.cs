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
            foreach (float face in new[] { -0.29f, 0.29f })
            {
                GameObject strip = AddBox("PostLight", look, new Vector3(2.05f * side, 1.3f, face), new Vector3(0.1f, 1.9f, 0.04f), beam);
                AnimationFactory.Glow(strip, 0.5f, 1.3f, 0.9f);
            }

            foreach (float height in BeamHeights)
                AddBox("Emitter", look, new Vector3(1.82f * side, height, 0f), new Vector3(0.08f, 0.16f, 0.16f), beam);
        }

        // The beams flicker fast, each a little out of step, like live energy.
        for (int i = 0; i < BeamHeights.Length; i++)
        {
            GameObject line = AddBox("Beam", look, new Vector3(0f, BeamHeights[i], 0f), new Vector3(3.6f, BeamWidth, BeamWidth), beam);
            AnimationFactory.Glow(line, 0.65f, 1.35f, 0.22f, i * 0.06f);
        }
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

        // Small guide lights along the rail. They flash one after another,
        // so a light runs along the rail all the time.
        int count = 0;
        for (float x = -length / 2f + 0.75f; x < length / 2f; x += 1.5f)
        {
            GameObject light = AddBox("GuideLight", rail, new Vector3(x, 0.015f, 0f), new Vector3(0.25f, 0.02f, 0.12f), guide);
            AnimationFactory.Glow(light, 0.3f, 3f, 1.6f, -count * 0.12f, true);
            count++;
        }
    }

    private static GameObject AddBox(string name, Transform parent, Vector3 position, Vector3 size, Material material)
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
        return box;
    }
}

using System.Collections.Generic;
using UnityEngine;

// Glowing circuit-board traces on the exit door, like the buses on a
// computer's motherboard: our logo "V//R" (VECTOR//RUN) in the middle of the door, thin traces running out from them that bend at
// 45 degrees and end in little ring pads, and bright "data pulses" running
// along some of them (Unity animation clips).
//
// The traces sit on the two sliding halves, so when the door opens they
// split apart with the logo and slide away.
// Positions are in the door's own space: x 0 = middle, y 0 = floor,
// z = how far in front of the door's center line.
public static class DoorCircuit
{
    private const float HalfZ = -0.28f;    // just in front of the sliding halves
    private const float FrameZ = -0.88f;   // just in front of the top beam
    private const float LogoY = 1.4f;      // height of the letters' middle
    private const float LogoWide = 1.1f;   // side traces start this far from the middle
    private const float LogoTall = 0.55f;  // top/bottom traces start this far above/below
    private const float Line = 0.022f;     // trace thickness

    public static void Build(Transform root, Transform leftHalf, Transform rightHalf, Material yellow, Material cyan)
    {
        Material bright = Dim(cyan, 1.1f);
        Material dim = Dim(cyan, 0.12f);

        Half(Holder(root, "Circuit_Left", leftHalf), -1f, bright, dim, cyan);
        Half(Holder(root, "Circuit_Right", rightHalf), 1f, bright, dim, cyan);
        TopBeam(Holder(root, "Circuit_TopBeam", null), Dim(yellow, 0.4f));

        // Our logo "V//R" in the middle, in the title screen's style (see DoorLogo.cs).
        DoorLogo.Build(root, leftHalf, rightHalf, P(0f, LogoY, HalfZ - 0.01f), 0.85f);
    }

    // One half of the circuit. side = -1 for the left half, +1 for the right.
    private static void Half(Transform h, float side, Material bright, Material dim, Material pulse)
    {
        // Seven traces out to the side, fanning up and down.
        for (int k = -3; k <= 3; k++)
        {
            float y = LogoY + k * 0.11f;
            float straight = LogoWide + 0.12f + Mathf.Abs(k) * 0.06f;
            float rise = k == 0 ? 0f : Mathf.Sign(k) * (0.12f + Mathf.Abs(k) * 0.13f);
            float end = 2.1f + Mathf.Abs((k * 37 + 11) % 7) * 0.14f;   // different lengths

            var path = new List<Vector3> { P(side * LogoWide, y), P(side * straight, y) };
            if (rise != 0f)
                path.Add(P(side * (straight + Mathf.Abs(rise)), y + rise));   // 45 degree bend
            path.Add(P(side * end, y + rise));

            bool lit = k == -2 || k == 1 || k == 3;
            Trace(h, path.ToArray(), lit ? bright : dim, lit ? Line * 1.25f : Line * 0.8f);
            Ring(h, path[0], lit ? bright : dim);
            Ring(h, path[path.Count - 1], lit ? bright : dim);
            if (lit)
                Pulse(h, path, pulse, (k + 3) * 0.37f + (side > 0 ? 0.5f : 0f));
        }

        // Three traces up from above the logo and three down from below, turning outward.
        for (int j = 0; j < 3; j++)
        {
            for (int up = -1; up <= 1; up += 2)
            {
                float x = side * (0.25f + j * 0.25f);
                float y0 = LogoY + up * LogoTall;
                float y1 = y0 + up * (0.1f + j * 0.07f);
                float d = 0.18f + j * 0.1f;
                Vector3[] path =
                {
                    P(x, y0),
                    P(x, y1),
                    P(x + side * d, y1 + up * d),            // 45 degree bend
                    P(side * (1.35f + j * 0.45f), y1 + up * d)
                };

                bool lit = j == 1;
                Trace(h, path, lit ? bright : dim, lit ? Line * 1.25f : Line * 0.8f);
                Ring(h, path[0], lit ? bright : dim);
                Ring(h, path[path.Length - 1], lit ? bright : dim);
                if (lit)
                    Pulse(h, new List<Vector3>(path), pulse, up > 0 ? 0.2f : 1.1f);
            }
        }
    }

    // On the top beam: two small buses running out to the corners.
    private static void TopBeam(Transform h, Material glow)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 3; i++)
            {
                float y = 2.72f + i * 0.07f;
                Vector3[] path =
                {
                    P(side * (0.3f + i * 0.07f), y, FrameZ),
                    P(side * (2.7f - i * 0.07f), y, FrameZ),
                    P(side * (2.88f - i * 0.07f + 0.18f), y + 0.18f, FrameZ),
                    P(side * (4.7f - i * 0.25f), y + 0.18f, FrameZ)
                };
                Trace(h, path, glow, Line);
                Ring(h, path[path.Length - 1], glow);
            }
        }
    }

    private static Vector3 P(float x, float y, float z = HalfZ)
    {
        return new Vector3(x, y, z);
    }

    // A group that follows one moving part of the door (or stays still).
    // It keeps its place and size in the world, so positions can be given
    // in the door's own space.
    private static Transform Holder(Transform root, string name, Transform follow)
    {
        Transform holder = new GameObject(name).transform;
        holder.SetParent(root, false);
        if (follow != null)
            holder.SetParent(follow, true);
        return holder;
    }

    // A thin glowing line through the points.
    private static void Trace(Transform parent, Vector3[] points, Material material, float width, bool loop = false)
    {
        LineRenderer line = new GameObject("Trace").AddComponent<LineRenderer>();
        line.transform.SetParent(parent, false);
        line.useWorldSpace = false;
        line.loop = loop;
        line.alignment = LineAlignment.TransformZ;   // flat on the door
        line.positionCount = points.Length;
        line.SetPositions(points);
        line.widthMultiplier = width;
        line.sharedMaterial = material;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
    }

    // A small ring pad at the end of a trace.
    private static void Ring(Transform parent, Vector3 center, Material material)
    {
        Vector3[] points = new Vector3[12];
        for (int i = 0; i < points.Length; i++)
        {
            float a = i * Mathf.PI * 2f / points.Length;
            points[i] = center + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.045f;
        }
        Trace(parent, points, material, Line * 0.8f, true);
    }

    // A bright dot that runs along a trace, out of the chip, again and again.
    private static void Pulse(Transform parent, List<Vector3> path, Material material, float startOffset)
    {
        GameObject dot = GameObject.CreatePrimitive(PrimitiveType.Cube);
        dot.name = "DataPulse";
        Object.Destroy(dot.GetComponent<Collider>());
        dot.transform.SetParent(parent, false);
        dot.transform.localPosition = path[0];
        dot.GetComponent<Renderer>().sharedMaterial = material;
        dot.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        const float speed = 1.8f;    // meters per second
        const float pause = 0.9f;    // dark time before the next pulse
        const float size = 0.075f;

        // Key times along the path, from each point's distance.
        float[] times = new float[path.Count + 1];
        for (int i = 1; i < path.Count; i++)
            times[i] = times[i - 1] + Vector3.Distance(path[i - 1], path[i]) / speed;
        float travel = times[path.Count - 1];
        float loop = travel + pause;
        times[path.Count] = loop;   // back to the start while hidden

        float[] xs = new float[times.Length], ys = new float[times.Length], zs = new float[times.Length];
        for (int i = 0; i < times.Length; i++)
        {
            Vector3 p = i < path.Count ? path[i] : path[0];
            xs[i] = p.x; ys[i] = p.y; zs[i] = p.z;
        }

        AnimationClip clip = new AnimationClip { name = "DataPulse", legacy = true, wrapMode = WrapMode.Loop };
        clip.SetCurve("", typeof(Transform), "localPosition.x", Straight(times, xs));
        clip.SetCurve("", typeof(Transform), "localPosition.y", Straight(times, ys));
        clip.SetCurve("", typeof(Transform), "localPosition.z", Straight(times, zs));

        // Visible while it runs, hidden during the pause.
        AnimationCurve show = Straight(
            new[] { 0f, travel, travel + 0.02f, loop - 0.02f, loop },
            new[] { size, size, 0f, 0f, size });
        clip.SetCurve("", typeof(Transform), "localScale.x", show);
        clip.SetCurve("", typeof(Transform), "localScale.y", show);
        clip.SetCurve("", typeof(Transform), "localScale.z", show);

        AnimationFactory.PlayLooping(dot, clip, startOffset % loop);
    }

    // A curve that moves in straight lines between its keys (no easing).
    private static AnimationCurve Straight(float[] times, float[] values)
    {
        Keyframe[] keys = new Keyframe[times.Length];
        for (int i = 0; i < times.Length; i++)
        {
            float slopeIn = i > 0 ? (values[i] - values[i - 1]) / Mathf.Max(times[i] - times[i - 1], 0.0001f) : 0f;
            float slopeOut = i < times.Length - 1 ? (values[i + 1] - values[i]) / Mathf.Max(times[i + 1] - times[i], 0.0001f) : 0f;
            keys[i] = new Keyframe(times[i], values[i], slopeIn, slopeOut);
        }
        return new AnimationCurve(keys);
    }

    // A copy of a glow material, brighter or dimmer.
    private static Material Dim(Material glow, float amount)
    {
        Material copy = new Material(glow);
        copy.SetColor("_EmissionColor", glow.GetColor("_EmissionColor") * amount);
        copy.color = glow.color * Mathf.Min(1f, amount);   // dim lines are dark too, not just less glowing
        return copy;
    }
}

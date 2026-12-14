using UnityEngine;

// Our logo on the exit door: "V//R", the initials of VECTOR//RUN, in the
// same style as the title screen (LandingPage.cs): the same bold font, white
// letters, magenta slashes, and a magenta and a cyan "ghost" copy that sit
// a little apart and glitch every few seconds.
//
// "V/" rides on the left door half and "/R" on the right one, so when the
// door opens the logo splits between the two slashes.
public class DoorLogo : MonoBehaviour
{
    // The same colors as the title screen.
    private static readonly Color Cyan = new Color(0.05f, 0.8f, 1f);
    private static readonly Color Magenta = new Color(1f, 0.18f, 0.6f);
    private const string Slash = "<color=#FF2E99>/</color>";

    private const float Glow = 1.5f;        // brighter than white, so it glows softly
    private const float GhostGap = 0.03f;   // how far the ghost copies sit apart (meters)

    private Font font;
    private Material[] materials;

    // center: the middle of the logo, in the door's space. height: letter height in meters.
    public static void Build(Transform root, Transform leftHalf, Transform rightHalf, Vector3 center, float height)
    {
        Material neon = Resources.Load<Material>("Materials/NeonText");
        if (neon == null)
            return;   // no logo if the material is missing

        DoorLogo logo = root.gameObject.AddComponent<DoorLogo>();
        logo.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");   // the title screen's font
        logo.materials = new[]
        {
            Tinted(neon, Color.white * Glow, false),   // main text covers its ghosts, like on the title screen
            Tinted(neon, new Color(Magenta.r, Magenta.g, Magenta.b, 0.75f) * Glow, true),
            Tinted(neon, new Color(Cyan.r, Cyan.g, Cyan.b, 0.75f) * Glow, true)
        };

        // Make sure the font has our letters ready, and use its letter picture.
        logo.font.RequestCharactersInTexture("V/R", 120, FontStyle.Bold);
        logo.LateUpdate();

        logo.Side(root, leftHalf, "Logo_Left", "V" + Slash, TextAnchor.MiddleRight, center + new Vector3(-0.02f, 0f, 0f), height);
        logo.Side(root, rightHalf, "Logo_Right", Slash + "R", TextAnchor.MiddleLeft, center + new Vector3(0.02f, 0f, 0f), height);
    }

    // One half of the logo: the white text plus its magenta and cyan ghosts.
    private void Side(Transform root, Transform half, string name, string text, TextAnchor anchor, Vector3 position, float height)
    {
        Transform group = new GameObject(name).transform;
        group.SetParent(root, false);
        group.localPosition = position;

        // Ghosts first (a bit behind), then the main white text.
        string plain = text.Replace(Slash, "/");   // the ghosts are one color, like the title screen
        Transform magenta = Text(group, "GhostMagenta", plain, anchor, materials[1], height, new Vector3(-GhostGap, 0f, 0.004f));
        Transform cyan = Text(group, "GhostCyan", plain, anchor, materials[2], height, new Vector3(GhostGap, 0f, 0.004f));
        Transform main = Text(group, "Main", text, anchor, materials[0], height, Vector3.zero);

        // The ghosts drift apart and back, and every few seconds jump in a
        // short glitch, like the title screen (Unity animation clips).
        AnimationFactory.PlayLooping(magenta.gameObject, GlitchClip(name + "_GhostMagenta", magenta.localPosition, -1f), 0f);
        AnimationFactory.PlayLooping(cyan.gameObject, GlitchClip(name + "_GhostCyan", cyan.localPosition, 1f), 0f);
        AnimationFactory.PlayLooping(main.gameObject, JitterClip(name + "_Main"), 0f);

        // Ride along with this door half.
        if (half != null)
            group.SetParent(half, true);
    }

    private Transform Text(Transform parent, string name, string content, TextAnchor anchor, Material material, float height, Vector3 offset)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = offset;

        TextMesh text = go.AddComponent<TextMesh>();
        text.font = font;
        text.fontSize = 120;
        text.fontStyle = FontStyle.Bold;
        text.richText = true;
        text.anchor = anchor;
        text.alignment = anchor == TextAnchor.MiddleRight ? TextAlignment.Right : TextAlignment.Left;
        text.characterSize = 0.01f;
        text.text = content;

        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // Scale so the letters are 'height' meters tall.
        float tall = renderer.bounds.size.y;
        if (tall > 0.0001f)
            go.transform.localScale = Vector3.one * (height / tall);

        return go.transform;
    }

    // Ghost moves: a slow drift apart and back, then a quick glitch at the end.
    private static AnimationClip GlitchClip(string name, Vector3 home, float direction)
    {
        float g = GhostGap * direction;
        AnimationClip clip = new AnimationClip { name = name, legacy = true, wrapMode = WrapMode.Loop };
        clip.SetCurve("", typeof(Transform), "localPosition.x", new AnimationCurve(
            new Keyframe(0f, home.x), new Keyframe(1.2f, home.x + g * 0.6f), new Keyframe(2.4f, home.x),
            new Keyframe(3.6f, home.x + g * 0.6f), new Keyframe(3.9f, home.x),
            new Keyframe(3.93f, home.x + g * 4f), new Keyframe(3.99f, home.x - g * 1.5f),
            new Keyframe(4.05f, home.x + g * 3f), new Keyframe(4.12f, home.x)));
        clip.SetCurve("", typeof(Transform), "localPosition.y", new AnimationCurve(
            new Keyframe(0f, home.y), new Keyframe(3.9f, home.y),
            new Keyframe(3.95f, home.y + g * 0.8f), new Keyframe(4.02f, home.y - g * 0.8f), new Keyframe(4.12f, home.y)));
        clip.SetCurve("", typeof(Transform), "localPosition.z", AnimationCurve.Constant(0f, 4.12f, home.z));
        return clip;
    }

    // The white text twitches sideways during the glitch.
    private static AnimationClip JitterClip(string name)
    {
        AnimationClip clip = new AnimationClip { name = name, legacy = true, wrapMode = WrapMode.Loop };
        clip.SetCurve("", typeof(Transform), "localPosition.x", new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(3.9f, 0f), new Keyframe(3.95f, 0.02f),
            new Keyframe(4.0f, -0.015f), new Keyframe(4.06f, 0.01f), new Keyframe(4.12f, 0f)));
        clip.SetCurve("", typeof(Transform), "localPosition.y", AnimationCurve.Constant(0f, 4.12f, 0f));
        clip.SetCurve("", typeof(Transform), "localPosition.z", AnimationCurve.Constant(0f, 4.12f, 0f));
        return clip;
    }

    private static Material Tinted(Material neon, Color color, bool addLight)
    {
        Material copy = new Material(neon);
        copy.SetColor("_Color", new Color(color.r, color.g, color.b, Mathf.Min(color.a, 1f)));
        // Ghosts add light (glow). The main text covers what is behind it and is drawn last.
        copy.SetFloat("_DstBlend", addLight ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        copy.renderQueue = addLight ? 3000 : 3001;
        return copy;
    }

    // The font's letter picture can be rebuilt when other text (like the
    // menus) needs new letters. Keep our materials pointing at the current one.
    private void LateUpdate()
    {
        Texture letters = font.material.mainTexture;
        foreach (Material material in materials)
        {
            if (material.mainTexture != letters)
                material.mainTexture = letters;
        }
    }
}

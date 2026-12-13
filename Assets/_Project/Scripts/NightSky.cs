using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Looks only: a dark sky, stars and a moon, all far behind the level.
// The moon sits where the moonlight comes from, so turning the
// light in PrototypeBootstrap also moves the moon.
//
// The pictures are in Assets/_Project/Resources/Sky.
public static class NightSky
{
    private const float SkyDistance = 800f;
    private const float StarDistance = 700f;
    private const float MoonDistance = 600f;

    private const float MoonSize = 190f;   // moon and glow together
    private const int StarCount = 4500;
    private const int TwinkleGroups = 3;

    // The Milky Way in SkyColor.png is a band around this direction.
    private static readonly Vector3 MilkyWayAxis = new Vector3(-0.5788f, 0.3786f, -0.7223f);

    private static readonly Vector3 LevelCenter = new Vector3(0f, 0f, 20f);

    private static readonly List<Vector3> points = new List<Vector3>();
    private static readonly List<Color> colors = new List<Color>();
    private static readonly List<Vector2> uvs = new List<Vector2>();
    private static readonly List<int> triangles = new List<int>();

    public static void Build(Transform world, Light moonlight)
    {
        Transform sky = new GameObject("NightSky").transform;
        sky.SetParent(world);
        sky.position = LevelCenter;

        // The light shines forward, so the moon is straight behind it.
        Vector3 moonDirection = -moonlight.transform.forward;

        BuildSky(sky);
        BuildStars(sky, moonDirection);
        BuildMoon(sky, moonDirection);
    }

    // A huge ball around the level with the sky picture on the inside.
    private static void BuildSky(Transform sky)
    {
        const int around = 64;
        const int rows = 32;

        for (int row = 0; row <= rows; row++)
        {
            float up = Mathf.Lerp(-90f, 90f, row / (float)rows);

            for (int i = 0; i <= around; i++)
            {
                points.Add(Direction(up, 360f * i / around) * SkyDistance);
                colors.Add(Color.white);
                uvs.Add(new Vector2(i / (float)around, row / (float)rows));

                if (row == rows || i == around)
                    continue;

                int a = row * (around + 1) + i;
                int b = a + around + 1;
                triangles.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
            }
        }

        AddMesh("Sky", sky, Resources.Load<Texture2D>("Sky/SkyColor"), 2901);
    }

    private static void BuildStars(Transform sky, Vector3 moonDirection)
    {
        // The same number every time gives the same stars every run.
        System.Random random = new System.Random(7);
        Texture2D dot = MakeStarTexture();

        // Each group twinkles at its own speed.
        for (int group = 0; group < TwinkleGroups; group++)
        {
            for (int i = 0; i < StarCount / TwinkleGroups; i++)
                AddStar(random, moonDirection);

            GameObject stars = AddMesh("Stars", sky, dot, 2902);
            stars.AddComponent<StarTwinkle>().speed = 0.9f + group * 0.6f;
        }
    }

    private static void AddStar(System.Random random, Vector3 moonDirection)
    {
        float up = Mathf.Asin((float)random.NextDouble()) * Mathf.Rad2Deg;
        Vector3 direction = Direction(up, 360f * (float)random.NextDouble());

        // Put more stars in the Milky Way than in the rest of the sky.
        float fromMilkyWay = Mathf.Abs(Vector3.Dot(direction, MilkyWayAxis));
        float chance = Mathf.Lerp(1f, 0.35f, fromMilkyWay / 0.3f);

        // Keep the space around the moon clear.
        if (random.NextDouble() > chance || Vector3.Angle(direction, moonDirection) < 9f)
            return;

        // Many faint stars, a few bright ones.
        float bright = Mathf.Pow((float)random.NextDouble(), 7f);

        // Real stars are a little blue, white or orange.
        float tint = (float)random.NextDouble();
        Color color = tint < 0.5f
            ? Color.Lerp(new Color(0.62f, 0.75f, 1f), Color.white, tint * 2f)
            : Color.Lerp(Color.white, new Color(1f, 0.8f, 0.6f), (tint - 0.5f) * 1.4f);
        color.a = Mathf.Lerp(0.35f, 1f, Mathf.Sqrt(bright));

        AddSquare(direction * StarDistance, Mathf.Lerp(3f, 11f, bright), color);
    }

    private static void BuildMoon(Transform sky, Vector3 moonDirection)
    {
        AddSquare(moonDirection * MoonDistance, MoonSize, Color.white);
        AddMesh("Moon", sky, Resources.Load<Texture2D>("Sky/Moon"), 2903);
    }

    // ---------- Star picture made in code ----------

    // A small bright dot with a soft glow.
    private static Texture2D MakeStarTexture()
    {
        return MakeTexture(32, (x, y) =>
        {
            float distance = new Vector2(x, y).magnitude;
            float center = Mathf.Clamp01((0.4f - distance) / 0.2f);
            float glow = Mathf.Clamp01(1f - distance);
            return new Color(1f, 1f, 1f, Mathf.Max(center, glow * glow * 0.6f));
        });
    }

    // Asks for the color of each dot. x and y go from -1 to 1.
    private static Texture2D MakeTexture(int size, System.Func<float, float, Color> colorAt)
    {
        Texture2D texture = new Texture2D(size, size);
        texture.wrapMode = TextureWrapMode.Clamp;

        Color[] dots = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                dots[y * size + x] = colorAt(
                    (x + 0.5f) / size * 2f - 1f,
                    (y + 0.5f) / size * 2f - 1f);
            }
        }

        texture.SetPixels(dots);
        texture.Apply();
        return texture;
    }

    // ---------- Shapes made in code ----------

    private static Vector3 Direction(float up, float around)
    {
        return Quaternion.Euler(-up, around, 0f) * Vector3.forward;
    }

    // A flat square that faces the level.
    private static void AddSquare(Vector3 center, float size, Color color)
    {
        Quaternion facing = Quaternion.LookRotation(center);
        Vector3 right = facing * Vector3.right * size / 2f;
        Vector3 up = facing * Vector3.up * size / 2f;
        int first = points.Count;

        points.Add(center - right - up);
        points.Add(center - right + up);
        points.Add(center + right + up);
        points.Add(center + right - up);

        uvs.Add(new Vector2(0f, 0f));
        uvs.Add(new Vector2(0f, 1f));
        uvs.Add(new Vector2(1f, 1f));
        uvs.Add(new Vector2(1f, 0f));

        for (int i = 0; i < 4; i++)
            colors.Add(color);

        triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
    }

    // Turns the collected points into an object. A higher order is drawn later (on top).
    private static GameObject AddMesh(string name, Transform sky, Texture2D texture, int order)
    {
        Mesh mesh = new Mesh();
        mesh.name = name;
        mesh.SetVertices(points);
        mesh.SetColors(colors);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);

        points.Clear();
        colors.Clear();
        uvs.Clear();
        triangles.Clear();

        // This shader ignores fog and lights, so the sky always shows.
        Material material = new Material(Shader.Find("Sprites/Default"));
        material.mainTexture = texture;
        material.renderQueue = order;

        GameObject part = new GameObject(name);
        part.transform.SetParent(sky, false);
        part.AddComponent<MeshFilter>().sharedMesh = mesh;

        MeshRenderer renderer = part.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        return part;
    }
}

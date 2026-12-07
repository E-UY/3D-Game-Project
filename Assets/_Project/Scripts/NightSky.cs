using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Looks only: a dark sky, stars and a moon, all far behind the level.
// The moon sits where the moonlight comes from, so turning the
// light in PrototypeBootstrap also moves the moon.
public static class NightSky
{
    private const float SkyDistance = 800f;
    private const float StarDistance = 700f;
    private const float MoonDistance = 600f;

    private const float MoonSize = 190f;   // moon and glow together
    private const int StarCount = 700;

    private static readonly Color SkyTop = new Color(0.01f, 0.015f, 0.05f);
    private static readonly Color SkyHorizon = new Color(0.09f, 0.08f, 0.22f);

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

    // A huge ball around the level: purple at the horizon, almost black on top.
    private static void BuildSky(Transform sky)
    {
        const int around = 32;
        const int rows = 16;

        for (int row = 0; row <= rows; row++)
        {
            float up = Mathf.Lerp(-90f, 90f, row / (float)rows);
            Color color = Color.Lerp(SkyHorizon, SkyTop, Mathf.Abs(up) / 50f);

            for (int i = 0; i <= around; i++)
            {
                points.Add(Direction(up, 360f * i / around) * SkyDistance);
                colors.Add(color);
                uvs.Add(Vector2.zero);

                if (row == rows || i == around)
                    continue;

                int a = row * (around + 1) + i;
                int b = a + around + 1;
                triangles.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
            }
        }

        AddMesh("Sky", sky, Texture2D.whiteTexture, 2901);
    }

    private static void BuildStars(Transform sky, Vector3 moonDirection)
    {
        // The same number every time gives the same stars every run.
        System.Random random = new System.Random(7);

        for (int i = 0; i < StarCount; i++)
        {
            float up = Mathf.Asin((float)random.NextDouble()) * Mathf.Rad2Deg;
            Vector3 direction = Direction(up, 360f * (float)random.NextDouble());

            float bright = (float)random.NextDouble();
            bright *= bright;   // many faint stars, a few bright ones

            // Keep the space around the moon clear.
            if (Vector3.Angle(direction, moonDirection) < 8f)
                continue;

            Color color = Color.Lerp(
                new Color(0.6f, 0.75f, 1f),
                Color.white,
                (float)random.NextDouble());
            color.a = Mathf.Lerp(0.35f, 1f, bright);

            AddSquare(direction * StarDistance, Mathf.Lerp(2.5f, 6f, bright), color);
        }

        AddMesh("Stars", sky, MakeStarTexture(), 2902);
    }

    private static void BuildMoon(Transform sky, Vector3 moonDirection)
    {
        AddSquare(moonDirection * MoonDistance, MoonSize, Color.white);
        AddMesh("Moon", sky, MakeMoonTexture(), 2903);
    }

    // ---------- Pictures made in code ----------

    // A soft round dot.
    private static Texture2D MakeStarTexture()
    {
        return MakeTexture(32, (x, y) =>
        {
            float fade = Mathf.Clamp01(1f - new Vector2(x, y).magnitude);
            return new Color(1f, 1f, 1f, fade);
        });
    }

    // A pale disc with darker patches, and a blue glow around it.
    private static Texture2D MakeMoonTexture()
    {
        const float moonRadius = 0.4f;

        return MakeTexture(512, (x, y) =>
        {
            Vector2 here = new Vector2(x, y);
            float distance = here.magnitude;

            float glow = Mathf.Clamp01((1f - distance) / (1f - moonRadius));
            Color glowColor = new Color(0.45f, 0.6f, 1f, glow * glow * glow * 0.4f);

            // Smooth random noise makes the dark patches.
            float patches = Mathf.PerlinNoise(x * 5f + 20f, y * 5f + 20f) * 0.8f +
                Mathf.PerlinNoise(x * 18f + 50f, y * 18f + 50f) * 0.2f;
            float shade = Mathf.Lerp(1f, 0.68f, Mathf.InverseLerp(0.42f, 0.68f, patches));

            Color moonColor = new Color(0.9f * shade, 0.94f * shade, shade, 1f);

            // 1 inside the moon, 0 outside, with a thin smooth edge.
            float inside = Mathf.Clamp01((moonRadius - distance) / 0.012f);
            return Color.Lerp(glowColor, moonColor, inside);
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
    private static void AddMesh(string name, Transform sky, Texture2D texture, int order)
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
    }
}

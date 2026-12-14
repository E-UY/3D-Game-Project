using UnityEngine;

// Small procedural UI sprites, generated in code so the project still needs
// no imported art. Each sprite is created once and cached.
//
// When the team has real UI art, replace these with imported sprites and
// the landing page code does not need to change.
public static class UiArt
{
    private static Sprite horizontalFade;
    private static Sprite vignette;
    private static Sprite scanlines;
    private static Sprite chamfer;

    // Opaque on the left, fading to transparent on the right.
    // Keeps the menu text readable while the level shows through on the right.
    public static Sprite HorizontalFade()
    {
        if (horizontalFade != null)
            return horizontalFade;

        const int width = 256;
        Texture2D texture = NewTexture(width, 1, TextureWrapMode.Clamp, FilterMode.Bilinear);

        for (int x = 0; x < width; x++)
        {
            float u = x / (float)(width - 1);
            float alpha = Mathf.SmoothStep(0.94f, 0f, Mathf.InverseLerp(0.30f, 0.92f, u));
            texture.SetPixel(x, 0, new Color(1f, 1f, 1f, alpha));
        }

        texture.Apply();
        horizontalFade = NewSprite(texture, 100f, Vector4.zero);
        return horizontalFade;
    }

    // Transparent in the middle, dark around the edges.
    public static Sprite Vignette()
    {
        if (vignette != null)
            return vignette;

        const int size = 128;
        Texture2D texture = NewTexture(size, size, TextureWrapMode.Clamp, FilterMode.Bilinear);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float t = Mathf.Clamp01((distance - 0.45f) / 0.75f);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, t * t * 0.9f));
            }
        }

        texture.Apply();
        vignette = NewSprite(texture, 100f, Vector4.zero);
        return vignette;
    }

    // One dark line every 4 pixels. Use with Image.Type.Tiled and a low alpha.
    // 256 wide so a full-screen tile grid stays at a few hundred quads.
    public static Sprite Scanlines()
    {
        if (scanlines != null)
            return scanlines;

        const int width = 256;
        const int height = 4;
        Texture2D texture = NewTexture(width, height, TextureWrapMode.Repeat, FilterMode.Point);

        for (int y = 0; y < height; y++)
        {
            float alpha = y == 0 ? 1f : 0f;

            for (int x = 0; x < width; x++)
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
        }

        texture.Apply();
        scanlines = NewSprite(texture, 100f, Vector4.zero);
        return scanlines;
    }

    // 9-sliced rectangle with the top-right and bottom-left corners cut at 45
    // degrees. Use with Image.Type.Sliced. Corners stay the same size at any
    // button width, which is what gives the menu its angular cyberpunk look.
    public static Sprite Chamfer()
    {
        if (chamfer != null)
            return chamfer;

        const int size = 32;
        const float cut = 12f;
        const float border = 14f;
        float root2 = Mathf.Sqrt(2f);

        Texture2D texture = NewTexture(size, size, TextureWrapMode.Clamp, FilterMode.Bilinear);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f;
                float py = y + 0.5f;

                // Signed distance (in pixels) from each cut line; > 0 is inside the shape.
                float topRight = ((size - px) + (size - py) - cut) / root2;
                float bottomLeft = (px + py - cut) / root2;

                float alpha = Mathf.Min(
                    Mathf.Clamp01(topRight + 0.5f),
                    Mathf.Clamp01(bottomLeft + 0.5f));

                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();
        chamfer = NewSprite(texture, 100f, new Vector4(border, border, border, border));
        return chamfer;
    }

    private static Texture2D NewTexture(
        int width,
        int height,
        TextureWrapMode wrap,
        FilterMode filter)
    {
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.wrapMode = wrap;
        texture.filterMode = filter;
        // Keep generated assets alive across scene reloads.
        texture.hideFlags = HideFlags.HideAndDontSave;
        return texture;
    }

    private static Sprite NewSprite(Texture2D texture, float pixelsPerUnit, Vector4 border)
    {
        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            pixelsPerUnit,
            0,
            SpriteMeshType.FullRect,
            border);

        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }
}

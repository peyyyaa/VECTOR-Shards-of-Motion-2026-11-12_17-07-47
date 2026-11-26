using UnityEngine;

/// <summary>
/// Small textures for the Motion Journal's hand-drawn layer, made in code the first time they're needed
/// (nothing to import, nothing to commit):
///   Pencil - a soft-edged line profile: SketchGraphic stretches it across each stroke so lines are anti-aliased.
///   Wash   - a watercolour blot: uneven pigment, darker where it pooled at the edge, slightly ragged outline.
///            Tint it with a RawImage's colour (the texture is grey-scale).
/// These are deliberately smooth (not pixel art): the journal's sketches contrast with the pixel-art paper.
/// </summary>
public static class SketchTextures
{
    private static Texture2D pencil, wash;

    public static Texture2D Pencil => pencil != null ? pencil : pencil = MakePencil();
    public static Texture2D Wash => wash != null ? wash : wash = MakeWash();

    // 4 x 16: opaque core, alpha ramps to 0 over the outer 3 texels on each side (v runs across the stroke).
    private static Texture2D MakePencil()
    {
        const int h = 16;
        Texture2D t = New(4, h);
        Color32[] px = new Color32[4 * h];
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            float edge = Mathf.Min(v, 1f - v) * h;            // texels from the nearer edge
            byte a = (byte)(Mathf.Clamp01(edge / 3f) * 255f);
            for (int x = 0; x < 4; x++) px[y * 4 + x] = new Color32(255, 255, 255, a);
        }
        t.SetPixels32(px);
        t.Apply(false, true);
        return t;
    }

    // 128 x 128 blot. Shape: a squarish super-ellipse whose radius wobbles with angle; pigment: value noise;
    // edge: a darker, more opaque rim (where watercolour pools as it dries).
    private static Texture2D MakeWash()
    {
        const int n = 128;
        Texture2D t = New(n, n);
        Color32[] px = new Color32[n * n];
        System.Random r = new System.Random(5);
        float p1 = (float)r.NextDouble() * 6.28f, p2 = (float)r.NextDouble() * 6.28f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                float rad = Mathf.Pow(Mathf.Pow(Mathf.Abs(u), 4f) + Mathf.Pow(Mathf.Abs(v), 4f), 0.25f);
                float ang = Mathf.Atan2(v, u);
                float bound = 0.9f + 0.035f * Mathf.Sin(ang * 5f + p1) + 0.02f * Mathf.Sin(ang * 11f + p2);
                float inside = bound - rad;                                    // > 0 inside
                float alpha = Mathf.Clamp01(inside / 0.025f);
                float noise = Mathf.PerlinNoise(x * 0.06f + 3.1f, y * 0.06f + 7.7f);
                float rim = Mathf.Clamp01(1f - inside / 0.09f);                // 1 at the edge, 0 deeper inside
                float a = alpha * Mathf.Lerp(0.5f + 0.25f * noise, 0.85f, rim * rim);
                byte lum = (byte)(255f * Mathf.Lerp(1f, 0.78f, rim * rim));
                px[y * n + x] = new Color32(lum, lum, lum, (byte)(a * 255f));
            }
        t.SetPixels32(px);
        t.Apply(false, true);
        return t;
    }

    private static Texture2D New(int w, int h)
    {
        return new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            name = "Sketch",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };
    }
}

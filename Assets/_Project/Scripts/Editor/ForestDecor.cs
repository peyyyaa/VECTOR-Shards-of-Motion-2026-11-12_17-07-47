using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Trees in three depth layers, so a room reads as a forest with distance instead of one flat backdrop.
/// The pines are cut from the Legacy Fantasy sheets (Assets/ThirdParty/LegacyFantasy, their own files untouched)
/// into Art/Sprites/Environment/Trees (32 PPU, point filtered, no compression):
///   Far_*   (green pines, baked 62% into the forest haze) - Background layer, just in front of the painting:
///           pale and low-contrast, they sit between the painting and the play space.
///   Mid_*   (green pines, baked 25% into the haze)         - BackDecor, behind the back walls and back props.
///   Near_Crown (the outer edge of a dark pine's crown)     - Foreground: a dark overhang in the top-right corner,
///           as if a big tree stood just past the screen edge.
/// The haze is baked into the pixels because a sprite's tint can only darken it; the per-room tint then nudges the
/// colour toward that room's painting.
/// Decoration only: no colliders. Everything is placed whole inside its room (x -10..10): the rooms sit side by side
/// 20 m apart, so anything past the edge would show in the neighbouring room. Tops may run past the top of the screen.
/// Used by the room visual passes (Room1VisualPass, Room2Dressing, ...). Tools > Shards of Motion > Trees > Build Tree Art redraws.
/// </summary>
public static class ForestDecor
{
    public const string Folder = "Assets/_Project/Art/Sprites/Environment/Trees";
    private const string Legacy = "Assets/ThirdParty/LegacyFantasy";
    private const float RoomHalfWidth = 10f, Pixel = 1f / 32f;

    /// <summary>Tree names for Far / Mid (heights in metres): XL 11.5, L 9.8, M 6.5, S 4.5, XS 3.4, Dead 9.8 (bare trunk).</summary>
    public const string XL = "XL", L = "L", M = "M", S = "S", XS = "XS", Dead = "Dead";

    // The forest haze in the Region 1 paintings (a little lighter than their forest bands, so baked trees stay darker).
    private static readonly Color32 Fog = new Color32(150, 205, 190, 255);
    private static readonly Vector2 Bottom = new Vector2(0.5f, 0f), TopRight = new Vector2(1f, 1f);

    // (sheet, pine, x0, y0, x1, y1 inclusive, top-left origin), measured on Green-Tree.png / Dark-Tree.png (same layout).
    private static readonly (string pine, int x0, int y0, int x1, int y1)[] Pines =
    {
        (XL, 0, 0, 106, 367),
        (L, 2, 391, 109, 703),
        (M, 4, 720, 91, 927),
        (S, 6, 944, 93, 1087),
        (XS, 5, 1092, 74, 1199),
        (Dead, 366, 391, 421, 703),
    };

    // The XL pine's crown, left of its trunk (centre x 60), down to the empty row at y 186: a clean, leafy lower edge.
    private const int CrownX0 = 0, CrownY0 = 0, CrownX1 = 46, CrownY1 = 185;

    [MenuItem("Tools/Shards of Motion/Trees/Build Tree Art")]
    public static void BuildAll() { if (Ensure(true)) Debug.Log("Tree art cut into " + Folder + "."); }

    public static Sprite Get(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Folder}/{name}.png");

    /// <summary>Cuts every tree sprite (all of them when 'redraw', else only missing ones). False if a source sheet is missing.</summary>
    public static bool Ensure(bool redraw = false)
    {
        Directory.CreateDirectory(Folder);
        Color32[] green = Load("Green-Tree.png", out int gw, out int gh), dark = Load("Dark-Tree.png", out int dw, out int dh);
        if (green == null || dark == null) return false;
        foreach (var p in Pines)
        {
            Cut("Far_" + p.pine, green, gw, gh, p.x0, p.y0, p.x1, p.y1, 0.62f, Bottom, redraw);
            Cut("Mid_" + p.pine, green, gw, gh, p.x0, p.y0, p.x1, p.y1, 0.25f, Bottom, redraw);
        }
        Cut("Near_Crown", dark, dw, dh, CrownX0, CrownY0, CrownX1, CrownY1, 0f, TopRight, redraw);
        return true;
    }

    // ------------------------------------------------------------------ placing

    /// <summary>A pale, hazy pine just in front of the painting. Put its base below the floor top (e.g. floor - 0.6) so the ground hides it.</summary>
    public static SpriteRenderer Far(Transform parent, string pine, float x, float baseY, Color tint, bool flip = false)
        => Tree(parent, "Far Tree", "Far_" + pine, x, baseY, "Background", 10, tint, flip);

    /// <summary>A darker pine behind the back walls and back props (BackDecor, order -10).</summary>
    public static SpriteRenderer Mid(Transform parent, string pine, float x, float baseY, Color tint, bool flip = false)
        => Tree(parent, "Mid Tree", "Mid_" + pine, x, baseY, "BackDecor", -10, tint, flip);

    /// <summary>The dark crown overhanging the top-right corner (Foreground): right edge on the room edge, lower edge at bottomY.</summary>
    public static SpriteRenderer NearCrown(Transform parent, float bottomY, Color tint)
    {
        SpriteRenderer sr = Make(parent, "Near Crown", "Near_Crown", "Foreground", 5, tint, false);
        if (sr == null) return null;
        Move(sr, new Vector2(RoomHalfWidth - sr.bounds.max.x, bottomY - sr.bounds.min.y));
        return sr;
    }

    private static SpriteRenderer Tree(Transform parent, string label, string sprite, float x, float baseY, string layer, int order, Color tint, bool flip)
    {
        SpriteRenderer sr = Make(parent, label, sprite, layer, order, tint, flip);
        if (sr == null) return null;
        Bounds b = sr.bounds;
        Move(sr, new Vector2(x - b.center.x, baseY - b.min.y));
        // Keep it whole inside the room: past x +-10 it would show in the next room.
        b = sr.bounds;
        float push = b.min.x < -RoomHalfWidth ? -RoomHalfWidth - b.min.x : b.max.x > RoomHalfWidth ? RoomHalfWidth - b.max.x : 0f;
        if (push != 0f)
        {
            Debug.LogWarning($"Trees: {sprite} at x {x} crossed the room edge; moved {push:0.00} m inward.");
            Move(sr, new Vector2(push, 0f));
        }
        return sr;
    }

    private static SpriteRenderer Make(Transform parent, string label, string sprite, string layer, int order, Color tint, bool flip)
    {
        Sprite s = Get(sprite);
        if (s == null) { Debug.LogWarning("Trees: no sprite " + sprite + " (run Tools > Shards of Motion > Trees > Build Tree Art)."); return null; }
        GameObject go = new GameObject(label + RoomDresser.VisualTag);
        go.transform.SetParent(parent, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.sortingLayerName = layer;
        sr.sortingOrder = order;
        sr.color = tint;
        sr.flipX = flip;
        return sr;
    }

    // Moves by 'delta', then snaps to the 1/32 m pixel grid so the art stays crisp.
    private static void Move(SpriteRenderer sr, Vector2 delta)
    {
        Vector3 p = sr.transform.position + (Vector3)delta;
        sr.transform.position = new Vector3(Mathf.Round(p.x / Pixel) * Pixel, Mathf.Round(p.y / Pixel) * Pixel, 0f);
    }

    // ------------------------------------------------------------------ cutting

    private static Color32[] Load(string file, out int w, out int h)
    {
        w = h = 0;
        string path = $"{Legacy}/{file}";
        if (!File.Exists(path)) { Debug.LogError("Trees: missing " + path); return null; }
        Texture2D sheet = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        sheet.LoadImage(File.ReadAllBytes(path)); // the file's own pixels (the imported texture needn't be readable)
        w = sheet.width; h = sheet.height;
        Color32[] px = sheet.GetPixels32();
        Object.DestroyImmediate(sheet);
        return px;
    }

    // Copies a rectangle (top-left origin, inclusive) and blends each opaque pixel 'haze' of the way to the fog colour.
    private static void Cut(string name, Color32[] all, int sw, int sh, int x0, int y0, int x1, int y1, float haze, Vector2 pivot, bool redraw)
    {
        if (!redraw && Get(name) != null) return;
        int w = x1 - x0 + 1, h = y1 - y0 + 1;
        Color32[] px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color32 c = all[(sh - 1 - (y1 - y)) * sw + x0 + x];
                if (c.a > 0 && haze > 0f) c = Color32.Lerp(c, new Color32(Fog.r, Fog.g, Fog.b, c.a), haze);
                px[y * w + x] = c;
            }
        Save(name, px, w, h, pivot);
    }

    private static void Save(string name, Color32[] pixels, int w, int h, Vector2 pivot)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.SetPixels32(pixels);
        string path = $"{Folder}/{name}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 32f;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        TextureImporterSettings s = new TextureImporterSettings();
        importer.ReadTextureSettings(s);
        s.spriteAlignment = (int)SpriteAlignment.Custom;
        s.spritePivot = pivot;
        importer.SetTextureSettings(s);
        importer.SaveAndReimport();
    }
}

using System.Collections.Generic;
using System.IO;
using System.Linq;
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

    /// <summary>Bushes for the bottom row (Tree-Assets.png): Olive (dark olive, for the brighter rooms) and Dark (near black,
    /// as hand-placed in Room 8 part 3). Each also comes as a "_Half" (its left half), cut off at a room edge.</summary>
    public const string Olive = "Olive", Dark = "Dark";
    private static readonly (string bush, int x0, int y0, int x1, int y1)[] Bushes =
    {
        (Olive, 210, 197, 333, 282),
        (Dark, 210, 293, 333, 378),
    };
    private const int BushHalfWidth = 62; // px: the left half, up to the bush's centre column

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
        Color32[] bushes = Load("Tree-Assets.png", out int bw, out int bh);
        if (bushes == null) return false;
        foreach (var b in Bushes)
        {
            Cut("Bush_" + b.bush, bushes, bw, bh, b.x0, b.y0, b.x1, b.y1, 0f, Bottom, redraw);
            Cut("Bush_" + b.bush + "_Half", bushes, bw, bh, b.x0, b.y0, b.x0 + BushHalfWidth - 1, b.y1, 0f, Bottom, redraw);
        }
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

    // ------------------------------------------------------------------ the bottom row of bushes

    // Base 2.3 m below the floor top: the bush's wide lower half darkens the ground strip at the bottom of the screen, and
    // only its middle ~1.7 m rises above the floor line, ~0.4 m high (at most ankle-to-knee on a player).
    private const float FloorTop = -4.5f, BushBase = -6.8f;
    private const float BushReach = 1f, BushStep = 2.2f;     // the hump above the floor is about +-0.85 m wide; centres 2.2 m apart
    private const float HalfReach = 1f;                      // a half bush's hump sits right on the room edge
    private const float PitMargin = 1.3f;                    // keeps the bush's wide lower half off pit and hazard edges
    private const float Margin = 0.15f;

    /// <summary>
    /// A row of dark bushes along the bottom of the screen, in FRONT of everything (Foreground layer), low enough that
    /// only ~0.4 m rises above the floor, in the spirit of Room 8 part 3.
    /// Placed automatically on the clear stretches of floor: never over a pressure plate, a lever, a moving platform or
    /// gate, a hazard or pit edge, a tunnel mouth at floor level, or machinery on the Background layer (Room 9's engine).
    /// Call it LAST in a room's dressing, after everything else exists. 'keepClear': extra x ranges (min, max) to leave open.
    /// </summary>
    public static void BushRow(Transform room, Transform parent, string bush, Color tint, params Vector2[] keepClear)
    {
        // 1. Floor: solid boxes whose top is the floor line (moving platforms aren't floor).
        List<Vector2> floor = new List<Vector2>(), blocked = new List<Vector2>(keepClear);
        foreach (BoxCollider2D box in room.GetComponentsInChildren<BoxCollider2D>(true))
        {
            if (box.isTrigger || !box.enabled) continue;
            Rect r = WorldRect(box);
            if (box.GetComponentInParent<Mover>() != null) { if (r.yMin < FloorTop + 0.5f) blocked.Add(new Vector2(r.xMin, r.xMax)); continue; }
            if (Mathf.Abs(r.yMax - FloorTop) <= 0.1f) floor.Add(new Vector2(r.xMin, r.xMax));
        }

        // 2. Keep clear: plates and hazards (their trigger boxes) ...
        foreach (PressurePlate plate in room.GetComponentsInChildren<PressurePlate>(true))
            foreach (Collider2D c in plate.GetComponents<Collider2D>())
                if (c is BoxCollider2D b) { Rect r = WorldRect(b); blocked.Add(new Vector2(r.xMin - 0.15f, r.xMax + 0.15f)); }
        foreach (HazardZone hazard in room.GetComponentsInChildren<HazardZone>(true))
            foreach (Collider2D c in hazard.GetComponents<Collider2D>())
                if (c is BoxCollider2D b) { Rect r = WorldRect(b); blocked.Add(new Vector2(r.xMin - PitMargin, r.xMax + PitMargin)); }
        // ... levers standing on the floor ...
        foreach (Lever lever in room.GetComponentsInChildren<Lever>(true))
            foreach (SpriteRenderer sr in lever.GetComponentsInChildren<SpriteRenderer>(true))
                if (sr.enabled && sr.sprite != null && sr.bounds.min.y < FloorTop + 0.6f) blocked.Add(new Vector2(sr.bounds.min.x - 0.2f, sr.bounds.max.x + 0.2f));
        // ... tunnel insides at floor level (RoomDresser's hollows) and machinery drawn on the Background layer (Room 9's engine).
        foreach (SpriteRenderer sr in room.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (!sr.enabled || !sr.gameObject.activeInHierarchy || sr.sprite == null) continue;
            bool hollow = sr.name.StartsWith("Hollow"), machine = sr.sortingLayerName == "Background" && !sr.name.StartsWith("Far Tree");
            if (!hollow && !machine) continue;
            Bounds b = sr.bounds;
            if (b.size.x >= 12f || b.max.y < FloorTop - 0.1f || b.min.y > FloorTop + 0.6f) continue; // 12 m+: the painting
            blocked.Add(new Vector2(b.min.x, b.max.x));
        }

        // 3. The clear stretches: floor minus the blocked ranges (with a margin), inside the room.
        List<Vector2> free = new List<Vector2>();
        foreach (Vector2 f in Merge(floor))
        {
            float start = Mathf.Max(f.x, -RoomHalfWidth);
            foreach (Vector2 k in Merge(blocked))
            {
                float k0 = k.x - Margin, k1 = k.y + Margin;
                if (k1 <= start || k0 >= f.y) continue;
                if (k0 > start) free.Add(new Vector2(start, Mathf.Min(k0, f.y)));
                start = Mathf.Max(start, k1);
            }
            float end = Mathf.Min(f.y, RoomHalfWidth);
            if (end > start) free.Add(new Vector2(start, end));
        }

        // 4. Fill each stretch: a half bush where it meets a room edge, then whole bushes spread evenly.
        int n = 0;
        foreach (Vector2 s in free)
        {
            float a = s.x, b = s.y;
            if (a <= -RoomHalfWidth + 0.01f && b - a >= HalfReach) { EdgeBush(parent, bush, tint, left: true, n++); a += HalfReach; }
            if (b >= RoomHalfWidth - 0.01f && b - a >= HalfReach) { EdgeBush(parent, bush, tint, left: false, n++); b -= HalfReach; }
            float length = b - a;
            if (length < 2f * BushReach) continue;
            int count = Mathf.FloorToInt((length - 2f * BushReach) / BushStep) + 1;
            float first = a + BushReach + (length - 2f * BushReach - (count - 1) * BushStep) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                SpriteRenderer sr = Make(parent, "Bush", "Bush_" + bush, "Foreground", n % 3, tint, n % 2 == 1);
                if (sr == null) return;
                Bounds bb = sr.bounds;
                Move(sr, new Vector2(first + i * BushStep - bb.center.x, BushBase + BaseJitter(n) - bb.min.y));
                n++;
            }
        }
        if (n == 0) Debug.Log("Trees: no clear stretch of floor for bushes in " + room.name + ".");
    }

    // A half bush whose cut side lies on the room edge (the left edge gets it mirrored).
    private static void EdgeBush(Transform parent, string bush, Color tint, bool left, int n)
    {
        SpriteRenderer sr = Make(parent, "Bush Edge", "Bush_" + bush + "_Half", "Foreground", n % 3, tint, left);
        if (sr == null) return;
        Bounds b = sr.bounds;
        float dx = left ? -RoomHalfWidth - b.min.x : RoomHalfWidth - b.max.x;
        Move(sr, new Vector2(dx, BushBase + BaseJitter(n) - b.min.y));
    }

    private static float BaseJitter(int n) => n % 3 == 0 ? 0f : n % 3 == 1 ? -0.15f : 0.1f; // uneven tops

    private static Rect WorldRect(BoxCollider2D box)
    {
        Vector3 a = box.transform.TransformPoint(box.offset - box.size * 0.5f), c = box.transform.TransformPoint(box.offset + box.size * 0.5f);
        return Rect.MinMaxRect(Mathf.Min(a.x, c.x), Mathf.Min(a.y, c.y), Mathf.Max(a.x, c.x), Mathf.Max(a.y, c.y));
    }

    private static List<Vector2> Merge(List<Vector2> ranges)
    {
        List<Vector2> sorted = ranges.OrderBy(r => r.x).ToList(), merged = new List<Vector2>();
        foreach (Vector2 r in sorted)
        {
            if (merged.Count > 0 && r.x <= merged[merged.Count - 1].y + 0.01f)
                merged[merged.Count - 1] = new Vector2(merged[merged.Count - 1].x, Mathf.Max(merged[merged.Count - 1].y, r.y));
            else merged.Add(r);
        }
        return merged;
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

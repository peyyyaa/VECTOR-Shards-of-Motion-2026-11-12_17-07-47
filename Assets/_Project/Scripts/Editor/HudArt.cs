using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Pixel art for the game HUD (ModernHudBuilder), drawn in code into Art/UI/Hud. Small geometric pieces only:
///   Hud_Icon_Map / Book / Bag / Gear / Pause - 16 px cream line icons with a dark outline (top-right menu), shown at 4x;
///   Hud_Diamond      - the gold quest diamond (quest tracker);
///   Hud_Fade         - a soft dark fade, left to right, behind the quest text (smooth filtering, not pixel art);
///   Hud_Disc         - a filled circle: the minimap's mask;
///   Hud_MinimapRing  - the minimap's gold frame with four compass notches;
///   Hud_Pin          - the cyan "you are here" drop on the minimap;  Hud_MapDot - a small dot (other places, tinted);
///   Hud_Medallion    - the dark round ability medallion;  Hud_MedallionRing - the ring around it (radial fill, tinted);
///   Hud_Burst        - P1's sunburst (Kinetic Burst);  Hud_Swirl - P2's swirl (Wind Tether);
///   Hud_KeyCap       - a white key cap, 9-sliced, under the key name (also the interact prompts' keys);
///   Hud_Plate        - the world labels' plate (Label prefab): dark, see-through, a thin gold edge, 9-sliced;
///   Hud_Band         - a soft dark band, strongest in the middle, fading to every side (behind room titles and
///                      "Solved!"; smooth filtering, not pixel art);
///   Hud_Flourish     - a gold line with a diamond in the middle, tapering out (under room titles and "Solved!").
/// Paper-menu pieces, at the paper's 2x (1 art px = 2 canvas px), for the Village Fund ledger:
///   Ledger_Stamp     - a worn moss-ink "FUNDED" rubber stamp with a double border (funded rows);
///   Ledger_Anvil     - a small ink sketch of an anvil and hammer with sparks (a corner doodle; shown faded);
///   Note_Box / Note_Tick - an ink checkbox, empty and with a moss tick (the notice board's Field Requests, PinnedNote).
/// Engine assembly guide (EngineAssemblyBuilder), at 3x:
///   Hud_TargetRing   - a dashed gold ring: where the current part goes (tinted green when it's close enough);
///   Hud_Lock         - a small ink padlock on parts that wait their turn;
///   Hud_Sweat        - a cyan sweat drop (a player straining under a heavy part alone);
///   Hud_Sparkle      - a gold four-point sparkle (a part fits).
/// Player cursors (HeadBadge, at 2x): Cursor_Head_P1 / _P2 - the player's head cut from their idle sprite
/// (Art/Characters/Px/Px_Idle_0.png, 28 x 28 from the top) in a cream disc with a ring in the player's colour.
/// Everything except the icons is shown at 3x (1 art px = 3 canvas px at 1080p).
/// Re-run with Tools > Shards of Motion > UI Kit > 4. Build HUD Art (the HUD builder draws missing pieces itself).
/// </summary>
public static class HudArt
{
    public const string Folder = "Assets/_Project/Art/UI/Hud";
    private const float Ppu2 = 50f, Ppu3 = 100f / 3f, Ppu4 = 25f; // canvas reference 100 px/unit

    private static readonly Color32 Clear = new Color32(0, 0, 0, 0);
    private static readonly Color32 Cream = Hex("f6ecd2"), Shade = Hex("2a1e18", 220);
    private static readonly Color32 GoldD = Hex("8a6420"), Gold = Hex("d4ac48"), GoldL = Hex("f6dc90");
    private static readonly Color32 OrangeD = Hex("7a3412"), Orange = Hex("e8893a"), OrangeL = Hex("ffc77a"), Sun = Hex("fff2c8");
    private static readonly Color32 TealD = Hex("174a56"), Cyan = Hex("49c2d0"), CyanL = Hex("bff3f6");

    public static Sprite Get(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Folder}/{name}.png");

    [MenuItem("Tools/Shards of Motion/UI Kit/4. Build HUD Art")]
    public static void BuildAll() { Ensure(true); Debug.Log("HUD art drawn into " + Folder + "."); }

    /// <summary>Draws every piece (all when 'redraw', else only the missing ones).</summary>
    public static void Ensure(bool redraw = false)
    {
        Directory.CreateDirectory(Folder);
        void Make(string name, System.Func<Color32[,]> draw, float ppu, Vector4 border = default, bool smooth = false)
        {
            if (redraw || Get(name) == null) Save(name, draw(), ppu, border, smooth);
        }
        Make("Hud_Icon_Map", IconMap, Ppu4);
        Make("Hud_Icon_Book", IconBook, Ppu4);
        Make("Hud_Icon_Bag", IconBag, Ppu4);
        Make("Hud_Icon_Gear", IconGear, Ppu4);
        Make("Hud_Icon_Pause", IconPause, Ppu4);
        Make("Hud_Diamond", Diamond, Ppu3);
        Make("Hud_Fade", Fade, Ppu3, default, true);
        Make("Hud_Disc", () => Disc(76, Color.white), Ppu3);
        Make("Hud_MinimapRing", MinimapRing, Ppu3);
        Make("Hud_Pin", Pin, Ppu3);
        Make("Hud_MapDot", MapDot, Ppu3);
        Make("Hud_Medallion", Medallion, Ppu3);
        Make("Hud_MedallionRing", MedallionRing, Ppu3);
        Make("Hud_Burst", Burst, Ppu3);
        Make("Hud_Swirl", Swirl, Ppu3);
        Make("Hud_KeyCap", KeyCap, Ppu3, new Vector4(3, 3, 3, 3));
        Make("Hud_Plate", Plate, Ppu3, new Vector4(4, 4, 4, 4));
        Make("Hud_Band", Band, Ppu3, default, true);
        Make("Hud_Flourish", Flourish, Ppu3);
        Make("Ledger_Stamp", LedgerStamp, Ppu2);
        Make("Ledger_Anvil", LedgerAnvil, Ppu2);
        Make("Note_Box", () => Checkbox(false), Ppu2);
        Make("Note_Tick", () => Checkbox(true), Ppu2);
        Make("Hud_TargetRing", TargetRing, Ppu3);
        Make("Hud_Lock", Lock, Ppu3);
        Make("Hud_Sweat", Sweat, Ppu3);
        Make("Hud_Sparkle", Sparkle, Ppu3);
    }

    // ------------------------------------------------------------------ menu icons (16 x 16, strokes in 1..14, outline added)

    private static Color32[,] IconMap()
    {
        Color32[,] p = New(16, 16);
        // A map folded in three: zigzag top and bottom edges, three folds.
        Line(p, 1, 3, 5, 1, Cream); Line(p, 5, 1, 10, 3, Cream); Line(p, 10, 3, 14, 1, Cream);
        Line(p, 1, 12, 5, 10, Cream); Line(p, 5, 10, 10, 12, Cream); Line(p, 10, 12, 14, 10, Cream);
        Line(p, 1, 3, 1, 12, Cream); Line(p, 5, 1, 5, 10, Cream); Line(p, 10, 3, 10, 12, Cream); Line(p, 14, 1, 14, 10, Cream);
        // The route and its X on the middle panel.
        Set(p, 7, 5, Cream); Set(p, 8, 6, Cream); Set(p, 7, 7, Cream); Set(p, 8, 8, Cream);
        Set(p, 12, 5, Cream); Set(p, 11, 6, Cream); Set(p, 13, 6, Cream); Set(p, 12, 7, Cream);
        return Outlined(p);
    }

    private static Color32[,] IconBook()
    {
        Color32[,] p = New(16, 16);
        // An open book seen from the front: two pages meeting at the spine.
        Line(p, 1, 3, 7, 4, Cream); Line(p, 8, 4, 14, 3, Cream);
        Line(p, 1, 12, 7, 13, Cream); Line(p, 8, 13, 14, 12, Cream);
        Line(p, 1, 3, 1, 12, Cream); Line(p, 14, 3, 14, 12, Cream);
        Line(p, 7, 4, 7, 13, Cream); Line(p, 8, 4, 8, 13, Cream);
        // Lines of writing.
        Line(p, 3, 6, 5, 6, Cream); Line(p, 3, 8, 5, 8, Cream); Line(p, 3, 10, 5, 10, Cream);
        Line(p, 10, 6, 12, 6, Cream); Line(p, 10, 8, 12, 8, Cream);
        return Outlined(p);
    }

    private static Color32[,] IconBag()
    {
        Color32[,] p = New(16, 16);
        // A satchel: handle, body with rounded corners, flap and buckle.
        Line(p, 6, 1, 9, 1, Cream); Line(p, 5, 2, 5, 4, Cream); Line(p, 10, 2, 10, 4, Cream);
        Line(p, 3, 5, 12, 5, Cream); Line(p, 3, 13, 12, 13, Cream);
        Line(p, 2, 6, 2, 12, Cream); Line(p, 13, 6, 13, 12, Cream);
        Line(p, 3, 8, 12, 8, Cream);
        Line(p, 7, 8, 7, 10, Cream); Line(p, 8, 8, 8, 10, Cream);
        return Outlined(p);
    }

    private static Color32[,] IconGear()
    {
        Color32[,] p = New(16, 16);
        // A gear with 8 teeth, drawn as its outer edge plus the axle hole.
        bool In(int x, int y)
        {
            float dx = x - 7.5f, dy = y - 7.5f, r = Mathf.Sqrt(dx * dx + dy * dy);
            float a = Mathf.Atan2(dy, dx) + Mathf.PI / 8f;
            float tooth = Mathf.Repeat(a, Mathf.PI / 4f) < Mathf.PI / 8f ? 6.6f : 5.0f;
            return r <= tooth && r >= 2.0f;
        }
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
                if (In(x, y) && (!In(x - 1, y) || !In(x + 1, y) || !In(x, y - 1) || !In(x, y + 1))) p[x, y] = Cream;
        return Outlined(p);
    }

    private static Color32[,] IconPause()
    {
        Color32[,] p = New(16, 16);
        Ring(p, 7.5f, 7.5f, 6.0f, 7.0f, Cream);
        Line(p, 6, 5, 6, 10, Cream); Line(p, 9, 5, 9, 10, Cream);
        return Outlined(p);
    }

    // ------------------------------------------------------------------ quest tracker

    private static Color32[,] Diamond()
    {
        Color32[,] p = New(11, 11);
        for (int y = 0; y < 11; y++)
            for (int x = 0; x < 11; x++)
            {
                int d = Mathf.Abs(x - 5) + Mathf.Abs(y - 5);
                if (d == 5) p[x, y] = GoldD;
                else if (d < 5) p[x, y] = d <= 1 ? Sun : x + y < 10 ? GoldL : Gold; // lit from the top left
            }
        return p;
    }

    private static Color32[,] Fade()
    {
        Color32[,] p = New(32, 4);
        for (int x = 0; x < 32; x++)
        {
            float t = x / 31f;
            byte a = (byte)(150f * (1f - t * t));
            for (int y = 0; y < 4; y++) p[x, y] = new Color32(16, 12, 20, a);
        }
        return p;
    }

    // ------------------------------------------------------------------ minimap

    private static Color32[,] MinimapRing()
    {
        Color32[,] p = New(80, 80);
        float c = 39.5f;
        Ring(p, c, c, 39.0f, 40.0f, Shade);
        Ring(p, c, c, 37.6f, 39.0f, Gold);
        Ring(p, c, c, 37.0f, 37.6f, GoldL);
        Ring(p, c, c, 36.0f, 37.0f, Shade);
        // Compass notches: small gold diamonds on the ring at N, E, S, W (N a little bigger).
        foreach ((int x, int y, int s) in new[] { (39, 1, 3), (78, 39, 2), (39, 78, 2), (1, 39, 2) })
            for (int dy = -s; dy <= s; dy++)
                for (int dx = -s; dx <= s; dx++)
                {
                    int d = Mathf.Abs(dx) + Mathf.Abs(dy);
                    int px = x + dx, py = y + dy;
                    if (px < 0 || py < 0 || px > 79 || py > 79) continue;
                    if (d == s) p[px, py] = Shade; else if (d < s) p[px, py] = d == 0 ? Sun : GoldL;
                }
        return p;
    }

    private static Color32[,] Pin()
    {
        Color32[,] p = New(11, 14);
        // A drop: round head, pointed tail at the bottom (the pivot is the sprite centre; the builder shifts it up).
        for (int y = 0; y < 14; y++)
            for (int x = 0; x < 11; x++)
            {
                float dx = x - 5f, dy = y - 5f;
                bool head = dx * dx + dy * dy <= 4.6f * 4.6f;
                bool tail = y >= 5 && y <= 12 && Mathf.Abs(dx) <= (12 - y) * 0.6f;
                if (head || tail) p[x, y] = dx * dx + dy * dy <= 2.2f * 2.2f ? CyanL : Cyan;
            }
        Set(p, 4, 4, Color.white);
        return Outlined(p, TealD);
    }

    private static Color32[,] MapDot()
    {
        Color32[,] p = New(5, 5);
        for (int y = 0; y < 5; y++) for (int x = 0; x < 5; x++)
            if (!((x == 0 || x == 4) && (y == 0 || y == 4))) p[x, y] = (x == 0 || x == 4 || y == 0 || y == 4) ? Shade : (Color32)Color.white;
        return p;
    }

    // ------------------------------------------------------------------ ability medallions

    private static Color32[,] Medallion()
    {
        Color32[,] p = New(38, 38);
        float c = 18.5f;
        Ring(p, c, c, 0f, 18.0f, Hex("231e2c", 225));
        Ring(p, c, c, 16.5f, 17.3f, Hex("4a4258", 235));
        Ring(p, c, c, 17.3f, 19.0f, Shade);
        return p;
    }

    private static Color32[,] MedallionRing()
    {
        Color32[,] p = New(46, 46);
        Ring(p, 22.5f, 22.5f, 20.0f, 22.0f, Color.white);
        return p;
    }

    private static Color32[,] Burst()
    {
        Color32[,] p = New(27, 27);
        float c = 13f;
        for (int y = 0; y < 27; y++)
            for (int x = 0; x < 27; x++)
            {
                float dx = x - c, dy = y - c, r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Atan2(dy, dx);
                float off = Mathf.Abs(Mathf.Repeat(a + Mathf.PI / 8f, Mathf.PI / 4f) - Mathf.PI / 8f); // angle to nearest ray
                bool ray = r <= 12.2f && off < 0.40f * (1f - (r - 5f) / 7.6f);
                if (r <= 2.6f) p[x, y] = Sun;
                else if (r <= 4.0f) p[x, y] = OrangeL;
                else if (r <= 5.2f) p[x, y] = r <= 4.6f ? OrangeD : Orange;
                else if (ray) p[x, y] = r < 8f ? OrangeL : Orange;
            }
        return Outlined(p, OrangeD);
    }

    private static Color32[,] Swirl()
    {
        Color32[,] p = New(27, 27);
        float c = 13f;
        for (int y = 0; y < 27; y++)
            for (int x = 0; x < 27; x++)
            {
                float dx = x - c, dy = y - c, r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r <= 1.8f) { p[x, y] = Color.white; continue; }
                if (r > 12.2f) continue;
                float a = Mathf.Atan2(dy, dx);
                float phase = Mathf.Repeat((a + r * 0.42f) / (Mathf.PI * 2f) * 3f, 1f); // three arms curling in
                float width = 0.42f * (1f - r / 16f);
                if (phase < width) p[x, y] = phase < width * 0.45f && r < 9f ? CyanL : Cyan;
            }
        return Outlined(p, TealD);
    }

    private static Color32[,] KeyCap()
    {
        Color32[,] p = New(10, 10);
        for (int y = 0; y < 10; y++)
            for (int x = 0; x < 10; x++)
            {
                if ((x == 0 || x == 9) && (y == 0 || y == 9)) continue;
                p[x, y] = y >= 8 ? Hex("b9b2a6") : Hex("fbf8f1");
            }
        return p;
    }

    // 12 x 12, 9-sliced (4 px borders): a dark see-through fill, a soft dark rim, a thin gold edge, rounded corners.
    private static Color32[,] Plate()
    {
        Color32[,] p = New(12, 12);
        Color32 fill = Hex("1a1520", 196), rim = Hex("0e0b12", 220), edge = Hex("a8853a", 230), edgeL = Hex("d8b864", 235);
        for (int y = 0; y < 12; y++)
            for (int x = 0; x < 12; x++)
            {
                bool outer = x == 0 || y == 0 || x == 11 || y == 11;
                bool corner = (x == 0 || x == 11) && (y == 0 || y == 11);
                bool inner = x == 1 || y == 1 || x == 10 || y == 10;
                bool innerCorner = (x == 1 || x == 10) && (y == 1 || y == 10);
                if (corner) continue;
                if (outer) p[x, y] = rim;
                else if (innerCorner) p[x, y] = rim;
                else if (inner) p[x, y] = y == 1 ? edgeL : edge; // a touch lighter along the top
                else p[x, y] = fill;
            }
        return p;
    }

    // 64 x 24: dark in the middle, fading out to the left, right, top and bottom (smoothstep both ways).
    private static Color32[,] Band()
    {
        Color32[,] p = New(64, 24);
        for (int y = 0; y < 24; y++)
            for (int x = 0; x < 64; x++)
            {
                float fx = 1f - Mathf.Abs(x - 31.5f) / 32f, fy = 1f - Mathf.Abs(y - 11.5f) / 12f;
                float a = Mathf.SmoothStep(0f, 1f, fx) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(fy * 1.6f));
                p[x, y] = new Color32(16, 12, 20, (byte)(165f * a));
            }
        return p;
    }

    // 101 x 7: a gold diamond in the middle, a line each side that fades toward its end, and a dot past each end.
    private static Color32[,] Flourish()
    {
        Color32[,] p = New(101, 7);
        const int c = 50;
        for (int y = 0; y < 7; y++)
            for (int x = c - 3; x <= c + 3; x++)
            {
                int d = Mathf.Abs(x - c) + Mathf.Abs(y - 3);
                if (d == 3) p[x, y] = GoldD; else if (d < 3) p[x, y] = d == 0 ? Sun : (x + y < c + 3 ? GoldL : Gold);
            }
        for (int dx = 5; dx <= 45; dx++)
        {
            Color32 col = dx < 14 ? GoldL : Gold;
            col.a = (byte)(255f * (1f - 0.75f * (dx - 5) / 40f));
            p[c - dx, 3] = col;
            p[c + dx, 3] = col;
        }
        foreach (int x in new[] { c - 48, c + 48 }) p[x, 3] = Gold;
        return p;
    }

    // ------------------------------------------------------------------ ledger (paper menus, 2x)

    private static readonly System.Collections.Generic.Dictionary<char, string[]> StampFont = new System.Collections.Generic.Dictionary<char, string[]>
    {
        { 'F', new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#...." } },
        { 'U', new[] { "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." } },
        { 'N', new[] { "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#", "#...#" } },
        { 'D', new[] { "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####." } },
        { 'E', new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#####" } },
    };

    // 43 x 15: "FUNDED" (5 x 7 letters) inside a double border, moss ink, with worn gaps like a real rubber stamp.
    private static Color32[,] LedgerStamp()
    {
        const string word = "FUNDED";
        int w = word.Length * 6 - 1 + 8, h = 7 + 8;
        Color32[,] p = New(w, h);
        Color32 ink = Hex("3e6230", 235);
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
            {
                bool outer = (x == 0 || x == w - 1 || y == 0 || y == h - 1) && !((x == 0 || x == w - 1) && (y == 0 || y == h - 1));
                bool inner = (x == 2 || x == w - 3) && y >= 2 && y <= h - 3 || (y == 2 || y == h - 3) && x >= 2 && x <= w - 3;
                if (outer || inner) p[x, y] = ink;
            }
        for (int i = 0; i < word.Length; i++)
        {
            string[] g = StampFont[word[i]];
            for (int gy = 0; gy < 7; gy++)
                for (int gx = 0; gx < 5; gx++)
                    if (g[gy][gx] == '#') p[4 + i * 6 + gx, 4 + gy] = ink;
        }
        // Worn: a few ink pixels didn't print (fixed seed, so it looks the same every rebuild).
        System.Random r = new System.Random(7);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (p[x, y].a > 0 && r.NextDouble() < 0.1) p[x, y] = Clear;
        return p;
    }

    // 42 x 19: an anvil (horn to the left, waist, base) with a hammer leaning on it, three sparks, a dashed floor line.
    private static Color32[,] LedgerAnvil()
    {
        Color32[,] p = New(42, 19);
        Color32 ink = Hex("3c3228");
        Line(p, 6, 4, 27, 4, ink);                                         // top face
        Line(p, 6, 4, 1, 5, ink); Line(p, 1, 5, 0, 6, ink); Line(p, 0, 6, 9, 8, ink); // horn
        Line(p, 27, 4, 27, 8, ink); Line(p, 9, 8, 27, 8, ink);             // face block
        Line(p, 12, 8, 14, 12, ink); Line(p, 25, 8, 23, 12, ink);          // waist
        Line(p, 9, 12, 28, 12, ink); Line(p, 9, 15, 28, 15, ink);          // base
        Line(p, 9, 12, 9, 15, ink); Line(p, 28, 12, 28, 15, ink);
        Line(p, 31, 15, 36, 5, ink);                                       // hammer handle
        Line(p, 33, 2, 40, 2, ink); Line(p, 33, 5, 40, 5, ink); Line(p, 33, 2, 33, 5, ink); Line(p, 40, 2, 40, 5, ink); // head
        Set(p, 15, 1, ink); Set(p, 19, 0, ink); Set(p, 22, 2, ink); Set(p, 18, 2, ink); // sparks
        for (int x = 2; x <= 36; x += 2) Set(p, x, 17, ink);               // floor
        return p;
    }

    // 11 x 11: a slightly hand-drawn ink box (corners left open), with a moss tick that overshoots the box when ticked.
    private static Color32[,] Checkbox(bool ticked)
    {
        Color32[,] p = New(11, 11);
        Color32 ink = Hex("4a3f34", 230);
        for (int i = 2; i <= 9; i++) { p[i, 2] = ink; p[i, 9] = ink; p[2, i] = ink; p[9, i] = ink; }
        p[2, 2] = p[9, 2] = p[2, 9] = p[9, 9] = Clear; // soft corners
        if (ticked)
        {
            Color32 moss = Hex("4b6626"), mossL = Hex("6f9440");
            int[,] pts = { { 3, 6 }, { 4, 7 }, { 5, 8 }, { 6, 7 }, { 7, 5 }, { 8, 3 }, { 9, 1 }, { 10, 0 } };
            for (int k = 0; k < pts.GetLength(0); k++)
            {
                p[pts[k, 0], pts[k, 1]] = moss;
                if (pts[k, 1] + 1 < 11) p[pts[k, 0], pts[k, 1] + 1] = k < 3 ? moss : mossL;
            }
        }
        return p;
    }

    // ------------------------------------------------------------------ engine assembly guide (3x)

    // 48 x 48: a dashed ring, 3 px thick (16 dashes), gold with a lighter inner edge.
    private static Color32[,] TargetRing()
    {
        Color32[,] p = New(48, 48);
        for (int y = 0; y < 48; y++)
            for (int x = 0; x < 48; x++)
            {
                float dx = x - 23.5f, dy = y - 23.5f, d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d < 20.5f || d >= 23.5f) continue;
                float a = Mathf.Atan2(dy, dx) + Mathf.PI;
                if (Mathf.Repeat(a / (Mathf.PI * 2f) * 16f, 1f) > 0.6f) continue; // the gaps
                p[x, y] = d < 21.5f ? GoldL : Gold;
            }
        return p;
    }

    // 9 x 11: a padlock (shackle and body with a keyhole), dark ink.
    private static Color32[,] Lock()
    {
        string[] rows =
        {
            "..#####..", ".##...##.", ".#.....#.", ".#.....#.", "#########", "#########",
            "####.####", "####.####", "#########", "#########", ".#######.",
        };
        Color32[,] p = New(9, 11);
        Color32 ink = Hex("5c584e");
        for (int y = 0; y < 11; y++) for (int x = 0; x < 9; x++) if (rows[y][x] == '#') p[x, y] = ink;
        return p;
    }

    // 5 x 7: a sweat drop.
    private static Color32[,] Sweat()
    {
        string[] rows = { "..#..", "..#..", ".###.", ".#o#.", "#ooo#", "#ooo#", ".###." };
        Color32[,] p = New(5, 7);
        for (int y = 0; y < 7; y++)
            for (int x = 0; x < 5; x++)
                if (rows[y][x] == '#') p[x, y] = TealD; else if (rows[y][x] == 'o') p[x, y] = CyanL;
        return p;
    }

    // 7 x 7: a four-point sparkle.
    private static Color32[,] Sparkle()
    {
        string[] rows = { "...#...", "...#...", "..#o#..", "##ooo##", "..#o#..", "...#...", "...#..." };
        Color32[,] p = New(7, 7);
        for (int y = 0; y < 7; y++)
            for (int x = 0; x < 7; x++)
                if (rows[y][x] == '#') p[x, y] = Gold; else if (rows[y][x] == 'o') p[x, y] = Sun;
        return p;
    }

    // ------------------------------------------------------------------ player head badges (2x)

    /// <summary>The player's head badge for cursors (drawn the first time, or always when 'redraw').</summary>
    public static Sprite HeadBadge(string who, Color32 ring, bool redraw = false)
    {
        string name = "Cursor_Head_" + who;
        if (redraw || Get(name) == null)
        {
            Directory.CreateDirectory(Folder);
            Save(name, DrawHeadBadge(who, ring), Ppu2, Vector4.zero, false);
        }
        return Get(name);
    }

    // 36 x 36: a cream disc with a 2 px ring in the player's colour, and the head (the idle sprite's 28 x 28 window
    // from x 10, y 10, counted from the top) inside it, clipped to the disc. No sprite file: just the disc.
    private static Color32[,] DrawHeadBadge(string who, Color32 ring)
    {
        const int size = 36;
        Color32[,] p = New(size, size);
        Color32 cream = Hex("f4e8cf"), dark = Hex("2a1e18", 230);
        const float c = 17.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                if (d < 15.5f) p[x, y] = cream;
                else if (d < 17.2f) p[x, y] = ring;
                else if (d < 18f) p[x, y] = dark;
            }
        string path = $"Assets/_Project/Art/Characters/{who}/{who}_Idle_0.png";
        if (!File.Exists(path)) return p;
        Texture2D src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        src.LoadImage(File.ReadAllBytes(path));
        for (int gy = 0; gy < 28; gy++)
            for (int gx = 0; gx < 28; gx++)
            {
                int sx = 10 + gx, syTop = 10 + gy;
                if (sx >= src.width || syTop >= src.height) continue;
                Color32 col = src.GetPixel(sx, src.height - 1 - syTop);
                int x = 4 + gx, y = 5 + gy;
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                if (col.a > 0 && d < 15.5f) p[x, y] = col;
            }
        Object.DestroyImmediate(src);
        return p;
    }

    // ------------------------------------------------------------------ helpers (grids are [x, y], y = 0 at the TOP)

    private static Color32[,] New(int w, int h)
    {
        Color32[,] p = new Color32[w, h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) p[x, y] = Clear;
        return p;
    }

    private static Color32[,] Disc(int size, Color32 c)
    {
        Color32[,] p = New(size, size);
        float m = (size - 1) / 2f;
        Ring(p, m, m, 0f, size / 2f, c);
        return p;
    }

    private static void Set(Color32[,] p, int x, int y, Color32 c)
    {
        if (x >= 0 && y >= 0 && x < p.GetLength(0) && y < p.GetLength(1)) p[x, y] = c;
    }

    private static void Line(Color32[,] p, int x0, int y0, int x1, int y1, Color32 c)
    {
        int dx = Mathf.Abs(x1 - x0), dy = -Mathf.Abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, err = dx + dy;
        while (true)
        {
            Set(p, x0, y0, c);
            if (x0 == x1 && y0 == y1) return;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x0 += sx; }
            if (e2 <= dx) { err += dx; y0 += sy; }
        }
    }

    // Every pixel whose centre is between radius r0 and r1 from (cx, cy).
    private static void Ring(Color32[,] p, float cx, float cy, float r0, float r1, Color32 c)
    {
        for (int y = 0; y < p.GetLength(1); y++)
            for (int x = 0; x < p.GetLength(0); x++)
            {
                float dx = x - cx, dy = y - cy, d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d >= r0 && d < r1) p[x, y] = c;
            }
    }

    // A 1 px outline (8 neighbours) around every opaque pixel.
    private static Color32[,] Outlined(Color32[,] src) => Outlined(src, Shade);

    private static Color32[,] Outlined(Color32[,] src, Color32 outline)
    {
        int w = src.GetLength(0), h = src.GetLength(1);
        Color32[,] p = (Color32[,])src.Clone();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (src[x, y].a > 0) continue;
                for (int dy = -1; dy <= 1 && p[x, y].a == 0; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h || src[nx, ny].a == 0) continue;
                        p[x, y] = outline;
                        break;
                    }
            }
        return p;
    }

    private static void Save(string name, Color32[,] pixels, float ppu, Vector4 border, bool smooth)
    {
        int w = pixels.GetLength(0), h = pixels.GetLength(1);
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) tex.SetPixel(x, h - 1 - y, pixels[x, y]); // grid top = texture top
        string path = $"{Folder}/{name}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = ppu;
        importer.spriteBorder = border;
        importer.filterMode = smooth ? FilterMode.Bilinear : FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        TextureImporterSettings s = new TextureImporterSettings();
        importer.ReadTextureSettings(s);
        s.spriteMeshType = SpriteMeshType.FullRect; // needed for sliced / filled UI images
        importer.SetTextureSettings(s);
        importer.SaveAndReimport();
    }

    private static Color32 Hex(string hex, byte alpha = 255)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color c);
        Color32 c32 = c;
        c32.a = alpha;
        return c32;
    }
}

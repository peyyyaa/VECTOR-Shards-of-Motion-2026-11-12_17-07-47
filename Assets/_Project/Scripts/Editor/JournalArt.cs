using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// Art for the Motion Journal (Wren's field journal), composed from Humble Paper UI pieces into Art/UI/Journal.
/// All of it is pixel art shown at 2x (50 PPU against the canvas's 100: 1 art pixel = 2 canvas pixels), placed whole:
/// nothing is stretched except the cover's plain edges (9-slice).
///   J_Cover        - the green book cover (from the pack's closed book icon), 9-sliced.
///   J_PageL/R      - the two pages: cream paper with a few torn tiles on the outer edges (the pack's Folding & Cutout
///                    tiles), the flourish frame, a dog-eared corner (left), and a darker sheet showing underneath.
///   J_PageFlap     - a plain page for the page-turn animation.
///   J_PageEdges    - the block of page edges under the pages.
///   J_Ribbon       - the title ribbon (Headers 4, shortened by repeating its plain middle).
///   J_BigIdea      - the curled note the Big Idea is written on.   J_Scrap - the darker torn scrap for Look Closer.
///   J_Tab/J_TabOn, J_Ring, J_Badge, J_Star, J_Divider, J_DotOn/Off, J_Key, J_CloseBg/J_CloseX, J_TipLabel, tab icons.
///   Quests spread: J_BarEmpty/J_BarFull (progress bar), J_TipScrap (Wren's tip), J_Button (arrow-tag button).
///   Pause / Settings (M_*): the two framed paper panels, block buttons (green / cream, from the pack's plain button),
///   focus ring and strip, cursors, chevron, slider knob and bar, a dotted rule, and a small pixel gamepad.
/// Licence: Humble Paper UI may be used and modified but not redistributed, so these PNGs are gitignored (their .meta
/// files are committed so references survive); each machine needs the pack in Assets/ThirdParty/HumblePaperUI,
/// including its "Folding & Cutout" folder (Paper UI Pack/Folding & Cutout: 1 Paper, 2 Headers, 4 Notification).
///
/// Also makes the font assets (dynamic): Caveat SDF (handwriting, Art/Fonts/Caveat-Variable.ttf) and UnifrakturCook SDF
/// (blackletter headings, Art/Fonts/UnifrakturCook-Bold.ttf). Both are SIL OFL: free to ship, licences beside them.
/// Re-run with Tools > Shards of Motion > UI Kit > 4. Build Journal Art (the UI builder makes missing pieces itself).
/// </summary>
public static class JournalArt
{
    public const string Folder = "Assets/_Project/Art/UI/Journal";
    public const string HandFontPath = "Assets/_Project/Art/Fonts/Caveat SDF.asset";
    private const string HandTtf = "Assets/_Project/Art/Fonts/Caveat-Variable.ttf";
    public const string TitleFontPath = "Assets/_Project/Art/Fonts/UnifrakturCook SDF.asset";
    private const string TitleTtf = "Assets/_Project/Art/Fonts/UnifrakturCook-Bold.ttf";
    private const string Fallback = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset";
    private const string Humble = "Assets/ThirdParty/HumblePaperUI";
    private const string Cut = Humble + "/Folding & Cutout";
    private const float Ppu = 50f;
    private const string AccentPref = "ShardsOfMotion.JournalArt.Accent";
    private static Color accent = new Color32(0x5B, 0x7A, 0x2E, 255);

    /// <summary>Page size in art pixels (the builder lays the book out around these).</summary>
    public const int PageW = 412, PageH = 413;
    public const int CoverBorder = 11;

    private static readonly Color32 Cream = new Color32(236, 221, 192, 255);
    private static readonly Color32 Under = new Color32(186, 160, 118, 255);
    private static readonly Color32 UnderDark = new Color32(150, 126, 88, 255);
    private static readonly int[] TopT = { 2, 4, 5 }, LeftT = { 7, 19, 13 }, RightT = { 24, 12 }, BotT = { 25, 26, 27, 29, 28 };

    public static Sprite Get(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Folder}/{name}.png");

    [MenuItem("Tools/Shards of Motion/UI Kit/4. Build Journal Art")]
    public static void BuildAll() { if (Ensure(true)) Debug.Log("Journal art drawn into " + Folder + "."); }

    /// <summary>Makes every piece (all when 'redraw', else only if one is missing). False if a Humble file is missing.</summary>
    public static bool Ensure(bool redraw = false)
    {
        EnsureHandFont();
        EnsureTitleFont();
        accent = PaperMenuBuilder.EnsureTheme().accent;
        string accentKey = ColorUtility.ToHtmlStringRGB(accent);
        bool accentChanged = EditorPrefs.GetString(AccentPref, "") != accentKey;   // art was drawn with another accent
        if (!redraw && !accentChanged && Get("J_TipLabel") != null && Get("J_PageL") != null && Get("J_Button") != null && Get("M_Pad") != null && Get("M_MapScroll") != null && Get("M_MapTick") != null && Get("M_PanelFund") != null && Get("M_PanelEngine") != null && Get("M_PanelInventory") != null) return true;
        EditorPrefs.SetString(AccentPref, accentKey);
        Directory.CreateDirectory(Folder);
        try
        {
            Save("J_Cover", Cover(), Center, new Vector4(CoverBorder, CoverBorder, CoverBorder, CoverBorder));
            Save("J_PageEdges", Tile(Load("Content/2 Icons/23.png").Crop(20, 66, 20, 11), PageW * 2 + 14 - 4, 11), Center);
            Save("J_PageL", Page(left: true), TopLeft);
            Save("J_PageR", Page(left: false), TopLeft);
            Px flap = new Px(PageW, PageH, Cream); flap.Over(Frame(PageW, PageH), 0, 0); RoundCorners(flap);
            Save("J_PageFlap", flap, Center);
            Save("J_Ring", Load("Paper/1 Paper/53.png"), Center);
            Save("J_Ribbon", Ribbon(300), Center);
            Save("J_Tab", Load("Content/5 Holders/13.png"), Center);
            Save("J_TabOn", Load("Content/5 Holders/12.png"), Center);
            Save("J_BigIdea", Shadow(LoadCut("4 Notification/2.png"), 3, 3, UnderDark), Center);
            Save("J_Scrap", Shadow(Torn(384, 96, 0.35f, "trb", 21).Tint(0.93f), 3, 3, UnderDark), Center);
            Save("J_Badge", Load("Content/5 Holders/6.png"), Center);
            Save("J_Star", Load("Content/1 Items/13.png"), Center);
            Save("J_Divider", Load("Content/5 Holders/19.png"), Center);
            Save("J_DotOn", Load("Content/5 Holders/21.png"), Center);
            Save("J_DotOff", Load("Content/5 Holders/22.png"), Center);
            Save("J_Key", Load("Content/4 Buttons/Sliced/10.png"), Center, new Vector4(5, 5, 5, 5));
            Save("J_CloseBg", Load("Content/5 Holders/4.png"), Center);
            Save("J_CloseX", Load("Content/2 Icons/14.png"), Center);
            Save("J_IconBook", Load("Content/1 Items/27.png").Trim(), Center);
            Save("J_IconCheck", Load("Content/2 Icons/10.png").Trim(), Center);
            Save("J_IconGear", Load("Content/2 Icons/1.png").Trim(), Center);
            Px tip = new Px(80, 26, Cream); RoundCorners(tip);
            Save("J_TipLabel", Shadow(tip, 2, 3, Under), Center);
            // Quests spread
            Save("J_BarEmpty", Bar(120, false), Center);
            Save("J_BarFull", Bar(120, true), Center);
            Save("J_TipScrap", Shadow(Torn(384, 80, 0.35f, "trb", 21).Tint(0.93f), 3, 3, UnderDark), Center);
            Save("J_Button", Button(180), Center);
            // Pause and Settings (PaperMenuBuilder)
            Save("M_PanelPause", PaperPanel(PausePanelW, PausePanelH), TopLeft);
            Save("M_PanelSettings", PaperPanel(SettingsPanelW, SettingsPanelH), TopLeft);
            Save("M_PanelFund", PaperPanel(FundPanelW, FundPanelH), TopLeft); // Village Fund ledger (PaperMenuBuilder.Fund)
            Save("M_PanelEngine", PaperPanel(EnginePanelW, EnginePanelH), TopLeft); // engine assembly screen (EngineAssemblyBuilder)
            Save("M_PanelInventory", PaperPanel(InventoryPanelW, InventoryPanelH), TopLeft); // inventory (PaperMenuBuilder.Inventory)
            (Px green, Vector4 gb) = Block(true);
            (Px creamBlock, Vector4 cb) = Block(false);
            Save("M_BlockGreen", green, Center, gb);
            Save("M_BlockCream", creamBlock, Center, cb);
            Save("M_Ring", Ring(), Center, new Vector4(3, 3, 3, 3));
            Save("M_Strip", Strip(), Center, new Vector4(2, 2, 2, 2));
            Save("M_Arrow", Arrow(), Center);
            Save("M_Cursor", White(Load("Content/4 Buttons/Sliced/7.png").Trim()).FlipH(), Center);
            Save("M_Chevron", Load("Content/4 Buttons/Sliced/5.png").Trim(), Center);
            Save("M_Knob", Load("Content/4 Buttons/Sliced/8.png").Trim(), Center);
            Save("M_BarEmpty", Bar(150, false), Center);
            Save("M_BarFull", Bar(150, true), Center);
            Save("M_Rule", Rule(264), Center);
            Save("M_Pad", Gamepad(), Center);
            // Map screen (MapTool)
            Save("M_PanelMap", PaperPanel(MapPanelW, MapPanelH), TopLeft);
            Save("M_MapSheet", Shadow(Torn(MapSheetW, MapSheetH, 0.35f, "tlbr", 12).Tint(0.98f), 3, 4, Under), TopLeft);
            Save("M_MapCard", Shadow(Torn(224, MapSheetH, 0.3f, "tlbr", 5).Tint(0.9f).Crop(0, 0, MapCardW, MapSheetH), 3, 4, UnderDark), TopLeft);
            Save("M_Banner", Banner(), Center, new Vector4(5, 3, 5, 3));
            Save("M_MapDisc", Disc(18, 8.6f, 2f, new Color32(244, 236, 216, 255), new Color32(52, 40, 30, 255)), Center);
            // Solved: the pack's teal fill, recoloured to the accent by Save.
            Save("M_MapDiscSolved", Disc(18, 8.6f, 2f, new Color32(13, 144, 104, 255), new Color32(52, 40, 30, 255)), Center);
            Save("M_MapRing", MapRing(), Center);
            Save("M_MapTick", MapTick(), Center);
            Save("M_MapArrow", MapArrow(), Center);
            Save("M_MapPin", Pin(), new Vector2(0.5f, 0f));
            Save("M_MapScroll", Scroll(), Center, new Vector4(13, 5, 13, 5));
        }
        catch (FileNotFoundException e)
        {
            Debug.LogError("Journal art: missing Humble Paper UI file " + e.FileName +
                           ". Import the pack (including Paper UI Pack/Folding & Cutout) into " + Humble + ".");
            return false;
        }
        return true;
    }

    // ------------------------------------------------------------------ pieces

    private static Px Cover()
    {
        Px src = Load("Content/2 Icons/23.png").Crop(9, 0, 55, 64);
        int b = CoverBorder, n = 2 * b + 4;
        Px im = new Px(n, n, new Color32(13, 144, 104, 255));
        im.Paste(src.Crop(b, 0, 4, b), b, 0);
        im.Paste(src.Crop(b, 64 - b, 4, b), b, n - b);
        im.Paste(src.Crop(0, 30, b, 4), 0, b);
        im.Paste(src.Crop(55 - b, 30, b, 4), n - b, b);
        im.Paste(src.Crop(0, 0, b, b), 0, 0);
        im.Paste(src.Crop(55 - b, 0, b, b), n - b, 0);
        im.Paste(src.Crop(0, 64 - b, b, b), 0, n - b);
        im.Paste(src.Crop(55 - b, 64 - b, b, b), n - b, n - b);
        return im;
    }

    // Torn outer edges (left page: top/left/bottom; right page: top/right/bottom); the bound edge stays straight.
    private static Px Page(bool left)
    {
        int w32 = (PageW + 31) / 32 * 32, h32 = (PageH + 31) / 32 * 32;
        Px big = Torn(w32, h32, 0.28f, left ? "tlb" : "trb", left ? 3 : 8);
        Px pg = left ? big.Crop(w32 - PageW, 0, PageW, PageH) : big.Crop(0, 0, PageW, PageH);
        pg.Over(Frame(PageW, PageH), 0, 0);
        if (left)
        {
            Px ear = LoadCut("1 Paper/45.png").FlipV();            // folded corner, missing triangle at the top left
            pg.Paste(new Px(ear.W, ear.H, new Color32(0, 0, 0, 0)), 0, 0);
            pg.Over(ear, 0, 0);
        }
        return Shadow(pg, 2, 3, Under);
    }

    private static Px Torn(int w, int h, float tear, string sides, int seed)
    {
        System.Random r = new System.Random(seed);
        Px im = new Px(w, h, Cream);
        int cols = w / 32, rows = h / 32;
        for (int c = 0; c < cols; c++)
        {
            if (sides.Contains("t") && r.NextDouble() < tear) im.Paste(LoadCut($"1 Paper/{TopT[r.Next(TopT.Length)]}.png"), c * 32, 0);
            if (sides.Contains("b") && r.NextDouble() < tear) im.Paste(LoadCut($"1 Paper/{BotT[r.Next(BotT.Length)]}.png"), c * 32, h - 32);
        }
        for (int k = 1; k < rows - 1; k++)
        {
            if (sides.Contains("l") && r.NextDouble() < tear) im.Paste(LoadCut($"1 Paper/{LeftT[r.Next(LeftT.Length)]}.png"), 0, k * 32);
            if (sides.Contains("r") && r.NextDouble() < tear) im.Paste(LoadCut($"1 Paper/{RightT[r.Next(RightT.Length)]}.png"), w - 32, k * 32);
        }
        RoundCorners(im);
        return im;
    }

    private static void RoundCorners(Px im)
    {
        int w = im.W, h = im.H;
        foreach (Vector2Int p in new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(w - 1, 0), new Vector2Int(w - 2, 0),
                     new Vector2Int(w - 1, 1), new Vector2Int(0, h - 1), new Vector2Int(1, h - 1), new Vector2Int(0, h - 2), new Vector2Int(w - 1, h - 1),
                     new Vector2Int(w - 2, h - 1), new Vector2Int(w - 1, h - 2) })
            im.Set(p.x, p.y, new Color32(0, 0, 0, 0));
    }

    // The pack's flourish frame (Paper 11 TL, 12 T, 13 TR, 10 L, 14 R, 17 BL, 16 B, 15 BR), edges repeated, never stretched.
    private static Px Frame(int w, int h)
    {
        Px tl = Load("Paper/1 Paper/11.png"), t = Load("Paper/1 Paper/12.png"), tr = Load("Paper/1 Paper/13.png"), l = Load("Paper/1 Paper/10.png"),
           r = Load("Paper/1 Paper/14.png"), bl = Load("Paper/1 Paper/17.png"), b = Load("Paper/1 Paper/16.png"), br = Load("Paper/1 Paper/15.png");
        Px im = new Px(w, h, new Color32(0, 0, 0, 0));
        const int s = 32;
        for (int x = s; x < w - s; x += s)
        {
            im.Over(t.Crop(0, 0, Mathf.Min(s, w - s - x), s), x, 0);
            im.Over(b.Crop(0, 0, Mathf.Min(s, w - s - x), s), x, h - s);
        }
        for (int y = s; y < h - s; y += s)
        {
            im.Over(l.Crop(0, 0, s, Mathf.Min(s, h - s - y)), 0, y);
            im.Over(r.Crop(0, 0, s, Mathf.Min(s, h - s - y)), w - s, y);
        }
        im.Over(tl, 0, 0); im.Over(tr, w - s, 0); im.Over(bl, 0, h - s); im.Over(br, w - s, h - s);
        return im;
    }

    private static Px Ribbon(int width)
    {
        Px src = LoadCut("2 Headers/4.png").Crop(0, 16, 448, 96);
        Px left = src.Crop(0, 0, 96, src.H), right = src.Crop(448 - 96, 0, 96, src.H), mid = src.Crop(112, 0, 24, src.H);
        Px im = new Px(width, src.H, new Color32(0, 0, 0, 0));
        for (int x = 96; x < width - 96; x += 24) im.Over(mid.Crop(0, 0, Mathf.Min(24, width - 96 - x), src.H), x, 0);
        im.Over(left, 0, 0);
        im.Over(right, width - 96, 0);
        return im;
    }

    // The pack's thin progress bar (Progress Bars 13 | 14 | 15: a 1 px teal frame with slashes, see-through inside),
    // made 2 px taller by doubling its two inside rows (the frame stays 1 px). Full: the inside filled with teal;
    // JournalPanel shows it over the empty one as a Filled image, cut to the fraction.
    private static Px Bar(int width, bool full)
    {
        Px l = Load("Content/3 Progress Bars/13.png").Trim(), m = Load("Content/3 Progress Bars/14.png").Trim(), r = Load("Content/3 Progress Bars/15.png").Trim();
        int h = l.H;
        Px strip = new Px(width, h, new Color32(0, 0, 0, 0));
        for (int x = l.W; x < width - r.W; x += m.W) strip.Over(m.Crop(0, 0, Mathf.Min(m.W, width - r.W - x), h), x, 0);
        strip.Over(l, 0, 0);
        strip.Over(r, width - r.W, 0);
        int[] rows = { 0, 1, 1, 2, 2, 3 };
        Px tall = new Px(width, rows.Length, new Color32(0, 0, 0, 0));
        for (int y = 0; y < rows.Length; y++) tall.Paste(strip.Crop(0, rows[y], width, 1), 0, y);
        if (full)
            for (int y = 1; y < rows.Length - 1; y++)
                for (int x = 1; x < width - 1; x++)
                    if (tall.C[y * width + x].a == 0) tall.Set(x, y, new Color32(30, 140, 100, 255));
        return tall;
    }

    // The pack's arrow-tag button (Buttons 0: knob, plain band, green chevrons), lengthened by repeating a plain column.
    private static Px Button(int width)
    {
        Px b = Load("Content/4 Buttons/0.png");
        Px im = new Px(width, b.H, new Color32(0, 0, 0, 0));
        for (int x = 28; x < width - 30; x += 8) im.Over(b.Crop(40, 0, Mathf.Min(8, width - 30 - x), b.H), x, 0);
        im.Over(b.Crop(0, 0, 28, b.H), 0, 0);
        im.Over(b.Crop(b.W - 30, 0, 30, b.H), width - 30, 0);
        return im;
    }

    // ------------------------------------------------------------------ menu pieces (Pause, Settings)

    public const int PausePanelW = 330, PausePanelH = 300, SettingsPanelW = 620, SettingsPanelH = 340, FundPanelW = 560, FundPanelH = 350,
        EnginePanelW = 750, EnginePanelH = 480, InventoryPanelW = 560, InventoryPanelH = 330;
    public const int MapPanelW = 880, MapPanelH = 450, MapSheetW = 608, MapSheetH = 384, MapCardW = 220;

    // A small paper name banner with notched ends (cream, brown outline), 9-sliced so it fits any name.
    private static Px Banner()
    {
        const int w = 30, h = 15;
        Color32 fill = new Color32(240, 230, 206, 240), line = new Color32(110, 86, 52, 255);
        Px im = new Px(w, h, new Color32(0, 0, 0, 0));
        for (int y = 1; y < h - 1; y++)
        {
            int notch = Mathf.RoundToInt(4f - Mathf.Abs(y - 7) * 4f / 6f);
            int xl = notch, xr = w - 1 - notch;
            for (int x = xl; x <= xr; x++) im.Set(x, y, (y == 1 || y == h - 2 || x == xl || x == xr) ? line : fill);
        }
        return im;
    }

    // A filled disc (or ring, with a clear fill) with an outline, size x size, anti-aliasing off (pixel art).
    private static Px Disc(int size, float radius, float thickness, Color32 fill, Color32 line)
    {
        Px im = new Px(size, size, new Color32(0, 0, 0, 0));
        float c = (size - 1) / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                if (d > radius) continue;
                im.Set(x, y, d > radius - thickness ? line : fill);
            }
        return im;
    }

    // Selection ring: a white band (tinted by the theme's focus colour) between two ink lines, so it reads on light and
    // dark parts of the painting. 32 px: sits a couple of pixels outside the 18 px disc.
    private static Px MapRing()
    {
        const int size = 32; const float radius = 15.4f;
        Px im = new Px(size, size, new Color32(0, 0, 0, 0));
        Color32 ink = new Color32(40, 30, 22, 255), band = new Color32(255, 255, 255, 255);
        float c = (size - 1) / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                if (d > radius || d <= radius - 4.2f) continue;
                im.Set(x, y, d > radius - 1.1f || d <= radius - 3.1f ? ink : band);
            }
        return im;
    }

    // Solved badge: a cream tick on a dark (accent) disc with an ink outline, 13 px.
    private static Px MapTick()
    {
        const int size = 13;
        Px im = new Px(size, size, new Color32(0, 0, 0, 0));
        Color32 ink = new Color32(40, 30, 22, 255), fill = new Color32(8, 96, 68, 255), cream = new Color32(244, 236, 216, 255);
        float c = (size - 1) / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                if (d <= 6.4f) im.Set(x, y, d > 5.3f ? ink : fill);
            }
        int[,] tick = { { 3, 6 }, { 4, 7 }, { 5, 8 }, { 6, 7 }, { 7, 6 }, { 8, 5 }, { 9, 4 } };
        for (int i = 0; i < tick.GetLength(0); i++) { im.Set(tick[i, 0], tick[i, 1], cream); im.Set(tick[i, 0], tick[i, 1] - 1, cream); }
        return im;
    }

    // The map's cursor: the menu arrow with an ink outline (white inside, tinted by the theme), 7 x 11.
    private static Px MapArrow()
    {
        Px im = new Px(7, 11, new Color32(0, 0, 0, 0));
        Color32 ink = new Color32(40, 30, 22, 255), white = new Color32(255, 255, 255, 255);
        for (int y = 0; y < 11; y++)
            for (int x = 0; x <= Mathf.Min(y, 10 - y) && x < 7; x++)
            {
                bool edge = x == 0 || x == Mathf.Min(y, 10 - y) || y == 0 || y == 10;
                im.Set(x, y, edge ? ink : white);
            }
        return im;
    }

    // "You are here" pin: a red head on a short dark needle (pivot at the needle's tip).
    private static Px Pin()
    {
        Px im = new Px(9, 17, new Color32(0, 0, 0, 0));
        Color32 red = new Color32(178, 68, 58, 255), dark = new Color32(110, 40, 34, 255), shine = new Color32(226, 140, 120, 255);
        for (int y = 0; y < 9; y++)
            for (int x = 0; x < 9; x++)
            {
                float d = Mathf.Sqrt((x - 4f) * (x - 4f) + (y - 4f) * (y - 4f));
                if (d <= 4.4f) im.Set(x, y, d > 3.4f ? dark : red);
            }
        im.Set(3, 2, shine);
        for (int y = 9; y < 17; y++) im.Set(4, y, dark);
        return im;
    }

    // The map title's scroll: a cream band with rolled ends, 9-sliced (the ends stay, the band stretches).
    private static Px Scroll()
    {
        const int w = 40, h = 26;
        Color32 band = new Color32(240, 230, 206, 245), roll = new Color32(226, 212, 184, 255), line = new Color32(110, 86, 52, 255);
        Px im = new Px(w, h, new Color32(0, 0, 0, 0));
        for (int y = 3; y <= 22; y++)
            for (int x = 7; x <= 32; x++) im.Set(x, y, (y == 3 || y == 22) ? line : band);
        foreach (int cx in new[] { 6, 33 })
            for (int y = 3; y <= 22; y++)
                for (int x = cx - 6; x <= cx + 6; x++)
                {
                    float dx = (x - cx) / 6.5f, dy = (y - 12.5f) / 10f;
                    float d = dx * dx + dy * dy;
                    if (d <= 1f) im.Set(x, y, d > 0.72f ? line : roll);
                }
        return im;
    }

    // A framed paper sheet: the pack's cream 9-slice (Paper 1-9) with the flourish frame, and its darker sheet
    // (Paper 18-26) showing beneath, offset 5,6 (the pack's stacked-paper look).
    private static Px PaperPanel(int w, int h)
    {
        Px im = new Px(w + 5, h + 6, new Color32(0, 0, 0, 0));
        im.Over(Nine(18, w, h), 5, 6);
        im.Over(Nine(1, w, h), 0, 0);
        im.Over(Frame(w, h), 0, 0);
        return im;
    }

    // 9-slice of the pack's paper tiles first..first+8 (TL, T, TR, L, C, R, BL, B, BR; 32 x 32), centre and edges repeated.
    private static Px Nine(int first, int w, int h)
    {
        Px[] t = new Px[9];
        for (int i = 0; i < 9; i++) t[i] = Load($"Paper/1 Paper/{first + i}.png");
        Px im = new Px(w, h, new Color32(0, 0, 0, 0));
        const int b = 32;
        for (int y = b; y < h - b; y += b)
            for (int x = b; x < w - b; x += b) im.Over(t[4].Crop(0, 0, Mathf.Min(b, w - b - x), Mathf.Min(b, h - b - y)), x, y);
        for (int x = b; x < w - b; x += b) { im.Over(t[1].Crop(0, 0, Mathf.Min(b, w - b - x), b), x, 0); im.Over(t[7].Crop(0, 0, Mathf.Min(b, w - b - x), b), x, h - b); }
        for (int y = b; y < h - b; y += b) { im.Over(t[3].Crop(0, 0, b, Mathf.Min(b, h - b - y)), 0, y); im.Over(t[5].Crop(0, 0, b, Mathf.Min(b, h - b - y)), w - b, y); }
        im.Over(t[0], 0, 0); im.Over(t[2], w - b, 0); im.Over(t[6], 0, h - b); im.Over(t[8], w - b, h - b);
        return im;
    }

    // The pack's plain button (Sliced 10 | 11 | 12: 1 px teal outline, raised double bottom edge, no knob or chevrons).
    // Green: recoloured to the book cover (dark outline, green face) for the main buttons; cream: a shade lighter than the
    // page so it lifts. Returned with its 9-slice border: the face rows and middle columns stretch (they're plain).
    private static (Px, Vector4) Block(bool green)
    {
        Px l = Load("Content/4 Buttons/Sliced/10.png").Trim(), m = Load("Content/4 Buttons/Sliced/11.png").Trim(), r = Load("Content/4 Buttons/Sliced/12.png").Trim();
        int h = l.H, w = l.W + m.W + r.W;
        Px im = new Px(w, h, new Color32(0, 0, 0, 0));
        im.Over(m, l.W, 0); im.Over(l, 0, 0); im.Over(r, l.W + m.W, 0);
        Color32 outline = new Color32(13, 144, 104, 255), face = new Color32(236, 221, 192, 255);
        for (int i = 0; i < im.C.Length; i++)
        {
            Color32 c = im.C[i];
            if (c.a == 0) continue;
            bool isOutline = c.r == outline.r && c.g == outline.g && c.b == outline.b;
            if (green) im.C[i] = isOutline ? new Color32(3, 33, 24, 255) : new Color32(13, 144, 104, 255);
            else if (!isOutline) im.C[i] = new Color32(246, 238, 220, 255);
        }
        return (im, new Vector4(2, 4, 2, 2)); // left, bottom (the raised double edge), right, top; rows 2-11 are plain face
    }

    // Focus ring: a 2 px white outline (tinted by MenuTheme.focusRing), 9-sliced.
    private static Px Ring()
    {
        Px im = new Px(10, 10, new Color32(0, 0, 0, 0));
        for (int y = 0; y < 10; y++)
            for (int x = 0; x < 10; x++)
                if (x < 2 || y < 2 || x > 7 || y > 7) im.Set(x, y, new Color32(255, 255, 255, 255));
        return im;
    }

    // Focus strip: a slightly pressed-in paper strip (white; tinted by MenuTheme.focusStrip), darker top and bottom edge.
    private static Px Strip()
    {
        Px im = new Px(12, 10, new Color32(255, 255, 255, 255));
        for (int x = 1; x < 11; x++) { im.Set(x, 0, new Color32(244, 242, 238, 255)); im.Set(x, 9, new Color32(230, 226, 218, 255)); }
        foreach (Vector2Int p in new[] { new Vector2Int(0, 0), new Vector2Int(11, 0), new Vector2Int(0, 9), new Vector2Int(11, 9) }) im.Set(p.x, p.y, new Color32(0, 0, 0, 0));
        return im;
    }

    // A small white right-pointing triangle (the cursor on block buttons; tinted per button).
    private static Px Arrow()
    {
        Px im = new Px(5, 9, new Color32(0, 0, 0, 0));
        for (int y = 0; y < 9; y++)
            for (int x = 0; x <= Mathf.Min(y, 8 - y) && x < 5; x++) im.Set(x, y, new Color32(255, 255, 255, 255));
        return im;
    }

    private static Px White(Px p)
    {
        for (int i = 0; i < p.C.Length; i++) if (p.C[i].a > 0) p.C[i] = new Color32(255, 255, 255, p.C[i].a);
        return p;
    }

    // A fine dotted teal rule, 1 px wide (Settings: between the category list and the pane).
    private static Px Rule(int length)
    {
        Px im = new Px(1, length, new Color32(0, 0, 0, 0));
        for (int y = 0; y < length; y += 3) { im.Set(0, y, new Color32(13, 112, 86, 150)); im.Set(0, y + 1, new Color32(13, 112, 86, 150)); }
        return im;
    }

    // A small pixel controller (84 x 46, our own drawing): ink outline, grey body, left stick, RB, Start, coloured face
    // buttons Y (top), X (left), B (right), A (bottom). Settings > Controls > Gamepad labels point at these.
    private static Px Gamepad()
    {
        const int w = 84, h = 46;
        Color32 ink = new Color32(60, 48, 40, 255), body = new Color32(150, 146, 156, 255), clear = new Color32(0, 0, 0, 0);
        Px im = new Px(w, h, clear);
        void Round(int x0, int y0, int x1, int y1, int rad, Color32 col)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    int cx = x < x0 + rad ? x0 + rad : x > x1 - rad ? x1 - rad : x, cy = y < y0 + rad ? y0 + rad : y > y1 - rad ? y1 - rad : y;
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= rad * rad) im.Set(x, y, col);
                }
        }
        Round(54, 2, 72, 8, 1, ink); Round(55, 3, 71, 7, 0, body);                                      // RB (behind the body)
        Round(6, 6, 77, 30, 10, ink); Round(2, 14, 26, 44, 10, ink); Round(57, 14, 81, 44, 10, ink);       // outline
        Round(7, 7, 76, 29, 9, body); Round(3, 15, 25, 43, 9, body); Round(58, 15, 80, 43, 9, body);       // body
        Round(14, 15, 24, 25, 5, ink); Round(15, 16, 23, 24, 4, new Color32(90, 86, 96, 255));              // left stick
        Round(43, 16, 48, 19, 0, ink);                                                                    // Start
        (int x, int y, Color32 c)[] face = { (64, 13, new Color32(232, 190, 70, 255)), (58, 19, new Color32(70, 120, 190, 255)),
                                             (70, 19, new Color32(196, 80, 64, 255)), (64, 25, new Color32(90, 160, 90, 255)) };
        foreach (var f in face) { Round(f.x - 3, f.y - 3, f.x + 3, f.y + 3, 3, ink); Round(f.x - 2, f.y - 2, f.x + 2, f.y + 2, 2, f.c); }
        return im;
    }

    private static Px Tile(Px src, int width, int height)
    {
        Px im = new Px(width, height, new Color32(0, 0, 0, 0));
        for (int x = 0; x < width; x += src.W) im.Over(src.Crop(0, 0, Mathf.Min(src.W, width - x), height), x, 0);
        return im;
    }

    // A darker sheet beneath, following the paper's silhouette (paper thickness / the page under it).
    private static Px Shadow(Px sheet, int dx, int dy, Color32 col)
    {
        Px im = new Px(sheet.W + dx, sheet.H + dy, new Color32(0, 0, 0, 0));
        Px sh = new Px(sheet.W, sheet.H, col);
        for (int i = 0; i < sh.C.Length; i++) sh.C[i].a = (byte)(col.a * sheet.C[i].a / 255);
        im.Over(sh, dx, dy);
        im.Over(sheet, 0, 0);
        return im;
    }

    // ------------------------------------------------------------------ fonts

    /// <summary>The Caveat SDF font asset (handwriting), created if it doesn't exist.</summary>
    public static TMP_FontAsset EnsureHandFont() => EnsureFont(HandTtf, HandFontPath, "Caveat SDF");

    /// <summary>The UnifrakturCook SDF font asset (blackletter page headings and title, as in the Humble Paper UI book), created if needed.</summary>
    public static TMP_FontAsset EnsureTitleFont() => EnsureFont(TitleTtf, TitleFontPath, "UnifrakturCook SDF");

    // A dynamic TMP font asset (glyphs are added as they're used), with LiberationSans as fallback for Σ, arrows etc.
    private static TMP_FontAsset EnsureFont(string ttfPath, string assetPath, string name)
    {
        TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (existing != null) return existing;
        Font ttf = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
        if (ttf == null) { Debug.LogError("Journal art: missing " + ttfPath); return null; }

        TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(ttf, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        if (font == null)
        {
            Debug.LogError("Journal art: TextMeshPro couldn't make a font asset from " + ttfPath +
                           ". Make one by hand (Window > TextMeshPro > Font Asset Creator, dynamic) and save it as " + assetPath + ".");
            return null;
        }
        font.name = name;
        AssetDatabase.CreateAsset(font, assetPath);
        font.atlasTextures[0].name = name + " Atlas";
        AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
        font.material.name = name + " Material";
        AssetDatabase.AddObjectToAsset(font.material, font);
        TMP_FontAsset fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Fallback);
        if (fallback != null) font.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
        EditorUtility.SetDirty(font);
        AssetDatabase.SaveAssets();
        return font;
    }

    // ------------------------------------------------------------------ pixels (top-left origin)

    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f), TopLeft = new Vector2(0f, 1f);

    private static Px Load(string rel) => Px.FromFile($"{Humble}/{rel}");
    private static Px LoadCut(string rel) => Px.FromFile($"{Cut}/{rel}");

    private class Px
    {
        public readonly int W, H;
        public readonly Color32[] C;

        public Px(int w, int h, Color32 fill)
        {
            W = w; H = h; C = new Color32[w * h];
            for (int i = 0; i < C.Length; i++) C[i] = fill;
        }

        public static Px FromFile(string path)
        {
            if (!File.Exists(path)) throw new FileNotFoundException("missing", path);
            Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.LoadImage(File.ReadAllBytes(path));
            Px p = new Px(t.width, t.height, default);
            Color32[] src = t.GetPixels32();
            for (int y = 0; y < t.height; y++)
                for (int x = 0; x < t.width; x++)
                    p.C[y * t.width + x] = src[(t.height - 1 - y) * t.width + x];
            Object.DestroyImmediate(t);
            return p;
        }

        public void Set(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < W && y < H) C[y * W + x] = c; }

        public Px Crop(int x0, int y0, int w, int h)
        {
            Px p = new Px(w, h, new Color32(0, 0, 0, 0));
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (x0 + x < W && y0 + y < H) p.C[y * w + x] = C[(y0 + y) * W + x0 + x];
            return p;
        }

        /// <summary>Copies pixels as they are, alpha included (the pack's torn tiles cut holes this way).</summary>
        public void Paste(Px s, int ox, int oy)
        {
            for (int y = 0; y < s.H; y++)
                for (int x = 0; x < s.W; x++)
                    Set(ox + x, oy + y, s.C[y * s.W + x]);
        }

        /// <summary>Alpha-composites on top.</summary>
        public void Over(Px s, int ox, int oy)
        {
            for (int y = 0; y < s.H; y++)
                for (int x = 0; x < s.W; x++)
                {
                    int dx = ox + x, dy = oy + y;
                    if (dx < 0 || dy < 0 || dx >= W || dy >= H) continue;
                    Color32 a = s.C[y * s.W + x];
                    if (a.a == 0) continue;
                    Color32 b = C[dy * W + dx];
                    float fa = a.a / 255f, fb = b.a / 255f * (1f - fa), outA = fa + fb;
                    C[dy * W + dx] = new Color32(
                        (byte)((a.r * fa + b.r * fb) / outA), (byte)((a.g * fa + b.g * fb) / outA), (byte)((a.b * fa + b.b * fb) / outA),
                        (byte)(outA * 255f));
                }
        }

        public Px Tint(float f)
        {
            for (int i = 0; i < C.Length; i++) C[i] = new Color32((byte)(C[i].r * f), (byte)(C[i].g * f), (byte)(C[i].b * f), C[i].a);
            return this;
        }

        public Px FlipH()
        {
            Px p = new Px(W, H, default);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++) p.C[y * W + x] = C[y * W + (W - 1 - x)];
            return p;
        }

        public Px FlipV()
        {
            Px p = new Px(W, H, default);
            for (int y = 0; y < H; y++) System.Array.Copy(C, (H - 1 - y) * W, p.C, y * W, W);
            return p;
        }

        public Px Trim()
        {
            int x0 = W, y0 = H, x1 = -1, y1 = -1;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    if (C[y * W + x].a > 0) { x0 = Mathf.Min(x0, x); y0 = Mathf.Min(y0, y); x1 = Mathf.Max(x1, x); y1 = Mathf.Max(y1, y); }
            return x1 < 0 ? this : Crop(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
        }
    }

    // The pack's teal family (hue 150-175 degrees: outlines, chevrons, the book cover, bars) moved to the theme's accent,
    // keeping each shade's lightness relative to the pack's main teal. Other colours are untouched.
    private static readonly Color PackTeal = new Color32(13, 144, 104, 255);

    private static Color32 ToAccent(Color32 c)
    {
        if (c.a == 0) return c;
        Color.RGBToHSV(c, out float h, out float s, out float v);
        if (s < 0.25f || h < 150f / 360f || h > 175f / 360f) return c;
        Color.RGBToHSV(PackTeal, out _, out float bs, out float bv);
        Color.RGBToHSV(accent, out float th, out float ts, out float tv);
        Color n = Color.HSVToRGB(th, Mathf.Min(1f, s * ts / bs), Mathf.Min(1f, v * tv / bv));
        n.a = c.a / 255f;
        return n;
    }

    private static void Save(string name, Px px, Vector2 pivot, Vector4 border = default)
    {
        for (int i = 0; i < px.C.Length; i++) px.C[i] = ToAccent(px.C[i]);
        Texture2D tex = new Texture2D(px.W, px.H, TextureFormat.RGBA32, false);
        Color32[] flipped = new Color32[px.C.Length];
        for (int y = 0; y < px.H; y++) System.Array.Copy(px.C, y * px.W, flipped, (px.H - 1 - y) * px.W, px.W);
        tex.SetPixels32(flipped);
        string path = $"{Folder}/{name}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = Ppu;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        TextureImporterSettings s = new TextureImporterSettings();
        importer.ReadTextureSettings(s);
        s.spriteAlignment = (int)SpriteAlignment.Custom;
        s.spritePivot = pivot;
        s.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(s);
        importer.spriteBorder = border;
        importer.SaveAndReimport();
    }
}

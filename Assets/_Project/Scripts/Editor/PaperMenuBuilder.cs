using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Builds the Pause menu and the Settings panel in the Humble Paper style (approved mock-ups: mock_pause_blocks,
/// mock_settings_S2_*). Called through MenuUIBuilder.PauseMenu / SettingsPanel, so the game canvas (Create UI Prefabs)
/// and the title screen (TitleSceneBuilder) both get them. Canvas pixels at the 1920 x 1080 reference; pixel art at 2x.
///
///   Pause    - framed paper panel, "Paused" ribbon; where you are (region, room, goal); block buttons in tiers:
///              Resume (wide, green) | Journal, Map (green) | Settings, Restart room... (cream) |
///              Return to Village..., Quit to Title... (small cream). Restart / Return / Quit confirm in place.
///   Settings - framed paper panel, "Settings" ribbon, close X; categories on the left (Sound, Display, Controls, Game),
///              the chosen category on the right.
/// Selection everywhere: MenuFocus (ring on block buttons, pressed-in strip on rows, underline on No / Yes, cursor),
/// colours from the MenuTheme asset (Assets/_Project/Data/UI/MenuTheme.asset), editable in the Inspector.
/// </summary>
public static class PaperMenuBuilder
{
    private const string Kit = "Assets/_Project/Art/Sprites/UI";
    private const string JerseyPath = "Assets/_Project/Art/Fonts/Jersey10 SDF.asset";
    private const string ThemePath = "Assets/_Project/Data/UI/MenuTheme.asset";
    private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";

    private static readonly Color32 Ink = new Color32(34, 40, 40, 255), Soft = new Color32(92, 88, 78, 255);
    private static readonly Color32 Cream = new Color32(236, 221, 192, 255), Leader = new Color32(110, 86, 52, 255);
    private static readonly Color32 P1 = new Color32(196, 100, 28, 255), P2 = new Color32(32, 128, 150, 255);
    private static readonly Color32 Dim = new Color32(26, 17, 10, 178);

    private static TMP_FontAsset jersey, blackletter;
    private static MenuTheme theme;

    private static void Prepare()
    {
        JournalArt.Ensure();
        jersey = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(JerseyPath);
        blackletter = JournalArt.EnsureTitleFont();
        theme = EnsureTheme();
    }

    /// <summary>The menus' colour theme asset, created with the default colours if it doesn't exist.</summary>
    public static MenuTheme EnsureTheme()
    {
        MenuTheme t = AssetDatabase.LoadAssetAtPath<MenuTheme>(ThemePath);
        if (t != null)
        {
            // Made before the accent moved to moss: its selected-text colour is still the pack's teal.
            if (((Color32)t.focusText).Equals(new Color32(13, 112, 86, 255))) { t.focusText = t.accentText; EditorUtility.SetDirty(t); AssetDatabase.SaveAssets(); }
            return t;
        }
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(ThemePath));
        t = ScriptableObject.CreateInstance<MenuTheme>();
        AssetDatabase.CreateAsset(t, ThemePath);
        AssetDatabase.SaveAssets();
        return t;
    }

    // ==================================================================== Pause

    public static PauseMenu Pause(Transform canvas, SettingsPanel settings, RegionMapData map)
    {
        Prepare();
        RectTransform root = MenuUIBuilder.Rect(canvas, "PauseMenu", Vector2.zero, Vector2.zero);
        Stretch(root);
        RectTransform panel = MenuUIBuilder.Fullscreen(root, "Panel", (Color)Dim);
        RectTransform card = Card(panel, JournalArt.PausePanelW, JournalArt.PausePanelH, "M_PanelPause");
        Title(card, "Paused", 300f);

        TMP_Text region = Txt(card, "Region", "", 22f, Soft, new Vector2(0f, 184f), new Vector2(600f, 30f));
        TMP_Text room = Txt(card, "Room", "", 30f, Ink, new Vector2(0f, 148f), new Vector2(600f, 40f));
        TMP_Text goal = Txt(card, "Goal", "", 22f, Soft, new Vector2(0f, 112f), new Vector2(600f, 30f));
        goal.enableAutoSizing = true; goal.fontSizeMax = 22f; goal.fontSizeMin = 16f;

        Button resume = Block(card, "Resume", "Resume", new Vector2(0f, 46f), new Vector2(528f, 68f), true, 34f, Cream, out _);
        Button journal = Block(card, "Journal", "Journal", new Vector2(-136f, -36f), new Vector2(256f, 56f), true, 28f, Cream, out _);
        Button mapButton = Block(card, "Map", "Map", new Vector2(136f, -36f), new Vector2(256f, 56f), true, 28f, Cream, out _);
        Button sett = Block(card, "Settings", "Settings", new Vector2(-136f, -112f), new Vector2(256f, 56f), false, 28f, Ink, out _);
        Button restart = Block(card, "Restart Room", "Restart room…", new Vector2(136f, -112f), new Vector2(256f, 56f), false, 26f, Ink, out TMP_Text restartLabel);
        Button village = Block(card, "Village", "Return to Village…", new Vector2(-136f, -198f), new Vector2(256f, 44f), false, 22f, Soft, out TMP_Text villageLabel);
        Button title = Block(card, "Title", "Quit to Title…", new Vector2(136f, -198f), new Vector2(256f, 44f), false, 22f, Soft, out TMP_Text titleLabel);
        Confirm(restart, restartLabel, 56f, 24f);
        Confirm(village, villageLabel, 44f, 22f);
        Confirm(title, titleLabel, 44f, 22f);

        Footer(card, -JournalArt.PausePanelH - 56f, new[] { ("↑ ↓ ← →", "move"), ("Enter / A", "select"), ("Esc / B", "resume") });

        PauseMenu menu = root.gameObject.AddComponent<PauseMenu>();
        menu.EditorSetup(panel.gameObject, resume, restart, journal, mapButton, sett, village, title, settings);
        menu.EditorSetupWhere(map, region, room, goal);
        settings.transform.SetAsLastSibling(); // settings draw on top of the pause card
        return menu;
    }

    // A block button (the pack's plain button, green or cream), its label, the focus ring and the small cursor.
    private static Button Block(RectTransform parent, string name, string label, Vector2 pos, Vector2 size, bool green, float px, Color32 colour, out TMP_Text text)
    {
        RectTransform rt = MenuUIBuilder.Rect(parent, name, pos, size);
        Image face = rt.gameObject.AddComponent<Image>();
        face.sprite = JournalArt.Get(green ? "M_BlockGreen" : "M_BlockCream");
        face.type = Image.Type.Sliced;
        Button b = rt.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.navigation = new Navigation { mode = Navigation.Mode.Automatic };

        Image ring = Img(rt, "FocusRing", JournalArt.Get("M_Ring"), Vector2.zero, size + new Vector2(12f, 12f));
        ring.type = Image.Type.Sliced;
        ring.enabled = false;
        Image arrow = Img(rt, "Cursor", JournalArt.Get("M_Arrow"), new Vector2(-size.x / 2f + 22f, 0f), new Vector2(10f, 18f));
        arrow.enabled = false;
        text = Txt(rt, "Label", label, px, colour, new Vector2(0f, 2f), new Vector2(size.x - 40f, size.y - 8f));
        text.enableAutoSizing = true; text.fontSizeMax = px; text.fontSizeMin = px * 0.75f;

        rt.gameObject.AddComponent<MenuFocus>().EditorSetup(theme, MenuFocus.Style.Ring, ring, arrow, green, text, false, face);
        return b;
    }

    // "Sure?  No  Yes" inside the button, shown by ConfirmAction; No / Yes are underlined when selected.
    private static void Confirm(Button button, TMP_Text normalLabel, float height, float px)
    {
        RectTransform rt = (RectTransform)button.transform;
        RectTransform group = MenuUIBuilder.Rect(rt, "Confirm", Vector2.zero, Vector2.zero);
        Stretch(group);
        Txt(group, "Sure", "Sure?", px, Ink, new Vector2(-62f, 2f), new Vector2(110f, height - 8f));
        Button no = Choice(group, "No", new Vector2(32f, 0f), height, px);
        Button yes = Choice(group, "Yes", new Vector2(88f, 0f), height, px);
        no.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = yes };
        yes.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = no };
        group.gameObject.SetActive(false);
        button.gameObject.AddComponent<ConfirmAction>().EditorSetup(normalLabel.gameObject, group.gameObject, no, yes);
    }

    private static Button Choice(RectTransform parent, string word, Vector2 pos, float height, float px)
    {
        RectTransform rt = MenuUIBuilder.Rect(parent, word, pos, new Vector2(52f, height - 6f));
        Image hit = rt.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f); // invisible, but clickable
        Button b = rt.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        TMP_Text t = Txt(rt, "Label", word, px, Ink, new Vector2(0f, 2f), new Vector2(52f, height - 8f));
        Image line = Img(rt, "Underline", null, new Vector2(0f, -height / 2f + 10f), new Vector2(34f, 4f));
        line.enabled = false;
        rt.gameObject.AddComponent<MenuFocus>().EditorSetup(theme, MenuFocus.Style.Underline, line, null, false, t, true, null);
        return b;
    }

    // ==================================================================== Settings

    public static SettingsPanel Settings(Transform canvas)
    {
        Prepare();
        RectTransform root = MenuUIBuilder.Fullscreen(canvas, "Settings", (Color)Dim);
        RectTransform card = Card(root, JournalArt.SettingsPanelW, JournalArt.SettingsPanelH, "M_PanelSettings");
        Title(card, "Settings", 340f);

        Image closeBg = Img(card, "Close", JournalArt.Get("J_CloseBg"), new Vector2(596f, 312f), null);
        closeBg.raycastTarget = true;
        Img(closeBg.rectTransform, "X", JournalArt.Get("J_CloseX"), Vector2.zero, null);
        Button close = closeBg.gameObject.AddComponent<Button>();
        close.navigation = new Navigation { mode = Navigation.Mode.None };

        // ---- categories
        string[] names = { "Sound", "Display", "Controls", "Game" };
        Button[] cats = new Button[4];
        TMP_Text[] catLabels = new TMP_Text[4];
        Graphic[] markers = new Graphic[4];
        for (int i = 0; i < 4; i++)
        {
            RectTransform rt = MenuUIBuilder.Rect(card, "Category_" + names[i], new Vector2(-430f, 200f - 72f * i), new Vector2(284f, 56f));
            Image hit = rt.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);
            Image strip = Img(rt, "FocusStrip", JournalArt.Get("M_Strip"), Vector2.zero, new Vector2(284f, 56f));
            strip.type = Image.Type.Sliced; strip.enabled = false;
            Image cursor = Img(rt, "Cursor", JournalArt.Get("M_Cursor"), new Vector2(-124f, 0f), null);
            cursor.enabled = false;
            catLabels[i] = Txt(rt, "Label", names[i], 28f, Ink, Vector2.zero, new Vector2(220f, 44f), TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0.5f), new Vector2(-100f, 2f));
            Image marker = Img(rt, "Marker", null, new Vector2(126f, 0f), new Vector2(6f, 36f));
            marker.enabled = false;
            markers[i] = marker;
            cats[i] = rt.gameObject.AddComponent<Button>();
            cats[i].transition = Selectable.Transition.None;
            rt.gameObject.AddComponent<MenuFocus>().EditorSetup(theme, MenuFocus.Style.Strip, strip, cursor, false, catLabels[i], false, null);
        }
        for (int i = 0; i < 4; i++)
            cats[i].navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = i > 0 ? cats[i - 1] : null, selectOnDown = i < 3 ? cats[i + 1] : null };
        Img(card, "Rule", JournalArt.Get("M_Rule"), new Vector2(-252f, -24f), null);

        GameObject[] panes = new GameObject[4];
        for (int i = 0; i < 4; i++) { RectTransform p = MenuUIBuilder.Rect(card, "Pane_" + names[i], Vector2.zero, Vector2.zero); Stretch(p); panes[i] = p.gameObject; }

        // ---- Sound
        TMP_Text[] pct = new TMP_Text[3];
        Slider master = SliderRow(panes[0], "Master", 208f, out pct[0]);
        Slider music = SliderRow(panes[0], "Music", 136f, out pct[1]);
        Slider sound = SliderRow(panes[0], "Sound effects", 64f, out pct[2]);
        Chain(master, music, sound);

        // ---- Display
        CycleOption window = CycleRow(panes[1], "Window", 208f);
        CycleOption resolution = CycleRow(panes[1], "Resolution", 136f);
        Chain(window.GetComponent<Selectable>(), resolution.GetComponent<Selectable>());

        // ---- Game
        CycleOption tips = CycleRow(panes[3], "Wren's tips", 208f);
        Chain(tips.GetComponent<Selectable>());
        TMP_Text help = Txt((RectTransform)panes[3].transform, "Help", "How long you spend in a room before Wren's tip appears at its journal stone.",
            22f, Soft, Vector2.zero, new Vector2(740f, 60f), TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(-180f, 168f));
        help.textWrappingMode = TextWrappingModes.Normal;

        // ---- Controls
        RectTransform cp = (RectTransform)panes[2].transform;
        Button kbTab = ViewTab(cp, "Keyboard", new Vector2(48f, 228f), out Graphic kbLine);
        Button padTab = ViewTab(cp, "Gamepad", new Vector2(304f, 228f), out Graphic padLine);
        kbTab.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = padTab };
        padTab.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = kbTab };
        RectTransform kbView = MenuUIBuilder.Rect(cp, "KeyboardView", Vector2.zero, Vector2.zero); Stretch(kbView);
        RectTransform padView = MenuUIBuilder.Rect(cp, "GamepadView", Vector2.zero, Vector2.zero); Stretch(padView);
        KeyboardView(kbView, out TMP_Text[] p1Keys, out TMP_Text[] p2Keys);
        TMP_Text[] padLabels = GamepadView(padView);
        padView.gameObject.SetActive(false);

        Footer(card, -JournalArt.SettingsPanelH - 56f, new[] { ("↑ ↓", "choose"), ("← →", "change"), ("Esc / B", "back") });

        SettingsPanel panel = root.gameObject.AddComponent<SettingsPanel>();
        panel.EditorSetup(master, music, sound, pct, window, resolution, tips, close,
            AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath), theme);
        panel.EditorSetupCategories(cats, catLabels, markers, panes,
            new Selectable[] { master, window.GetComponent<Selectable>(), kbTab, tips.GetComponent<Selectable>() });
        panel.EditorSetupControls(kbTab, padTab, kbView.gameObject, padView.gameObject, kbLine, padLine, p1Keys, p2Keys, padLabels);
        root.gameObject.SetActive(false);
        return panel;
    }

    // A row: focus strip, cursor, label on the left; the control on the right (pane x from -208 to 560).
    private static (Image strip, Image cursor, TMP_Text label) Row(GameObject pane, string label, float y)
    {
        RectTransform p = (RectTransform)pane.transform;
        Image strip = Img(p, label + " Strip", JournalArt.Get("M_Strip"), new Vector2(172f, y), new Vector2(792f, 56f));
        strip.type = Image.Type.Sliced; strip.enabled = false;
        Image cursor = Img(p, label + " Cursor", JournalArt.Get("M_Cursor"), new Vector2(-206f, y), null);
        cursor.enabled = false;
        TMP_Text text = Txt(p, label + " Label", label, 26f, Ink, Vector2.zero, new Vector2(300f, 40f), TextAlignmentOptions.MidlineLeft,
            new Vector2(0f, 0.5f), new Vector2(-180f, y + 2f));
        return (strip, cursor, text);
    }

    private static Slider SliderRow(GameObject pane, string label, float y, out TMP_Text percent)
    {
        (Image strip, Image cursor, TMP_Text text) = Row(pane, label, y);
        RectTransform p = (RectTransform)pane.transform;
        RectTransform rt = MenuUIBuilder.Rect(p, label + " Slider", new Vector2(278f, y), new Vector2(300f, 28f));
        Slider s = rt.gameObject.AddComponent<Slider>();
        Img(rt, "Background", JournalArt.Get("M_BarEmpty"), Vector2.zero, new Vector2(300f, 12f));
        RectTransform fillArea = MenuUIBuilder.Rect(rt, "Fill Area", Vector2.zero, new Vector2(300f, 12f));
        Image fill = Img(fillArea, "Fill", JournalArt.Get("M_BarFull"), Vector2.zero, Vector2.zero);
        Stretch(fill.rectTransform);
        fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        RectTransform slide = MenuUIBuilder.Rect(rt, "Handle Slide Area", Vector2.zero, Vector2.zero); Stretch(slide);
        Image knob = Img(slide, "Handle", JournalArt.Get("M_Knob"), Vector2.zero, null);
        knob.raycastTarget = true;
        s.fillRect = fill.rectTransform;
        s.handleRect = knob.rectTransform;
        s.targetGraphic = knob;
        s.direction = Slider.Direction.LeftToRight;
        s.minValue = 0f; s.maxValue = 1f;
        s.transition = Selectable.Transition.None;
        percent = Txt(p, label + " Value", "80%", 26f, Ink, Vector2.zero, new Vector2(120f, 40f), TextAlignmentOptions.MidlineRight,
            new Vector2(1f, 0.5f), new Vector2(552f, y + 2f));
        rt.gameObject.AddComponent<MenuFocus>().EditorSetup(theme, MenuFocus.Style.Strip, strip, cursor, false, text, true, null);
        return s;
    }

    private static CycleOption CycleRow(GameObject pane, string label, float y)
    {
        (Image strip, Image cursor, TMP_Text text) = Row(pane, label, y);
        RectTransform rt = MenuUIBuilder.Rect((RectTransform)pane.transform, label + " Option", new Vector2(346f, y), new Vector2(428f, 48f));
        Image hit = rt.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);
        Button b = rt.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        Img(rt, "Left", JournalArt.Get("M_Chevron"), new Vector2(-196f, 0f), null);
        Image right = Img(rt, "Right", JournalArt.Get("M_Chevron"), new Vector2(196f, 0f), null);
        right.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
        TMP_Text value = Txt(rt, "Value", "", 26f, Ink, new Vector2(0f, 2f), new Vector2(340f, 40f));
        CycleOption cycle = rt.gameObject.AddComponent<CycleOption>();
        cycle.EditorSetup(value);
        rt.gameObject.AddComponent<MenuFocus>().EditorSetup(theme, MenuFocus.Style.Strip, strip, cursor, false, text, true, null);
        return cycle;
    }

    private static void Chain(params Selectable[] items)
    {
        for (int i = 0; i < items.Length; i++)
            items[i].navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = i > 0 ? items[i - 1] : null,
                selectOnDown = i < items.Length - 1 ? items[i + 1] : null,
            };
    }

    // Keyboard / Gamepad switch in the Controls pane: label, underline for the view showing, focus strip + cursor.
    private static Button ViewTab(RectTransform pane, string label, Vector2 pos, out Graphic underline)
    {
        RectTransform rt = MenuUIBuilder.Rect(pane, label + " Tab", pos, new Vector2(200f, 44f));
        Image hit = rt.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);
        Image strip = Img(rt, "FocusStrip", JournalArt.Get("M_Strip"), Vector2.zero, new Vector2(200f, 44f));
        strip.type = Image.Type.Sliced; strip.enabled = false;
        Image cursor = Img(rt, "Cursor", JournalArt.Get("M_Cursor"), new Vector2(-84f, 0f), null);
        cursor.enabled = false;
        TMP_Text t = Txt(rt, "Label", label, 24f, Soft, new Vector2(0f, 2f), new Vector2(180f, 40f));
        float w = t.GetPreferredValues(label).x + 12f;
        Image line = Img(rt, "Underline", null, new Vector2(0f, -18f), new Vector2(w, 4f));
        line.enabled = false;
        underline = line;
        Button b = rt.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        rt.gameObject.AddComponent<MenuFocus>().EditorSetup(theme, MenuFocus.Style.Strip, strip, cursor, false, t, true, null);
        return b;
    }

    // Player 1's keys | action | Player 2's keys (the shared keyboard: left half, right half). Keys are filled in at run time.
    private static void KeyboardView(RectTransform view, out TMP_Text[] p1, out TMP_Text[] p2)
    {
        Img(view, "P1 Icon", AssetDatabase.LoadAssetAtPath<Sprite>(Kit + "/UI_Icon_Burst.png"), new Vector2(-122f, 156f), new Vector2(36f, 36f));
        Txt(view, "P1", "Player 1", 24f, P1, Vector2.zero, new Vector2(160f, 34f), TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0.5f), new Vector2(-98f, 158f));
        Img(view, "P2 Icon", AssetDatabase.LoadAssetAtPath<Sprite>(Kit + "/UI_Icon_Tether.png"), new Vector2(350f, 156f), new Vector2(36f, 36f));
        Txt(view, "P2", "Player 2", 24f, P2, Vector2.zero, new Vector2(160f, 34f), TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0.5f), new Vector2(374f, 158f));
        string[] actions = { "Move", "Jump", "Dash", "Ability", "Interact" };
        p1 = new TMP_Text[5]; p2 = new TMP_Text[5];
        for (int i = 0; i < 5; i++)
        {
            float y = 96f - 60f * i;
            p1[i] = Cap(view, "P1 " + actions[i], new Vector2(-60f, y));
            Txt(view, actions[i], actions[i], 26f, Ink, new Vector2(176f, y + 2f), new Vector2(200f, 40f));
            p2[i] = Cap(view, "P2 " + actions[i], new Vector2(412f, y));
        }
        Txt(view, "Note", "Shared keyboard: Player 1 on the left half, Player 2 on the right.    Pause: Esc", 22f, Soft,
            new Vector2(176f, -224f), new Vector2(760f, 30f));
    }

    private static TMP_Text Cap(RectTransform parent, string name, Vector2 pos)
    {
        Image cap = Img(parent, name, JournalArt.Get("M_BlockCream"), pos, new Vector2(64f, 40f));
        cap.type = Image.Type.Sliced;
        TMP_Text t = Txt(cap.rectTransform, "Key", "", 22f, Ink, new Vector2(0f, 3f), new Vector2(64f, 34f));
        Stretch(t.rectTransform);
        t.rectTransform.offsetMin = new Vector2(0f, 6f); // sit on the cap's face, above its raised bottom edge
        t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    // The controller drawing at 4x canvas (2x art), labels with leader lines to each button. Labels filled at run time.
    private static TMP_Text[] GamepadView(RectTransform view)
    {
        Image pad = Img(view, "Pad", JournalArt.Get("M_Pad"), new Vector2(176f, 36f), new Vector2(336f, 184f));
        Vector2 P(float x, float y) => new Vector2(8f + x * 4f, 128f - y * 4f);   // pad art px -> pane canvas px
        TMP_Text[] labels = new TMP_Text[6];
        (int index, Vector2 from, Vector2 at, bool right)[] callouts =
        {
            (0, P(19, 20), new Vector2(-44f, -12f), false), // Move  - left stick
            (2, P(63, 5), new Vector2(396f, 148f), true),   // Dash  - RB
            (4, P(64, 13), new Vector2(396f, 92f), true),   // Interact - Y
            (3, P(58, 19), new Vector2(396f, 40f), true),   // Ability  - X
            (1, P(64, 25), new Vector2(396f, -12f), true),  // Jump  - A
        };
        foreach (var c in callouts)
        {
            Line(view, c.from, c.at + new Vector2(c.right ? -6f : 6f, 0f));
            labels[c.index] = Txt(view, "Label " + c.index, "", 24f, Ink, Vector2.zero, new Vector2(260f, 34f),
                c.right ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.MidlineRight, new Vector2(c.right ? 0f : 1f, 0.5f), c.at + new Vector2(0f, 2f));
        }
        Line(view, P(45, 18), new Vector2(176f, -116f));
        labels[5] = Txt(view, "Label 5", "", 24f, Ink, new Vector2(176f, -132f), new Vector2(300f, 34f));
        Txt(view, "Note", "Each player can use their own gamepad.", 22f, Soft, new Vector2(176f, -252f), new Vector2(600f, 30f));
        return labels;
    }

    private static void Line(RectTransform parent, Vector2 a, Vector2 b)
    {
        Image line = Img(parent, "Leader", null, (a + b) * 0.5f, new Vector2(Vector2.Distance(a, b), 2f));
        line.color = (Color)Leader;
        line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
    }

    // ==================================================================== shared

    // The framed paper card (its sprite includes the darker sheet beneath; pivot top-left), w x h art px.
    private static RectTransform Card(RectTransform parent, int w, int h, string sprite)
    {
        RectTransform card = MenuUIBuilder.Rect(parent, "Card", new Vector2(0f, -28f), new Vector2(w * 2f, h * 2f));
        Image paper = Img(card, "Paper", JournalArt.Get(sprite), Vector2.zero, null);
        RectTransform pr = paper.rectTransform;
        pr.anchorMin = pr.anchorMax = new Vector2(0f, 1f);
        pr.pivot = new Vector2(0f, 1f);
        pr.anchoredPosition = Vector2.zero;
        return card;
    }

    // The title ribbon across the card's top edge, with the title in blackletter.
    private static void Title(RectTransform card, string title, float halfHeight)
    {
        Img(card, "Ribbon", JournalArt.Get("J_Ribbon"), new Vector2(0f, halfHeight - 28f), null);
        TMP_Text t = Txt(card, "Title", title, 40f, Ink, new Vector2(0f, halfHeight + 8f), new Vector2(420f, 56f));
        if (blackletter != null) t.font = blackletter;
    }

    // Key hints under the card: [key] label   [key] label ... centred (key caps from the plain button).
    private static void Footer(RectTransform card, float y, (string key, string label)[] hints)
    {
        RectTransform bar = MenuUIBuilder.Rect(card, "Hints", new Vector2(0f, y), new Vector2(1000f, 44f));
        List<(RectTransform rt, float w)> parts = new List<(RectTransform, float)>();
        foreach ((string key, string label) in hints)
        {
            TMP_Text k = Cap(bar, "Key " + key, Vector2.zero);
            k.text = key;
            float kw = Mathf.Max(48f, k.GetPreferredValues(key).x + 28f);
            RectTransform cap = (RectTransform)k.transform.parent;
            cap.sizeDelta = new Vector2(kw, 40f);
            TMP_Text l = Txt(bar, "Hint " + label, label, 24f, Cream, Vector2.zero, new Vector2(200f, 34f), TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0.5f), Vector2.zero);
            float lw = l.GetPreferredValues(label).x + 4f;
            l.rectTransform.sizeDelta = new Vector2(lw, 34f);
            parts.Add((cap, kw)); parts.Add((l.rectTransform, lw + 30f));
        }
        float total = 0f;
        for (int i = 0; i < parts.Count; i++) total += parts[i].w + (i % 2 == 0 ? 10f : 0f);
        float x = -total / 2f;
        for (int i = 0; i < parts.Count; i++)
        {
            RectTransform rt = parts[i].rt;
            rt.anchoredPosition = new Vector2(i % 2 == 0 ? x + parts[i].w / 2f : x, 0f);
            x += parts[i].w + (i % 2 == 0 ? 10f : 0f);
        }
    }

    private static Image Img(RectTransform parent, string name, Sprite sprite, Vector2 pos, Vector2? size)
    {
        RectTransform rt = MenuUIBuilder.Rect(parent, name, pos, Vector2.zero);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        if (size.HasValue) rt.sizeDelta = size.Value;
        else if (sprite != null) img.SetNativeSize();
        return img;
    }

    private static TMP_Text Txt(RectTransform parent, string name, string text, float px, Color32 colour, Vector2 pos, Vector2 box,
        TextAlignmentOptions align = TextAlignmentOptions.Center, Vector2? pivot = null, Vector2? pivotPos = null)
    {
        TMP_Text t = MenuUIBuilder.Text(parent, name, text, px, (Color)colour, pos, box, align);
        if (jersey != null) t.font = jersey;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        if (pivot.HasValue) { t.rectTransform.pivot = pivot.Value; t.rectTransform.anchoredPosition = pivotPos ?? pos; }
        return t;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}

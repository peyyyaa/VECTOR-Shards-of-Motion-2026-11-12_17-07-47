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

    // ==================================================================== shared pieces for other screens

    /// <summary>The menus' warm dim behind a full-screen panel.</summary>
    public static Color MenuDim => (Color)Dim;

    /// <summary>
    /// The menus' framed paper card (JournalArt panel sprite, w x h art px at 2x, centred 28 px below the middle) with
    /// the title ribbon and a blackletter title across its top edge. Returns the card (its centre = 0, 0).
    /// </summary>
    public static RectTransform FramedCard(RectTransform parent, int w, int h, string sprite, string title)
    {
        Prepare();
        RectTransform card = Card(parent, w, h, sprite);
        if (!string.IsNullOrEmpty(title)) Title(card, title, h);
        return card;
    }

    /// <summary>A key cap (the menus' cream block) with its text, as in the footers. Size it with the returned text's parent.</summary>
    public static TMP_Text KeyCap(RectTransform parent, string name, Vector2 pos, Vector2 size)
    {
        Prepare();
        TMP_Text t = Cap(parent, name, pos);
        ((RectTransform)t.transform.parent).sizeDelta = size;
        t.enableAutoSizing = true; t.fontSizeMax = 22f; t.fontSizeMin = 14f;
        return t;
    }

    // ==================================================================== Inventory

    /// <summary>
    /// The Inventory in the Settings style: framed card, "Inventory" on the title ribbon, the close X, key hints under the
    /// card. Left: a 3 x 2 grid of cream holders, one per item (focus ring + cursor when selected; the sixth stays empty).
    /// Right: the detail card for the selected item. InventoryPanel fills it in from the save.
    /// </summary>
    public static InventoryPanel Inventory(Transform canvas, RegionMapData map, InventoryPanel.Item[] items)
    {
        Prepare();
        RectTransform root = MenuUIBuilder.Fullscreen(canvas, "InventoryPanel", (Color)Dim);
        int w = JournalArt.InventoryPanelW, h = JournalArt.InventoryPanelH;
        RectTransform card = Card(root, w, h, "M_PanelInventory");
        Title(card, "Inventory", h);

        Image closeBg = Img(card, "Close", JournalArt.Get("J_CloseBg"), new Vector2(w - 24f, h - 28f), null);
        closeBg.raycastTarget = true;
        Img(closeBg.rectTransform, "X", JournalArt.Get("J_CloseX"), Vector2.zero, null);
        Button close = closeBg.gameObject.AddComponent<Button>();
        close.navigation = new Navigation { mode = Navigation.Mode.None };

        // ---- grid: 3 x 2 holders
        Txt(card, "Satchel", "Satchel", 26f, theme.accentText, new Vector2(-513f, 160f), new Vector2(190f, 34f), TextAlignmentOptions.MidlineLeft,
            new Vector2(0f, 0.5f), new Vector2(-513f, 160f)); // just above the grid, left of the title ribbon
        const float cell = 150f, gap = 18f;
        InventoryPanel.Slot[] slots = new InventoryPanel.Slot[items.Length];
        for (int i = 0; i < 6; i++)
        {
            Vector2 pos = new Vector2(-270f + (i % 3 - 1) * (cell + gap), 60f - (i / 3) * (cell + gap)); // the grid sits in the middle of the card
            if (i >= items.Length)
            {
                Image empty = Img(card, "Holder_Empty", JournalArt.Get("M_BlockCream"), pos, new Vector2(cell, cell));
                empty.type = Image.Type.Sliced;
                empty.color = new Color(1f, 1f, 1f, 0.45f);
                continue;
            }
            Button b = Block(card, "Holder_" + items[i].name, "", pos, new Vector2(cell, cell), false, 22f, Ink, out TMP_Text unused);
            unused.gameObject.SetActive(false);
            b.navigation = new Navigation { mode = Navigation.Mode.Automatic };
            Image icon = Img((RectTransform)b.transform, "Icon", items[i].icon, new Vector2(0f, 6f), new Vector2(96f, 96f));
            icon.preserveAspect = true;
            TMP_Text count = Txt((RectTransform)b.transform, "Count", "", 30f, Ink, new Vector2(30f, -50f), new Vector2(76f, 32f), TextAlignmentOptions.Right); // inside the corner
            slots[i] = new InventoryPanel.Slot { button = b, icon = icon, count = count };
        }
        TMP_Text emptyNote = Txt(card, "Empty", "Your satchel is empty. Shards and machine parts you find go here.", 22f, Soft,
            new Vector2(-270f, -228f), new Vector2(500f, 30f));
        emptyNote.enableAutoSizing = true; emptyNote.fontSizeMax = 22f; emptyNote.fontSizeMin = 16f;

        // ---- detail card (right)
        Image mat = Img(card, "Detail", null, new Vector2(290f, -50f), new Vector2(440f, 450f));
        mat.color = new Color32(186, 160, 118, 70);
        Image detailIcon = Img(card, "Detail Icon", null, new Vector2(290f, 92f), new Vector2(130f, 130f));
        detailIcon.preserveAspect = true;
        TMP_Text detailName = Txt(card, "Detail Name", "", 40f, Ink, new Vector2(290f, 2f), new Vector2(400f, 48f));
        detailName.enableAutoSizing = true; detailName.fontSizeMax = 40f; detailName.fontSizeMin = 26f;
        TMP_Text detailStatus = Txt(card, "Detail Status", "", 26f, theme.accentText, new Vector2(290f, -36f), new Vector2(400f, 32f));
        Image divider = Img(card, "Detail Divider", null, new Vector2(290f, -62f), new Vector2(320f, 2f));
        divider.color = new Color(Soft.r / 255f, Soft.g / 255f, Soft.b / 255f, 0.4f);
        TMP_Text detailText = Txt(card, "Detail Text", "", 24f, Soft, new Vector2(290f, -168f), new Vector2(390f, 190f), TextAlignmentOptions.Top); // from the divider to the bottom
        detailText.textWrappingMode = TextWrappingModes.Normal;
        detailText.enableAutoSizing = true; detailText.fontSizeMax = 24f; detailText.fontSizeMin = 18f;
        detailText.lineSpacing = 10f; // a little air between lines

        Footer(card, -h - 56f, new[] { ("↑ ↓ ← →", "look"), ("Esc / B", "close") });

        InventoryPanel panel = root.gameObject.AddComponent<InventoryPanel>();
        panel.EditorSetup(map, items, new InventoryPanel.Row[0], emptyNote, close);
        panel.EditorSetupGrid(slots, detailIcon, detailName, detailStatus, detailText);
        root.gameObject.SetActive(false);
        return panel;
    }

    // ==================================================================== Village Fund (Bram's ledger)

    private const string ShardSprite = "Assets/_Project/Art/Sprites/Props/SP_MotionShard.png";

    /// <summary>
    /// The Village Fund ledger in the Pause / Settings style: the framed paper card with "Village Fund" on the title
    /// ribbon, Bram's line, the shards to spend, then one ledger row per project (VillageFund.All) between ink rules:
    /// price badge (shard + number), name and description, and a button (green "Fund" when affordable, cream "Need n
    /// more" when not), replaced by a moss tick and "Funded" once done. Back under the rows, key hints under the card.
    /// Selection: the menus' focus ring and cursor (MenuFocus). FundPanel / FundRow fill it in.
    /// Small touches (HudArt, at the paper's 2x): funded rows get a tilted moss "FUNDED" rubber stamp, and a faded ink
    /// sketch of Bram's anvil sits in the card's bottom-right corner.
    /// </summary>
    public static FundPanel Fund(Transform canvas)
    {
        Prepare();
        HudArt.Ensure();
        RectTransform root = MenuUIBuilder.Fullscreen(canvas, "FundPanel", (Color)Dim);
        RectTransform card = Card(root, JournalArt.FundPanelW, JournalArt.FundPanelH, "M_PanelFund");
        float half = JournalArt.FundPanelH; // card height in canvas px / 2 (2x art)
        Title(card, "Village Fund", half);

        TMP_Text speech = Txt(card, "Speech", "", 26f, Soft, new Vector2(0f, half - 112f), new Vector2(980f, 40f));
        speech.enableAutoSizing = true; speech.fontSizeMax = 26f; speech.fontSizeMin = 18f;

        Image shard = Img(card, "Shard Icon", AssetDatabase.LoadAssetAtPath<Sprite>(ShardSprite), new Vector2(-250f, half - 160f), new Vector2(30f, 40f));
        shard.preserveAspect = true;
        TMP_Text balance = Txt(card, "Balance", "", 32f, Ink, new Vector2(-226f, half - 160f), new Vector2(640f, 44f),
            TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0.5f), new Vector2(-226f, half - 160f));

        int count = VillageFund.All.Length;
        FundRow[] rows = new FundRow[count];
        const float rowH = 92f;
        float top = half - 198f;
        Rule(card, top);
        for (int i = 0; i < count; i++)
        {
            float y = top - rowH * (i + 0.5f);
            rows[i] = FundLedgerRow(card, i, y, rowH);
            Rule(card, y - rowH * 0.5f);
        }

        float bottom = top - rowH * count;
        TMP_Text status = Txt(card, "Status", "", 24f, Ink, new Vector2(0f, bottom - 30f), new Vector2(1000f, 34f));
        status.enableAutoSizing = true; status.fontSizeMax = 24f; status.fontSizeMin = 18f;
        Button back = Block(card, "Back", "Back", new Vector2(0f, bottom - 82f), new Vector2(220f, 50f), false, 26f, Ink, out _);

        Footer(card, -half - 56f, new[] { ("↑ ↓", "move"), ("Enter / A", "fund"), ("Esc / B", "back") });

        // Bram's anvil, sketched faintly in the corner (above the frame's corner flourish).
        Image anvil = Img(card, "Anvil Doodle", HudArt.Get("Ledger_Anvil"), new Vector2(420f, -292f), null);
        anvil.color = new Color(1f, 1f, 1f, 0.45f);
        anvil.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -4f);

        FundPanel panel = root.gameObject.AddComponent<FundPanel>();
        panel.EditorSetup(speech, balance, status, rows, back);
        root.gameObject.SetActive(false);
        return panel;
    }

    // One ledger row: price badge, name + description, and the Fund button or the Funded mark.
    private static FundRow FundLedgerRow(RectTransform card, int index, float y, float height)
    {
        VillageFund.Project project = VillageFund.All[index];
        RectTransform row = MenuUIBuilder.Rect(card, "Project " + (index + 1), new Vector2(0f, y), new Vector2(1000f, height));
        Image hit = row.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f); // invisible: hovering the row selects its button (FundRow)

        Image shard = Img(row, "Price Shard", AssetDatabase.LoadAssetAtPath<Sprite>(ShardSprite), new Vector2(-468f, 0f), new Vector2(26f, 36f));
        shard.preserveAspect = true;
        TMP_Text price = Txt(row, "Price", project.price.ToString(), 34f, Ink, new Vector2(-426f, 0f), new Vector2(50f, 44f), TextAlignmentOptions.MidlineLeft,
            new Vector2(0f, 0.5f), new Vector2(-446f, 0f));

        TMP_Text name = Txt(row, "Name", project.name, 32f, Ink, new Vector2(-390f, 16f), new Vector2(640f, 40f), TextAlignmentOptions.MidlineLeft,
            new Vector2(0f, 0.5f), new Vector2(-390f, 16f));
        TMP_Text description = Txt(row, "Description", project.description, 22f, Soft, new Vector2(-390f, -18f), new Vector2(640f, 32f),
            TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0.5f), new Vector2(-390f, -18f));

        // The button: built cream (so the focus cursor is the dark one); FundRow swaps in the green face when affordable.
        Button fund = Block(row, "Fund", "Fund", new Vector2(370f, 0f), new Vector2(240f, 56f), false, 28f, Ink, out TMP_Text fundLabel);
        Image face = fund.GetComponent<Image>();

        // Funded: a tilted moss "FUNDED" rubber stamp where the button was.
        RectTransform mark = MenuUIBuilder.Rect(row, "Funded", new Vector2(370f, 0f), new Vector2(240f, 56f));
        Image stamp = Img(mark, "Stamp", HudArt.Get("Ledger_Stamp"), Vector2.zero, null);
        stamp.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 6f - 3f * index); // each stamp a little different
        mark.gameObject.SetActive(false);

        FundRow r = row.gameObject.AddComponent<FundRow>();
        r.EditorSetup(name, description, fund, fundLabel);
        r.EditorSetupLedger(price, face, JournalArt.Get("M_BlockGreen"), JournalArt.Get("M_BlockCream"), Cream, Ink, mark.gameObject, theme.accentText);
        return r;
    }

    // A thin ink line across the ledger: 2 canvas px (1 art px at 2x), soft ink. (M_Rule is the vertical divider
    // between Settings' sidebar and pane, 1 x 264 px: it can't be stretched sideways into a horizontal line.)
    private static void Rule(RectTransform card, float y)
    {
        Image rule = Img(card, "Rule", null, new Vector2(0f, y), new Vector2(1000f, 2f));
        rule.color = new Color(Soft.r / 255f, Soft.g / 255f, Soft.b / 255f, 0.45f);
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

    // ==================================================================== Map

    private static readonly Color32 MapInk = new Color32(52, 40, 30, 255), Pencil = new Color32(96, 82, 64, 255), PencilSoft = new Color32(130, 116, 96, 255);
    private static readonly Color32 PinRed = new Color32(178, 68, 58, 255), Frame = new Color32(240, 230, 206, 255);

    /// <summary>
    /// The map screen (approved mock-up mock_map_A3): framed paper panel with the "Map" ribbon; on the left the region's
    /// painting on a torn parchment sheet (markers, path, haze, clouds, notes, title scroll); on the right a darker torn
    /// card for the selected place. Card-local canvas pixels (the card is 1760 x 900, its centre the origin).
    /// </summary>
    public static MapPanel Map(Transform canvas, RegionMapData data)
    {
        Prepare();
        TMP_FontAsset hand = JournalArt.EnsureHandFont();
        RectTransform root = MenuUIBuilder.Fullscreen(canvas, "MapPanel", (Color)Dim);
        RectTransform card = Card(root, JournalArt.MapPanelW, JournalArt.MapPanelH, "M_PanelMap");
        card.anchoredPosition = new Vector2(0f, -14f);
        float half = JournalArt.MapPanelH;
        Title(card, "Map", half);

        // ---- the painting on its torn sheet
        TopLeft(Img(card, "Sheet", JournalArt.Get("M_MapSheet"), Vector2.zero, null).rectTransform, new Vector2(40f, -100f));
        RectTransform window = MenuUIBuilder.Rect(card, "Window", Vector2.zero, new Vector2((JournalArt.MapSheetW - 16) * 2f, (JournalArt.MapSheetH - 16) * 2f));
        TopLeft(window, new Vector2(56f, -116f));
        window.gameObject.AddComponent<RectMask2D>(); // the painting is a little taller than the sheet: trim its bottom

        Sprite art = data.paintedArt;
        Vector2 artSize = art != null ? art.rect.size : new Vector2(1577f, 997f);
        float k = window.sizeDelta.x / artSize.x;                       // painting px -> canvas px
        Vector2 L(Vector2 p) => new Vector2(p.x * k, -p.y * k);         // painting px (top-left origin) -> painting local
        Image paintingImage = Img(window, "Painting", art, Vector2.zero, artSize * k);
        RectTransform painting = paintingImage.rectTransform;
        TopLeft(painting, Vector2.zero);
        paintingImage.preserveAspect = false;

        RawImage haze = Layer<RawImage>(painting, "Haze");
        RawImage[] clouds = new RawImage[data.lockedRegions.Count];
        for (int i = 0; i < clouds.Length; i++)
        {
            RectTransform c = MenuUIBuilder.Rect(painting, "Clouds " + data.lockedRegions[i].name, Vector2.zero, Vector2.zero);
            TopLeft(c, Vector2.zero);
            clouds[i] = c.gameObject.AddComponent<RawImage>();
            clouds[i].raycastTarget = false;
        }
        SketchGraphic path = Layer<SketchGraphic>(painting, "Path");

        // Locked regions: lock, name and "not yet explored", over their clouds.
        foreach (RegionMapData.LockedRegion region in data.lockedRegions)
        {
            RectTransform g = MenuUIBuilder.Rect(painting, "Locked " + region.name, Vector2.zero, Vector2.zero);
            TopLeft(g, L(region.labelPaint));
            g.pivot = new Vector2(0.5f, 0.5f);
            Image lockIcon = Img(g, "Lock", AssetDatabase.LoadAssetAtPath<Sprite>($"{Kit}/UI_Icon_Lock.png"), new Vector2(0f, 52f), new Vector2(40f, 40f));
            lockIcon.preserveAspect = true;
            Hand(g, "Name", region.name.Replace("The ", ""), 40f, Pencil, Vector2.zero, -2f, hand);
            Hand(g, "Not yet", "not yet explored", 28f, PencilSoft, new Vector2(0f, -34f), 1f, hand);
        }

        // Wren's notes.
        foreach (RegionMapData.MapNote note in data.notes)
        {
            TMP_Text t = Hand(painting, "Note", note.text, note.faint ? 28f : 30f, note.faint ? PencilSoft : new Color32(52, 44, 36, 255), Vector2.zero, note.angle, hand);
            RectTransform rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(note.centred ? 0.5f : 0f, 0.5f);
            t.alignment = note.centred ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
            rt.anchoredPosition = L(note.paintPosition);
        }

        // The title scroll.
        RectTransform scroll = MenuUIBuilder.Rect(painting, "Title Scroll", Vector2.zero, Vector2.zero);
        TopLeft(scroll, L(new Vector2(790f, 48f)));
        scroll.pivot = new Vector2(0.5f, 0.5f);
        Image scrollImage = scroll.gameObject.AddComponent<Image>();
        scrollImage.sprite = JournalArt.Get("M_MapScroll");
        scrollImage.type = Image.Type.Sliced;
        scrollImage.raycastTarget = false;
        TMP_Text regionTitle = Txt(scroll, "Title", data.regionName, 34f, MapInk, new Vector2(0f, 1f), new Vector2(700f, 48f));
        if (blackletter != null) regionTitle.font = blackletter;
        scroll.sizeDelta = new Vector2(regionTitle.GetPreferredValues(data.regionName).x + 64f, 52f);

        // Markers last, so their banners and pins draw over everything else.
        MapMarker village = MapPlace(painting, "Alderbrook", L(data.villagePaint), data.villageLabelOffset, null, hand);
        MapMarker[] markers = new MapMarker[data.rooms.Count];
        for (int i = 0; i < markers.Length; i++)
            markers[i] = MapPlace(painting, $"Room{i + 1}", L(data.rooms[i].paintPosition), data.rooms[i].labelOffset, (i + 1).ToString(), hand);
        village.transform.SetAsLastSibling();

        // ---- the side card (top-left 1284, 100 in from the card corner = x 404 .. 844, y 350 .. -418 from its centre)
        TopLeft(Img(card, "Side Card", JournalArt.Get("M_MapCard"), Vector2.zero, null).rectTransform, new Vector2(1284f, -100f));
        const float cx = 624f;
        TMP_Text cardTitle = Txt(card, "Place", "", 28f, MapInk, new Vector2(cx, 302f), new Vector2(400f, 40f));
        cardTitle.enableAutoSizing = true; cardTitle.fontSizeMax = 28f; cardTitle.fontSizeMin = 20f;

        Vector2 box = new Vector2(320f, 220f);
        Image frame = Img(card, "Picture Frame", null, new Vector2(cx, 154f), box + new Vector2(12f, 12f));
        frame.color = (Color)Frame;
        frame.gameObject.AddComponent<Outline>().effectColor = (Color)Leader;
        frame.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -1.5f);
        RectTransform pic = MenuUIBuilder.Rect(frame.rectTransform, "Picture", Vector2.zero, box);
        RawImage picture = pic.gameObject.AddComponent<RawImage>();
        picture.raycastTarget = false;

        // Rows: big icons (36 px), label, value on the right; 50 px apart.
        RectTransform rows = MenuUIBuilder.Rect(card, "Rows", Vector2.zero, Vector2.zero);
        (string icon, string label)[] rowSpec =
        {
            ($"{MapArt}/Map_Check.png", "Solved"), ($"{MapArt}/Map_Shard.png", "Motion Shards"),
            ($"{MapArt}/Map_Part.png", "Machine part"), ($"{Kit}/UI_Icon_Book.png", "Journal"),
        };
        TMP_Text[] values = new TMP_Text[rowSpec.Length];
        for (int i = 0; i < rowSpec.Length; i++)
        {
            float y = -i * 50f;
            Image ic = Img(rows, rowSpec[i].label + " Icon", AssetDatabase.LoadAssetAtPath<Sprite>(rowSpec[i].icon), new Vector2(464f, y), new Vector2(36f, 36f));
            ic.preserveAspect = true;
            Txt(rows, rowSpec[i].label, rowSpec[i].label, 28f, MapInk, new Vector2(496f, y), new Vector2(180f, 40f), TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0.5f), new Vector2(496f, y));
            values[i] = Txt(rows, rowSpec[i].label + " Value", "", 28f, Soft, new Vector2(814f, y), new Vector2(150f, 40f), TextAlignmentOptions.MidlineRight, new Vector2(1f, 0.5f), new Vector2(814f, y));
            values[i].enableAutoSizing = true; values[i].fontSizeMax = 28f; values[i].fontSizeMin = 18f;
        }

        Button travel = Block(card, "Travel", "Travel here", new Vector2(cx, -228f), new Vector2(360f, 60f), true, 30f, Cream, out TMP_Text travelLabel);
        travel.targetGraphic = travel.GetComponent<Image>();
        TMP_Text travelNote = Txt(card, "Travel Note", "", 22f, Soft, new Vector2(cx, -282f), new Vector2(400f, 30f));
        TMP_Text totals = Txt(card, "Totals", "", 24f, MapInk, new Vector2(cx, -350f), new Vector2(400f, 34f));

        Footer(card, -half - 36f, new[] { ("← →", "along the path"), ("Enter / A", "choose"), ("Esc / B", "close") });

        MapPanel panel = root.gameObject.AddComponent<MapPanel>();
        panel.EditorSetup(data, painting, paintingImage, village, markers, path, haze, clouds);
        panel.EditorSetupCard(cardTitle, picture, box, rows.gameObject, values, travel, travelLabel, travelNote, totals);
        root.gameObject.SetActive(false);
        return panel;
    }

    private const string MapArt = "Assets/_Project/Art/Map";

    // One place: the disc (Button + MapMarker + MenuFocus), its number, the gold ring and cursor when selected, the moss
    // tick, the red pin with "you are here", and the name banner (child "Banner", moved by MapPanel to the label offset).
    private static MapMarker MapPlace(RectTransform painting, string name, Vector2 at, Vector2 labelOffset, string number, TMP_FontAsset hand)
    {
        RectTransform rt = MenuUIBuilder.Rect(painting, name, Vector2.zero, new Vector2(36f, 36f));
        TopLeft(rt, at);
        rt.pivot = new Vector2(0.5f, 0.5f);
        Image disc = rt.gameObject.AddComponent<Image>();
        disc.sprite = JournalArt.Get("M_MapDisc");
        Button b = rt.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.targetGraphic = disc;

        RectTransform banner = MenuUIBuilder.Rect(rt, "Banner", new Vector2(labelOffset.x, -labelOffset.y), new Vector2(120f, 30f));
        Image bannerImage = banner.gameObject.AddComponent<Image>();
        bannerImage.sprite = JournalArt.Get("M_Banner");
        bannerImage.type = Image.Type.Sliced;
        bannerImage.raycastTarget = false;
        TMP_Text bannerText = Txt(banner, "Label", name, 22f, MapInk, new Vector2(0f, 1f), Vector2.zero);
        Stretch(bannerText.rectTransform);

        TMP_Text num = number == null ? null : Txt(rt, "Number", number, 30f, MapInk, new Vector2(0f, 1f), new Vector2(36f, 36f));
        Image ring = Img(rt, "FocusRing", JournalArt.Get("M_MapRing"), Vector2.zero, new Vector2(64f, 64f));
        ring.enabled = false;
        Image arrow = Img(rt, "Cursor", JournalArt.Get("M_MapArrow"), new Vector2(-48f, 0f), new Vector2(14f, 22f));
        arrow.enabled = false;
        Image tick = Img(rt, "Solved", JournalArt.Get("M_MapTick"), new Vector2(17f, 17f), new Vector2(26f, 26f)); // badge on the upper-right edge

        Image pin = Img(rt, "Pin", JournalArt.Get("M_MapPin"), new Vector2(0f, 16f), null);
        pin.rectTransform.pivot = new Vector2(0.5f, 0f);
        TMP_Text here = Hand(pin.rectTransform, "You are here", "you are here", 30f, PinRed, new Vector2(18f, 44f), 3f, hand);
        here.rectTransform.pivot = new Vector2(0f, 0.5f);
        here.alignment = TextAlignmentOptions.MidlineLeft;
        pin.gameObject.SetActive(false);

        rt.gameObject.AddComponent<MenuFocus>().EditorSetup(theme, MenuFocus.Style.Ring, ring, arrow, false, num, false, disc);
        MapMarker marker = rt.gameObject.AddComponent<MapMarker>();
        marker.EditorSetup(b, disc, JournalArt.Get("M_MapDisc"), JournalArt.Get("M_MapDiscSolved"), num, tick.gameObject, pin.gameObject, banner, bannerText);
        return marker;
    }

    // Wren's handwriting (Caveat), slightly tilted; falls back to Jersey if the font is missing.
    private static TMP_Text Hand(RectTransform parent, string name, string text, float px, Color32 colour, Vector2 pos, float angle, TMP_FontAsset hand)
    {
        TMP_Text t = Txt(parent, name, text, px, colour, pos, new Vector2(420f, px + 10f));
        if (hand != null) t.font = hand;
        t.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
        return t;
    }

    // An overlay that covers its parent exactly (no clicks).
    private static T Layer<T>(RectTransform parent, string name) where T : Graphic
    {
        RectTransform rt = MenuUIBuilder.Rect(parent, name, Vector2.zero, Vector2.zero);
        Stretch(rt);
        T g = rt.gameObject.AddComponent<T>();
        g.raycastTarget = false;
        return g;
    }

    // Anchors and pivot at the parent's top-left, placed at pos from there.
    private static void TopLeft(RectTransform rt, Vector2 pos)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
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

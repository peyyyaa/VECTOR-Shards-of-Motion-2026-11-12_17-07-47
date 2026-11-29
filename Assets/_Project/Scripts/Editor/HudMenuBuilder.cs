using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the HUD menu bar and its Inventory screen into UI_Canvas (called by UIPrefabBuilder, Create UI Prefabs):
///   HudMenuBar      - five paper icon tiles in the top-right corner, under the shard counter:
///                     Map | Quests | Inventory | Settings | Pause, with a label under the hovered one;
///   InventoryPanel  - Motion Shards and the key items (three machine parts, the Great Shard).
/// Quests opens the journal's Quests spread (JournalPanel.OpenQuests); Map, Settings and Pause open the screens that
/// already exist (MapPanel, SettingsPanel, PauseMenu).
/// Look: the journal UI kit (paper card tiles, parchment page, Jersey 10), like the pause and settings menus.
/// Missing kit icons are drawn first (UIKitBuilder.EnsureIcons). Canvas units are 1080p pixels.
/// Modern style (modern = true, the game HUD of ModernHudBuilder): no tiles, just HudArt's cream line icons with a
/// drop shadow, in the top-right corner itself (the shard counter card is gone: the quest tracker shows shards).
/// </summary>
public static class HudMenuBuilder
{
    private const string Kit = "Assets/_Project/Art/Sprites/UI";
    private const string ShardSprite = "Assets/_Project/Art/Sprites/Props/SP_MotionShard.png";
    private static readonly Color32 InkSoft = new Color32(107, 74, 46, 255);
    private const float Tile = 72f, Gap = 5f; // 5 tiles + 4 gaps = 380, the shard counter's width
    private const float ModernTile = 76f, ModernGap = 16f;

    private static Sprite KitSprite(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Kit}/{n}.png");

    public static HudMenuBar Build(Transform canvas, RegionMapData map, PauseMenu pause, SettingsPanel settings, JournalPanel journal, Transform drawUnder,
        bool modern = false)
    {
        UIKitBuilder.EnsureIcons();
        if (modern) HudArt.Ensure();
        float tile = modern ? ModernTile : Tile, gap = modern ? ModernGap : Gap;
        InventoryPanel inventory = BuildInventory(canvas, map);

        // ---- The bar: top right, right under the shard counter (which is 90 tall at y = -24).
        RectTransform bar = MenuUIBuilder.Rect(canvas, "HudMenuBar", Vector2.zero, new Vector2(5 * tile + 4 * gap, tile));
        bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(1f, 1f);
        bar.anchoredPosition = modern ? new Vector2(-24f, -24f) : new Vector2(-28f, -122f);
        CanvasGroup group = bar.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;
        HudMenuBar menu = bar.gameObject.AddComponent<HudMenuBar>();

        (string name, string label, string icon)[] defs =
        {
            ("Map", "Map", "UI_Icon_Map"), ("Journal", "Quests", "UI_Icon_Book"), ("Inventory", "Inventory", "UI_Icon_Bag"),
            ("Settings", "Settings", "UI_Icon_Gear"), ("Pause", "Pause  (Esc)", "UI_Icon_Pause"),
        };
        Button[] buttons = new Button[defs.Length];
        float x0 = -bar.sizeDelta.x / 2f + tile / 2f;
        for (int i = 0; i < defs.Length; i++)
        {
            Vector2 pos = new Vector2(x0 + i * (tile + gap), -tile / 2f);
            buttons[i] = modern ? ModernIcon(bar, menu, defs[i].name, defs[i].label, defs[i].icon.Replace("UI_Icon_", "Hud_Icon_"), pos)
                                : IconTile(bar, menu, defs[i].name, defs[i].label, defs[i].icon, pos);
        }

        // ---- Tooltip: a small paper label under the hovered tile (moved there by HudMenuBar).
        RectTransform tip = MenuUIBuilder.Card(bar, "Tooltip", new Vector2(0f, -tile - 26f), new Vector2(190f, 44f));
        tip.anchorMin = tip.anchorMax = new Vector2(0.5f, 1f);
        tip.anchoredPosition = new Vector2(0f, -tile - 26f);
        tip.GetComponent<Image>().pixelsPerUnitMultiplier = 1.5f;
        TMP_Text tipText = MenuUIBuilder.Text(tip, "Label", "Map", 26f, MenuUIBuilder.Ink, new Vector2(0f, 2f), new Vector2(180f, 40f));

        menu.EditorSetup(group, buttons, journal, inventory, settings, pause, tip, tipText, tip.anchoredPosition.y);

        if (drawUnder != null) bar.SetSiblingIndex(drawUnder.GetSiblingIndex()); // under the dialogue box and menus
        return menu;
    }

    // A paper tile with an ink icon: lighter on hover, darker when pressed (Button colour tint); HudMenuButton adds
    // the icon nudge and the tooltip. No navigation: the bar is for the mouse (see HudMenuBar).
    private static Button IconTile(RectTransform bar, HudMenuBar menu, string name, string label, string icon, Vector2 pos)
    {
        RectTransform rt = MenuUIBuilder.Rect(bar, name, pos, new Vector2(Tile, Tile));
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f); // measured from the bar's top edge, like the tooltip
        rt.anchoredPosition = pos;
        Image bg = rt.gameObject.AddComponent<Image>();
        bg.sprite = KitSprite("UI_Card");
        bg.type = Image.Type.Tiled;
        bg.pixelsPerUnitMultiplier = 1.5f; // 2 screen px per art px, like the story HUD's paper cards
        Button b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = bg;
        ColorBlock c = b.colors;
        c.normalColor = new Color(0.93f, 0.9f, 0.85f);
        c.highlightedColor = Color.white;
        c.pressedColor = new Color(0.76f, 0.69f, 0.58f);
        c.selectedColor = c.normalColor;
        c.fadeDuration = 0.06f;
        b.colors = c;
        b.navigation = new Navigation { mode = Navigation.Mode.None };

        RectTransform iconRt = MenuUIBuilder.Rect(rt, "Icon", Vector2.zero, new Vector2(48f, 48f)); // 12 px art at 4x
        Image ic = iconRt.gameObject.AddComponent<Image>();
        ic.sprite = KitSprite(icon);
        ic.preserveAspect = true;
        ic.raycastTarget = false;
        rt.gameObject.AddComponent<HudMenuButton>().EditorSetup(menu, iconRt, label);
        return b;
    }

    // Modern style: a cream line icon with a drop shadow and no tile. An invisible hit area takes the mouse; the icon
    // is the Button's tint target (a little dimmed normally, full cream on hover, darker when pressed).
    private static Button ModernIcon(RectTransform bar, HudMenuBar menu, string name, string label, string icon, Vector2 pos)
    {
        RectTransform rt = MenuUIBuilder.Rect(bar, name, pos, new Vector2(ModernTile, ModernTile));
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.anchoredPosition = pos;
        Image hit = rt.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f); // invisible, still catches the mouse

        RectTransform iconRt = MenuUIBuilder.Rect(rt, "Icon", Vector2.zero, new Vector2(64f, 64f)); // 16 px art at 4x
        Image ic = iconRt.gameObject.AddComponent<Image>();
        ic.sprite = HudArt.Get(icon);
        ic.preserveAspect = true;
        ic.raycastTarget = false;
        Shadow sh = iconRt.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0.05f, 0.03f, 0.06f, 0.45f);
        sh.effectDistance = new Vector2(3f, -3f);

        Button b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = ic;
        ColorBlock c = b.colors;
        c.normalColor = new Color(0.9f, 0.9f, 0.9f);
        c.highlightedColor = Color.white;
        c.pressedColor = new Color(0.7f, 0.66f, 0.6f);
        c.selectedColor = c.normalColor;
        c.fadeDuration = 0.06f;
        b.colors = c;
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        rt.gameObject.AddComponent<HudMenuButton>().EditorSetup(menu, iconRt, label);
        return b;
    }

    // ------------------------------------------------------------------ Inventory

    private static InventoryPanel BuildInventory(Transform canvas, RegionMapData map)
    {
        InventoryPanel.Item[] items =
        {
            new InventoryPanel.Item { name = "Motion Shards", kind = InventoryPanel.Kind.MotionShards,
                icon = AssetDatabase.LoadAssetAtPath<Sprite>(ShardSprite),
                description = "Pieces of the broken crystal. Bram turns them into village repairs (Village Fund).",
                notFound = "None yet. They glow in hidden corners of every room." },
            new InventoryPanel.Item { name = "Flywheel", kind = InventoryPanel.Kind.QuestItem, id = "R1_Part_Flywheel",
                icon = KitSprite("UI_Icon_Flywheel"),
                description = "Machine part. A heavy wheel: once it spins it is hard to stop, so it keeps the engine turning.",
                notFound = "A machine part is still hidden in the Shattered Grounds." },
            new InventoryPanel.Item { name = "Counterweight", kind = InventoryPanel.Kind.QuestItem, id = "R1_Part_Counterweight",
                icon = KitSprite("UI_Icon_Weight"),
                description = "Machine part. A block of dense iron that balances the engine's moving parts.",
                notFound = "A machine part is still hidden in the Shattered Grounds." },
            new InventoryPanel.Item { name = "Bearing", kind = InventoryPanel.Kind.QuestItem, id = "R1_Part_Bearing",
                icon = KitSprite("UI_Icon_Bearing"),
                description = "Machine part. Rolling balls let the axle turn with very little friction.",
                notFound = "A machine part is still hidden in the Shattered Grounds." },
            new InventoryPanel.Item { name = "The Great Shard", kind = InventoryPanel.Kind.SaveEvent, id = "region1_complete",
                icon = KitSprite("UI_Icon_GreatShard"),
                description = "Healed and free again. Its light shines over Alderbrook.",
                notFound = "Still bound deep in the Heart of the Forest." },
        };

        RectTransform root = MenuUIBuilder.Fullscreen(canvas, "InventoryPanel", new Color(0f, 0f, 0f, 0.55f));
        RectTransform card = MenuUIBuilder.Card(root, "Card", Vector2.zero, new Vector2(1180f, 860f), "UI_Page");
        MenuUIBuilder.Text(card, "Heading", "Inventory", 54f, MenuUIBuilder.Green, new Vector2(0f, 380f), new Vector2(600f, 70f));
        MenuUIBuilder.Text(card, "Collectibles", "COLLECTIBLES", 26f, MenuUIBuilder.Green, new Vector2(0f, 318f), new Vector2(1060f, 34f), TextAlignmentOptions.Left);
        MenuUIBuilder.Text(card, "Key Items", "KEY ITEMS", 26f, MenuUIBuilder.Green, new Vector2(0f, 178f), new Vector2(1060f, 34f), TextAlignmentOptions.Left);

        float[] rowY = { 250f, 108f, 4f, -100f, -204f };
        InventoryPanel.Row[] rows = new InventoryPanel.Row[rowY.Length];
        for (int i = 0; i < rowY.Length; i++) rows[i] = ItemRow(card, $"Item {i + 1}", rowY[i]);

        TMP_Text empty = MenuUIBuilder.Text(card, "Empty", "Your satchel is empty. Motion Shards and machine parts you find will appear here.",
            26f, InkSoft, new Vector2(0f, -290f), new Vector2(1060f, 40f));
        Button close = MenuUIBuilder.Button(card, "Close", "Close", new Vector2(0f, -375f), 260f);

        InventoryPanel panel = root.gameObject.AddComponent<InventoryPanel>();
        panel.EditorSetup(map, items, rows, empty, close);
        root.gameObject.SetActive(false);
        return panel;
    }

    // One row: a note card with the icon (72 px), name, one or two lines of description, and a count on the right.
    private static InventoryPanel.Row ItemRow(RectTransform card, string name, float y)
    {
        RectTransform row = MenuUIBuilder.Card(card, name, new Vector2(0f, y), new Vector2(1060f, 98f));
        RectTransform iconRt = MenuUIBuilder.Rect(row, "Icon", new Vector2(-470f, 0f), new Vector2(72f, 72f));
        Image icon = iconRt.gameObject.AddComponent<Image>();
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        TMP_Text title = MenuUIBuilder.Text(row, "Name", "", 32f, MenuUIBuilder.Ink, new Vector2(-30f, 22f), new Vector2(800f, 38f), TextAlignmentOptions.Left);
        TMP_Text detail = MenuUIBuilder.Text(row, "Detail", "", 22f, InkSoft, new Vector2(-30f, -16f), new Vector2(800f, 50f), TextAlignmentOptions.TopLeft);
        detail.textWrappingMode = TextWrappingModes.Normal;
        TMP_Text count = MenuUIBuilder.Text(row, "Count", "", 38f, MenuUIBuilder.Green, new Vector2(445f, 0f), new Vector2(120f, 50f), TextAlignmentOptions.Right);
        return new InventoryPanel.Row { icon = icon, name = title, detail = detail, count = count };
    }
}

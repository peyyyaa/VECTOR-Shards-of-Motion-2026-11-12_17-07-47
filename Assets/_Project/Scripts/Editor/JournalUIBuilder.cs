using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the Motion Journal (JournalPanel) inside UI_Canvas; called by UIPrefabBuilder (Tools > Shards of Motion >
/// Create UI Prefabs). Layout, in canvas pixels at the 1920 x 1080 reference (pixel art at 2x: 1 art px = 2 px):
///
///   Dim          full screen, warm dark overlay over the paused game (blocks clicks to the HUD behind).
///   Book         1720 x 880, centred: shadow, side tabs (tucked under the cover), green cover, page-edge block,
///                two torn-edged pages, spiral rings, the title ribbon across the spine, a close button.
///     Left page  Wren's field note (handwritten), "Field sketch" heading + the hand-drawn force diagram / room sketch,
///                caption, P1 and P2 margin comments (round badges, offset like scribbles).
///     Right page Big Idea on a curled note, "Wren's notes" + notes + a margin doodle, Look Closer on a darker torn
///                scrap, the fun fact as a handwritten aside with a star.
///     Footer     (under the book) hold-to-close hint, page dots, the players' Interact keys + "Next page".
/// Art: JournalArt (Humble Paper UI pieces) and the existing UI kit (player icons, arrow, shadow).
/// Text: Jersey 10 for printed parts; Caveat (handwriting) for Wren's scribbles.
/// </summary>
public static class JournalUIBuilder
{
    private const string Kit = "Assets/_Project/Art/Sprites/UI";
    private const string JerseyFont = "Assets/_Project/Art/Fonts/Jersey10 SDF.asset";

    private static readonly Color32 Ink = new Color32(34, 40, 40, 255), Teal = new Color32(13, 112, 86, 255);
    private static readonly Color32 Soft = new Color32(92, 88, 78, 255), Graphite = new Color32(72, 64, 56, 255);
    private static readonly Color32 CreamText = new Color32(236, 221, 192, 255), ScrapInk = new Color32(96, 70, 36, 255);
    private static readonly Color32 P1Color = new Color32(196, 100, 28, 255), P2Color = new Color32(32, 128, 150, 255);

    private const float BookW = 1720f, BookH = 880f;           // 860 x 440 art px
    private const float FooterY = -BookH * 0.5f - 32f;
    private const float PromptRight = 840f;

    private const float Margin = -372f;                         // left edge of text on both pages (page = 824 wide)

    private static TMP_FontAsset jersey, hand, blackletter;

    public static JournalPanel Build(Transform canvas)
    {
        JournalArt.Ensure();
        jersey = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(JerseyFont);
        hand = JournalArt.EnsureHandFont();
        blackletter = JournalArt.EnsureTitleFont();

        RectTransform root = NewRect(canvas, "JournalPanel");
        Stretch(root);
        CanvasGroup group = root.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = true;   // close button and tabs are clickable; the dim blocks clicks to whatever is behind
        group.interactable = true;

        RectTransform dim = NewRect(root, "Dim");
        Stretch(dim);
        Image dimImage = dim.gameObject.AddComponent<Image>();
        dimImage.color = new Color32(26, 17, 10, 178);

        RectTransform book = NewRect(root, "Book");
        book.sizeDelta = new Vector2(BookW, BookH);
        book.anchoredPosition = new Vector2(0f, -6f);

        Image shadow = Img(book, "Shadow", Kit + "/UI_Shadow", new Vector2(10f, -22f), new Vector2(BookW + 30f, BookH + 30f));
        shadow.color = new Color(0f, 0f, 0f, 0.8f);

        // Side tabs, drawn before the cover so they tuck under it. Notes (this book) is selected; the rest open screens.
        (string name, Sprite icon, int scale)[] tabDefs =
        {
            ("Notes", JournalArt.Get("J_IconBook"), 2), ("Quests", JournalArt.Get("J_IconCheck"), 3), ("Items", JournalArt.Get("J_Star"), 2),
            ("Map", AssetDatabase.LoadAssetAtPath<Sprite>(Kit + "/UI_Icon_Map.png"), 0), ("Settings", JournalArt.Get("J_IconGear"), 3),
        };
        Button[] tabButtons = new Button[4];
        RectTransform[] tabRects = new RectTransform[5];
        for (int i = 0; i < tabDefs.Length; i++)
        {
            bool selected = i == 0;
            float left = BookW * 0.5f - 28f + (selected ? 24f : 0f), y = 308f - 76f * i;
            Image tab = Img(book, "Tab_" + tabDefs[i].name, JournalArt.Get(selected ? "J_TabOn" : "J_Tab"), new Vector2(left + 32f, y));
            tabRects[i] = tab.rectTransform;
            if (!selected) tab.color = new Color(0.9f, 0.9f, 0.9f);
            Sprite icon = tabDefs[i].icon;
            if (icon != null)
            {
                Vector2 size = tabDefs[i].scale > 0 ? icon.rect.size * tabDefs[i].scale : new Vector2(24f, 24f);
                Image ic = Img(tab.rectTransform, "Icon", icon, new Vector2(12f, 0f), size);
                if (!selected) ic.color = new Color(0.9f, 0.9f, 0.9f);
            }
            if (selected) continue;
            tab.raycastTarget = true;
            Button b = tab.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            tabButtons[i - 1] = b;
        }

        Image cover = Img(book, "Cover", JournalArt.Get("J_Cover"), Vector2.zero, new Vector2(BookW, BookH));
        cover.type = Image.Type.Sliced;
        cover.pixelsPerUnitMultiplier = 1f;
        Img(book, "PageEdges", JournalArt.Get("J_PageEdges"), new Vector2(0f, -421f));

        // Pages (sprites include the darker sheet beneath, pivot top-left).
        Image pageL = Img(book, "Page_Left", JournalArt.Get("J_PageL"), Vector2.zero);
        pageL.rectTransform.pivot = new Vector2(0f, 1f);
        pageL.rectTransform.anchoredPosition = new Vector2(-838f, 418f);
        Image pageR = Img(book, "Page_Right", JournalArt.Get("J_PageR"), Vector2.zero);
        pageR.rectTransform.pivot = new Vector2(0f, 1f);
        pageR.rectTransform.anchoredPosition = new Vector2(14f, 418f);

        Vector2 pageSize = new Vector2(JournalArt.PageW * 2f, JournalArt.PageH * 2f);
        RectTransform lc = NewRect(book, "Left_Content");
        lc.sizeDelta = pageSize;
        lc.anchoredPosition = new Vector2(-426f, 5f);
        CanvasGroup leftGroup = lc.gameObject.AddComponent<CanvasGroup>();
        leftGroup.blocksRaycasts = false;
        RectTransform rc = NewRect(book, "Right_Content");
        rc.sizeDelta = pageSize;
        rc.anchoredPosition = new Vector2(426f, 5f);
        CanvasGroup rightGroup = rc.gameObject.AddComponent<CanvasGroup>();
        rightGroup.blocksRaycasts = false;

        // ---------------- left page
        TMP_Text fieldNote = Hand(lc, "FieldNote", 34f, Graphite, new Vector2(-268f, 362f), new Vector2(560f, 50f), TextAlignmentOptions.Left, 4f);
        fieldNote.rectTransform.pivot = new Vector2(0f, 0.5f);

        RectTransform sketchSection = NewRect(lc, "FieldSketch");
        Heading(sketchSection, "Field sketch", 322f);
        RectTransform area = NewRect(sketchSection, "Diagram");
        area.anchoredPosition = new Vector2(0f, 48f);
        area.sizeDelta = new Vector2(760f, 420f);
        ForceDiagramView diagram = area.gameObject.AddComponent<ForceDiagramView>();
        diagram.EditorSetup(hand);
        RectTransform sketchRt = NewRect(sketchSection, "RoomSketch"); // Wren's room sketches (300 x 170 px), at exactly 2x
        sketchRt.anchoredPosition = new Vector2(0f, 48f);
        sketchRt.sizeDelta = new Vector2(600f, 340f);
        Image sketch = sketchRt.gameObject.AddComponent<Image>();
        sketch.raycastTarget = false;
        sketch.preserveAspect = true;
        sketchRt.gameObject.SetActive(false);

        TMP_Text caption = Txt(lc, "Caption", 24f, Soft, Vector2.zero, new Vector2(744f, 60f), TextAlignmentOptions.TopLeft, 18f,
            new Vector2(0f, 1f), new Vector2(Margin, -178f));

        RectTransform p1Row = NewRect(lc, "Margin_P1");
        TMP_Text marginP1 = MarginRow(p1Row, "UI_Icon_Burst", P1Color, new Vector2(Margin + 32f, -284f), 690f);
        RectTransform p2Row = NewRect(lc, "Margin_P2");
        TMP_Text marginP2 = MarginRow(p2Row, "UI_Icon_Tether", P2Color, new Vector2(Margin + 32f, -350f), 690f);

        // ---------------- right page
        Image ideaCard = Img(rc, "BigIdea", JournalArt.Get("J_BigIdea"), new Vector2(0f, 290f));
        Txt(ideaCard.rectTransform, "Heading", 20f, Teal, Vector2.zero, new Vector2(300f, 24f), TextAlignmentOptions.TopLeft, 0f, new Vector2(0f, 1f), new Vector2(-232f, 41f)).text = "BIG IDEA";
        TMP_Text bigIdea = Txt(ideaCard.rectTransform, "Text", 26f, Ink, Vector2.zero, new Vector2(480f, 84f), TextAlignmentOptions.TopLeft, 18f, new Vector2(0f, 1f), new Vector2(-232f, 15f));

        Heading(rc, "Wren's notes", 166f);
        TMP_Text notes = Txt(rc, "Notes", 26f, Ink, Vector2.zero, new Vector2(570f, 210f), TextAlignmentOptions.TopLeft, 19f, new Vector2(0f, 1f), new Vector2(Margin, 112f));

        RectTransform doodleRt = NewRect(rc, "Doodle");
        doodleRt.anchoredPosition = new Vector2(296f, 10f);
        doodleRt.sizeDelta = new Vector2(180f, 220f);
        RectTransform doodleLines = NewRect(doodleRt, "Lines");
        Stretch(doodleLines);
        SketchGraphic doodleSketch = doodleLines.gameObject.AddComponent<SketchGraphic>();
        doodleSketch.raycastTarget = false;
        TMP_Text doodleNote = Hand(doodleRt, "Caption", 24f, Soft, new Vector2(0f, -100f), new Vector2(220f, 40f), TextAlignmentOptions.Center, -4f);
        JournalDoodle doodle = doodleRt.gameObject.AddComponent<JournalDoodle>();
        doodle.EditorSetup(doodleSketch, doodleNote);

        Image scrap = Img(rc, "LookCloser", JournalArt.Get("J_Scrap"), new Vector2(0f, -200f));
        TMP_Text lookCloser = Txt(scrap.rectTransform, "Text", 22f, Ink, Vector2.zero, new Vector2(716f, 156f), TextAlignmentOptions.MidlineLeft, 15f,
            new Vector2(0f, 0.5f), new Vector2(Margin + 14f, 2f));

        RectTransform funRow = NewRect(rc, "FunFact");
        Img(funRow, "Star", JournalArt.Get("J_Star"), new Vector2(Margin + 16f, -340f));
        TMP_Text funFact = Hand(funRow, "Text", 28f, Soft, new Vector2(Margin + 42f, -342f), new Vector2(700f, 70f), TextAlignmentOptions.MidlineLeft, -1.5f);
        funFact.rectTransform.pivot = new Vector2(0f, 0.5f);
        funFact.textWrappingMode = TextWrappingModes.Normal;
        funFact.enableAutoSizing = true;
        funFact.fontSizeMax = 28f;
        funFact.fontSizeMin = 20f;
        funFact.lineSpacing = -18f;

        // ---------------- turning page, rings, title, close
        Image flapImg = Img(book, "TurningPage", JournalArt.Get("J_PageFlap"), new Vector2(14f, 5f));
        RectTransform flap = flapImg.rectTransform;
        flap.pivot = new Vector2(0f, 0.5f);
        flap.gameObject.SetActive(false);

        for (int i = 0; i < 10; i++) Img(book, "Ring", JournalArt.Get("J_Ring"), new Vector2(0f, 358f - 80f * i));

        Img(book, "Ribbon", JournalArt.Get("J_Ribbon"), new Vector2(0f, 408f));
        TMP_Text title = Txt(book, "Title", 38f, Ink, new Vector2(0f, 446f), new Vector2(460f, 56f), TextAlignmentOptions.Center, 24f);
        if (blackletter != null) title.font = blackletter;

        Image closeBg = Img(book, "Close", JournalArt.Get("J_CloseBg"), new Vector2(848f, 436f));
        closeBg.raycastTarget = true;
        Img(closeBg.rectTransform, "X", JournalArt.Get("J_CloseX"), Vector2.zero);
        Button close = closeBg.gameObject.AddComponent<Button>();
        close.navigation = new Navigation { mode = Navigation.Mode.None };
        ColorBlock cb = close.colors;
        cb.highlightedColor = new Color(1f, 0.92f, 0.8f);
        cb.pressedColor = new Color(0.8f, 0.74f, 0.66f);
        close.colors = cb;

        // Tab name labels: separate objects drawn above the book (a tab's own child would sit under the cover).
        for (int i = 1; i < tabDefs.Length; i++)
        {
            Image label = Img(book, "TabLabel_" + tabDefs[i].name, JournalArt.Get("J_TipLabel"),
                new Vector2(BookW * 0.5f - 28f - 8f - 82f, tabRects[i].anchoredPosition.y));
            Txt(label.rectTransform, "Text", 24f, Ink, new Vector2(-1f, 2f), new Vector2(150f, 40f), TextAlignmentOptions.Center).text = tabDefs[i].name;
            label.gameObject.SetActive(false);
            tabButtons[i - 1].gameObject.AddComponent<JournalTab>().EditorSetup(label.gameObject);
        }

        // ---------------- footer under the book:  hold to close        • o o        [E] [Enter]  Next page ▸
        TMP_Text hint = Txt(book, "HoldHint", 22f, CreamText, Vector2.zero, new Vector2(220f, 30f), TextAlignmentOptions.Left, 0f,
            new Vector2(0f, 0.5f), new Vector2(-BookW * 0.5f + 20f, FooterY));
        hint.text = "hold to close";
        Image fill = Img(hint.rectTransform, "HoldFill", Kit + "/UI_ArrowShaft", Vector2.zero, new Vector2(150f, 6f));
        fill.rectTransform.pivot = new Vector2(0f, 0.5f);
        fill.rectTransform.anchorMin = fill.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        fill.rectTransform.anchoredPosition = new Vector2(0f, -18f);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = 0f;
        fill.color = new Color32(214, 96, 70, 255);
        fill.enabled = false;

        Image[] dots = new Image[6];
        for (int i = 0; i < dots.Length; i++) dots[i] = Img(book, "Dot", JournalArt.Get("J_DotOff"), new Vector2(-90f + i * 36f, FooterY));

        RectTransform[] badges = new RectTransform[2];
        TMP_Text[] keys = new TMP_Text[2];
        for (int i = 0; i < 2; i++)
        {
            Image key = Img(book, "Key_P" + (i + 1), JournalArt.Get("J_Key"), Vector2.zero, new Vector2(52f, 44f));
            key.type = Image.Type.Sliced;
            badges[i] = key.rectTransform;
            badges[i].pivot = new Vector2(1f, 0.5f);
            badges[i].anchoredPosition = new Vector2(PromptRight - 150f - i * 60f, FooterY);
            keys[i] = Txt(badges[i], "Key", 26f, i == 0 ? P1Color : P2Color, Vector2.zero, new Vector2(52f, 40f), TextAlignmentOptions.Center);
            keys[i].enableAutoSizing = false;
            keys[i].textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(keys[i].rectTransform);
            keys[i].rectTransform.offsetMin = new Vector2(0f, 4f); // sit on the key cap, above its darker bottom edge
        }
        TMP_Text prompt = Txt(book, "Prompt", 28f, CreamText, Vector2.zero, new Vector2(140f, 36f), TextAlignmentOptions.Right, 0f,
            new Vector2(1f, 0.5f), new Vector2(PromptRight - 30f, FooterY));
        prompt.enableAutoSizing = false;
        prompt.textWrappingMode = TextWrappingModes.NoWrap;
        Image arrow = Img(book, "PromptArrow", Kit + "/UI_ArrowHead", new Vector2(PromptRight - 10f, FooterY), new Vector2(18f, 18f));
        arrow.color = CreamText;

        JournalPanel panel = root.gameObject.AddComponent<JournalPanel>();
        panel.EditorSetupText(title, fieldNote, bigIdea, notes, lookCloser, funFact, marginP1, marginP2, caption);
        panel.EditorSetupSections(ideaCard.gameObject, scrap.gameObject, funRow.gameObject, p1Row.gameObject, p2Row.gameObject,
            sketchSection.gameObject, diagram, sketch, doodle);
        panel.EditorSetupBook(group, book, leftGroup, rightGroup, flap, close, tabButtons);
        panel.EditorSetupBar(dots, JournalArt.Get("J_DotOn"), JournalArt.Get("J_DotOff"), badges, keys, prompt, arrow.gameObject, hint, fill, PromptRight);
        return panel;
    }

    /// <summary>Lets the journal's side tabs open the HUD menu bar's screens (built after the journal).</summary>
    public static void ConnectMenu(JournalPanel panel, HudMenuBar menu) => panel.EditorSetupMenu(menu);

    // A page heading in blackletter (UnifrakturCook), centred, with the pack's small divider under it.
    private static void Heading(RectTransform parent, string text, float y)
    {
        TMP_Text t = Txt(parent, "Heading", 46f, Teal, new Vector2(0f, y), new Vector2(520f, 62f), TextAlignmentOptions.Center);
        if (blackletter != null) t.font = blackletter;
        t.text = text;
        Img(parent, "Divider", JournalArt.Get("J_Divider"), new Vector2(0f, y - 36f));
    }

    // A player's margin comment: round badge with their ability icon, then the line in their colour.
    private static TMP_Text MarginRow(RectTransform row, string icon, Color32 color, Vector2 badgePos, float width)
    {
        Img(row, "Badge", JournalArt.Get("J_Badge"), badgePos);
        Img(row, "Icon", Kit + "/" + icon, badgePos, new Vector2(48f, 48f));
        TMP_Text t = Txt(row, "Text", 26f, color, Vector2.zero, new Vector2(width, 40f), TextAlignmentOptions.Left, 18f,
            new Vector2(0f, 0.5f), badgePos + new Vector2(44f, 0f));
        return t;
    }

    // ------------------------------------------------------------------ helpers

    private static Image Img(RectTransform parent, string name, string spritePath, Vector2 pos, Vector2 size)
        => Img(parent, name, AssetDatabase.LoadAssetAtPath<Sprite>(spritePath + ".png"), pos, size);

    /// <summary>An image at its native size (sprite pixels x 2 at 50 PPU) unless a size is given.</summary>
    private static Image Img(RectTransform parent, string name, Sprite sprite, Vector2 pos, Vector2? size = null)
    {
        RectTransform rt = NewRect(parent, name);
        rt.anchoredPosition = pos;
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
        if (size.HasValue) rt.sizeDelta = size.Value;
        else if (sprite != null) img.SetNativeSize();
        return img;
    }

    private static TMP_Text Txt(RectTransform parent, string name, float size, Color32 color, Vector2 pos, Vector2 box,
        TextAlignmentOptions align, float minSize = 0f, Vector2? pivot = null, Vector2? pivotPos = null)
    {
        RectTransform rt = NewRect(parent, name);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (jersey != null) t.font = jersey;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        rt.sizeDelta = box;
        if (pivot.HasValue) rt.pivot = pivot.Value;
        rt.anchoredPosition = pivotPos ?? pos;
        if (minSize > 0f) { t.enableAutoSizing = true; t.fontSizeMax = size; t.fontSizeMin = minSize; } // long entries shrink to fit
        return t;
    }

    private static TMP_Text Hand(RectTransform parent, string name, float size, Color32 color, Vector2 pos, Vector2 box, TextAlignmentOptions align, float angle)
    {
        RectTransform rt = NewRect(parent, name);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (hand != null) t.font = hand;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        rt.sizeDelta = box;
        rt.anchoredPosition = pos;
        rt.localRotation = Quaternion.Euler(0f, 0f, angle);
        return t;
    }

    private static RectTransform NewRect(Transform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}

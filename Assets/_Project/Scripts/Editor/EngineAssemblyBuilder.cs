using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the Momentum Engine assembly screen (EngineAssemblyPanel) into UI_Canvas, in the menus' style (like Pause,
/// Settings and the Village Fund: framed paper card, blackletter title ribbon, warm dim; PaperMenuBuilder.FramedCard):
/// the empty engine as a 4x blueprint (Engine_Base) with faint marks where the parts go, a tray with the three parts
/// (bearing, flywheel, counterweight from the parts sheet), two ring cursors (P1 orange, P2 teal), a hint line and the
/// controls as key caps. The blueprint lies on a flat drafting mat; the tray is three cream slots under "Parts".
/// Guide (one step at a time): slot glow and locks, a gold target ring with a tag, 1/2 - 2/2 chips on heavy parts, a prompt
/// next to each cursor, the checklist as one row. Cursors are the players' head badges (HudArt.HeadBadge, cut from their
/// idle sprites) with a mitt at the grab point, a sweat drop and sparkles. Art: HudArt.
/// Socket positions come from EngineArtTool (the art's wheel centre and hook), so they line up with the drawing.
/// Called by UIPrefabBuilder (Create UI Prefabs). Needs Room 8 > 0. Import Engine Art first; without the art it builds
/// nothing and the engine installs its parts directly.
/// </summary>
public static class EngineAssemblyBuilder
{
    private const float Scale = 4f;                                   // blueprint pixels per art pixel
    private static readonly Vector2 BlueprintCentre = new Vector2(-230f, -10f); // a little low: clear of the title ribbon
    private static readonly Color32 InkSoft = new Color32(107, 74, 46, 255);
    private static readonly Color32 P1 = new Color32(232, 137, 58, 255), P2 = new Color32(73, 194, 208, 255);
    private static readonly Color Mark = new Color(0.29f, 0.18f, 0.11f, 0.3f);

    public static EngineAssemblyPanel Build(Transform canvas)
    {
        Sprite baseSprite = EngineArtTool.Load("Engine_Base"), loaded = EngineArtTool.Load("Engine_Base_Loaded"),
               wheel = EngineArtTool.Load("Engine_Wheel"), flywheel = EngineArtTool.Load("Part_Flywheel"),
               bearing = EngineArtTool.Load("Part_Bearing"), weight = EngineArtTool.Load("Part_Counterweight"),
               ring = EngineArtTool.Load("Cursor_Ring");
        if (baseSprite == null || loaded == null || wheel == null || flywheel == null || bearing == null || weight == null || ring == null)
        {
            Debug.LogWarning("Engine assembly screen: engine art not found (Room 8 > 0. Import Engine Art). Skipped: the engine will install its parts directly.");
            return null;
        }

        RectTransform root = MenuUIBuilder.Fullscreen(canvas, "EngineAssemblyPanel", PaperMenuBuilder.MenuDim);
        RectTransform card = PaperMenuBuilder.FramedCard(root, JournalArt.EnginePanelW, JournalArt.EnginePanelH, "M_PanelEngine", "Rebuild the Engine");
        MenuTheme theme = PaperMenuBuilder.EnsureTheme();
        // Bottom: the numbered checklist under the blueprint, hints under the tray, the controls along the very bottom.
        HudArt.Ensure();
        TMP_Text steps = MenuUIBuilder.Text(card, "Steps", "", 27f, MenuUIBuilder.Ink, new Vector2(-230f, -372f), new Vector2(860f, 40f),
            TextAlignmentOptions.Center); // one row: 1 Bearing -> 2 Flywheel -> 3 Counterweight
        TMP_Text hint = MenuUIBuilder.Text(card, "Hint", "", 21f, MenuUIBuilder.Ink, new Vector2(470f, -385f), new Vector2(420f, 110f));
        TMP_Text controls = MenuUIBuilder.Text(card, "Controls", "", 22f, InkSoft, new Vector2(0f, -452f), new Vector2(1380f, 34f));
        TMP_Text[] keys = ControlRow(card, -452f); // under the steps, above the frame's bottom edge

        RectTransform board = MenuUIBuilder.Rect(card, "Board", Vector2.zero, new Vector2(1440f, 880f));

        // Blueprint: the empty engine at 4x on a flat drafting mat (shadow paper, see-through).
        Vector2 size = new Vector2(baseSprite.rect.width, baseSprite.rect.height) * Scale;
        Img(board, "Blueprint_Mat", null, BlueprintCentre, size + new Vector2(60f, 50f), new Color32(186, 160, 118, 70));
        Image blueprint = Img(board, "Blueprint", baseSprite, BlueprintCentre, size, Color.white);
        Vector2 basePivot = BlueprintCentre + new Vector2(0f, -size.y * 0.5f);
        Vector2 hub = basePivot + EngineArtTool.FromBase(EngineArtTool.WheelCX, EngineArtTool.WheelCY) * Scale;
        Vector2 hook = basePivot + EngineArtTool.FromBase(EngineArtTool.WeightCX, EngineArtTool.WeightCY) * Scale;
        Vector2 wheelSize = new Vector2(wheel.rect.width, wheel.rect.height) * Scale, hubSize = new Vector2(112f, 112f), weightSize = new Vector2(120f, 120f);

        // Socket marks (faint outlines of what goes where).
        Image markWheel = Img(board, "Socket_Flywheel", wheel, hub, wheelSize, Mark);
        Image markBearing = Img(board, "Socket_Bearing", bearing, hub, hubSize, Mark);
        Image markWeight = Img(board, "Socket_Counterweight", weight, hook, weightSize, Mark);

        // Tray: "Parts" and three cream slots (the menus' block), each part sitting in its slot.
        Vector2[] slots = { new Vector2(470f, 190f), new Vector2(470f, -10f), new Vector2(470f, -210f) }; // 200 apart: slot (162) + label
        Vector2 traySize = new Vector2(150f, 150f);
        MenuUIBuilder.Text(board, "Tray_Heading", "Parts", 32f, theme.accentText, new Vector2(470f, 306f), new Vector2(300f, 40f));
        Image[] slotImages = new Image[slots.Length];
        GameObject[] locks = new GameObject[slots.Length];
        for (int i = 0; i < slots.Length; i++)
        {
            Image s = Img(board, "Slot_" + (i + 1), JournalArt.Get("M_BlockCream"), slots[i], traySize + new Vector2(12f, 12f), Color.white);
            s.type = Image.Type.Sliced;
            s.preserveAspect = false;
            slotImages[i] = s;
            locks[i] = Img(board, "Lock_" + (i + 1), HudArt.Get("Hud_Lock"), slots[i] + new Vector2(70f, 70f), new Vector2(27f, 33f), Color.white).gameObject;
        }
        string[] trayLabels = { "Bearing · light: one of you", "Flywheel · heavy: both of you", "Counterweight · heavy: both of you" };
        for (int i = 0; i < 3; i++)
            MenuUIBuilder.Text(board, "Label_" + (i + 1), trayLabels[i], 20f, InkSoft, slots[i] + new Vector2(0f, -94f), new Vector2(320f, 26f));

        EngineAssemblyPanel.Part pBearing = new EngineAssemblyPanel.Part
        {
            name = "bearing", step = "Pick up the bearing and drop it on the glowing ring, in the centre of the engine.", heavy = false, trayPosition = slots[0], socketPosition = hub,
            fittedSprite = bearing, fittedSize = hubSize, socketMark = markBearing,
            fittedHint = "Bearing in! Its steel balls roll instead of rubbing, so the flywheel will lose very little momentum to friction.",
        };
        EngineAssemblyPanel.Part pFlywheel = new EngineAssemblyPanel.Part
        {
            name = "flywheel", step = "The flywheel is heavy: grab it together and drop it over the bearing.", heavy = true, trayPosition = slots[1], socketPosition = hub,
            fittedSprite = wheel, fittedSize = wheelSize, socketMark = markWheel, requires = 0,
            requiresHint = "The flywheel grinds on the bare axle: far too much friction. Fit the bearing first.",
            fittedHint = "Flywheel on! A heavy spinning wheel can store a lot of momentum.",
        };
        EngineAssemblyPanel.Part pWeight = new EngineAssemblyPanel.Part
        {
            name = "counterweight", step = "Last one, also heavy: carry the counterweight together to the hook, top right.", heavy = true, trayPosition = slots[2], socketPosition = hook,
            blueprintAfter = loaded, socketMark = markWeight,
            fittedHint = "Counterweight hung. Its weight, W = m·g = 3 kg × 29.43 N/kg = 88.3 N, will pull the lift.",
        };
        // The ring where the current part goes, and its tag (under the parts, over the blueprint).
        Image target = Img(board, "Target_Ring", HudArt.Get("Hud_TargetRing"), hub, new Vector2(150f, 150f), Color.white);
        target.preserveAspect = false;
        TMP_Text targetTag = MenuUIBuilder.Text(board, "Target_Tag", "", 24f, new Color32(162, 96, 41, 255), hub, new Vector2(320f, 30f));

        (EngineAssemblyPanel.Part part, Sprite sprite)[] all = { (pBearing, bearing), (pFlywheel, flywheel), (pWeight, weight) };
        foreach ((EngineAssemblyPanel.Part part, Sprite sprite) in all)
        {
            part.image = Img(board, "Part_" + char.ToUpper(part.name[0]) + part.name.Substring(1), sprite, part.trayPosition, traySize, Color.white);
            part.rect = part.image.rectTransform;
        }

        // 1/2 - 2/2 chips (one per part; only heavy ones use theirs).
        Image[] chips = new Image[3];
        TMP_Text[] chipTexts = new TMP_Text[3];
        for (int i = 0; i < 3; i++)
        {
            chips[i] = Img(board, "Lift_Chip_" + (i + 1), HudArt.Get("Hud_KeyCap"), Vector2.zero, new Vector2(70f, 34f), Color.white);
            chips[i].type = Image.Type.Sliced;
            chips[i].preserveAspect = false;
            chipTexts[i] = MenuUIBuilder.Text(chips[i].rectTransform, "Count", "1/2", 24f, new Color32(255, 251, 240, 255), new Vector2(0f, 2f), new Vector2(70f, 34f));
            chips[i].gameObject.SetActive(false);
        }

        // Cursors: the players' heads.
        RectTransform c1 = Cursor(board, "Cursor_P1", "P1", P1, out RectTransform h1, out GameObject s1, out RectTransform k1);
        RectTransform c2 = Cursor(board, "Cursor_P2", "P2", P2, out RectTransform h2, out GameObject s2, out RectTransform k2);

        // Prompts next to the cursors ("[E] Grab").
        Image[] prompts = new Image[2];
        TMP_Text[] promptTexts = new TMP_Text[2];
        for (int i = 0; i < 2; i++)
        {
            prompts[i] = Img(board, $"Prompt_P{i + 1}", HudArt.Get("Hud_KeyCap"), Vector2.zero, new Vector2(120f, 36f), Color.white);
            prompts[i].type = Image.Type.Sliced;
            prompts[i].preserveAspect = false;
            prompts[i].rectTransform.pivot = new Vector2(0f, 0f);
            Image edge = Img(prompts[i].rectTransform, "Player_Edge", null, new Vector2(0f, 0f), new Vector2(4f, 26f), i == 0 ? P1 : P2);
            edge.rectTransform.anchorMin = edge.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            edge.rectTransform.anchoredPosition = new Vector2(6f, 2f);
            promptTexts[i] = MenuUIBuilder.Text(prompts[i].rectTransform, "Label", "", 22f, new Color32(42, 30, 24, 255), Vector2.zero, Vector2.zero);
            RectTransform pr = promptTexts[i].rectTransform;
            pr.anchorMin = Vector2.zero; pr.anchorMax = Vector2.one; pr.offsetMin = new Vector2(12f, 5f); pr.offsetMax = new Vector2(-4f, 0f);
            promptTexts[i].textWrappingMode = TextWrappingModes.NoWrap;
            prompts[i].gameObject.SetActive(false);
        }

        EngineAssemblyPanel panel = root.gameObject.AddComponent<EngineAssemblyPanel>();
        panel.EditorSetup(board, blueprint, new[] { pBearing, pFlywheel, pWeight }, new[] { c1, c2 }, hint, controls, steps, new Vector2(700f, 400f));
        panel.EditorSetupControlKeys(keys);
        panel.EditorSetupGuide(slotImages, locks, target, targetTag, chips, chipTexts, prompts, promptTexts, true);
        panel.EditorSetupHeads(new[] { h1, h2 }, new[] { s1, s2 }, new[] { k1, k2 });
        root.gameObject.SetActive(false);
        return panel;
    }

    private static Image Img(RectTransform parent, string name, Sprite sprite, Vector2 pos, Vector2 size, Color color)
    {
        RectTransform rt = MenuUIBuilder.Rect(parent, name, pos, size);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    // The controls along the card's bottom: [P1 · key] grab / drop   [P2 · key] grab / drop   [Esc / B] step away.
    // The players' keys are filled in when the screen opens (EngineAssemblyPanel); caps are wide enough for "Right Ctrl".
    private static TMP_Text[] ControlRow(RectTransform card, float y)
    {
        RectTransform row = MenuUIBuilder.Rect(card, "Control Keys", new Vector2(0f, y), new Vector2(1300f, 44f));
        TMP_Text[] keys = new TMP_Text[2];
        (string who, Color32 colour, float x)[] players = { ("P1", P1, -520f), ("P2", P2, -110f) };
        for (int i = 0; i < 2; i++)
        {
            TMP_Text who = MenuUIBuilder.Text(row, players[i].who, players[i].who, 26f, players[i].colour, new Vector2(players[i].x - 112f, 2f), new Vector2(50f, 36f));
            who.fontStyle = FontStyles.Bold;
            keys[i] = PaperMenuBuilder.KeyCap(row, "Key " + players[i].who, new Vector2(players[i].x, 0f), new Vector2(150f, 40f));
            MenuUIBuilder.Text(row, "Grab " + players[i].who, "grab / drop", 24f, InkSoft, new Vector2(players[i].x + 160f, 2f), new Vector2(160f, 36f),
                TextAlignmentOptions.Left);
        }
        TMP_Text esc = PaperMenuBuilder.KeyCap(row, "Key Esc", new Vector2(340f, 0f), new Vector2(120f, 40f));
        esc.text = "Esc / B";
        MenuUIBuilder.Text(row, "Step Away", "step away", 24f, InkSoft, new Vector2(490f, 2f), new Vector2(160f, 36f), TextAlignmentOptions.Left);
        return keys;
    }

    // A player's cursor: the mitt (a dot in their colour) is the grab point; their head badge sits up and to the left of it,
    // with a sweat drop (straining alone) and three sparkles (a part fits) that EngineAssemblyPanel shows and animates.
    private static RectTransform Cursor(RectTransform board, string name, string who, Color32 color, out RectTransform head, out GameObject sweat,
        out RectTransform sparkles)
    {
        RectTransform root = MenuUIBuilder.Rect(board, name, Vector2.zero, new Vector2(64f, 64f));
        Img(root, "Mitt", HudArt.Get("Hud_MapDot"), Vector2.zero, new Vector2(21f, 21f), color);
        Image face = Img(root, "Head", HudArt.HeadBadge(who, color), new Vector2(-30f, 36f), new Vector2(72f, 72f), Color.white);
        head = face.rectTransform;
        sweat = Img(head, "Sweat", HudArt.Get("Hud_Sweat"), new Vector2(32f, 26f), new Vector2(15f, 21f), Color.white).gameObject;
        sweat.SetActive(false);
        sparkles = MenuUIBuilder.Rect(head, "Sparkles", Vector2.zero, Vector2.zero);
        Img(sparkles, "Sparkle_1", HudArt.Get("Hud_Sparkle"), new Vector2(-42f, 26f), new Vector2(21f, 21f), Color.white);
        Img(sparkles, "Sparkle_2", HudArt.Get("Hud_Sparkle"), new Vector2(40f, 34f), new Vector2(21f, 21f), Color.white);
        Img(sparkles, "Sparkle_3", HudArt.Get("Hud_Sparkle"), new Vector2(6f, -46f), new Vector2(15f, 15f), Color.white);
        sparkles.gameObject.SetActive(false);
        TMP_Text t = MenuUIBuilder.Text(head, "Label", who, 20f, color, new Vector2(0f, -46f), new Vector2(50f, 24f));
        t.fontStyle = FontStyles.Bold;
        return root;
    }
}

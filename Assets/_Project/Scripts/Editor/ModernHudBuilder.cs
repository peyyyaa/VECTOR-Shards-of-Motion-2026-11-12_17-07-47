using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the game HUD into UI_Canvas (called by UIPrefabBuilder, Create UI Prefabs). A clean overlay with no paper
/// cards, floating over the scene:
///   Minimap           - top left: a gold-ringed circle cut from the painted region map, with an N notch and a pin;
///   QuestTracker      - under it: a gold diamond, the quest title and a row of facts on a soft dark fade
///                       (replaces the goal note and the old shard counter card);
///   AbilityMedallions - bottom corners: P1's sunburst / P2's swirl medallions with a ring and a key cap.
/// The top-right icons are HudMenuBuilder's bar in its modern style (no tiles). Art: HudArt (drawn if missing).
/// Text uses Jersey 10 with a soft dark underlay (one shared material preset) so it reads over any background.
/// Canvas units are 1080p pixels.
/// </summary>
public static class ModernHudBuilder
{
    private const string FontPath = "Assets/_Project/Art/Fonts/Jersey10 SDF.asset";
    private const string ShadowMaterialPath = HudArt.Folder + "/Jersey10 SDF - HUD Shadow.mat";
    private static readonly Color Cream = new Color32(246, 236, 210, 255);
    private static readonly Color P1 = new Color(1f, 0.65f, 0.3f), P2 = new Color(0.35f, 0.85f, 0.95f);
    private const float Margin = 24f;

    public static void Build(Transform canvas, RegionMapData map)
    {
        HudArt.Ensure();
        Material shadow = ShadowMaterial();

        RectTransform minimap = BuildMinimap(canvas, map, shadow);
        RectTransform quest = BuildQuestTracker(canvas, map, shadow);
        RectTransform medallions = BuildMedallions(canvas, shadow);

        // Under everything else on the canvas (dialogue box, menus): later siblings draw on top.
        foreach (Transform t in new Transform[] { medallions, quest, minimap }) t.SetAsFirstSibling();
    }

    // ------------------------------------------------------------------ minimap

    private static RectTransform BuildMinimap(Transform canvas, RegionMapData map, Material shadow)
    {
        const float ring = 240f, disc = 228f; // 80 and 76 art px at 3x
        RectTransform root = Group(canvas, "Minimap", new Vector2(0f, 1f), new Vector2(Margin + ring / 2f, -Margin - ring / 2f), new Vector2(ring, ring), out CanvasGroup group);

        // The window: a circle mask (its own image is not drawn) that also takes the click.
        RectTransform window = MenuUIBuilder.Rect(root, "Window", Vector2.zero, new Vector2(disc, disc));
        Image mask = window.gameObject.AddComponent<Image>();
        mask.sprite = HudArt.Get("Hud_Disc");
        window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        Button button = window.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };

        RectTransform paintRt = MenuUIBuilder.Rect(window, "Painting", Vector2.zero, Vector2.zero);
        Stretch(paintRt);
        RawImage painting = paintRt.gameObject.AddComponent<RawImage>();
        painting.raycastTarget = false;
        if (map != null && map.paintedArt != null) painting.texture = map.paintedArt.texture;

        Image dot = Sprite(window, "Dot", "Hud_MapDot", Vector2.zero, new Vector2(15f, 15f));
        dot.gameObject.SetActive(false);

        Image pin = Sprite(window, "Pin", "Hud_Pin", Vector2.zero, new Vector2(33f, 42f));
        pin.rectTransform.pivot = new Vector2(0.5f, 1f / 14f); // the drop's tip sits on the place

        Sprite(root, "Ring", "Hud_MinimapRing", Vector2.zero, new Vector2(ring, ring));
        TMP_Text n = Text(root, "N", "N", 30f, shadow, new Vector2(0f, 88f), new Vector2(40f, 36f), TextAlignmentOptions.Center);
        n.color = new Color32(246, 220, 144, 255);

        Minimap minimap = root.gameObject.AddComponent<Minimap>();
        minimap.EditorSetup(group, map, window, painting, pin.rectTransform, dot, button);
        return root;
    }

    // ------------------------------------------------------------------ quest tracker

    private static RectTransform BuildQuestTracker(Transform canvas, RegionMapData map, Material shadow)
    {
        RectTransform root = Group(canvas, "QuestTracker", new Vector2(0f, 1f), new Vector2(Margin, -Margin - 252f), new Vector2(620f, 100f), out CanvasGroup group);
        root.pivot = new Vector2(0f, 1f);
        root.anchoredPosition = new Vector2(Margin, -Margin - 252f);

        RectTransform fade = TopLeft(MenuUIBuilder.Rect(root, "Fade", new Vector2(-Margin, 6f), new Vector2(680f, 108f)));
        Image fadeImg = fade.gameObject.AddComponent<Image>();
        fadeImg.sprite = HudArt.Get("Hud_Fade");
        fadeImg.raycastTarget = false;

        Image diamond = Sprite(root, "Diamond", "Hud_Diamond", new Vector2(14f, -8f), new Vector2(33f, 33f));
        TopLeft(diamond.rectTransform);
        diamond.rectTransform.anchoredPosition = new Vector2(14f, -10f);

        TMP_Text title = Text(root, "Title", "Restore Alderbrook", 42f, shadow, new Vector2(60f, -2f), new Vector2(560f, 48f), TextAlignmentOptions.Left);
        TopLeft(title.rectTransform);
        title.rectTransform.anchoredPosition = new Vector2(60f, -2f);

        TMP_Text facts = Text(root, "Facts", "• Shards 0/24", 30f, shadow, new Vector2(64f, -52f), new Vector2(560f, 38f), TextAlignmentOptions.Left);
        TopLeft(facts.rectTransform);
        facts.rectTransform.pivot = new Vector2(0f, 0.5f); // pulses from its left edge
        facts.rectTransform.anchoredPosition = new Vector2(64f, -68f);
        facts.color = new Color(1f, 1f, 1f, 0.92f);

        root.gameObject.AddComponent<QuestTracker>().EditorSetup(group, title, facts, map);
        return root;
    }

    // ------------------------------------------------------------------ ability medallions

    private static RectTransform BuildMedallions(Transform canvas, Material shadow)
    {
        RectTransform root = Group(canvas, "AbilityMedallions", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, out CanvasGroup group);
        Stretch(root);
        AbilityMedallions.Slot[] slots =
        {
            Medallion(root, shadow, "P1", false, "Hud_Burst", P1, "F"),
            Medallion(root, shadow, "P2", true, "Hud_Swirl", P2, "Right Ctrl"),
        };
        root.gameObject.AddComponent<AbilityMedallions>().EditorSetup(group, slots);
        return root;
    }

    // One corner: ring (dim track + filled ring), medallion, icon; "P1" and the key cap beside it, toward the screen centre.
    private static AbilityMedallions.Slot Medallion(RectTransform root, Material shadow, string player, bool right, string icon, Color color, string key)
    {
        const float ringSize = 138f, medSize = 114f; // 46 and 38 art px at 3x
        float side = right ? -1f : 1f;
        Vector2 anchor = new Vector2(right ? 1f : 0f, 0f);
        Vector2 centre = new Vector2(side * (Margin + ringSize / 2f), Margin + ringSize / 2f);

        RectTransform corner = MenuUIBuilder.Rect(root, "Medallion_" + player, centre, new Vector2(ringSize, ringSize));
        corner.anchorMin = corner.anchorMax = anchor;
        corner.anchoredPosition = centre;

        Image track = Sprite(corner, "Track", "Hud_MedallionRing", Vector2.zero, new Vector2(ringSize, ringSize));
        track.color = new Color(0.08f, 0.06f, 0.1f, 0.55f);
        Image ring = Sprite(corner, "Ring", "Hud_MedallionRing", Vector2.zero, new Vector2(ringSize, ringSize));
        ring.type = Image.Type.Filled;
        ring.fillMethod = Image.FillMethod.Radial360;
        ring.fillOrigin = (int)Image.Origin360.Top;
        ring.fillClockwise = true;
        ring.color = color;

        RectTransform med = Sprite(corner, "Disc", "Hud_Medallion", Vector2.zero, new Vector2(medSize, medSize)).rectTransform;
        RectTransform ic = Sprite(med, "Icon", icon, Vector2.zero, new Vector2(81f, 81f)).rectTransform;

        // "P1" and the key cap, beside the medallion (toward the middle of the screen).
        float textX = side * (ringSize / 2f + 14f);
        TMP_Text label = Text(corner, "Player", player, 34f, shadow, new Vector2(textX, 20f), new Vector2(120f, 40f),
            right ? TextAlignmentOptions.Right : TextAlignmentOptions.Left);
        label.rectTransform.pivot = new Vector2(right ? 1f : 0f, 0.5f);
        label.rectTransform.anchoredPosition = new Vector2(textX, 22f);
        label.color = Cream;

        RectTransform cap = MenuUIBuilder.Rect(corner, "KeyCap", new Vector2(textX, -24f), new Vector2(60f, 42f));
        cap.pivot = new Vector2(right ? 1f : 0f, 0.5f);
        cap.anchoredPosition = new Vector2(textX, -24f);
        Image capImg = cap.gameObject.AddComponent<Image>();
        capImg.sprite = HudArt.Get("Hud_KeyCap");
        capImg.type = Image.Type.Sliced;
        capImg.pixelsPerUnitMultiplier = 1f;
        capImg.raycastTarget = false;
        TMP_Text keyText = MenuUIBuilder.Text(cap, "Key", key, 28f, new Color32(42, 30, 24, 255), new Vector2(0f, 2f), Vector2.zero);
        Stretch(keyText.rectTransform);
        keyText.rectTransform.offsetMin = new Vector2(0f, 4f); // sit above the key's darker bottom edge

        return new AbilityMedallions.Slot { medallion = med, ring = ring, icon = ic, key = keyText, keyCap = cap, color = color };
    }

    // ------------------------------------------------------------------ helpers

    // A HUD group anchored at 'anchor', with a CanvasGroup (starts invisible; never blocks the mouse unless its script says so).
    private static RectTransform Group(Transform canvas, string name, Vector2 anchor, Vector2 pos, Vector2 size, out CanvasGroup group)
    {
        RectTransform rt = MenuUIBuilder.Rect(canvas, name, pos, size);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = pos;
        group = rt.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;
        return rt;
    }

    private static Image Sprite(Transform parent, string name, string sprite, Vector2 pos, Vector2 size)
    {
        RectTransform rt = MenuUIBuilder.Rect(parent, name, pos, size);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = HudArt.Get(sprite);
        img.raycastTarget = false;
        return img;
    }

    private static TMP_Text Text(Transform parent, string name, string text, float size, Material shadow, Vector2 pos, Vector2 box, TextAlignmentOptions align)
    {
        TMP_Text t = MenuUIBuilder.Text(parent, name, text, size, Cream, pos, box, align);
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        if (shadow != null) t.fontSharedMaterial = shadow;
        return t;
    }

    private static RectTransform TopLeft(RectTransform rt)
    {
        Vector2 pos = rt.anchoredPosition;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        return rt;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    // Jersey 10's material with a soft dark underlay (drop shadow), saved once as a material preset next to the HUD art.
    private static Material ShadowMaterial()
    {
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null || font.material == null) return null;
        Material m = AssetDatabase.LoadAssetAtPath<Material>(ShadowMaterialPath);
        bool created = m == null;
        if (created) m = new Material(font.material);
        else m.CopyPropertiesFromMaterial(font.material);
        m.shaderKeywords = font.material.shaderKeywords;
        m.EnableKeyword("UNDERLAY_ON");
        m.SetColor("_UnderlayColor", new Color(0.05f, 0.03f, 0.06f, 0.8f));
        m.SetFloat("_UnderlayOffsetX", 0.5f);
        m.SetFloat("_UnderlayOffsetY", -0.5f);
        m.SetFloat("_UnderlayDilate", 0.2f);
        m.SetFloat("_UnderlaySoftness", 0.25f);
        if (created) AssetDatabase.CreateAsset(m, ShadowMaterialPath);
        else EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssets();
        return m;
    }
}

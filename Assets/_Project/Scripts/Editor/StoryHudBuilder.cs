using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the story HUD into UI_Canvas (called by UIPrefabBuilder, Create UI Prefabs):
///   RoomTitleBanner - Humble's curved ribbon, upper middle: "3 · Together We Move" and a line under it;
///   GoalNote        - a paper card, top left: the current goal;
///   StoryToasts     - a paper note under the shard counter and the HUD menu bar (top right) that slides in for story moments;
///   PlayerCards     - two paper cards in the bottom corners: each player's colour, ability icon, name and key.
/// With cards = false (the modern game HUD, ModernHudBuilder) only the room title and the toasts are built: the goal
/// note and player cards are replaced by the quest tracker and ability medallions, and the toasts sit higher (under
/// the top-right icons, where the shard counter card used to be). The room title and toasts then take the overlay style
/// too: the title in large cream text over a soft dark band with a gold flourish (no ribbon), the toasts as a gold
/// diamond and cream text on a dark fade that reaches the right edge of the screen.
/// Paper: StoryUIArt's card (2x) and banner; icons and dots: the journal UI kit (3x). Canvas units are 1080p pixels.
/// </summary>
public static class StoryHudBuilder
{
    private const string Kit = "Assets/_Project/Art/Sprites/UI";
    private static readonly Color P1 = new Color(1f, 0.65f, 0.3f), P2 = new Color(0.35f, 0.85f, 0.95f);

    private static Sprite KitSprite(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Kit}/{n}.png");

    public static void Build(Transform canvas, RegionMapData map, bool cards = true)
    {
        StoryUIArt.Ensure();
        Sprite card = StoryUIArt.Get("Paper_Card"), banner = StoryUIArt.Get("Banner");

        // ---- Room title: the ribbon, upper middle (overlay style: OverlayTitle).
        RectTransform titleRoot = Group(canvas, "RoomTitleBanner", Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), out CanvasGroup titleGroup);
        if (!cards) OverlayTitle(titleRoot, titleGroup, map);
        else
        {
        RectTransform ribbon = MenuUIBuilder.Rect(titleRoot, "Ribbon", new Vector2(0f, 250f), new Vector2(1152f, 288f));
        Image ribbonImg = ribbon.gameObject.AddComponent<Image>();
        ribbonImg.sprite = banner;
        ribbonImg.raycastTarget = false;
        if (banner != null) ribbonImg.SetNativeSize();
        // The band arches: at its middle it spans the top 57 of the art's 144 rows (centre: row 28, +88 at 2x).
        TMP_Text title = MenuUIBuilder.Text(ribbon, "Title", "3 · Together We Move", 46f, MenuUIBuilder.Ink, new Vector2(0f, 86f), new Vector2(640f, 64f));
        TMP_Text subtitle = MenuUIBuilder.Text(ribbon, "Subtitle", "The Shattered Grounds", 30f, Color.white, new Vector2(0f, -4f), new Vector2(640f, 44f)); // just under the band
        subtitle.outlineWidth = 0.25f;
        subtitle.outlineColor = new Color32(40, 28, 22, 255);
        titleRoot.gameObject.AddComponent<RoomTitleBanner>().EditorSetup(map, titleGroup, ribbon, title, subtitle);
        }

        // ---- Goal note: top left.
        RectTransform goal = null, cardsRoot = null;
        if (cards)
        {
        goal = Group(canvas, "GoalNote", new Vector2(24f + 290f, -24f - 60f), new Vector2(580f, 120f), new Vector2(0f, 1f), out CanvasGroup goalGroup);
        Paper(goal, card);
        TMP_Text goalText = MenuUIBuilder.Text(goal, "Goal", "", 28f, MenuUIBuilder.Ink, new Vector2(4f, -2f), new Vector2(474f, 84f), TextAlignmentOptions.Left); // clear of the card's corner flourishes
        goalText.textWrappingMode = TextWrappingModes.Normal;
        goal.gameObject.AddComponent<GoalNote>().EditorSetup(goalGroup, goalText, map);
        }

        // ---- Story toasts: under the shard counter and the HUD menu bar, top right (slides in from the right edge).
        RectTransform toastRoot = Group(canvas, "StoryToasts", new Vector2(-24f - 290f, cards ? -300f : -190f), new Vector2(580f, 86f), new Vector2(1f, 1f), out CanvasGroup toastGroup);
        if (cards)
        {
            Paper(toastRoot, card);
            TMP_Text toastText = MenuUIBuilder.Text(toastRoot, "Text", "", 28f, MenuUIBuilder.Ink, Vector2.zero, new Vector2(480f, 70f), TextAlignmentOptions.Left);
            toastRoot.gameObject.AddComponent<StoryToasts>().EditorSetup(toastRoot, toastGroup, toastText);
        }
        else OverlayToast(toastRoot, toastGroup);

        // ---- Player cards: bottom corners.
        if (cards)
        {
        cardsRoot = Group(canvas, "PlayerCards", Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), out CanvasGroup cardsGroup);
        cardsRoot.anchorMin = Vector2.zero; cardsRoot.anchorMax = Vector2.one; cardsRoot.offsetMin = cardsRoot.offsetMax = Vector2.zero;
        TMP_Text k1 = PlayerCard(cardsRoot, card, "Card_P1", new Vector2(0f, 0f), new Vector2(24f + 185f, 24f + 46f), P1, "UI_Icon_Burst", "P1 · Kinetic Burst");
        TMP_Text k2 = PlayerCard(cardsRoot, card, "Card_P2", new Vector2(1f, 0f), new Vector2(-24f - 185f, 24f + 46f), P2, "UI_Icon_Tether", "P2 · Wind Tether");
        cardsRoot.gameObject.AddComponent<PlayerCards>().EditorSetup(cardsGroup, new[] { k1, k2 });
        }

        // Under everything else on the canvas (dialogue box, menus): later siblings draw on top.
        foreach (Transform t in new Transform[] { cardsRoot, toastRoot, goal, titleRoot }) if (t != null) t.SetAsFirstSibling();
    }

    // ------------------------------------------------------------------ overlay style (the game HUD's look)

    private static readonly Color Cream = new Color32(246, 236, 210, 255);

    // Room title: cream title, gold flourish, the region (or "Part 2 of 3") under it, over a soft dark band.
    // RoomTitleBanner pops the "ribbon" rect: here it is the whole title block.
    private static void OverlayTitle(RectTransform titleRoot, CanvasGroup titleGroup, RegionMapData map)
    {
        HudArt.Ensure();
        Material shadow = ModernHudBuilder.ShadowMaterial();
        RectTransform block = MenuUIBuilder.Rect(titleRoot, "Title Block", new Vector2(0f, 250f), new Vector2(1000f, 200f));
        Image band = MenuUIBuilder.Rect(block, "Band", Vector2.zero, new Vector2(1240f, 250f)).gameObject.AddComponent<Image>();
        band.sprite = HudArt.Get("Hud_Band");
        band.raycastTarget = false;
        TMP_Text title = MenuUIBuilder.Text(block, "Title", "3 · Together We Move", 60f, Cream, new Vector2(0f, 30f), new Vector2(960f, 72f));
        Image flourish = MenuUIBuilder.Rect(block, "Flourish", new Vector2(0f, -16f), new Vector2(303f, 21f)).gameObject.AddComponent<Image>();
        flourish.sprite = HudArt.Get("Hud_Flourish");
        flourish.raycastTarget = false;
        TMP_Text subtitle = MenuUIBuilder.Text(block, "Subtitle", "The Shattered Grounds", 32f, new Color(Cream.r, Cream.g, Cream.b, 0.85f), new Vector2(0f, -52f), new Vector2(960f, 44f));
        if (shadow != null) title.fontSharedMaterial = subtitle.fontSharedMaterial = shadow;
        titleRoot.gameObject.AddComponent<RoomTitleBanner>().EditorSetup(map, titleGroup, block, title, subtitle);
    }

    // Toast: a dark fade from the right edge of the screen, a gold diamond, cream text with gold / moss labels.
    private static void OverlayToast(RectTransform toastRoot, CanvasGroup toastGroup)
    {
        HudArt.Ensure();
        Material shadow = ModernHudBuilder.ShadowMaterial();
        // Hud_Fade is dark on its left: mirrored, so it is darkest at the screen edge (the note's right side + margin).
        RectTransform fade = MenuUIBuilder.Rect(toastRoot, "Fade", new Vector2(24f + 12f, 0f), new Vector2(680f, 96f));
        fade.localScale = new Vector3(-1f, 1f, 1f);
        Image f = fade.gameObject.AddComponent<Image>();
        f.sprite = HudArt.Get("Hud_Fade");
        f.raycastTarget = false;
        Image diamond = MenuUIBuilder.Rect(toastRoot, "Diamond", new Vector2(-250f, 0f), new Vector2(27f, 27f)).gameObject.AddComponent<Image>();
        diamond.sprite = HudArt.Get("Hud_Diamond");
        diamond.raycastTarget = false;
        TMP_Text text = MenuUIBuilder.Text(toastRoot, "Text", "", 30f, Cream, new Vector2(30f, 0f), new Vector2(500f, 70f), TextAlignmentOptions.Left);
        text.textWrappingMode = TextWrappingModes.Normal;
        if (shadow != null) text.fontSharedMaterial = shadow;
        StoryToasts toasts = toastRoot.gameObject.AddComponent<StoryToasts>();
        toasts.EditorSetup(toastRoot, toastGroup, text);
        toasts.EditorSetupColors(new Color32(246, 220, 144, 255), new Color32(176, 214, 120, 255)); // gold part, light moss news
    }

    // A HUD group anchored at a corner (anchor), with a CanvasGroup (starts invisible; never blocks the mouse).
    private static RectTransform Group(Transform canvas, string name, Vector2 pos, Vector2 size, Vector2 anchor, out CanvasGroup group)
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

    private static void Paper(RectTransform rt, Sprite card)
    {
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = card;
        img.type = Image.Type.Sliced;
        img.raycastTarget = false;
    }

    private static TMP_Text PlayerCard(Transform parent, Sprite card, string name, Vector2 anchor, Vector2 pos, Color color, string icon, string label)
    {
        RectTransform rt = MenuUIBuilder.Rect(parent, name, pos, new Vector2(370f, 92f));
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = pos;
        Paper(rt, card);
        RectTransform dotRt = MenuUIBuilder.Rect(rt, "Dot", new Vector2(-130f, 0f), new Vector2(18f, 18f)); // inside the corner flourishes
        Image dot = dotRt.gameObject.AddComponent<Image>();
        dot.sprite = KitSprite("UI_Dot");
        dot.color = color;
        dot.raycastTarget = false;
        RectTransform iconRt = MenuUIBuilder.Rect(rt, "Icon", new Vector2(-90f, 0f), new Vector2(48f, 48f));
        Image ic = iconRt.gameObject.AddComponent<Image>();
        ic.sprite = KitSprite(icon);
        ic.preserveAspect = true;
        ic.raycastTarget = false;
        MenuUIBuilder.Text(rt, "Ability", label, 26f, MenuUIBuilder.Ink, new Vector2(42f, 13f), new Vector2(210f, 34f), TextAlignmentOptions.Left);
        return MenuUIBuilder.Text(rt, "Key", "[F]", 24f, new Color32(107, 74, 46, 255), new Vector2(42f, -17f), new Vector2(210f, 30f), TextAlignmentOptions.Left);
    }
}

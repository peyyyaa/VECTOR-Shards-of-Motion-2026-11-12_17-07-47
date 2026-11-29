using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds two pieces of game-flow UI, called by UIPrefabBuilder (Create UI Prefabs):
///   - the "room solved" banner (SolvedBanner) inside UI_Canvas: a journal ribbon at the top of the screen with a
///     small paper card under it, or (overlay = true, the game HUD's style) "Solved!" in gold and the room's name over
///     a soft dark band, a gold flourish, then the takeaway and the shard line in cream;
///   - the scene transition (SceneTransition) as its own prefab in Assets/_Project/Resources, so GameFlow can load it
///     from any scene: black screen, region name in blackletter (UnifrakturCook), subtitle, the gold pixel flourish
///     drawing itself in (HudArt), and progress as three icon + number groups (shards, machine parts, rooms solved).
/// </summary>
public static class HudBuilder
{
    private const string Kit = "Assets/_Project/Art/Sprites/UI";
    private const string FontPath = "Assets/_Project/Art/Fonts/Jersey10 SDF.asset";
    private const string GlowMaterial = "Assets/_Project/Art/Fonts/Jersey10 Title Glow.mat";
    private const string ResourcesFolder = "Assets/_Project/Resources";
    private const string TransitionPath = ResourcesFolder + "/SceneTransition.prefab";

    private static readonly Color32 Ink = new Color32(74, 47, 28, 255), InkSoft = new Color32(107, 74, 46, 255), Paper = new Color32(255, 251, 240, 255);
    private static readonly Color32 Parchment = new Color32(232, 214, 176, 255), Gold = new Color32(214, 170, 90, 255);

    private static Sprite KitSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Kit}/{name}.png");

    // ------------------------------------------------------------------ the room-solved ribbon

    public static SolvedBanner SolvedBanner(Transform canvas, RegionMapData map, bool overlay = false)
    {
        if (overlay) return OverlaySolvedBanner(canvas, map);
        RectTransform root = MenuUIBuilder.Rect(canvas, "SolvedBanner", Vector2.zero, Vector2.zero);
        root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;

        RectTransform panel = MenuUIBuilder.Rect(root, "Panel", Vector2.zero, new Vector2(900f, 170f));
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 1f);
        panel.pivot = new Vector2(0.5f, 1f);
        CanvasGroup group = panel.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        RectTransform card = MenuUIBuilder.Card(panel, "Card", new Vector2(0f, -112f), new Vector2(820f, 104f));
        TMP_Text idea = MenuUIBuilder.Text(card, "Idea", "", 26f, Ink, new Vector2(0f, 14f), new Vector2(760f, 50f));
        idea.enableAutoSizing = true; idea.fontSizeMin = 20f; idea.fontSizeMax = 26f;
        TMP_Text shards = MenuUIBuilder.Text(card, "Shards", "", 24f, InkSoft, new Vector2(0f, -28f), new Vector2(760f, 30f));

        RectTransform ribbon = MenuUIBuilder.Rect(panel, "Ribbon", new Vector2(0f, -40f), new Vector2(900f, 72f));
        Image r = ribbon.gameObject.AddComponent<Image>();
        r.sprite = KitSprite("UI_Ribbon");
        r.type = r.sprite != null && r.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        r.raycastTarget = false;
        TMP_Text title = MenuUIBuilder.Text(ribbon, "Title", "Solved!", 40f, Paper, new Vector2(0f, 2f), new Vector2(820f, 56f));

        SolvedBanner banner = root.gameObject.AddComponent<SolvedBanner>();
        banner.EditorSetup(map, panel, group, title, idea, shards);
        return banner;
    }

    // The overlay style: no ribbon or card. Slides down from the top like the paper one (SolvedBanner moves the Panel).
    private static SolvedBanner OverlaySolvedBanner(Transform canvas, RegionMapData map)
    {
        HudArt.Ensure();
        Material shadow = ModernHudBuilder.ShadowMaterial();
        Color cream = new Color32(246, 236, 210, 255);

        RectTransform root = MenuUIBuilder.Rect(canvas, "SolvedBanner", Vector2.zero, Vector2.zero);
        root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;

        RectTransform panel = MenuUIBuilder.Rect(root, "Panel", Vector2.zero, new Vector2(900f, 170f));
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 1f);
        panel.pivot = new Vector2(0.5f, 1f);
        CanvasGroup group = panel.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        HudImage(panel, "Band", "Hud_Band", new Vector2(0f, -85f), new Vector2(1180f, 230f));
        TMP_Text title = HudText(panel, "Title", "Solved!", 46f, cream, shadow, new Vector2(0f, -34f), new Vector2(880f, 56f));
        HudImage(panel, "Flourish", "Hud_Flourish", new Vector2(0f, -70f), new Vector2(303f, 21f));
        TMP_Text idea = HudText(panel, "Idea", "", 28f, cream, shadow, new Vector2(0f, -104f), new Vector2(860f, 40f));
        idea.enableAutoSizing = true; idea.fontSizeMin = 22f; idea.fontSizeMax = 28f;
        TMP_Text shards = HudText(panel, "Shards", "", 24f, new Color(cream.r, cream.g, cream.b, 0.75f), shadow, new Vector2(0f, -138f), new Vector2(860f, 32f));

        SolvedBanner banner = root.gameObject.AddComponent<SolvedBanner>();
        banner.EditorSetup(map, panel, group, title, idea, shards);
        banner.EditorSetupSolvedColor(new Color32(246, 220, 144, 255)); // gold, like the HUD's diamond
        return banner;
    }

    private static Image HudImage(RectTransform parent, string name, string sprite, Vector2 pos, Vector2 size)
    {
        RectTransform rt = MenuUIBuilder.Rect(parent, name, pos, size);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.anchoredPosition = pos;
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = HudArt.Get(sprite);
        img.raycastTarget = false;
        return img;
    }

    private static TMP_Text HudText(RectTransform parent, string name, string text, float size, Color color, Material shadow, Vector2 pos, Vector2 box)
    {
        TMP_Text t = MenuUIBuilder.Text(parent, name, text, size, color, pos, box);
        t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        t.rectTransform.anchoredPosition = pos;
        if (shadow != null) t.fontSharedMaterial = shadow;
        return t;
    }

    // ------------------------------------------------------------------ the scene transition (Resources prefab)

    public static void SceneTransitionPrefab(RegionMapData[] regions)
    {
        if (!AssetDatabase.IsValidFolder(ResourcesFolder)) { Directory.CreateDirectory(ResourcesFolder); AssetDatabase.Refresh(); }
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

        GameObject root = new GameObject("SceneTransition", typeof(RectTransform));
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000; // above every scene's UI
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;
        CanvasGroup all = root.AddComponent<CanvasGroup>();
        all.blocksRaycasts = false;
        all.interactable = false;

        RectTransform black = MenuUIBuilder.Rect(root.transform, "Black", Vector2.zero, Vector2.zero);
        black.anchorMin = Vector2.zero; black.anchorMax = Vector2.one; black.offsetMin = black.offsetMax = Vector2.zero;
        Image bg = black.gameObject.AddComponent<Image>();
        bg.color = new Color32(14, 11, 9, 255); // warm near-black, like dark parchment in shadow
        bg.raycastTarget = false;

        RectTransform card = MenuUIBuilder.Rect(root.transform, "Card", Vector2.zero, new Vector2(1400f, 400f));
        CanvasGroup cardGroup = card.gameObject.AddComponent<CanvasGroup>();
        TMP_Text title = MenuUIBuilder.Text(card, "Title", "The Shattered Grounds", 110f, Parchment, new Vector2(0f, 70f), new Vector2(1400f, 140f));
        TMP_FontAsset blackletter = JournalArt.EnsureTitleFont();
        if (blackletter != null) title.font = blackletter;
        else
        {
            Material glow = AssetDatabase.LoadAssetAtPath<Material>(GlowMaterial);
            if (glow != null) title.fontSharedMaterial = glow;
        }
        TMP_Text subtitle = MenuUIBuilder.Text(card, "Subtitle", "Region 1", 36f, Gold, new Vector2(0f, -30f), new Vector2(1200f, 50f));

        HudArt.Ensure();
        RectTransform line = MenuUIBuilder.Rect(card, "Flourish", new Vector2(0f, -76f), new Vector2(404f, 28f)); // 101 x 7 art px at 4x
        Image flourish = line.gameObject.AddComponent<Image>();
        flourish.sprite = HudArt.Get("Hud_Flourish");
        flourish.color = Color.white;
        flourish.type = Image.Type.Filled;
        flourish.fillMethod = Image.FillMethod.Horizontal;
        flourish.fillOrigin = (int)Image.OriginHorizontal.Left;
        flourish.fillAmount = 0f;
        flourish.raycastTarget = false;

        Color32 statColour = new Color32(200, 186, 156, 255);
        TMP_Text progress = MenuUIBuilder.Text(card, "Progress", "", 30f, statColour, new Vector2(0f, -125f), new Vector2(1300f, 44f));

        // Progress as three icon + number groups (shown once the region has been visited).
        RectTransform stats = MenuUIBuilder.Rect(card, "Stats", new Vector2(0f, -128f), new Vector2(1200f, 50f));
        TMP_Text shards = Stat(stats, "Shards", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Sprites/Props/SP_MotionShard.png"), new Vector2(30f, 40f), -330f, statColour);
        TMP_Text parts = Stat(stats, "Parts", KitSprite("UI_Icon_Flywheel"), new Vector2(36f, 36f), 0f, statColour);
        TMP_Text rooms = Stat(stats, "Rooms", JournalArt.Get("M_MapTick"), new Vector2(39f, 39f), 330f, statColour);
        stats.gameObject.SetActive(false);

        SceneTransition transition = root.AddComponent<SceneTransition>();
        transition.EditorSetup(all, cardGroup, title, subtitle, progress, flourish, regions);
        transition.EditorSetupStats(stats.gameObject, shards, parts, rooms);
        if (font != null) foreach (TMP_Text t in root.GetComponentsInChildren<TMP_Text>(true)) if (t.font == null) t.font = font;

        PrefabUtility.SaveAsPrefabAsset(root, TransitionPath);
        Object.DestroyImmediate(root);
    }

    // One progress group: an icon, then "6/24 shards" to its right; the pair is centred on x.
    private static TMP_Text Stat(RectTransform row, string name, Sprite icon, Vector2 iconSize, float x, Color colour)
    {
        RectTransform group = MenuUIBuilder.Rect(row, name, new Vector2(x, 0f), new Vector2(300f, 50f));
        RectTransform iconRt = MenuUIBuilder.Rect(group, "Icon", new Vector2(-96f, 0f), iconSize);
        Image img = iconRt.gameObject.AddComponent<Image>();
        img.sprite = icon;
        img.preserveAspect = true;
        img.raycastTarget = false;
        TMP_Text t = MenuUIBuilder.Text(group, "Value", "0/0", 30f, colour, new Vector2(-70f, 0f), new Vector2(230f, 44f), TextAlignmentOptions.MidlineLeft);
        t.rectTransform.pivot = new Vector2(0f, 0.5f);
        t.rectTransform.anchoredPosition = new Vector2(-70f, 0f);
        return t;
    }
}

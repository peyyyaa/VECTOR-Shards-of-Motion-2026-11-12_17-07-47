using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Editor tool: Tools > Shards of Motion > Create UI Prefabs (Add To Scene).
/// Builds (or rebuilds) two prefabs in Assets/_Project/Prefabs/UI and puts the canvas in the open scene:
///   Label      - a dark rounded panel with centered text; every world-pinned label is a copy.
///   UI_Canvas  - screen-space canvas (1920x1080 reference, pixel perfect) with a Labels container
///                and the Motion Journal (Wren's field journal, JournalUIBuilder; opens when a Journal stone is read),
///                the pause menu, settings, the map screen (MapTool), the Village Fund ledger (FundUIBuilder) and the
///                room-solved ribbon (HudBuilder). Also builds Resources/SceneTransition (HudBuilder).
/// After building, restyle the prefabs freely in the editor (font, colors, sprite, sizes);
/// re-running the tool would overwrite those changes, so only run it again to reset them.
/// </summary>
public static class UIPrefabBuilder
{
    private const string Folder = "Assets/_Project/Prefabs/UI";
    private const string LabelPath = Folder + "/Label.prefab";
    private const string CanvasPath = Folder + "/UI_Canvas.prefab";

    [MenuItem("Tools/Shards of Motion/Create UI Prefabs (Add To Scene)")]
    public static void Build()
    {
        GameObject canvasPrefab = BuildPrefabs();
        AddToScene(canvasPrefab);
        Debug.Log("UI prefabs built in " + Folder + ". UI_Canvas is in the scene under _Managers; save the scene (Ctrl+S).");
    }

    /// <summary>Returns the UI_Canvas prefab, building both UI prefabs first if they don't exist yet.</summary>
    public static GameObject EnsurePrefabs()
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPath);
        return existing != null ? existing : BuildPrefabs();
    }

    private static GameObject BuildPrefabs()
    {
        if (!AssetDatabase.IsValidFolder(Folder))
        {
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
        }

        Sprite rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        ScreenLabel labelPrefab = BuildLabel(rounded);
        return BuildCanvas(rounded, labelPrefab);
    }

    // Overlay style (ModernHud): HudArt's dark plate with a thin gold edge (2 screen px per art px), Jersey 10 with the
    // HUD's soft shadow, text a little larger (Font Scale) since the pixel font reads smaller than the default one.
    // Old style: Unity's rounded panel, dark and see-through, the default TMP font.
    private const float LabelFontScale = 1.15f;

    private static ScreenLabel BuildLabel(Sprite rounded)
    {
        GameObject root = new GameObject("Label", typeof(RectTransform), typeof(CanvasGroup));
        Image panel = root.AddComponent<Image>();
        if (ModernHud) HudArt.Ensure();
        Sprite plate = ModernHud ? HudArt.Get("Hud_Plate") : null;
        panel.sprite = plate != null ? plate : rounded;
        panel.type = Image.Type.Sliced;
        panel.color = plate != null ? Color.white : WorldText.PanelColor;
        if (plate != null) panel.pixelsPerUnitMultiplier = 1.5f;
        panel.raycastTarget = false;
        ((RectTransform)root.transform).sizeDelta = new Vector2(160f, 44f);

        TextMeshProUGUI text = NewText(root.transform, "Text", 26f, TextAlignmentOptions.Center, FontStyles.Normal);
        text.text = "Label";
        TMP_FontAsset jersey = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(JerseyFont);
        Material shadow = ModernHud ? ModernHudBuilder.ShadowMaterial() : null;
        if (plate != null && jersey != null)
        {
            text.font = jersey;
            if (shadow != null) text.fontSharedMaterial = shadow;
        }

        ScreenLabel label = root.AddComponent<ScreenLabel>();
        label.EditorSetup(text, panel, plate != null && jersey != null ? LabelFontScale : 1f);

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, LabelPath);
        Object.DestroyImmediate(root);
        return saved.GetComponent<ScreenLabel>();
    }

    private static GameObject BuildCanvas(Sprite rounded, ScreenLabel labelPrefab)
    {
        GameObject root = new GameObject("UI_Canvas", typeof(RectTransform));
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        canvas.pixelPerfect = true;
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, WorldText.ReferenceHeight);
        scaler.matchWidthOrHeight = 1f;
        root.AddComponent<GraphicRaycaster>(); // mouse clicks on menu buttons

        // Labels container: fills the screen; labels are positioned inside it at runtime.
        RectTransform labels = NewRect(root.transform, "Labels");
        Stretch(labels);
        labels.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false; // UIRoot fades labels while the journal is open

        JournalPanel panel = JournalUIBuilder.Build(root.transform, MapTool.EnsureData()); // the Motion Journal (layout: JournalUIBuilder)
        panel.gameObject.SetActive(false); // shown when a Journal stone is read

        // Game shell: pause menu (Esc / Start) with its settings panel, and the EventSystem menus need.
        SettingsPanel settingsPanel = MenuUIBuilder.SettingsPanel(root.transform);
        PauseMenu pauseMenu = MenuUIBuilder.PauseMenu(root.transform, settingsPanel);
        MapPanel map = MapTool.BuildPanel(root.transform); // the map screen (draws the map art first if it doesn't exist yet)
        FundPanel fund = FundUIBuilder.Build(root.transform); // Bram's Village Fund ledger
        EngineAssemblyPanel assembly = EngineAssemblyBuilder.Build(root.transform); // Room 8: both players rebuild the engine
        DialoguePanel dialogue = DialogueUIBuilder.Build(root.transform); // villagers' conversations (NpcTalk)
        dialogue.transform.SetAsFirstSibling(); // drawn under the menus (pause, journal, map): later siblings draw on top
        StoryHudBuilder.Build(root.transform, MapTool.EnsureData(), !ModernHud); // room titles, story toasts (+ goal note, player cards in the old style) (under the dialogue box)
        if (ModernHud) ModernHudBuilder.Build(root.transform, MapTool.EnsureData()); // minimap, quest tracker, ability medallions (under the dialogue box)
        HudMenuBar menu = HudMenuBuilder.Build(root.transform, MapTool.EnsureData(), pauseMenu, settingsPanel, panel, dialogue.transform, ModernHud); // top-right menu icons (Quests opens the journal) + Inventory screen
        JournalUIBuilder.ConnectMenu(panel, menu); // the journal's side tabs open those screens
        HudBuilder.SolvedBanner(root.transform, MapTool.EnsureData(), ModernHud); // "room solved" banner at the top of the screen
        HudBuilder.SceneTransitionPrefab(new[] { MapTool.EnsureData() }); // Resources/SceneTransition (title card between scenes)
        panel.transform.SetAsLastSibling(); // the journal dims everything under it (HUD, cards, toasts); it pauses, so no menu opens over it
        settingsPanel.transform.SetAsLastSibling();
        MenuUIBuilder.EventSystemObject(root.transform);

        UIRoot ui = root.AddComponent<UIRoot>();
        ui.EditorSetup(labels, labelPrefab, panel);
        ui.EditorSetupMap(map);
        ui.EditorSetupFund(fund);
        ui.EditorSetupEngineAssembly(assembly);
        ui.EditorSetupDialogue(dialogue);
        if (ModernHud)
        {
            ui.EditorSetupPrompts(HudArt.Get("Hud_KeyCap"), KitSprite("UI_Dot")); // interact prompts: the HUD's white key cap + player dot
            ui.EditorSetupOverlay(new Color32(42, 30, 24, 255), ModernHudBuilder.ShadowMaterial()); // dark key text, shadowed verb
        }
        else ui.EditorSetupPrompts(KitSprite("UI_Button"), KitSprite("UI_Dot")); // interact prompts: wooden key-cap + player dot
        ui.EditorSetupPaper(KitSprite("UI_Card"), AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(JerseyFont)); // speech & notice boards
        HudArt.Ensure();
        ui.EditorSetupStoryCards(StoryUIArt.Get("Paper_Card"), JournalArt.Get("J_Ribbon"), HudArt.Get("Hud_Flourish"), KitSprite("UI_Dot"),
            JournalArt.EnsureTitleFont(), JournalArt.EnsureHandFont()); // end-of-region cards and credits (StoryCardView)
        ui.EditorSetupNotes(HudArt.Get("Note_Box"), HudArt.Get("Note_Tick")); // pinned notes (the notice board, PinnedNote)

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, CanvasPath);
        Object.DestroyImmediate(root);
        return saved;
    }

    private const string Kit = "Assets/_Project/Art/Sprites/UI";
    // The game HUD's style: true = the clean overlay (ModernHudBuilder: minimap, quest tracker, ability medallions, line
    // icons); false = the earlier paper cards (goal note, player cards, tiled icons, shard counter card).
    private const bool ModernHud = true;
    private const string JerseyFont = "Assets/_Project/Art/Fonts/Jersey10 SDF.asset";

    private static Sprite KitSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Kit}/{name}.png");

    private static void AddToScene(GameObject canvasPrefab)
    {
        if (Object.FindFirstObjectByType<UIRoot>(FindObjectsInactive.Include) != null) return; // already there

        GameObject managers = GameObject.Find("_Managers");
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(canvasPrefab);
        Undo.RegisterCreatedObjectUndo(instance, "Add UI_Canvas");
        if (managers != null) Undo.SetTransformParent(instance.transform, managers.transform, false, "Add UI_Canvas");
        EditorSceneManager.MarkSceneDirty(instance.scene);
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

    private static TextMeshProUGUI NewText(Transform parent, string name, float size, TextAlignmentOptions align, FontStyles style)
    {
        RectTransform rt = NewRect(parent, name);
        TextMeshProUGUI tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.fontSize = size;
        tmp.alignment = align;
        tmp.fontStyle = style;
        tmp.color = Color.white;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;
        return tmp;
    }
}

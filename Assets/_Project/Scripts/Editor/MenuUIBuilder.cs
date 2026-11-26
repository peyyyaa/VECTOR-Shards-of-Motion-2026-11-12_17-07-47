using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Builds the game-shell menus in the Motion Journal's field-notebook style (UI kit sprites + Jersey 10):
/// the pause menu and settings panel (added to UI_Canvas by UIPrefabBuilder) and the title screen's menu.
/// (The map screen is built by MapTool.)
/// Buttons work with mouse, keyboard (arrows + Enter) and gamepad (stick/d-pad + South) via the EventSystem.
/// </summary>
public static class MenuUIBuilder
{
    private const string Kit = "Assets/_Project/Art/Sprites/UI";
    private const string FontPath = "Assets/_Project/Art/Fonts/Jersey10 SDF.asset";
    private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
    public static readonly Color32 Ink = new Color32(74, 47, 28, 255), Paper = new Color32(255, 251, 240, 255), Green = new Color32(62, 98, 48, 255);

    private static TMP_FontAsset Font => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
    private static Sprite Sprite(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Kit}/{n}.png");

    // ------------------------------------------------------------------ pieces

    public static RectTransform Rect(Transform parent, string name, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    public static RectTransform Fullscreen(Transform parent, string name, Color dim)
    {
        RectTransform rt = Rect(parent, name, Vector2.zero, Vector2.zero);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = dim;
        img.raycastTarget = true; // blocks clicks to whatever is behind
        return rt;
    }

    public static RectTransform Card(Transform parent, string name, Vector2 pos, Vector2 size, string sprite = "UI_Card")
    {
        RectTransform rt = Rect(parent, name, pos, size);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = Sprite(sprite);
        img.type = Image.Type.Tiled;
        img.raycastTarget = false;
        return rt;
    }

    public static TMP_Text Text(Transform parent, string name, string text, float size, Color color, Vector2 pos, Vector2 box,
        TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        RectTransform rt = Rect(parent, name, pos, box);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (Font != null) t.font = Font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        return t;
    }

    /// <summary>A kit button: paper key-cap, tints when selected/hovered, pressed sprite when clicked.</summary>
    public static Button Button(Transform parent, string name, string label, Vector2 pos, float width, out TMP_Text text)
    {
        RectTransform rt = Rect(parent, name, pos, new Vector2(width, 66f));
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = Sprite("UI_Button");
        img.type = Image.Type.Sliced;
        Button b = rt.gameObject.AddComponent<Button>();
        ColorBlock c = b.colors;
        c.normalColor = new Color(0.92f, 0.9f, 0.86f);
        c.highlightedColor = Color.white;
        c.selectedColor = new Color(1f, 0.93f, 0.7f); // keyboard/gamepad focus: warm highlight
        c.pressedColor = new Color(0.85f, 0.8f, 0.7f);
        b.colors = c;
        text = Text(rt, "Label", label, 34f, Paper, new Vector2(0f, 4f), new Vector2(width - 20f, 56f)); // light text: the key-cap is dark wood
        return b;
    }

    public static Button Button(Transform parent, string name, string label, Vector2 pos, float width) => Button(parent, name, label, pos, width, out _);

    public static Slider Slider(Transform parent, string label, Vector2 pos)
    {
        Text(parent, label + " Label", label, 30f, Ink, pos + new Vector2(-250f, 0f), new Vector2(300f, 44f), TextAlignmentOptions.Left);
        GameObject go = DefaultControls.CreateSlider(new DefaultControls.Resources());
        go.name = label + " Slider";
        go.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchoredPosition = pos + new Vector2(170f, 0f);
        rt.sizeDelta = new Vector2(420f, 24f);
        Slider s = go.GetComponent<Slider>();
        s.minValue = 0f; s.maxValue = 1f;
        foreach (Image img in go.GetComponentsInChildren<Image>(true))
        {
            if (img.name == "Background") img.color = new Color32(176, 150, 110, 255);
            else if (img.name == "Fill") img.color = Green;
            else if (img.name == "Handle") { img.sprite = Sprite("UI_Button"); img.color = Color.white; }
        }
        ColorBlock c = s.colors;
        c.selectedColor = new Color(1f, 0.85f, 0.5f);
        s.colors = c;
        return s;
    }

    public static CycleOption Cycle(Transform parent, string label, Vector2 pos)
    {
        Text(parent, label + " Label", label, 30f, Ink, pos + new Vector2(-250f, 0f), new Vector2(300f, 44f), TextAlignmentOptions.Left);
        Button b = Button(parent, label + " Option", "", pos + new Vector2(170f, 0f), 420f, out TMP_Text value);
        CycleOption cycle = b.gameObject.AddComponent<CycleOption>();
        cycle.EditorSetup(value);
        return cycle;
    }

    public static void EventSystemObject(Transform parent)
    {
        GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        es.transform.SetParent(parent, false);
    }

    // ------------------------------------------------------------------ panels

    // Pause and Settings are built by PaperMenuBuilder (Humble Paper style); kept here so every caller stays the same.
    public static SettingsPanel SettingsPanel(Transform canvas) => PaperMenuBuilder.Settings(canvas);

    public static PauseMenu PauseMenu(Transform canvas, SettingsPanel settings) => PaperMenuBuilder.Pause(canvas, settings, MapTool.EnsureData());
}

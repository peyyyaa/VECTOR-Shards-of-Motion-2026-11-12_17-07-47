using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the dialogue box (DialoguePanel) into UI_Canvas: along the bottom of the screen, a stack of two parchment sheets
/// (Humble Paper UI's card, the back one darker and offset), the speaker as a big outlined bust in front of the paper on
/// the left (standing on its bottom border, rising over the top edge), their name on the ribbon over the top edge, the
/// line (typed out, right of the bust), up to four topic choices, and a bobbing "next" arrow with the Interact keys. Called by UIPrefabBuilder (Create UI Prefabs). Art: StoryUIArt + the UI kit.
/// Shared menu look: each topic row has the Settings rows' focus strip and cursor (JournalArt M_Strip / M_Cursor,
/// colours from MenuTheme); the "next" keys are the HUD's white key caps with each player's colour dot; the arrow is
/// in the accent colour.
/// Canvas units are 1080p pixels; the Humble card shows at 2x, the kit at 3x (their own pixel sizes).
/// </summary>
public static class DialogueUIBuilder
{
    private const string Kit = "Assets/_Project/Art/Sprites/UI";
    private static readonly Vector2 BoxSize = new Vector2(1440f, 290f);
    private const float BoxY = -540f + 40f + 145f; // its bottom 40 px above the screen's bottom edge
    // The speaker's bust, in FRONT of the paper on the left: the space it may fill (a ~130 px outlined portrait at 3x),
    // its centre in the box (box-local x), and how far above the box's bottom edge it stands (on the inner border).
    private static readonly Vector2 BustBox = new Vector2(400f, 420f);
    private const float BustX = -480f, BustInset = 16f;

    private static Sprite KitSprite(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Kit}/{n}.png");

    public static DialoguePanel Build(Transform canvas)
    {
        StoryUIArt.Ensure();
        Sprite card = StoryUIArt.Get("Paper_Card");

        RectTransform root = MenuUIBuilder.Rect(canvas, "DialoguePanel", Vector2.zero, Vector2.zero);
        root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
        CanvasGroup group = root.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        RectTransform box = MenuUIBuilder.Rect(root, "Box", new Vector2(0f, BoxY), BoxSize);
        Sheet(box, "Back_Sheet", card, new Vector2(-14f, -12f), BoxSize, new Color(0.84f, 0.76f, 0.6f));
        Sheet(box, "Front_Sheet", card, Vector2.zero, BoxSize, Color.white);

        // The speaker: a big bust in FRONT of the paper on the left, standing on the box's inner bottom border and rising
        // over its top edge, facing the text (sticker outline, flat bottom: DialoguePanel.ShowPortrait).
        float bustBottom = -BoxSize.y * 0.5f + BustInset;
        RectTransform bust = MenuUIBuilder.Rect(box, "Portrait_Holder", new Vector2(BustX, bustBottom), BustBox);
        bust.pivot = new Vector2(0.5f, 0f);
        bust.anchoredPosition = new Vector2(BustX, bustBottom);
        RectTransform faceRt = MenuUIBuilder.Rect(bust, "Portrait", Vector2.zero, new Vector2(384f, 384f));
        faceRt.anchorMin = faceRt.anchorMax = new Vector2(0.5f, 0f);
        faceRt.pivot = new Vector2(0.5f, 0f);
        faceRt.anchoredPosition = Vector2.zero;
        Image face = faceRt.gameObject.AddComponent<Image>();
        face.raycastTarget = false;
        face.preserveAspect = true;

        // Name on the ribbon, over the box's top edge, at the start of the text (right of the bust).
        float textLeft = BustX + BustBox.x * 0.5f + 20f, textWidth = BoxSize.x * 0.5f - 70f - textLeft;
        RectTransform ribbonRt = MenuUIBuilder.Rect(box, "Name_Ribbon", new Vector2(textLeft + 170f, BoxSize.y * 0.5f + 6f), new Vector2(380f, 66f));
        Image ribbon = ribbonRt.gameObject.AddComponent<Image>();
        ribbon.sprite = KitSprite("UI_Ribbon");
        ribbon.type = Image.Type.Sliced;
        ribbon.raycastTarget = false;
        TMP_Text name = MenuUIBuilder.Text(ribbonRt, "Name", "Wren Alder", 36f, MenuUIBuilder.Green, new Vector2(0f, 4f), new Vector2(340f, 56f));

        // The line, and the topic choices in the same space.
        TMP_Text body = MenuUIBuilder.Text(box, "Line", "", 34f, MenuUIBuilder.Ink, new Vector2(textLeft + textWidth * 0.5f, 8f), new Vector2(textWidth, 210f),
                                           TextAlignmentOptions.TopLeft);
        body.textWrappingMode = TextWrappingModes.Normal;
        body.lineSpacing = 6f;
        TMP_Text[] choices = new TMP_Text[4];
        GameObject[] rows = new GameObject[choices.Length];
        Image[] strips = new Image[choices.Length], cursors = new Image[choices.Length];
        for (int i = 0; i < choices.Length; i++)
        {
            // A row: the focus strip behind, the cursor at its left, the text inset past the cursor.
            RectTransform row = MenuUIBuilder.Rect(box, $"Choice_{i + 1}", new Vector2(textLeft + textWidth * 0.5f - 10f, 78f - i * 50f), new Vector2(textWidth + 20f, 48f));
            strips[i] = Img(row, "FocusStrip", JournalArt.Get("M_Strip"), Vector2.zero, row.sizeDelta);
            strips[i].type = Image.Type.Sliced;
            strips[i].enabled = false;
            cursors[i] = Img(row, "Cursor", JournalArt.Get("M_Cursor"), new Vector2(-row.sizeDelta.x * 0.5f + 20f, 0f), Vector2.zero);
            cursors[i].enabled = false;
            choices[i] = MenuUIBuilder.Text(row, "Text", "", 32f, MenuUIBuilder.Ink, new Vector2(18f, 0f), new Vector2(textWidth - 16f, 46f), TextAlignmentOptions.Left);
            rows[i] = row.gameObject;
            row.gameObject.SetActive(false);
        }

        // "Next": the players' Interact keys and a bobbing arrow pointing down, bottom right.
        RectTransform nextHolder = MenuUIBuilder.Rect(box, "Next_Holder", new Vector2(BoxSize.x * 0.5f - 70f, -BoxSize.y * 0.5f + 46f), new Vector2(40f, 40f));
        RectTransform nextRt = MenuUIBuilder.Rect(nextHolder, "Next", Vector2.zero, new Vector2(36f, 36f));
        Image arrow = nextRt.gameObject.AddComponent<Image>();
        arrow.sprite = KitSprite("UI_ArrowHead");
        arrow.color = PaperMenuBuilder.EnsureTheme().accent;
        arrow.raycastTarget = false;
        arrow.preserveAspect = true;
        nextRt.localRotation = Quaternion.Euler(0f, 0f, -90f); // the kit's arrowhead points right: turn it down
        TMP_Text keys = MenuUIBuilder.Text(nextRt.parent, "Keys", "", 26f, new Color32(107, 74, 46, 255), new Vector2(-120f, 0f),
                                           new Vector2(200f, 36f), TextAlignmentOptions.Right); // used only without key caps

        // Key caps (P1, P2), placed by DialoguePanel to the left of the arrow.
        HudArt.Ensure();
        RectTransform[] caps = new RectTransform[2];
        TMP_Text[] capTexts = new TMP_Text[2];
        Image[] dots = new Image[2];
        for (int i = 0; i < caps.Length; i++)
        {
            caps[i] = MenuUIBuilder.Rect(nextHolder, $"KeyCap_P{i + 1}", Vector2.zero, new Vector2(60f, 40f));
            caps[i].pivot = new Vector2(1f, 0.5f);
            Image cap = caps[i].gameObject.AddComponent<Image>();
            cap.sprite = HudArt.Get("Hud_KeyCap");
            cap.type = Image.Type.Sliced;
            cap.raycastTarget = false;
            capTexts[i] = MenuUIBuilder.Text(caps[i], "Key", "E", 26f, new Color32(42, 30, 24, 255), Vector2.zero, Vector2.zero);
            RectTransform kr = capTexts[i].rectTransform;
            kr.anchorMin = Vector2.zero; kr.anchorMax = Vector2.one; kr.offsetMin = new Vector2(0f, 5f); kr.offsetMax = Vector2.zero;
            dots[i] = Img(caps[i], "Dot", KitSprite("UI_Dot"), Vector2.zero, new Vector2(10f, 10f));
            dots[i].rectTransform.anchorMin = dots[i].rectTransform.anchorMax = new Vector2(0f, 1f);
            dots[i].rectTransform.anchoredPosition = new Vector2(8f, -8f);
            caps[i].gameObject.SetActive(false);
        }

        DialoguePanel panel = root.gameObject.AddComponent<DialoguePanel>();
        panel.EditorSetup(group, face, name, ribbon, body, nextRt, keys, choices);
        panel.EditorSetupFocus(PaperMenuBuilder.EnsureTheme(), rows, strips, cursors);
        panel.EditorSetupKeyCaps(caps, capTexts, dots);
        root.gameObject.SetActive(false);
        return panel;
    }

    // An image; size zero = the sprite's own size (its pixels at their import scale).
    private static Image Img(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size)
    {
        RectTransform rt = MenuUIBuilder.Rect(parent, name, pos, size);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        if (size == Vector2.zero && sprite != null) img.SetNativeSize();
        return img;
    }

    private static void Sheet(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size, Color color)
    {
        RectTransform rt = MenuUIBuilder.Rect(parent, name, pos, size);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = false;
    }
}

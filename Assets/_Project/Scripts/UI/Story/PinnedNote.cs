using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A paper notice pinned above something in the world (the village notice board's Field Requests): a parchment card
/// with a red pin, a blackletter title, a handwritten signature, a thin rule, a checklist (a drawn box per row, a moss
/// tick and grey struck-through text once done, progress like "1/6" on the right) and a footer line.
/// It grows UPWARD from its anchor point, so whatever sits under it (the interact prompt) stays visible.
/// Built in code inside UI_Canvas's label container (so it fades with the world labels while the journal is open);
/// art and fonts come from UIRoot (Story Cards and Note checkbox sprites). Without them, Create() returns null and the
/// caller falls back to a plain paper label.
/// </summary>
[DefaultExecutionOrder(1000)] // after the room camera moves, like ScreenLabel
public class PinnedNote : MonoBehaviour
{
    public struct Row
    {
        public string text;
        public string progress; // e.g. "1/6", or empty
        public bool done;
    }

    private const float Width = 640f, PadX = 34f, RowH = 38f;
    private static readonly Color Ink = new Color32(34, 40, 40, 255), Soft = new Color32(92, 88, 78, 255);
    private static readonly Color Done = new Color32(138, 128, 110, 255), Moss = new Color32(75, 102, 38, 255);

    private RectTransform root;
    private TMP_Text title, signature, footer;
    private Image rule;
    private RectTransform rowsRoot;
    private Sprite box, tick;
    private TMP_FontAsset body;
    private int builtRows = -1;
    private Image[] marks = new Image[0];
    private TMP_Text[] texts = new TMP_Text[0], progress = new TMP_Text[0];

    /// <summary>Where the note's bottom edge sits, in world coordinates.</summary>
    public Vector3 WorldPosition { get; set; }

    /// <summary>Makes a note in the UI_Canvas label container, or null if the scene's UI_Canvas lacks the art.</summary>
    public static PinnedNote Create(string name)
    {
        UIRoot ui = UIRoot.Instance;
        if (ui == null || ui.LabelContainer == null || ui.StoryCardSprite == null || ui.NoteBoxSprite == null || ui.NoteTickSprite == null) return null;
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(ui.LabelContainer, false);
        PinnedNote note = go.AddComponent<PinnedNote>();
        note.Build(ui);
        return note;
    }

    private void Build(UIRoot ui)
    {
        root = (RectTransform)transform;
        root.pivot = new Vector2(0.5f, 0f);
        root.sizeDelta = new Vector2(Width, 200f);
        GetComponent<CanvasGroup>().blocksRaycasts = false;
        box = ui.NoteBoxSprite;
        tick = ui.NoteTickSprite;
        body = ui.PaperFont;

        Image paper = gameObject.AddComponent<Image>();
        paper.sprite = ui.StoryCardSprite;
        paper.type = Image.Type.Sliced;
        paper.raycastTarget = false;

        title = Text("Title", ui.TitleFont != null ? ui.TitleFont : body, 38f, Ink, TextAlignmentOptions.Center);
        signature = Text("Signature", ui.HandFont != null ? ui.HandFont : body, 30f, Soft, TextAlignmentOptions.Right);
        rule = NewImage("Rule", null, new Color(Soft.r, Soft.g, Soft.b, 0.45f));
        rowsRoot = NewRect(transform, "Rows");
        rowsRoot.anchorMin = rowsRoot.anchorMax = new Vector2(0.5f, 1f);
        rowsRoot.pivot = new Vector2(0.5f, 1f);
        footer = Text("Footer", body, 22f, Soft, TextAlignmentOptions.Right);

        if (ui.StoryDotSprite != null) // the pin, over the top edge
        {
            Image pin = NewImage("Pin", ui.StoryDotSprite, new Color32(178, 68, 58, 255));
            Place(pin.rectTransform, new Vector2(0f, -6f), new Vector2(18f, 18f));
            Image shine = NewImage("Pin Shine", ui.StoryDotSprite, new Color32(232, 140, 128, 255));
            shine.transform.SetParent(pin.transform, false);
            shine.rectTransform.anchorMin = shine.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            shine.rectTransform.anchoredPosition = new Vector2(-3f, 3f);
            shine.rectTransform.sizeDelta = new Vector2(6f, 6f);
        }
    }

    /// <summary>Fills the note in: title and signature, the checklist, and a footer line (empty hides it).</summary>
    public void Show(string titleText, string signatureText, Row[] rows, string footerText)
    {
        if (builtRows != rows.Length) BuildRows(rows.Length);
        title.text = titleText;
        signature.text = signatureText;
        footer.text = footerText ?? "";
        for (int i = 0; i < rows.Length; i++)
        {
            Row r = rows[i];
            marks[i].sprite = r.done ? tick : box;
            texts[i].text = r.done ? $"<s>{r.text}</s>" : r.text;
            texts[i].color = r.done ? Done : Ink;
            progress[i].text = r.done ? "" : r.progress ?? "";
        }

        // Top to bottom: pin space, title, signature, rule, rows, footer.
        float y = -30f;
        Place(title.rectTransform, new Vector2(0f, y - 22f), new Vector2(Width - 2f * PadX, 46f)); y -= 46f;
        Place(signature.rectTransform, new Vector2(0f, y - 14f), new Vector2(Width - 2f * PadX, 32f)); y -= 34f;
        Place(rule.rectTransform, new Vector2(0f, y - 4f), new Vector2(Width - 2f * PadX, 2f)); y -= 14f;
        rowsRoot.anchoredPosition = new Vector2(0f, y);
        rowsRoot.sizeDelta = new Vector2(Width - 2f * PadX, rows.Length * RowH);
        y -= rows.Length * RowH;
        bool hasFooter = !string.IsNullOrEmpty(footer.text);
        footer.gameObject.SetActive(hasFooter);
        if (hasFooter) { Place(footer.rectTransform, new Vector2(0f, y - 18f), new Vector2(Width - 2f * PadX, 28f)); y -= 30f; }
        root.sizeDelta = new Vector2(Width, -y + 24f);
    }

    private void BuildRows(int count)
    {
        foreach (Transform child in rowsRoot) Destroy(child.gameObject);
        marks = new Image[count];
        texts = new TMP_Text[count];
        progress = new TMP_Text[count];
        float inner = Width - 2f * PadX;
        for (int i = 0; i < count; i++)
        {
            RectTransform row = NewRect(rowsRoot, "Row " + (i + 1));
            row.anchorMin = row.anchorMax = new Vector2(0.5f, 1f);
            row.anchoredPosition = new Vector2(0f, -RowH * (i + 0.5f));
            row.sizeDelta = new Vector2(inner, RowH);
            marks[i] = NewImage("Box", box, Color.white);
            marks[i].transform.SetParent(row, false);
            marks[i].rectTransform.anchorMin = marks[i].rectTransform.anchorMax = new Vector2(0f, 0.5f);
            marks[i].rectTransform.anchoredPosition = new Vector2(11f, 0f);
            marks[i].rectTransform.sizeDelta = new Vector2(22f, 22f);
            texts[i] = Text("Text", body, 26f, Ink, TextAlignmentOptions.MidlineLeft, row);
            texts[i].rectTransform.anchorMin = new Vector2(0f, 0f);
            texts[i].rectTransform.anchorMax = new Vector2(1f, 1f);
            texts[i].rectTransform.offsetMin = new Vector2(34f, 0f);
            texts[i].rectTransform.offsetMax = new Vector2(-70f, 0f);
            texts[i].enableAutoSizing = true; texts[i].fontSizeMax = 26f; texts[i].fontSizeMin = 18f;
            progress[i] = Text("Progress", body, 24f, Moss, TextAlignmentOptions.MidlineRight, row);
            progress[i].rectTransform.anchorMin = new Vector2(1f, 0f);
            progress[i].rectTransform.anchorMax = new Vector2(1f, 1f);
            progress[i].rectTransform.pivot = new Vector2(1f, 0.5f);
            progress[i].rectTransform.anchoredPosition = Vector2.zero;
            progress[i].rectTransform.sizeDelta = new Vector2(70f, 0f);
        }
        builtRows = count;
    }

    private void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        Vector3 screen = cam.WorldToScreenPoint(WorldPosition);
        transform.position = new Vector3(Mathf.Round(screen.x), Mathf.Round(screen.y), 0f);
    }

    // ------------------------------------------------------------------ helpers (children are placed from the top edge)

    private void Place(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static RectTransform NewRect(Transform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private Image NewImage(string name, Sprite sprite, Color color)
    {
        Image img = NewRect(transform, name).gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private TMP_Text Text(string name, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align, Transform parent = null)
    {
        TextMeshProUGUI t = NewRect(parent != null ? parent : transform, name).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }
}

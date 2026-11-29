using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The look of the full-screen story cards (end of region: RegionFinale; the ending: CreditsRoll), built in code on
/// their overlay canvas: a night sky with a few twinkling stars, and a parchment card in the middle (Humble's card, a
/// darker sheet beneath, like the dialogue box) with the menus' title ribbon carrying the heading in blackletter.
///   Normal - heading on the ribbon, a title, the gold flourish, the body text;
///   Big    - a large blackletter title (the game's name, "Thank you for playing!") with a line under it;
///   Wren   - the body in Wren's handwriting (Caveat), signed "— Wren".
/// Art and fonts come from UIRoot (Story Cards, set by Create UI Prefabs). Without them (no UI_Canvas in the scene) it
/// falls back to plain text on the night sky, so the sequences always play. Fade it with Alpha.
/// </summary>
public class StoryCardView : MonoBehaviour
{
    public enum Style { Normal, Big, Wren }

    private static readonly Color Ink = new Color32(34, 40, 40, 255), Soft = new Color32(92, 88, 78, 255);
    private static readonly Color Back = new Color(0.84f, 0.76f, 0.6f);
    private const float CardW = 1360f, CardH = 560f;

    private CanvasGroup card;
    private Image ribbon, flourish;
    private TMP_Text heading, title, body, signature;
    private TMP_FontAsset jersey, blackletter, hand;
    private bool paper;
    private RectTransform[] stars = new RectTransform[0];
    private Image[] starImages = new Image[0];
    private float[] starPhase = new float[0];

    /// <summary>The card's opacity (the night sky stays).</summary>
    public float Alpha { get => card.alpha; set => card.alpha = value; }

    /// <summary>Adds the view to 'root' (which has the overlay Canvas) and builds the sky and the card.</summary>
    public static StoryCardView Build(Transform root)
    {
        StoryCardView v = root.gameObject.AddComponent<StoryCardView>();
        v.Make();
        return v;
    }

    private void Make()
    {
        UIRoot ui = UIRoot.Instance;
        jersey = ui != null ? ui.PaperFont : null;
        blackletter = ui != null ? ui.TitleFont : null;
        hand = ui != null ? ui.HandFont : null;
        Sprite cardSprite = ui != null ? ui.StoryCardSprite : null;
        paper = cardSprite != null;

        Image night = NewImage(transform, "Night", null, Vector2.zero, Vector2.zero);
        Stretch(night.rectTransform);
        night.color = new Color(0.03f, 0.05f, 0.08f, 1f);
        if (ui != null && ui.StoryDotSprite != null) MakeStars(ui.StoryDotSprite);

        RectTransform cardRt = NewRect(transform, "Card", new Vector2(0f, -20f), new Vector2(CardW, CardH));
        card = cardRt.gameObject.AddComponent<CanvasGroup>();
        card.alpha = 0f;
        card.blocksRaycasts = false;

        if (paper)
        {
            Image back = NewImage(cardRt, "Back Sheet", cardSprite, new Vector2(-14f, -12f), new Vector2(CardW, CardH));
            back.type = Image.Type.Sliced;
            back.color = Back;
            Image front = NewImage(cardRt, "Front Sheet", cardSprite, Vector2.zero, new Vector2(CardW, CardH));
            front.type = Image.Type.Sliced;
            if (ui.StoryRibbonSprite != null)
            {
                ribbon = NewImage(cardRt, "Ribbon", ui.StoryRibbonSprite, new Vector2(0f, CardH / 2f - 28f), Vector2.zero);
                ribbon.SetNativeSize();
            }
            if (ui.StoryFlourishSprite != null) flourish = NewImage(cardRt, "Flourish", ui.StoryFlourishSprite, Vector2.zero, new Vector2(303f, 21f));
        }

        heading = NewText(cardRt, "Heading", paper && blackletter != null ? blackletter : jersey, paper ? 40f : 30f,
            paper ? Ink : new Color(0.55f, 0.9f, 1f, 0.8f), paper ? new Vector2(0f, CardH / 2f + 8f) : new Vector2(0f, 270f),
            paper ? new Vector2(480f, 56f) : new Vector2(1400f, 50f)); // inside the ribbon's band
        heading.enableAutoSizing = true; heading.fontSizeMax = heading.fontSize; heading.fontSizeMin = 22f;
        heading.textWrappingMode = TextWrappingModes.NoWrap;
        title = NewText(cardRt, "Title", jersey, 56f, paper ? Ink : new Color(1f, 0.85f, 0.5f), Vector2.zero, new Vector2(1240f, 80f));
        body = NewText(cardRt, "Body", jersey, 34f, paper ? Soft : new Color(0.92f, 0.95f, 1f), Vector2.zero, new Vector2(1220f, 300f));
        body.enableAutoSizing = true; body.fontSizeMin = 22f;
        signature = NewText(cardRt, "Signature", hand != null ? hand : jersey, 44f, Ink, new Vector2(380f, -210f), new Vector2(420f, 60f));
        signature.alignment = TextAlignmentOptions.Right;
        signature.text = "— Wren";
    }

    /// <summary>Shows one card's text (empty strings hide that part).</summary>
    public void Show(string headingText, string titleText, string bodyText, Style style = Style.Normal)
    {
        bool hasHeading = !string.IsNullOrEmpty(headingText), hasTitle = !string.IsNullOrEmpty(titleText);
        heading.text = headingText ?? "";
        if (ribbon != null) ribbon.enabled = hasHeading;
        signature.gameObject.SetActive(style == Style.Wren);

        title.text = titleText ?? "";
        title.gameObject.SetActive(hasTitle && style != Style.Wren);
        TMP_FontAsset titleFont = style == Style.Big && blackletter != null ? blackletter : jersey;
        if (titleFont != null) title.font = titleFont;
        title.fontSize = style == Style.Big ? 88f : 56f;

        body.text = bodyText ?? "";
        TMP_FontAsset bodyFont = style == Style.Wren && hand != null ? hand : jersey;
        if (bodyFont != null) body.font = bodyFont;
        body.fontSizeMax = style == Style.Wren ? 48f : style == Style.Big ? 32f : 36f;
        body.color = paper ? (style == Style.Wren ? Ink : Soft) : body.color;

        // Layout (card centre = 0). Without a title the body takes the middle of the card.
        if (style == Style.Big)
        {
            Place(title.rectTransform, new Vector2(0f, 60f), new Vector2(1240f, 120f));
            PlaceFlourish(-14f, true);
            Place(body.rectTransform, new Vector2(0f, -120f), new Vector2(1180f, 150f));
        }
        else if (style == Style.Wren)
        {
            PlaceFlourish(0f, false);
            Place(body.rectTransform, new Vector2(0f, 20f), new Vector2(1160f, 360f));
        }
        else if (hasTitle)
        {
            Place(title.rectTransform, new Vector2(0f, 150f), new Vector2(1240f, 80f));
            PlaceFlourish(100f, true);
            Place(body.rectTransform, new Vector2(0f, -70f), new Vector2(1220f, 300f));
        }
        else
        {
            PlaceFlourish(0f, false);
            Place(body.rectTransform, new Vector2(0f, -10f), new Vector2(1220f, 420f));
        }
        if (!paper) // the plain fallback keeps the old positions
        {
            Place(title.rectTransform, new Vector2(0f, 110f), new Vector2(1400f, 90f));
            Place(body.rectTransform, new Vector2(0f, -60f), new Vector2(1400f, 300f));
        }
    }

    private void Update()
    {
        float t = Time.unscaledTime;
        for (int i = 0; i < starImages.Length; i++)
        {
            Color c = starImages[i].color;
            c.a = 0.35f + 0.45f * (0.5f + 0.5f * Mathf.Sin(t * (0.8f + starPhase[i] * 0.3f) + starPhase[i] * 6f));
            starImages[i].color = c;
        }
    }

    // ~70 small stars across the sky (fixed seed: the same sky every time).
    private void MakeStars(Sprite dot)
    {
        System.Random r = new System.Random(19);
        int n = 70;
        stars = new RectTransform[n];
        starImages = new Image[n];
        starPhase = new float[n];
        for (int i = 0; i < n; i++)
        {
            float size = r.Next(2, 4) * 2f;
            Vector2 pos = new Vector2((float)(r.NextDouble() - 0.5) * 1900f, (float)(r.NextDouble() - 0.5) * 1060f);
            Image img = NewImage(transform, "Star", dot, pos, new Vector2(size, size));
            img.color = new Color(1f, 0.96f, 0.85f, 0.6f);
            stars[i] = img.rectTransform;
            starImages[i] = img;
            starPhase[i] = (float)r.NextDouble();
        }
    }

    private void PlaceFlourish(float y, bool on)
    {
        if (flourish == null) return;
        flourish.enabled = on;
        flourish.rectTransform.anchoredPosition = new Vector2(0f, y);
    }

    private static void Place(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static RectTransform NewRect(Transform parent, string name, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    private static Image NewImage(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size)
    {
        Image img = NewRect(parent, name, pos, size).gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }

    private static TMP_Text NewText(Transform parent, string name, TMP_FontAsset font, float size, Color color, Vector2 pos, Vector2 box)
    {
        TextMeshProUGUI t = NewRect(parent, name, pos, box).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        return t;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}

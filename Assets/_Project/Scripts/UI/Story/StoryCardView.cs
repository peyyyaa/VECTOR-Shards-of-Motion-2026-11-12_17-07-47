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
/// The RIBBON grows to fit its heading: its art is cut in five (two tails, the scalloped middle, and the two plain strips
/// either side of it, which are the only parts that stretch), so a long heading never runs onto the tails.
/// The text is laid out as ONE block (title, flourish, body) centred on the card, measured from the body's real height.
/// A card can carry a MEMORY: a photo (a room capture, or a crop of the painted map) in a polaroid frame pinned to the
/// left of the note, tilted a little, with a handwritten caption; the text then takes the right-hand side.
/// Art and fonts come from UIRoot (Story Cards, set by Create UI Prefabs). Without them (no UI_Canvas in the scene) it
/// falls back to plain text on the night sky, so the sequences always play. Fade it with Alpha.
/// </summary>
public class StoryCardView : MonoBehaviour
{
    public enum Style { Normal, Big, Wren }

    private static readonly Color Ink = new Color32(34, 40, 40, 255), Soft = new Color32(92, 88, 78, 255);
    private static readonly Color Back = new Color(0.84f, 0.76f, 0.6f);
    private const float CardW = 1360f, CardH = 560f;
    private const float TitleH = 70f, FlourishH = 21f, Gap = 22f, BodyMaxH = 330f;

    // The ribbon art (J_Ribbon, 300 x 96 px) cut at these x positions: left tail | plain strip | scalloped middle |
    // plain strip | right tail. Only the plain strips stretch. The flat band the heading sits on runs from 64 to 236.
    private static readonly float[] RibbonCuts = { 0f, 80f, 88f, 212f, 220f, 300f };
    private const float RibbonBandLeft = 64f, RibbonBandRight = 236f, HeadingPadding = 56f, HeadingMax = 40f;

    // The polaroid: the photo (16:9) in a white frame with a deeper bottom strip for the caption.
    private static readonly Vector2 PhotoSize = new Vector2(400f, 225f);
    private const float FrameSide = 18f, FrameBottom = 74f, PolaroidX = -385f, PolaroidTilt = -3.5f;
    private const float TextColumnX = 250f, TextColumnW = 640f; // left edge -70: ~90 px of paper clear of the polaroid

    private CanvasGroup card;
    private RectTransform ribbonRoot;
    private Image[] ribbonParts = new Image[0];
    private float ribbonScale = 2f;
    private Image flourish;
    private TMP_Text heading, title, body, signature, caption;
    private RectTransform polaroid;
    private RawImage photo;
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
            MakePolaroid(cardRt);
            if (ui.StoryRibbonSprite != null) MakeRibbon(cardRt, ui.StoryRibbonSprite);
            if (ui.StoryFlourishSprite != null) flourish = NewImage(cardRt, "Flourish", ui.StoryFlourishSprite, Vector2.zero, new Vector2(303f, FlourishH));
        }

        heading = NewText(cardRt, "Heading", paper && blackletter != null ? blackletter : jersey, paper ? HeadingMax : 30f,
            paper ? Ink : new Color(0.55f, 0.9f, 1f, 0.8f), paper ? new Vector2(0f, CardH / 2f + 8f) : new Vector2(0f, 270f),
            paper ? new Vector2(RibbonBandRight - RibbonBandLeft, 56f) * new Vector2(ribbonScale, 1f) : new Vector2(1400f, 50f));
        heading.enableAutoSizing = true; heading.fontSizeMax = heading.fontSize; heading.fontSizeMin = 22f;
        heading.textWrappingMode = TextWrappingModes.NoWrap;
        title = NewText(cardRt, "Title", jersey, 56f, paper ? Ink : new Color(1f, 0.85f, 0.5f), Vector2.zero, new Vector2(1240f, 80f));
        body = NewText(cardRt, "Body", jersey, 40f, paper ? Soft : new Color(0.92f, 0.95f, 1f), Vector2.zero, new Vector2(1220f, 300f));
        body.enableAutoSizing = true; body.fontSizeMin = 22f;
        signature = NewText(cardRt, "Signature", hand != null ? hand : jersey, 44f, Ink, new Vector2(380f, -210f), new Vector2(420f, 60f));
        signature.alignment = TextAlignmentOptions.Right;
        signature.text = "— Wren";
    }

    // ------------------------------------------------------------------ the ribbon

    private void MakeRibbon(RectTransform cardRt, Sprite art)
    {
        ribbonRoot = NewRect(cardRt, "Ribbon", new Vector2(0f, CardH / 2f - 28f), Vector2.zero);
        ribbonParts = new Image[RibbonCuts.Length - 1];
        Rect r = art.rect;
        for (int i = 0; i < ribbonParts.Length; i++)
        {
            float x0 = RibbonCuts[i], w = RibbonCuts[i + 1] - RibbonCuts[i];
            Sprite piece = Sprite.Create(art.texture, new Rect(r.x + x0, r.y, w, r.height), new Vector2(0.5f, 0.5f), art.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            ribbonParts[i] = NewImage(ribbonRoot, "Ribbon " + i, piece, Vector2.zero, Vector2.zero);
        }
        ribbonParts[0].SetNativeSize();
        ribbonScale = ribbonParts[0].rectTransform.sizeDelta.x / (RibbonCuts[1] - RibbonCuts[0]); // canvas px per art px
        if (ribbonScale <= 0f) ribbonScale = 2f;
        LayoutRibbon(0f);
    }

    // Lays the five pieces side by side; the two plain strips are widened by 'extra' (canvas px) between them.
    private void LayoutRibbon(float extra)
    {
        if (ribbonRoot == null) return;
        float height = 96f * ribbonScale;
        float[] widths = new float[ribbonParts.Length];
        float total = 0f;
        for (int i = 0; i < widths.Length; i++)
        {
            widths[i] = (RibbonCuts[i + 1] - RibbonCuts[i]) * ribbonScale + (i == 1 || i == 3 ? extra * 0.5f : 0f);
            total += widths[i];
        }
        float x = -total / 2f;
        for (int i = 0; i < widths.Length; i++)
        {
            RectTransform rt = ribbonParts[i].rectTransform;
            rt.sizeDelta = new Vector2(widths[i] + (i < widths.Length - 1 ? 1f : 0f), height); // +1: no hairline seams
            rt.anchoredPosition = new Vector2(x + widths[i] / 2f, 0f);
            x += widths[i];
        }
    }

    // Grows the ribbon so the heading (at full size) fits on its flat band; very long headings shrink a little instead.
    private void FitHeading(string text)
    {
        if (ribbonRoot == null || !paper) return;
        float band = (RibbonBandRight - RibbonBandLeft) * ribbonScale;
        heading.fontSize = HeadingMax;
        float needed = string.IsNullOrEmpty(text) ? 0f : heading.GetPreferredValues(text).x + HeadingPadding;
        float extra = Mathf.Clamp(needed - band, 0f, 560f);
        LayoutRibbon(extra);
        heading.rectTransform.sizeDelta = new Vector2(band + extra - HeadingPadding * 0.5f, 56f);
    }

    // ------------------------------------------------------------------ the polaroid

    private void MakePolaroid(RectTransform cardRt)
    {
        Vector2 frame = new Vector2(PhotoSize.x + FrameSide * 2f, PhotoSize.y + FrameSide + FrameBottom);
        polaroid = NewRect(cardRt, "Polaroid", new Vector2(PolaroidX, -8f), frame);
        polaroid.localRotation = Quaternion.Euler(0f, 0f, PolaroidTilt);
        Sprite white = Solid();
        Image shadow = NewImage(polaroid, "Shadow", white, new Vector2(8f, -10f), frame);
        shadow.color = new Color(0.25f, 0.18f, 0.1f, 0.28f);
        Image paperFrame = NewImage(polaroid, "Frame", white, Vector2.zero, frame);
        paperFrame.color = new Color(0.97f, 0.95f, 0.9f);
        Image edge = NewImage(polaroid, "Photo Edge", white, new Vector2(0f, frame.y / 2f - FrameSide - PhotoSize.y / 2f), PhotoSize + new Vector2(4f, 4f));
        edge.color = new Color(0.55f, 0.5f, 0.42f);
        photo = NewRect(polaroid, "Photo", edge.rectTransform.anchoredPosition, PhotoSize).gameObject.AddComponent<RawImage>();
        photo.raycastTarget = false;
        caption = NewText(polaroid, "Caption", hand != null ? hand : jersey, 34f, Ink, new Vector2(0f, -frame.y / 2f + FrameBottom / 2f), new Vector2(frame.x - 30f, FrameBottom - 10f));
        caption.enableAutoSizing = true; caption.fontSizeMax = 34f; caption.fontSizeMin = 20f;
        caption.textWrappingMode = TextWrappingModes.NoWrap;
        Image pin = NewImage(polaroid, "Pin", Pin(), new Vector2(0f, frame.y / 2f - 6f), new Vector2(28f, 36f));
        pin.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -PolaroidTilt + 8f); // pushed in straight-ish
        polaroid.gameObject.SetActive(false);
    }

    private static Sprite solid, pin;

    private static Sprite Solid()
    {
        if (solid != null) return solid;
        Texture2D t = new Texture2D(1, 1) { filterMode = FilterMode.Point };
        t.SetPixel(0, 0, Color.white);
        t.Apply();
        return solid = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
    }

    // A little red push-pin, drawn in code (7 x 9 px, upscaled): a round head with a highlight and a short needle.
    private static Sprite Pin()
    {
        if (pin != null) return pin;
        string[] art =
        {
            "..ooo..",
            ".oHhoo.",
            "oHhooon",
            "ohooonn",
            "oooonnn",
            ".onnnn.",
            "..nnn..",
            "...s...",
            "...s...",
        };
        var colors = new System.Collections.Generic.Dictionary<char, Color>
        {
            { 'o', new Color32(196, 58, 52, 255) }, { 'n', new Color32(138, 34, 34, 255) }, { 'h', new Color32(236, 120, 100, 255) },
            { 'H', new Color32(255, 214, 196, 255) }, { 's', new Color32(120, 120, 128, 255) },
        };
        Texture2D t = new Texture2D(7, 9) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 9; y++)
            for (int x = 0; x < 7; x++)
                t.SetPixel(x, 8 - y, colors.TryGetValue(art[y][x], out Color c) ? c : Color.clear);
        t.Apply();
        return pin = Sprite.Create(t, new Rect(0, 0, 7, 9), new Vector2(0.5f, 0.5f), 1f);
    }

    // ------------------------------------------------------------------ showing a card

    /// <summary>Shows one card's text (empty strings hide that part). Memory: an optional photo for the polaroid (a
    /// whole texture, or the part of it given by Uv), with a handwritten caption.</summary>
    public void Show(string headingText, string titleText, string bodyText, Style style = Style.Normal,
                     Texture memory = null, Rect uv = default, string memoryCaption = null)
    {
        bool hasHeading = !string.IsNullOrEmpty(headingText), hasTitle = !string.IsNullOrEmpty(titleText);
        heading.text = headingText ?? "";
        if (ribbonRoot != null) ribbonRoot.gameObject.SetActive(hasHeading);
        FitHeading(heading.text);
        signature.gameObject.SetActive(style == Style.Wren);

        bool hasPhoto = paper && polaroid != null && memory != null && style == Style.Normal;
        if (polaroid != null) polaroid.gameObject.SetActive(hasPhoto);
        if (hasPhoto)
        {
            photo.texture = memory;
            photo.uvRect = uv.width > 0f && uv.height > 0f ? uv : new Rect(0f, 0f, 1f, 1f);
            caption.text = memoryCaption ?? "";
        }
        float cx = hasPhoto ? TextColumnX : 0f, w = hasPhoto ? TextColumnW : 1220f;

        title.text = titleText ?? "";
        title.gameObject.SetActive(hasTitle && style != Style.Wren);
        TMP_FontAsset titleFont = style == Style.Big && blackletter != null ? blackletter : jersey;
        if (titleFont != null) title.font = titleFont;
        title.fontSize = style == Style.Big ? 88f : 56f;
        title.enableAutoSizing = style != Style.Big; title.fontSizeMax = title.fontSize; title.fontSizeMin = 36f;

        body.text = bodyText ?? "";
        TMP_FontAsset bodyFont = style == Style.Wren && hand != null ? hand : jersey;
        if (bodyFont != null) body.font = bodyFont;
        body.fontSizeMax = style == Style.Wren ? 48f : style == Style.Big ? 32f : 40f;
        body.color = paper ? (style == Style.Wren ? Ink : Soft) : body.color;

        if (!paper) // the plain fallback keeps the old positions
        {
            Place(title.rectTransform, new Vector2(0f, 110f), new Vector2(1400f, 90f));
            Place(body.rectTransform, new Vector2(0f, -60f), new Vector2(1400f, 300f));
            return;
        }

        // Layout (card centre = 0; the ribbon covers the top, so the block centres a little below it).
        const float centre = -12f;
        if (style == Style.Big)
        {
            Place(title.rectTransform, new Vector2(0f, 60f), new Vector2(1240f, 120f));
            PlaceFlourish(0f, -14f, true);
            Place(body.rectTransform, new Vector2(0f, -120f), new Vector2(1180f, 150f));
        }
        else if (style == Style.Wren)
        {
            PlaceFlourish(0f, 0f, false);
            Place(body.rectTransform, new Vector2(0f, 20f), new Vector2(1160f, 360f));
        }
        else
        {
            // One block: [title, gap, flourish, gap] above the body, all centred on the card as a whole.
            float bodyH = Mathf.Min(BodyMaxH, BodyHeight(body.text, w));
            float headH = hasTitle ? TitleH + Gap + FlourishH + Gap : 0f;
            float top = centre + (headH + bodyH) / 2f;
            if (hasTitle)
            {
                Place(title.rectTransform, new Vector2(cx, top - TitleH / 2f), new Vector2(w, TitleH));
                PlaceFlourish(cx, top - TitleH - Gap - FlourishH / 2f, true);
            }
            else PlaceFlourish(cx, 0f, false);
            Place(body.rectTransform, new Vector2(cx, top - headH - bodyH / 2f), new Vector2(w, bodyH));
        }
    }

    // The body's height at its largest size in a column this wide (it shrinks to fit if that's over the limit).
    private float BodyHeight(string text, float width)
    {
        if (string.IsNullOrEmpty(text)) return 0f;
        body.fontSize = body.fontSizeMax;
        return Mathf.Ceil(body.GetPreferredValues(text, width, 0f).y) + 6f;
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

    private void PlaceFlourish(float x, float y, bool on)
    {
        if (flourish == null) return;
        flourish.enabled = on;
        flourish.rectTransform.anchoredPosition = new Vector2(x, y);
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

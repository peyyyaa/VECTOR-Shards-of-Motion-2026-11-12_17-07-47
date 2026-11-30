using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A topic players can ask a villager about (a choice in the dialogue box), with what the villager says.</summary>
[Serializable]
public class DialogueTopic
{
    public string label = "Ask about...";
    [TextArea(2, 4)] public string[] lines = new string[0];
}

/// <summary>
/// The dialogue box (part of UI_Canvas; opened by NpcTalk): a parchment card along the bottom of the screen with the
/// speaker as a big outlined bust in front of the paper on the left (rising over its top edge, facing the text;
/// ShowPortrait), their name on a ribbon, and the line typing itself out letter by letter.
///   - Either player's Interact: finishes the line at once if it is still typing, else goes on to the next line.
///   - A blinking arrow with the players' Interact keys shows when it is waiting.
///   - Topics (Wren): after the opening lines, a short list of questions ("What is momentum?" ... "Bye"). Move up/down
///     with either player's movement, Interact to ask; the answer plays, then the list comes back. "Bye" ends it.
///     The selected topic shows the menus' focus look (MenuTheme): a pressed-in paper strip, a small cursor and the
///     focus text colour (when the rows have strips; else a "> " marker).
///   - "Next": a key cap per player with their Interact key and colour dot (when built with caps; else plain text).
/// While it is open the players stand still (PlayerInputReader.GameplaySuspended): the world keeps moving, but the
/// conversation has their attention. The pause menu still works over it (typing follows game time, so it waits).
/// Setup: built by DialogueUIBuilder (Create UI Prefabs); UIRoot.Dialogue points to it.
/// </summary>
public class DialoguePanel : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private Image portrait;
    [SerializeField] private TMP_Text speakerName;
    [SerializeField] private Image nameRibbon;
    [SerializeField] private TMP_Text body;
    [SerializeField] private RectTransform next;
    [SerializeField] private TMP_Text nextKeys;
    [SerializeField] private TMP_Text[] choices = new TMP_Text[0];
    [SerializeField, Min(1f)] private float lettersPerSecond = 55f;
    [SerializeField] private Color choiceColor = new Color32(107, 74, 46, 255);
    [SerializeField] private Color choiceSelected = new Color32(162, 96, 41, 255);
    [Header("Focus look (optional)")]
    [SerializeField] private MenuTheme theme;
    [Tooltip("Per choice: the row object shown or hidden (holds the strip, cursor and text). Empty = the text itself.")]
    [SerializeField] private GameObject[] choiceRows = new GameObject[0];
    [SerializeField] private Image[] choiceStrips = new Image[0];
    [SerializeField] private Image[] choiceCursors = new Image[0];
    [Header("Next: key caps (optional)")]
    [SerializeField] private RectTransform[] keyCaps = new RectTransform[0];
    [SerializeField] private TMP_Text[] keyCapTexts = new TMP_Text[0];
    [SerializeField] private Image[] keyCapDots = new Image[0];
    [SerializeField] private Color[] playerColors = { new Color32(232, 132, 48, 255), new Color32(72, 186, 206, 255) };

    private enum State { Closed, Typing, Waiting, Choosing }
    private State state = State.Closed;
    private string[] lines = new string[0];
    private DialogueTopic[] topics;
    private int line, choice, openedFrame;
    private float shown, fade, moveCooldown;
    private Action onDone;
    private bool suspendedHere;
    private PlayerInputReader[] readers = new PlayerInputReader[0];

    public bool IsOpen => state != State.Closed;

    /// <summary>Starts a conversation. Topics (optional) are offered after the lines; On Done runs when it ends normally.</summary>
    public void Open(string speaker, Color nameColor, Sprite face, string[] say, DialogueTopic[] ask, Action done)
    {
        if (IsOpen || ((say == null || say.Length == 0) && (ask == null || ask.Length == 0))) return;
        gameObject.SetActive(true);
        Sfx.Play("paper_slide");
        readers = FindObjectsByType<PlayerInputReader>(FindObjectsSortMode.None);
        if (!PlayerInputReader.GameplaySuspended) { PlayerInputReader.GameplaySuspended = true; suspendedHere = true; }
        speakerName.text = speaker;
        // The ribbon takes a touch of the speaker's colour; the name is light cream on it, so it reads on any ribbon.
        if (nameRibbon != null) nameRibbon.color = Color.Lerp(Color.white, nameColor, 0.25f);
        speakerName.color = new Color32(255, 246, 228, 255);
        ShowPortrait(speaker, face);
        if (keyCaps != null && keyCaps.Length > 0) LayoutKeyCaps(); else nextKeys.text = KeyNames();
        lines = say ?? new string[0];
        topics = ask != null && ask.Length > 0 ? ask : null;
        onDone = done;
        openedFrame = Time.frameCount;
        fade = 0f;
        line = 0;
        if (lines.Length > 0) StartLine(lines[0]); else ShowChoices();
    }

    private void Update()
    {
        if (state == State.Closed) return;
        float dt = Time.deltaTime; // game time: the pause menu stops the conversation too
        fade = Mathf.MoveTowards(fade, 1f, dt * 6f);
        group.alpha = fade;
        bool press = Time.frameCount > openedFrame && AnyPress();

        switch (state)
        {
            case State.Typing:
                int before = Mathf.FloorToInt(shown);
                shown += lettersPerSecond * dt;
                if (Mathf.FloorToInt(shown) / 3 != before / 3) Sfx.Play("blip"); // a soft blip every few letters
                body.maxVisibleCharacters = Mathf.FloorToInt(shown);
                if (press) shown = body.textInfo.characterCount; // finish the line at once
                if (shown >= body.textInfo.characterCount) { body.maxVisibleCharacters = 99999; state = State.Waiting; }
                break;
            case State.Waiting:
                if (press) Advance();
                break;
            case State.Choosing:
                Choose(dt, press);
                break;
        }
        next.parent.gameObject.SetActive(state == State.Waiting); // the arrow and the key names beside it
        if (state == State.Waiting) next.anchoredPosition = new Vector2(next.anchoredPosition.x, -6f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)));
    }

    private void StartLine(string text)
    {
        state = State.Typing;
        SetChoicesVisible(false);
        body.gameObject.SetActive(true);
        body.text = text;
        body.maxVisibleCharacters = 0;
        body.ForceMeshUpdate();
        shown = 0f;
    }

    private void Advance()
    {
        line++;
        if (line < lines.Length) { StartLine(lines[line]); return; }
        if (topics != null) { ShowChoices(); return; }
        End();
    }

    private void ShowChoices()
    {
        state = State.Choosing;
        body.gameObject.SetActive(false);
        int count = Mathf.Min(choices.Length, topics.Length + 1);
        for (int i = 0; i < choices.Length; i++) Row(i).SetActive(i < count);
        choice = Mathf.Clamp(choice, 0, count - 1);
        moveCooldown = 0.2f;
        PaintChoices(count);
    }

    private void Choose(float dt, bool press)
    {
        int count = Mathf.Min(choices.Length, topics.Length + 1);
        float y = 0f;
        foreach (PlayerInputReader r in readers) if (r != null && Mathf.Abs(r.MenuMove.y) > Mathf.Abs(y)) y = r.MenuMove.y;
        moveCooldown -= dt;
        if (Mathf.Abs(y) < 0.3f) moveCooldown = Mathf.Min(moveCooldown, 0f); // let go: the next push moves at once
        else if (moveCooldown <= 0f)
        {
            choice = (choice + (y < 0f ? 1 : -1) + count) % count;
            moveCooldown = 0.22f;
        }
        PaintChoices(count);
        if (!press) return;
        if (choice >= topics.Length) { End(); return; } // "Bye"
        lines = topics[choice].lines;
        line = 0;
        if (lines.Length > 0) StartLine(lines[0]);
    }

    private void PaintChoices(int count)
    {
        MenuTheme t = theme != null ? theme : MenuTheme.Default;
        for (int i = 0; i < count; i++)
        {
            string label = i < topics.Length ? topics[i].label : "Bye";
            bool on = i == choice;
            Image strip = i < choiceStrips.Length ? choiceStrips[i] : null;
            if (strip != null)
            {
                choices[i].text = label;
                choices[i].color = on ? t.focusText : choiceColor;
                strip.enabled = on;
                strip.color = t.focusStrip;
                Image cursor = i < choiceCursors.Length ? choiceCursors[i] : null;
                if (cursor != null) { cursor.enabled = on; cursor.color = t.cursorOnPaper; }
            }
            else
            {
                choices[i].text = on ? $"> {label}" : $"   {label}";
                choices[i].color = on ? choiceSelected : choiceColor;
            }
        }
    }

    private GameObject Row(int i) => i < choiceRows.Length && choiceRows[i] != null ? choiceRows[i] : choices[i].gameObject;

    private void SetChoicesVisible(bool on)
    {
        for (int i = 0; i < choices.Length; i++) if (choices[i] != null) Row(i).SetActive(on);
    }

    // One key cap per player (P1 first), right-aligned against the arrow: their Interact key and colour dot.
    private void LayoutKeyCaps()
    {
        nextKeys.text = "";
        PlayerInputReader[] byIndex = new PlayerInputReader[keyCaps.Length];
        foreach (PlayerInputReader r in readers)
            if (r != null && r.PlayerIndex >= 0 && r.PlayerIndex < byIndex.Length) byIndex[r.PlayerIndex] = r;
        float x = -30f; // just left of the arrow
        for (int i = keyCaps.Length - 1; i >= 0; i--)
        {
            bool on = byIndex[i] != null && keyCaps[i] != null;
            if (keyCaps[i] != null) keyCaps[i].gameObject.SetActive(on);
            if (!on) continue;
            string key = byIndex[i].InteractDisplayName;
            keyCapTexts[i].text = key;
            float w = Mathf.Max(44f, keyCapTexts[i].GetPreferredValues(key).x + 26f);
            keyCaps[i].sizeDelta = new Vector2(w, keyCaps[i].sizeDelta.y);
            keyCaps[i].anchoredPosition = new Vector2(x, 0f);
            if (i < keyCapDots.Length && keyCapDots[i] != null && i < playerColors.Length) keyCapDots[i].color = playerColors[i];
            x -= w + 8f;
        }
    }

    private void End()
    {
        Action done = onDone;
        Close();
        done?.Invoke();
    }

    /// <summary>Closes without counting as finished (e.g. the scene is leaving).</summary>
    public void Close()
    {
        Release();
        gameObject.SetActive(false);
    }

    // Ends the conversation's hold on the players (without touching the object's active state).
    private void Release()
    {
        state = State.Closed;
        onDone = null;
        if (suspendedHere) PlayerInputReader.GameplaySuspended = false;
        suspendedHere = false;
    }

    private bool AnyPress()
    {
        foreach (PlayerInputReader r in readers) if (r != null && r.MenuGrabPressedThisFrame) return true;
        return false;
    }

    private string KeyNames()
    {
        string keys = "";
        foreach (PlayerInputReader r in readers)
        {
            if (r == null) continue;
            string k = r.InteractDisplayName;
            if (!keys.Contains(k)) keys += (keys.Length > 0 ? " / " : "") + k;
        }
        return keys.Length > 0 ? keys : "Interact";
    }

    // ------------------------------------------------------------------ the speaker's bust

    private static readonly System.Collections.Generic.Dictionary<Sprite, Sprite> crops = new System.Collections.Generic.Dictionary<Sprite, Sprite>();
    private float portraitSlide;

    /// <summary>The speaker's portrait, in front of the box on the left, facing the text (to its right):
/// Resources/Portraits/&lt;first name&gt; (e.g. "Wren" for "Wren Alder"; drawn facing left, so it is mirrored), with
    /// a sticker outline and a flat bottom (Sticker); else the head and shoulders of their in-game sprite (which already
    /// faces right). Shown as big as fits, in whole-pixel steps so the pixels stay crisp.</summary>
    private void ShowPortrait(string speaker, Sprite face)
    {
        if (portrait == null) return;
        string first = string.IsNullOrEmpty(speaker) ? "" : speaker.Split(' ')[0];
        Sprite art = first.Length > 0 ? Resources.Load<Sprite>("Portraits/" + first) : null;
        bool fallback = art == null && face != null;
        if (fallback) art = HeadAndShoulders(face);
        else if (art != null) art = Sticker(art);
        portrait.sprite = art;
        portrait.enabled = art != null;
        if (art == null) return;
        RectTransform holder = (RectTransform)portrait.transform.parent;
        Vector2 room = holder.rect.size, px = art.rect.size;
        float scale = Mathf.Max(1f, Mathf.Floor(Mathf.Min(room.x / px.x, room.y / px.y)));
        portrait.rectTransform.sizeDelta = px * scale;
        portrait.rectTransform.localScale = new Vector3(fallback ? 1f : -1f, 1f, 1f); // portraits face left: turn them to the text
        portraitSlide = 1f; // slides up into place as the box opens
    }

    private static readonly System.Collections.Generic.Dictionary<Sprite, Sprite> stickers = new System.Collections.Generic.Dictionary<Sprite, Sprite>();
    private static readonly Color32 StickerEdge = new Color32(255, 246, 228, 255);

    // The portrait as a sticker: a one-pixel cream outline all round except along the bottom, and the bottom trimmed
    // flat (a bust that rounds off at the bottom loses the rows narrower than its widest, so it stands squarely on the
    // box's border). Needs the texture readable (PortraitImporter); otherwise the portrait is used as it is.
    private static Sprite Sticker(Sprite art)
    {
        if (stickers.TryGetValue(art, out Sprite done) && done != null) return done;
        Texture2D tex = art.texture;
        if (tex == null || !tex.isReadable) return art;
        Rect r = art.rect;
        int w = (int)r.width, h = (int)r.height;
        Color32[] src = tex.GetPixels32();
        int tw = tex.width;
        bool Solid(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && src[((int)r.y + y) * tw + (int)r.x + x].a > 0;

        // Row widths from the bottom; drop bottom rows narrower than the widest row near the bottom.
        int look = Mathf.Min(40, h), widest = 0;
        int[] width = new int[look];
        for (int y = 0; y < look; y++)
        {
            int min = -1, max = -1;
            for (int x = 0; x < w; x++) if (Solid(x, y)) { if (min < 0) min = x; max = x; }
            width[y] = min < 0 ? 0 : max - min + 1;
            widest = Mathf.Max(widest, width[y]);
        }
        int cut = 0;
        while (cut < look - 1 && width[cut] < widest * 0.95f) cut++;

        int ow = w + 2, oh = h - cut + 1; // one pixel more each side and on top (none at the flat bottom)
        Color32[] o = new Color32[ow * oh];
        for (int y = 0; y < oh; y++)
            for (int x = 0; x < ow; x++)
            {
                int sx = x - 1, sy = y + cut;
                if (Solid(sx, sy)) { o[y * ow + x] = src[((int)r.y + sy) * tw + (int)r.x + sx]; continue; }
                bool edge = false;
                for (int dy = -1; dy <= 1 && !edge; dy++)
                    for (int dx = -1; dx <= 1 && !edge; dx++)
                        if ((dx != 0 || dy != 0) && sy + dy >= cut && Solid(sx + dx, sy + dy)) edge = true;
                o[y * ow + x] = edge ? StickerEdge : new Color32(0, 0, 0, 0);
            }
        Texture2D t = new Texture2D(ow, oh, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        t.SetPixels32(o);
        t.Apply();
        Sprite s = Sprite.Create(t, new Rect(0, 0, ow, oh), new Vector2(0.5f, 0f), art.pixelsPerUnit);
        stickers[art] = s;
        return s;
    }

    // The top of a 48 x 60 character sprite: head and shoulders (the middle 36 px of the top 38 rows).
    private static Sprite HeadAndShoulders(Sprite face)
    {
        if (crops.TryGetValue(face, out Sprite s) && s != null) return s;
        Rect r = face.rect;
        float w = Mathf.Min(36f, r.width), h = Mathf.Min(38f, r.height);
        s = Sprite.Create(face.texture, new Rect(r.x + (r.width - w) / 2f, r.y + r.height - h, w, h), new Vector2(0.5f, 0f), face.pixelsPerUnit);
        crops[face] = s;
        return s;
    }

    private void LateUpdate()
    {
        if (portrait == null || portraitSlide <= 0f) return;
        portraitSlide = Mathf.MoveTowards(portraitSlide, 0f, Time.unscaledDeltaTime * 5f);
        float e = portraitSlide * portraitSlide; // eases in
        portrait.rectTransform.anchoredPosition = new Vector2(0f, -40f * e);
    }

    private void OnDisable()
    {
        if (state != State.Closed) Release(); // e.g. the scene is unloading mid-conversation
    }

#if UNITY_EDITOR
    public void EditorSetup(CanvasGroup canvasGroup, Image face, TMP_Text nameText, Image ribbon, TMP_Text bodyText, RectTransform nextArrow,
                            TMP_Text keys, TMP_Text[] choiceTexts)
    {
        group = canvasGroup; portrait = face; speakerName = nameText; nameRibbon = ribbon; body = bodyText; next = nextArrow;
        nextKeys = keys; choices = choiceTexts;
    }

    public void EditorSetupFocus(MenuTheme menuTheme, GameObject[] rows, Image[] strips, Image[] cursors)
    {
        theme = menuTheme; choiceRows = rows; choiceStrips = strips; choiceCursors = cursors;
    }

    public void EditorSetupKeyCaps(RectTransform[] caps, TMP_Text[] texts, Image[] dots)
    {
        keyCaps = caps; keyCapTexts = texts; keyCapDots = dots;
    }
#endif
}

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
/// speaker's portrait, their name on a ribbon, and the line typing itself out letter by letter.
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
        if (nameRibbon != null) nameRibbon.color = Color.Lerp(Color.white, nameColor, 0.35f);
        speakerName.color = nameColor;
        if (portrait != null)
        {
            portrait.sprite = face;
            portrait.enabled = face != null;
            if (face != null) FitPortrait(face);
        }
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

    // The portrait keeps its pixel shape: the largest whole-number scale that fits its frame.
    private void FitPortrait(Sprite face)
    {
        RectTransform frame = (RectTransform)portrait.transform.parent;
        Vector2 box = frame.rect.size - new Vector2(40f, 40f);
        Vector2 px = face.rect.size;
        float scale = Mathf.Max(1f, Mathf.Floor(Mathf.Min(box.x / px.x, box.y / px.y)));
        portrait.rectTransform.sizeDelta = px * scale;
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

using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// The Motion Journal: Wren Alder's field journal, opened over the paused game when a player reads a Journal stone
/// (or from the pause menu / Objectives screen). One page of the entry at a time, laid out as a two-page spread:
///   Left page:  Wren's field note (handwritten, top corner), "Field sketch": the hand-drawn force diagram (or the
///               room sketch), its caption, and the two players' margin comments.
///   Right page: the Big Idea on a pinned note, Wren's notes with a doodle in the margin, Look Closer (the formulas)
///               on a darker torn scrap, and the fun fact as a handwritten aside.
/// Empty sections are hidden.
///
/// While open the game is paused (MenuFreeze, keeping the players' controls for this menu) and the HUD menu bar hides.
/// Controls (either player): TAP Interact = next page (closes on the last page), HOLD Interact = close,
/// Esc / gamepad B = close. Mouse: the close button, and the side tabs (Quests, Items, Map, Settings) close the
/// journal and open that screen.
///
/// Feel: the book pops open; turning a page folds a blank page over the spine while the content fades; the force
/// sketch then draws itself. Animations use unscaled time.
/// Part of the UI_Canvas prefab (Tools > Shards of Motion > Create UI Prefabs; layout in JournalUIBuilder). Starts inactive.
/// </summary>
public class JournalPanel : MonoBehaviour
{
    [Header("Text")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text fieldNoteText;
    [SerializeField] private TMP_Text bigIdeaText;
    [SerializeField] private TMP_Text notesText;
    [SerializeField] private TMP_Text lookCloserText;
    [SerializeField] private TMP_Text funFactText;
    [SerializeField] private TMP_Text marginP1Text;
    [SerializeField] private TMP_Text marginP2Text;
    [SerializeField] private TMP_Text captionText;

    [Header("Sections (hidden when empty)")]
    [SerializeField] private GameObject bigIdeaCard;
    [SerializeField] private GameObject lookCloserCard;
    [SerializeField] private GameObject funFactRow;
    [SerializeField] private GameObject marginP1Row;
    [SerializeField] private GameObject marginP2Row;
    [Tooltip("The 'Field sketch' heading and the area the diagram or room sketch is drawn in.")]
    [SerializeField] private GameObject diagramCard;
    [SerializeField] private ForceDiagramView diagram;
    [Tooltip("Shows a page's sketch (e.g. Wren's room sketch) instead of a force diagram.")]
    [SerializeField] private Image sketchImage;
    [SerializeField] private JournalDoodle doodle;

    [Header("Book")]
    [SerializeField] private CanvasGroup group;
    [Tooltip("The book itself (pops open); the dim overlay behind it stays put.")]
    [SerializeField] private RectTransform book;
    [SerializeField] private CanvasGroup leftContent;
    [SerializeField] private CanvasGroup rightContent;
    [Tooltip("Blank page that folds over the spine when turning.")]
    [SerializeField] private RectTransform flap;

    [Header("Mouse")]
    [SerializeField] private Button closeButton;
    [Tooltip("Side tabs, in order: Quests, Items, Map, Settings.")]
    [SerializeField] private Button[] tabs = new Button[0];
    [SerializeField] private HudMenuBar menu;

    [Header("Bottom bar")]
    [SerializeField] private Image[] dots = new Image[0];
    [SerializeField] private Sprite dotOn;
    [SerializeField] private Sprite dotOff;
    [SerializeField] private RectTransform[] keyBadges = new RectTransform[2];
    [SerializeField] private TMP_Text[] keyTexts = new TMP_Text[2];
    [SerializeField] private TMP_Text promptLabel;
    [SerializeField] private GameObject promptArrow;
    [SerializeField] private TMP_Text holdHint;
    [SerializeField] private Image holdFill;
    [SerializeField] private float promptRight = 840f;

    [Header("Timing")]
    [SerializeField] private float openTime = 0.3f;
    [SerializeField] private float turnTime = 0.26f;
    [SerializeField] private float contentFadeTime = 0.12f;
    [Tooltip("Hold Interact this long to close the journal.")]
    [SerializeField] private float holdToClose = 0.5f;

    private const float Spine = 14f; // half the gap between the pages
    private const string Mark = "<mark=#E8B24661>"; // watercolour-ish highlighter for <mark> in Notes
    private const string LookCloserHeading = "<size=90%><color=#604624>LOOK CLOSER</color></size>\n";
    private const float DotSpacing = 36f;

    private JournalEntry entry;
    private int page;
    private float openTimer = float.MaxValue;
    private float turnTimer = float.MaxValue;
    private bool swapped = true;
    private float fadeTimer = float.MaxValue;
    private int openFrame = -1;
    private bool frozeHere;
    private bool listening;
    private PlayerInputReader[] readers = new PlayerInputReader[0];
    private readonly List<float> holdTimes = new List<float>();
    private readonly List<bool> tracking = new List<bool>();

    /// <summary>The stone whose entry is showing, or null when closed.</summary>
    public JournalStone Source { get; private set; }
    public bool IsOpen => Source != null;
    public bool HasNextPage => entry != null && page < entry.pages.Count - 1;

    public void Open(JournalStone source, JournalEntry journalEntry)
    {
        if (!listening) Listen();
        if (!IsOpen) frozeHere = MenuFreeze.Freeze(keepControlsForMenu: true); // pause the game; Interact still reaches the journal
        Source = source;
        entry = journalEntry;
        page = 0;
        openFrame = Time.frameCount; // the press that opened the journal must not also turn the page
        FindReaders();
        transform.SetAsLastSibling(); // above HUD made at run time (the shard counter); nothing else opens while it's up
        gameObject.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(null); // Enter (P2's Interact) must never "click" a button

        openTimer = 0f;
        turnTimer = float.MaxValue;
        swapped = true;
        fadeTimer = float.MaxValue;
        SetContentAlpha(1f);
        if (flap != null) flap.gameObject.SetActive(false);
        ShowPage(openTime * 0.6f);
        ApplyOpen(0f);
    }

    /// <summary>Turns the page (with the fold animation). Returns false (and closes) if this was the last page.</summary>
    public bool NextPage()
    {
        if (!HasNextPage) { Hide(); return false; }
        if (turnTimer < turnTime) FinishTurn(); // tapping fast: finish the current turn first
        page++;
        turnTimer = 0f;
        swapped = false;
        fadeTimer = float.MaxValue;
        SetContentAlpha(0f);
        if (flap != null) flap.gameObject.SetActive(true);
        return true;
    }

    public void Hide()
    {
        Source = null;
        entry = null;
        if (book != null) book.localScale = Vector3.one;
        gameObject.SetActive(false);
        Unfreeze();
    }

    // Kept for older callers: shows a simple one-page entry.
    public void Show(JournalStone source, string title, string body, string hint)
    {
        JournalEntry e = ScriptableObject.CreateInstance<JournalEntry>();
        e.title = title;
        e.pages.Add(new JournalPage { notes = body });
        Open(source, e);
    }

    private void Unfreeze()
    {
        if (!frozeHere) return;
        frozeHere = false;
        MenuFreeze.Unfreeze();
    }

    private void OnDisable()
    {
        if (IsOpen) { Source = null; entry = null; }
        Unfreeze(); // never leave the game paused (scene change, panel destroyed)
    }

    // ------------------------------------------------------------------ mouse

    private void Listen()
    {
        listening = true;
        if (closeButton != null) closeButton.onClick.AddListener(() => { Deselect(); Hide(); });
        for (int i = 0; i < tabs.Length; i++)
        {
            if (tabs[i] == null) continue;
            HudMenuBar.Screen screen = (HudMenuBar.Screen)i;
            tabs[i].onClick.AddListener(() => OpenTab(screen));
        }
    }

    // A side tab: close the journal (which unpauses), then open that screen (which pauses again).
    private void OpenTab(HudMenuBar.Screen screen)
    {
        Deselect();
        Hide();
        if (menu != null) menu.OpenScreen(screen);
    }

    private static void Deselect() => EventSystem.current?.SetSelectedGameObject(null);

    // ------------------------------------------------------------------ per frame

    private void Update()
    {
        if (!IsOpen) return;
        float dt = Time.unscaledDeltaTime;

        if (openTimer < openTime) { openTimer += dt; ApplyOpen(Mathf.Clamp01(openTimer / openTime)); }
        if (turnTimer < turnTime) { turnTimer += dt; ApplyTurn(); }
        if (fadeTimer < contentFadeTime) { fadeTimer += dt; SetContentAlpha(Mathf.Clamp01(fadeTimer / contentFadeTime)); }

        if (Time.frameCount != openFrame && BackPressed()) { Hide(); return; }
        ReadInput(dt);
    }

    private static bool BackPressed()
    {
        return (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
               || Gamepad.all.Any(g => g.buttonEast.wasPressedThisFrame || g.startButton.wasPressedThisFrame);
    }

    // Tap (press and release before Hold To Close) = next page; hold = close. Either player.
    // Reads the Menu values: gameplay input is suspended while the journal pauses the game.
    private void ReadInput(float dt)
    {
        float longest = 0f;
        for (int i = 0; i < readers.Length; i++)
        {
            PlayerInputReader r = readers[i];
            if (r == null) continue;
            if (r.MenuGrabPressedThisFrame && Time.frameCount != openFrame) { tracking[i] = true; holdTimes[i] = 0f; }
            if (!tracking[i]) continue;

            if (r.MenuGrabHeld)
            {
                holdTimes[i] += dt;
                if (holdTimes[i] >= holdToClose) { Hide(); return; }
                longest = Mathf.Max(longest, holdTimes[i]);
            }
            else
            {
                tracking[i] = false;
                NextPage();
                if (!IsOpen) return;
                LayoutBottomBar();
            }
        }

        if (holdFill != null) // only shows once it's clearly a hold, so taps don't flash it
        {
            float fill = longest > 0.12f ? Mathf.Clamp01(longest / holdToClose) : 0f;
            holdFill.fillAmount = fill;
            holdFill.enabled = fill > 0f;
        }
    }

    private void ApplyOpen(float t)
    {
        // Pops open from the spine: width overshoots slightly, then settles. The dim behind just fades in.
        float x = Mathf.LerpUnclamped(0.25f, 1f, BackOut(t));
        float y = Mathf.Lerp(0.92f, 1f, Mathf.SmoothStep(0f, 1f, t));
        if (book != null) book.localScale = new Vector3(x, y, 1f);
        if (group != null) group.alpha = Mathf.Clamp01(t * 2.5f);
    }

    private void ApplyTurn()
    {
        float half = turnTime * 0.5f;
        if (flap == null)
        {
            if (!swapped) { ShowPage(0f); swapped = true; }
        }
        else if (turnTimer < half)
        {
            // Phase 1: a page lifts off the right side and folds toward the spine.
            float s = 1f - Mathf.SmoothStep(0f, 1f, turnTimer / half);
            SetFlap(new Vector2(0f, 0.5f), Spine, s);
        }
        else
        {
            if (!swapped) { ShowPage(half + contentFadeTime * 0.5f); swapped = true; }
            // Phase 2: it lands on the left side.
            float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((turnTimer - half) / half));
            SetFlap(new Vector2(1f, 0.5f), -Spine, s);
        }

        if (turnTimer >= turnTime) FinishTurn();
    }

    private void FinishTurn()
    {
        if (!swapped) { ShowPage(0f); swapped = true; }
        turnTimer = float.MaxValue;
        if (flap != null) flap.gameObject.SetActive(false);
        fadeTimer = 0f; // content fades back in
    }

    private void SetFlap(Vector2 pivot, float x, float scaleX)
    {
        flap.pivot = pivot;
        flap.anchoredPosition = new Vector2(x, flap.anchoredPosition.y);
        flap.localScale = new Vector3(Mathf.Max(0.001f, scaleX), 1f, 1f);
        Image img = flap.GetComponent<Image>();
        if (img != null) img.color = Color.Lerp(new Color(0.78f, 0.74f, 0.68f), Color.white, scaleX); // darker when edge-on
    }

    private void SetContentAlpha(float a)
    {
        if (leftContent != null) leftContent.alpha = a;
        if (rightContent != null) rightContent.alpha = a;
    }

    private static float BackOut(float t)
    {
        const float c1 = 1.4f, c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }

    // ------------------------------------------------------------------ content

    private void ShowPage(float diagramDelay)
    {
        JournalPage p = entry.pages.Count > 0 ? entry.pages[Mathf.Clamp(page, 0, entry.pages.Count - 1)] : new JournalPage();
        Set(titleText, entry.title);
        Set(fieldNoteText, entry.fieldNote, fieldNoteText != null ? fieldNoteText.gameObject : null);
        Set(bigIdeaText, p.bigIdea, bigIdeaCard);
        Set(notesText, p.notes != null ? p.notes.Replace("<mark>", Mark) : null);
        Set(lookCloserText, p.lookCloser, lookCloserCard);
        if (!string.IsNullOrWhiteSpace(p.lookCloser)) lookCloserText.text = LookCloserHeading + p.lookCloser; // one block, centred on the scrap
        Set(funFactText, p.funFact, funFactRow);
        Set(marginP1Text, p.marginP1, marginP1Row);
        Set(marginP2Text, p.marginP2, marginP2Row);
        Set(captionText, p.diagram != null ? p.diagram.caption : "");
        bool hasSketch = p.sketch != null && sketchImage != null;
        if (diagramCard != null) diagramCard.SetActive(hasSketch || (p.diagram != null && p.diagram.show));
        if (diagram != null) diagram.Draw(hasSketch ? null : p.diagram, diagramDelay, p.sketchNote);
        if (sketchImage != null)
        {
            sketchImage.gameObject.SetActive(hasSketch);
            if (hasSketch) sketchImage.sprite = p.sketch;
        }
        if (doodle != null) doodle.Draw(p.doodle, p.doodleNote, page);

        int count = Mathf.Max(1, entry.pages.Count);
        for (int i = 0; i < dots.Length; i++)
        {
            if (dots[i] == null) continue;
            dots[i].gameObject.SetActive(count > 1 && i < count);
            dots[i].sprite = i == page ? dotOn : dotOff;
            RectTransform dr = dots[i].rectTransform; // centred under the spine, whatever the page count
            dr.anchoredPosition = new Vector2((i - (Mathf.Min(count, dots.Length) - 1) * 0.5f) * DotSpacing, dr.anchoredPosition.y);
        }
        LayoutBottomBar();
    }

    // Right-aligned under the book: [P1 key] [P2 key]  Next page ▸   (or "Close" on the last page)
    private void LayoutBottomBar()
    {
        bool more = HasNextPage;
        if (holdHint != null) holdHint.gameObject.SetActive(more);
        if (promptArrow != null) promptArrow.SetActive(more);
        if (promptLabel == null) return;

        promptLabel.text = more ? "Next page" : "Close";
        float x = promptRight - (more ? 30f : 0f);
        float w = promptLabel.GetPreferredValues(promptLabel.text).x;
        RectTransform lr = promptLabel.rectTransform;
        lr.sizeDelta = new Vector2(w + 4f, lr.sizeDelta.y);
        lr.anchoredPosition = new Vector2(x, lr.anchoredPosition.y);
        x -= w + 16f;

        for (int i = keyBadges.Length - 1; i >= 0; i--)
        {
            RectTransform badge = keyBadges[i];
            if (badge == null) continue;
            PlayerInputReader r = ReaderFor(i);
            badge.gameObject.SetActive(r != null);
            if (r == null || keyTexts[i] == null) continue;
            keyTexts[i].text = r.InteractDisplayName;
            float bw = Mathf.Max(44f, keyTexts[i].GetPreferredValues(keyTexts[i].text).x + 26f);
            badge.sizeDelta = new Vector2(bw, badge.sizeDelta.y);
            badge.anchoredPosition = new Vector2(x, badge.anchoredPosition.y);
            x -= bw + 8f;
        }
    }

    private PlayerInputReader ReaderFor(int playerIndex)
    {
        foreach (PlayerInputReader r in readers) if (r != null && r.PlayerIndex == playerIndex) return r;
        return null;
    }

    private void FindReaders()
    {
        readers = FindObjectsByType<PlayerInputReader>(FindObjectsSortMode.None);
        System.Array.Sort(readers, (a, b) => a.PlayerIndex.CompareTo(b.PlayerIndex));
        holdTimes.Clear();
        tracking.Clear();
        foreach (PlayerInputReader _ in readers) { holdTimes.Add(0f); tracking.Add(false); }
        if (holdFill != null) holdFill.enabled = false;
    }

    private static void Set(TMP_Text text, string value, GameObject section = null)
    {
        bool has = !string.IsNullOrWhiteSpace(value);
        if (section != null) section.SetActive(has);
        if (text != null) text.text = has ? value : "";
    }

#if UNITY_EDITOR
    public void EditorSetupText(TMP_Text title, TMP_Text fieldNote, TMP_Text bigIdea, TMP_Text notes, TMP_Text lookCloser, TMP_Text funFact,
        TMP_Text marginP1, TMP_Text marginP2, TMP_Text caption)
    {
        titleText = title; fieldNoteText = fieldNote; bigIdeaText = bigIdea; notesText = notes; lookCloserText = lookCloser;
        funFactText = funFact; marginP1Text = marginP1; marginP2Text = marginP2; captionText = caption;
    }

    public void EditorSetupSections(GameObject bigIdeaSection, GameObject lookCloserSection, GameObject funFactSection,
        GameObject marginP1Section, GameObject marginP2Section, GameObject diagramSection, ForceDiagramView diagramView,
        Image sketch, JournalDoodle pageDoodle)
    {
        bigIdeaCard = bigIdeaSection; lookCloserCard = lookCloserSection; funFactRow = funFactSection;
        marginP1Row = marginP1Section; marginP2Row = marginP2Section; diagramCard = diagramSection; diagram = diagramView;
        sketchImage = sketch; doodle = pageDoodle;
    }

    public void EditorSetupBook(CanvasGroup canvasGroup, RectTransform bookRect, CanvasGroup left, CanvasGroup right, RectTransform flapPage,
        Button close, Button[] sideTabs)
    {
        group = canvasGroup; book = bookRect; leftContent = left; rightContent = right; flap = flapPage;
        closeButton = close; tabs = sideTabs;
    }

    public void EditorSetupMenu(HudMenuBar hudMenu) => menu = hudMenu;

    public void EditorSetupBar(Image[] pageDots, Sprite on, Sprite off, RectTransform[] badges, TMP_Text[] keys, TMP_Text label,
        GameObject arrow, TMP_Text hint, Image fill, float right)
    {
        dots = pageDots; dotOn = on; dotOff = off; keyBadges = badges; keyTexts = keys; promptLabel = label;
        promptArrow = arrow; holdHint = hint; holdFill = fill; promptRight = right;
    }
#endif
}

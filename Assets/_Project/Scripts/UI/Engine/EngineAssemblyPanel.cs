using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// The Momentum Engine assembly screen (part of UI_Canvas; opened by MomentumEngine in Room 8 once all its parts are found).
/// A blueprint of the empty engine with the parts in a tray beside it. Each player moves their own ring cursor (P1 orange,
/// P2 teal) with their own movement keys / stick and grabs or drops a part with their own Interact, read through their
/// PlayerInputReader (MenuMove, MenuGrabPressedThisFrame). Dropping a part on its socket fits it. Three small physics rules:
///   - FORCE: heavy parts (flywheel, counterweight) barely move with one cursor (a = F / m: one pull, little acceleration);
///     grab them with both and they move freely (two pulls add up).
///   - FRICTION: the flywheel won't go on the bare axle; the bearing goes in first.
///   - WEIGHT: the counterweight hangs on the hook (W = m·g).
/// When all are fitted it says so, closes and tells the engine (MomentumEngine.CompleteInstall). Esc / Start / B steps
/// away without installing (the parts go back to the tray next time).
/// While open, time is stopped and gameplay ignores input (MenuFreeze.Freeze(keepControlsForMenu: true)).
/// Positions are in canvas units (1080p reference) relative to the Board.
///
/// Guide (optional, set by EngineAssemblyBuilder; empty = the plain screen): one step at a time. The current part's tray
/// slot glows, later parts wait dimmed with a lock (they can't be picked up yet), and a gold dashed ring pulses where the
/// current part goes ("Bearing goes here"; green once it's close enough to drop). Each cursor shows what its button will do
/// now ("[E] Grab", "[E] Drop", "[Enter] Help lift", "Not yet"). A heavy part being held shows 1/2 (red: one player, it
/// barely moves) or 2/2 (green: both). The checklist is one row (1 Bearing -> 2 Flywheel -> 3 Counterweight).
/// Cursor characters (optional): each player's head badge with a small mitt at the grab point; the head bobs when idle,
/// grows over a part, shakes and sweats under a heavy part alone, and sparkles when a part it carried fits.
/// </summary>
public class EngineAssemblyPanel : MonoBehaviour
{
    [Serializable]
    public class Part
    {
        public string name = "Part";
        [Tooltip("This part's line in the checklist, e.g. \"Bearing  ->  the axle (centre)\".")]
        public string step = "";
        public RectTransform rect;
        public Image image;
        [Tooltip("Needs both cursors to move at full speed.")]
        public bool heavy;
        public Vector2 trayPosition;
        public Vector2 socketPosition;
        [Tooltip("Sprite and size once fitted. No sprite: the part's image hides and the blueprint becomes Blueprint After.")]
        public Sprite fittedSprite;
        public Vector2 fittedSize;
        public Sprite blueprintAfter;
        [Tooltip("Index of a part that must be fitted first (-1: none).")]
        public int requires = -1;
        [TextArea] public string requiresHint;
        [TextArea] public string fittedHint;
        public Image socketMark;

        [NonSerialized] public bool fitted;
        [NonSerialized] public int holders;                       // bit 0 = P1, bit 1 = P2
        [NonSerialized] public Vector2[] offsets = new Vector2[2]; // grab point to part centre, per player
        [NonSerialized] public Sprite traySprite;
        [NonSerialized] public Vector2 traySize;
        [NonSerialized] public Vector2 position;
    }

    [SerializeField] private RectTransform board;
    [SerializeField] private Image blueprint;
    [SerializeField] private Part[] parts = new Part[0];
    [SerializeField] private RectTransform[] cursors = new RectTransform[2];
    [SerializeField] private TMP_Text hint;
    [Tooltip("The numbered checklist: done steps ticked off, the next one highlighted.")]
    [SerializeField] private TMP_Text steps;
    [SerializeField] private TMP_Text controls;
    [Tooltip("Optional: the players' grab keys on key caps (P1, P2). When set, Controls holds no text.")]
    [SerializeField] private TMP_Text[] controlKeys = new TMP_Text[0];
    [Tooltip("Half the area cursors can move in (canvas units).")]
    [SerializeField] private Vector2 boardHalfSize = new Vector2(700f, 400f);
    [SerializeField, Min(1f)] private float cursorSpeed = 750f;
    [Tooltip("Speed factor for a heavy part held by one cursor (one force instead of two, a = F / m).")]
    [SerializeField, Range(0.02f, 1f)] private float heavyAloneFactor = 0.15f;
    [SerializeField, Min(1f)] private float grabRadius = 90f;
    [SerializeField, Min(1f)] private float snapRadius = 80f;
    [SerializeField, Min(0f)] private float inputDelay = 0.25f;
    [SerializeField, Min(0f)] private float finishDelay = 1.6f;

    [Header("Guide (optional)")]
    [Tooltip("Parts go in checklist order: later parts are locked until their turn.")]
    [SerializeField] private bool oneStepAtATime = true;
    [Tooltip("Per part: its tray slot (glows when it's the current step, dims when locked).")]
    [SerializeField] private Image[] slots = new Image[0];
    [Tooltip("Per part: the lock shown while it waits its turn.")]
    [SerializeField] private GameObject[] slotLocks = new GameObject[0];
    [Tooltip("The ring that pulses where the current part goes, and its tag.")]
    [SerializeField] private Image target;
    [SerializeField] private TMP_Text targetTag;
    [Tooltip("Per part: the 1/2 - 2/2 chip under a heavy part while it is held.")]
    [SerializeField] private Image[] heavyChips = new Image[0];
    [SerializeField] private TMP_Text[] heavyChipTexts = new TMP_Text[0];
    [Tooltip("Per player: the prompt next to the cursor (what its button does now).")]
    [SerializeField] private Image[] prompts = new Image[0];
    [SerializeField] private TMP_Text[] promptTexts = new TMP_Text[0];
    [Tooltip("The checklist as one row instead of three lines.")]
    [SerializeField] private bool stepsAsRow;

    [Header("Cursor characters (optional)")]
    [Tooltip("Per player: the head badge (a child of the cursor), its sweat drop and its sparkles.")]
    [SerializeField] private RectTransform[] heads = new RectTransform[0];
    [SerializeField] private GameObject[] sweats = new GameObject[0];
    [SerializeField] private RectTransform[] sparkles = new RectTransform[0];

    private static readonly Color Gold = new Color(0.91f, 0.7f, 0.27f), Near = new Color(0.36f, 0.62f, 0.3f);
    private static readonly Color ChipRed = new Color32(178, 68, 58, 255), ChipGreen = new Color32(91, 122, 46, 255);
    private readonly float[] sparkleTimer = new float[2];
    private readonly string[] keyNames = { "Interact", "Interact" };
    private Vector2[] headHome = new Vector2[0];

    private readonly PlayerInputReader[] readers = new PlayerInputReader[2];
    private readonly Vector2[] cursorPos = new Vector2[2];
    private readonly int[] holding = { -1, -1 };
    private MomentumEngine engine;
    private Sprite blueprintStart;
    private bool frozeHere;
    private bool finishing;
    private float openedAt, finishTimer;
    private static readonly string Intro = "Move your ring onto a part and press Interact to pick it up. Carry it to its glowing outline " +
                                           "on the engine and press Interact again to drop it in.";

    public bool IsOpen => gameObject.activeSelf;

    private bool Guided => slots != null && slots.Length > 0;

    private void Awake()
    {
        headHome = new Vector2[heads != null ? heads.Length : 0];
        for (int i = 0; i < headHome.Length; i++) if (heads[i] != null) headHome[i] = heads[i].anchoredPosition;
        if (blueprint != null) blueprintStart = blueprint.sprite;
        foreach (Part p in parts)
        {
            if (p.image != null) p.traySprite = p.image.sprite;
            if (p.rect != null) p.traySize = p.rect.sizeDelta;
        }
    }

    public void Open(MomentumEngine target)
    {
        if (IsOpen || target == null) return;
        frozeHere = MenuFreeze.Freeze(keepControlsForMenu: true);
        if (!frozeHere) return; // the pause menu or another screen is up
        engine = target;
        gameObject.SetActive(true); // the first time, this runs Awake (remembers the tray look)
        openedAt = Time.unscaledTime;
        finishing = false;

        foreach (PlayerInputReader r in FindObjectsByType<PlayerInputReader>(FindObjectsSortMode.None))
            if (r.PlayerIndex == 0 || r.PlayerIndex == 1) readers[r.PlayerIndex] = r;
        for (int i = 0; i < 2; i++)
        {
            cursorPos[i] = new Vector2(i == 0 ? -120f : 120f, -260f);
            holding[i] = -1;
            if (cursors[i] != null) cursors[i].gameObject.SetActive(readers[i] != null);
        }
        if (blueprint != null) blueprint.sprite = blueprintStart;
        foreach (Part p in parts) ResetPart(p);
        for (int i = 0; i < 2; i++) { sparkleTimer[i] = 0f; keyNames[i] = Key(i); }
        SetHint(Guided && parts.Length > 0 ? parts[0].step : Intro);
        if (controlKeys != null && controlKeys.Length >= 2 && controlKeys[0] != null && controlKeys[1] != null)
        {
            controlKeys[0].text = Key(0);
            controlKeys[1].text = Key(1);
        }
        else if (controls != null)
            controls.text = $"P1: move + {Key(0)} to grab / drop      P2: move + {Key(1)} to grab / drop      Esc / B: step away";
        Refresh();
    }

    public void Close()
    {
        if (!IsOpen) return;
        gameObject.SetActive(false);
        for (int i = 0; i < 2; i++) readers[i] = null;
        if (frozeHere) MenuFreeze.Unfreeze();
        frozeHere = false;
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (finishing)
        {
            if ((finishTimer -= dt) > 0f) return;
            MomentumEngine target = engine;
            Close();
            if (target != null) target.CompleteInstall();
            return;
        }
        if (Time.unscaledTime - openedAt < inputDelay) return;

        bool back = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                    || Gamepad.all.Any(g => g.startButton.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame);
        if (back) { Close(); return; }

        for (int i = 0; i < 2; i++)
        {
            PlayerInputReader r = readers[i];
            if (r == null) continue;
            float speed = cursorSpeed;
            int h = holding[i];
            if (h >= 0 && parts[h].heavy && CountHolders(parts[h]) < 2) speed *= heavyAloneFactor;
            cursorPos[i] += r.MenuMove * speed * dt;
            cursorPos[i] = new Vector2(Mathf.Clamp(cursorPos[i].x, -boardHalfSize.x, boardHalfSize.x),
                                       Mathf.Clamp(cursorPos[i].y, -boardHalfSize.y, boardHalfSize.y));
            if (r.MenuGrabPressedThisFrame) { if (holding[i] >= 0) Release(i); else Grab(i); }
        }

        foreach (Part p in parts)
        {
            if (p.holders == 0) continue;
            Vector2 sum = Vector2.zero;
            int n = 0;
            for (int i = 0; i < 2; i++)
                if ((p.holders & (1 << i)) != 0) { sum += cursorPos[i] + p.offsets[i]; n++; }
            p.position = sum / n;
        }
        Refresh();
    }

    private void Grab(int player)
    {
        int best = -1;
        float bestDist = float.MaxValue;
        for (int k = 0; k < parts.Length; k++)
        {
            Part p = parts[k];
            if (p.fitted) continue;
            float reach = Mathf.Max(grabRadius, Mathf.Min(p.rect.sizeDelta.x, p.rect.sizeDelta.y) * 0.5f);
            float d = Vector2.Distance(cursorPos[player], p.position);
            if (d <= reach && d < bestDist) { best = k; bestDist = d; }
        }
        if (best < 0) return;
        if (Locked(best))
        {
            SetHint($"Not yet: first the {parts[NextStep].name}.");
            return;
        }
        Part part = parts[best];
        holding[player] = best;
        part.holders |= 1 << player;
        part.offsets[player] = part.position - cursorPos[player];
        part.rect.SetAsLastSibling();
        KeepCursorsOnTop();
        if (part.heavy && CountHolders(part) < 2)
            SetHint($"The {part.name} is heavy: one pull barely moves it (a = F / m). Grab it together: two forces add up.");
        else if (part.heavy)
            SetHint($"Together! Two pulls on the {part.name}: double the force, double the acceleration.");
    }

    private void Release(int player)
    {
        int k = holding[player];
        holding[player] = -1;
        if (k < 0) return;
        Part part = parts[k];
        int carriers = part.holders;
        part.holders &= ~(1 << player);
        if (part.holders == 0) TryFit(k, carriers);
    }

    private void TryFit(int k, int carriers = 0)
    {
        Part part = parts[k];
        if (Vector2.Distance(part.position, part.socketPosition) <= snapRadius)
        {
            if (part.requires >= 0 && part.requires < parts.Length && !parts[part.requires].fitted)
            {
                SetHint(part.requiresHint);
                part.position = part.trayPosition;
                return;
            }
            part.fitted = true;
            part.position = part.socketPosition;
            if (part.fittedSprite != null)
            {
                part.image.sprite = part.fittedSprite;
                part.rect.sizeDelta = part.fittedSize;
            }
            else
            {
                part.image.enabled = false;
                if (blueprint != null && part.blueprintAfter != null) blueprint.sprite = part.blueprintAfter;
            }
            if (part.socketMark != null) part.socketMark.enabled = false;
            for (int i = 0; i < 2; i++) if ((carriers & (1 << i)) != 0) sparkleTimer[i] = 0.9f; // they did it
            SetHint(part.fittedHint);
            if (parts.All(p => p.fitted))
            {
                SetHint(part.fittedHint + "\n<color=#3e6230>The Momentum Engine is whole again!</color>");
                finishing = true;
                finishTimer = finishDelay;
            }
            return;
        }
        for (int j = 0; j < parts.Length; j++)
            if (j != k && !parts[j].fitted && Vector2.Distance(part.position, parts[j].socketPosition) <= snapRadius)
            {
                SetHint($"The {part.name} doesn't fit there.");
                part.position = part.trayPosition;
                return;
            }
        // Dropped elsewhere: it stays where it was put.
    }

    private void Refresh()
    {
        for (int k = 0; k < parts.Length; k++)
        {
            Part p = parts[k];
            if (p.rect == null) continue;
            Vector2 at = p.position;
            if (p.holders != 0 && p.heavy && CountHolders(p) < 2)
                at += new Vector2(Mathf.Sin(Time.unscaledTime * 40f) * 2f, 0f); // straining
            p.rect.anchoredPosition = at;
            if (p.socketMark != null && !p.fitted)
            {
                // The next step's outline glows; outlines for later steps stay faint.
                bool next = k == NextStep;
                bool near = p.holders != 0 && Vector2.Distance(p.position, p.socketPosition) <= snapRadius;
                float pulse = next ? 0.45f + 0.25f * Mathf.Sin(Time.unscaledTime * 5f) : 0.12f;
                p.socketMark.color = near ? new Color(0.25f, 0.6f, 0.3f, 0.85f) : new Color(0.29f, 0.18f, 0.11f, pulse);
            }
        }
        if (steps != null && stepsAsRow)
        {
            string text = "";
            int next = NextStep;
            for (int k = 0; k < parts.Length; k++)
            {
                string label = $"{k + 1} {Title(parts[k].name)}";
                if (parts[k].fitted) label = $"<color=#3e6230>{label}  done</color>";
                else if (k == next) label = $"<b><color=#a26029>{label}</color></b>";
                else label = $"<color=#8a7a66>{label}</color>";
                text += (k > 0 ? "<color=#8a7a66>   ->   </color>" : "") + label;
            }
            steps.text = text;
        }
        else if (steps != null)
        {
            string text = "";
            int next = NextStep;
            for (int k = 0; k < parts.Length; k++)
            {
                string line = $"{k + 1}. {parts[k].step}";
                if (parts[k].fitted) line = $"<color=#3e6230><s>{line}</s>  done</color>";
                else if (k == next) line = $"<b><color=#a26029>> {line}</color></b>";
                else line = $"<color=#8a7a66>{line}</color>";
                text += (k > 0 ? "\n" : "") + line;
            }
            steps.text = text;
        }
        for (int i = 0; i < 2; i++)
        {
            if (cursors[i] == null) continue;
            cursors[i].anchoredPosition = cursorPos[i];
            bool hasHead = heads != null && i < heads.Length && heads[i] != null;
            cursors[i].localScale = Vector3.one * (holding[i] >= 0 && !hasHead ? 0.8f : 1f);
        }
        if (Guided) RefreshGuide();
        RefreshHeads();
    }

    // ------------------------------------------------------------------ guide

    private void RefreshGuide()
    {
        float t = Time.unscaledTime;
        int next = NextStep;
        for (int k = 0; k < parts.Length; k++)
        {
            Part p = parts[k];
            bool locked = Locked(k);
            Image slot = k < slots.Length ? slots[k] : null;
            if (slot != null)
            {
                float glow = 0.5f + 0.5f * Mathf.Sin(t * 4f);
                slot.color = p.fitted ? new Color(1f, 1f, 1f, 0.35f)
                           : k == next ? Color.Lerp(Color.white, new Color(1f, 0.82f, 0.45f), glow)
                           : new Color(1f, 1f, 1f, locked ? 0.5f : 1f);
                slot.rectTransform.localScale = Vector3.one * (k == next && !p.fitted ? 1f + 0.03f * glow : 1f);
            }
            if (k < slotLocks.Length && slotLocks[k] != null) slotLocks[k].SetActive(locked);
            if (p.image != null && !p.fitted) p.image.color = locked && p.holders == 0 ? new Color(1f, 1f, 1f, 0.5f) : Color.white;

            // 1/2 - 2/2 under a heavy part while it's held.
            Image chip = k < heavyChips.Length ? heavyChips[k] : null;
            if (chip != null)
            {
                bool show = p.heavy && p.holders != 0 && !p.fitted;
                chip.gameObject.SetActive(show);
                if (show)
                {
                    int n = CountHolders(p);
                    chip.color = n >= 2 ? ChipGreen : ChipRed;
                    if (k < heavyChipTexts.Length && heavyChipTexts[k] != null) heavyChipTexts[k].text = $"{n}/2";
                    chip.rectTransform.anchoredPosition = p.position + new Vector2(0f, -(p.rect != null ? p.rect.sizeDelta.y : 120f) * 0.5f - 22f);
                }
            }
        }

        // The ring where the current part goes.
        if (target != null)
        {
            bool show = next >= 0;
            target.gameObject.SetActive(show);
            if (targetTag != null) targetTag.gameObject.SetActive(show);
            if (show)
            {
                Part p = parts[next];
                float size = Mathf.Clamp(p.fittedSprite != null ? Mathf.Max(p.fittedSize.x, p.fittedSize.y) * 1.1f : 150f, 120f, 420f);
                bool near = p.holders != 0 && Vector2.Distance(p.position, p.socketPosition) <= snapRadius;
                target.rectTransform.anchoredPosition = p.socketPosition;
                target.rectTransform.sizeDelta = Vector2.one * size;
                target.rectTransform.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(t * 5f));
                target.color = near ? Near : Gold;
                if (targetTag != null)
                {
                    targetTag.text = near ? "Drop it!" : $"{Title(p.name)} goes here";
                    targetTag.color = near ? Near : new Color32(162, 96, 41, 255);
                    targetTag.rectTransform.anchoredPosition = p.socketPosition + new Vector2(0f, -size * 0.5f - 22f);
                }
            }
        }

        // What each player's button does now, next to their cursor.
        for (int i = 0; i < 2; i++)
        {
            Image chip = i < prompts.Length ? prompts[i] : null;
            TMP_Text text = i < promptTexts.Length ? promptTexts[i] : null;
            if (chip == null || text == null) continue;
            string say = readers[i] != null ? Prompt(i) : null;
            chip.gameObject.SetActive(say != null);
            if (say == null) continue;
            if (text.text != say)
            {
                text.text = say;
                chip.rectTransform.sizeDelta = new Vector2(text.GetPreferredValues(say).x + 22f, chip.rectTransform.sizeDelta.y);
            }
            chip.rectTransform.anchoredPosition = cursorPos[i] + new Vector2(30f, 26f);
            chip.rectTransform.SetAsLastSibling();
        }
    }

    // "[E] Grab", "[E] Drop", "[Enter] Help lift", "Not yet", or nothing.
    private string Prompt(int i)
    {
        string key = $"<b>{keyNames[i]}</b>  ";
        int h = holding[i];
        if (h >= 0)
        {
            Part p = parts[h];
            if (Vector2.Distance(p.position, p.socketPosition) <= snapRadius) return key + "Drop";
            return null; // carrying: the target ring shows where to go
        }
        int other = 1 - i;
        int o = holding[other];
        if (o >= 0 && parts[o].heavy && CountHolders(parts[o]) < 2) return key + "Help lift";
        int under = PartUnder(i);
        if (under < 0) return null;
        return Locked(under) ? "Not yet" : key + "Grab";
    }

    // The part under this player's cursor (within grab reach), or -1.
    private int PartUnder(int player)
    {
        int best = -1;
        float bestDist = float.MaxValue;
        for (int k = 0; k < parts.Length; k++)
        {
            Part p = parts[k];
            if (p.fitted || p.rect == null) continue;
            float reach = Mathf.Max(grabRadius, Mathf.Min(p.rect.sizeDelta.x, p.rect.sizeDelta.y) * 0.5f);
            float d = Vector2.Distance(cursorPos[player], p.position);
            if (d <= reach && d < bestDist) { best = k; bestDist = d; }
        }
        return best;
    }

    // A part waiting its turn (guide on, one step at a time, not the current step).
    private bool Locked(int k) => Guided && oneStepAtATime && !parts[k].fitted && k != NextStep;

    // ------------------------------------------------------------------ cursor characters

    private void RefreshHeads()
    {
        if (heads == null) return;
        float t = Time.unscaledTime, dt = Time.unscaledDeltaTime;
        for (int i = 0; i < heads.Length && i < 2; i++)
        {
            RectTransform head = heads[i];
            if (head == null) continue;
            int h = holding[i];
            bool straining = h >= 0 && parts[h].heavy && CountHolders(parts[h]) < 2;
            bool over = h < 0 && PartUnder(i) >= 0;
            Vector2 at = i < headHome.Length ? headHome[i] : Vector2.zero;
            if (straining) at += new Vector2(Mathf.Sin(t * 45f) * 2.5f, 0f);
            else if (h < 0) at += new Vector2(0f, Mathf.Sin(t * 3f + i * 1.7f) * 3f); // idle bob
            head.anchoredPosition = at;
            head.localScale = Vector3.one * (over ? 1.12f : 1f);
            Image img = head.GetComponent<Image>();
            if (img != null) img.color = straining ? new Color(1f, 0.78f, 0.72f) : Color.white;
            if (i < sweats.Length && sweats[i] != null) sweats[i].SetActive(straining);

            if (i < sparkles.Length && sparkles[i] != null)
            {
                sparkleTimer[i] = Mathf.Max(0f, sparkleTimer[i] - dt);
                bool on = sparkleTimer[i] > 0f;
                sparkles[i].gameObject.SetActive(on);
                if (on)
                {
                    float k = 1f - sparkleTimer[i] / 0.9f;            // 0 -> 1
                    sparkles[i].localScale = Vector3.one * (0.6f + 0.8f * Mathf.Sin(k * Mathf.PI));
                    sparkles[i].localRotation = Quaternion.Euler(0f, 0f, k * 90f);
                }
            }
        }
    }

    private static string Title(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

    /// <summary>The first part (in checklist order) not fitted yet, or -1.</summary>
    private int NextStep
    {
        get
        {
            for (int k = 0; k < parts.Length; k++) if (!parts[k].fitted) return k;
            return -1;
        }
    }

    private void ResetPart(Part p)
    {
        p.fitted = false;
        p.holders = 0;
        p.position = p.trayPosition;
        if (p.image != null) { p.image.enabled = true; p.image.sprite = p.traySprite; }
        if (p.rect != null) p.rect.sizeDelta = p.traySize;
        if (p.socketMark != null) p.socketMark.enabled = true;
    }

    private void KeepCursorsOnTop()
    {
        foreach (RectTransform c in cursors) if (c != null) c.SetAsLastSibling();
    }

    private static int CountHolders(Part p) => (p.holders & 1) + ((p.holders >> 1) & 1);

    private string Key(int player) => readers[player] != null ? readers[player].InteractDisplayName : "Interact";

    private void SetHint(string text)
    {
        if (hint != null) hint.text = text;
    }

#if UNITY_EDITOR
    public void EditorSetup(RectTransform boardRect, Image blueprintImage, Part[] partList, RectTransform[] cursorRects, TMP_Text hintText,
                            TMP_Text controlsText, TMP_Text stepsText, Vector2 halfSize)
    {
        board = boardRect; blueprint = blueprintImage; parts = partList; cursors = cursorRects; hint = hintText; controls = controlsText;
        steps = stepsText; boardHalfSize = halfSize;
    }

    public void EditorSetupControlKeys(TMP_Text[] keys) => controlKeys = keys;

    public void EditorSetupGuide(Image[] slotImages, GameObject[] locks, Image targetRing, TMP_Text tag, Image[] chips, TMP_Text[] chipTexts,
                                 Image[] promptChips, TMP_Text[] promptLabels, bool rowSteps)
    {
        slots = slotImages; slotLocks = locks; target = targetRing; targetTag = tag; heavyChips = chips; heavyChipTexts = chipTexts;
        prompts = promptChips; promptTexts = promptLabels; stepsAsRow = rowSteps;
    }

    public void EditorSetupHeads(RectTransform[] headRects, GameObject[] sweatDrops, RectTransform[] sparkleGroups)
    {
        heads = headRects; sweats = sweatDrops; sparkles = sparkleGroups;
    }
#endif
}

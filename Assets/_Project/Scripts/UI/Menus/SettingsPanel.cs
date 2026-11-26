using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Settings (shared by the title screen and the pause menu): a list of four categories on the left, the chosen
/// category's settings on the right (layout: PaperMenuBuilder).
///   Sound    - master / music / sound-effect volume
///   Display  - window mode, resolution
///   Controls - Keyboard: both players compared (Player 1's keys | action | Player 2's keys, as on the shared keyboard);
///              Gamepad: a controller drawing with labels. Read-only, straight from the input bindings.
///   Game     - Wren's tip timer
/// Navigation: Up / Down through the list shows each category at once; Right / Enter (or a click) goes into its
/// settings; Left / Right changes a value; Esc / B goes back to the list, and from the list closes Settings.
/// Every change is saved at once (SaveSystem) and applied (GameFlow).
/// </summary>
public class SettingsPanel : MonoBehaviour
{
    [Header("Sound")]
    [SerializeField] private Slider master;
    [SerializeField] private Slider music;
    [SerializeField] private Slider sound;
    [Tooltip("The % readouts beside the three sliders.")]
    [SerializeField] private TMP_Text[] percents = new TMP_Text[3];
    [Header("Display / Game")]
    [SerializeField] private CycleOption display;
    [SerializeField] private CycleOption resolution;
    [SerializeField] private CycleOption tips;
    [Header("Categories (Sound, Display, Controls, Game)")]
    [SerializeField] private Button[] categories = new Button[4];
    [SerializeField] private TMP_Text[] categoryLabels = new TMP_Text[4];
    [SerializeField] private Graphic[] categoryMarkers = new Graphic[4];
    [SerializeField] private GameObject[] panes = new GameObject[4];
    [SerializeField] private Selectable[] paneFirst = new Selectable[4];
    [Header("Controls")]
    [SerializeField] private Button keyboardTab;
    [SerializeField] private Button gamepadTab;
    [SerializeField] private GameObject keyboardView;
    [SerializeField] private GameObject gamepadView;
    [SerializeField] private Graphic keyboardUnderline;
    [SerializeField] private Graphic gamepadUnderline;
    [Tooltip("Key labels in action order (Move, Jump, Dash, Ability, Interact).")]
    [SerializeField] private TMP_Text[] p1Keys = new TMP_Text[5];
    [SerializeField] private TMP_Text[] p2Keys = new TMP_Text[5];
    [Tooltip("Gamepad labels in order: Move, Jump, Dash, Ability, Interact, Pause.")]
    [SerializeField] private TMP_Text[] padLabels = new TMP_Text[6];
    [Header("Other")]
    [SerializeField] private Button back;
    [SerializeField] private MenuTheme theme;
    [Tooltip("The project's input actions (InputSystem_Actions), for the controls.")]
    [SerializeField] private InputActionAsset inputActions;

    private static readonly float[] TipDelays = { 0f, 60f, 90f, 120f };
    private static readonly string[] TipNames = { "Off", "after 60 s", "after 90 s", "after 120 s" };
    private static readonly string[] Actions = { "Move", "Jump", "Dash", "Ability", "Interact" };
    private static readonly Color Ink = new Color32(34, 40, 40, 255);
    private Resolution[] resolutions = new Resolution[0];
    private Action onClose;
    private bool loading;
    private int current;

    public bool IsOpen => gameObject.activeSelf;

    /// <summary>Frame the panel last closed on, so the same Esc/B press does not also close the menu behind it.</summary>
    public static int ClosedFrame { get; private set; } = -1;

    private MenuTheme Theme => theme != null ? theme : MenuTheme.Default;

    private void Awake()
    {
        master.onValueChanged.AddListener(v => { Changed(s => s.masterVolume = v); Percent(0, v); });
        music.onValueChanged.AddListener(v => { Changed(s => s.musicVolume = v); Percent(1, v); });
        sound.onValueChanged.AddListener(v => { Changed(s => s.soundVolume = v); Percent(2, v); });
        back.onClick.AddListener(Close);
        for (int i = 0; i < categories.Length; i++)
        {
            int index = i;
            categories[i].onClick.AddListener(() => EnterPane(index));
            MenuFocus f = categories[i].GetComponent<MenuFocus>();
            if (f != null) f.Selected += () => ShowCategory(index);
        }
        keyboardTab.onClick.AddListener(() => ShowControls(true));
        gamepadTab.onClick.AddListener(() => ShowControls(false));
        keyboardTab.GetComponent<MenuFocus>().Selected += () => ShowControls(true);
        gamepadTab.GetComponent<MenuFocus>().Selected += () => ShowControls(false);
    }

    public void Open(Action closed)
    {
        onClose = closed;
        gameObject.SetActive(true);
        loading = true;
        SettingsData s = SaveSystem.Data.settings;
        master.value = s.masterVolume;
        music.value = s.musicVolume;
        sound.value = s.soundVolume;
        Percent(0, s.masterVolume); Percent(1, s.musicVolume); Percent(2, s.soundVolume);
        display.Setup(new[] { "Fullscreen", "Windowed" }, s.fullscreen ? 0 : 1, i => Changed(d => d.fullscreen = i == 0));

        resolutions = Screen.resolutions.GroupBy(r => (r.width, r.height)).Select(g => g.First()).ToArray();
        int now = Array.FindIndex(resolutions, r => r.width == (s.resolutionWidth > 0 ? s.resolutionWidth : Screen.width)
                                                   && r.height == (s.resolutionHeight > 0 ? s.resolutionHeight : Screen.height));
        resolution.Setup(resolutions.Select(r => $"{r.width} x {r.height}").ToArray(), Mathf.Max(0, now),
            i => Changed(d => { d.resolutionWidth = resolutions[i].width; d.resolutionHeight = resolutions[i].height; }));

        int tip = Array.IndexOf(TipDelays, s.tipDelay);
        tips.Setup(TipNames, tip < 0 ? 2 : tip, i => Changed(d => d.tipDelay = TipDelays[i]));
        loading = false;

        FillControls();
        ShowControls(true);
        ShowCategory(0);
        EventSystem.current?.SetSelectedGameObject(categories[0].gameObject);
    }

    public void Close()
    {
        gameObject.SetActive(false);
        ClosedFrame = Time.frameCount;
        Action closed = onClose;
        onClose = null;
        closed?.Invoke();
    }

    private void Update()
    {
        bool backPressed = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                           || Gamepad.all.Any(g => g.buttonEast.wasPressedThisFrame);
        if (!backPressed) return;
        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        if (selected != null && panes[current] != null && selected.transform.IsChildOf(panes[current].transform))
            EventSystem.current.SetSelectedGameObject(categories[current].gameObject); // in a pane: back to the list
        else Close();
    }

    // ------------------------------------------------------------------ categories

    private void ShowCategory(int index)
    {
        current = index;
        for (int i = 0; i < panes.Length; i++)
        {
            if (panes[i] != null) panes[i].SetActive(i == index);
            if (categoryMarkers[i] != null) { categoryMarkers[i].enabled = i == index; categoryMarkers[i].color = Theme.focusText; }
            if (categoryLabels[i] != null) categoryLabels[i].color = i == index ? Theme.focusText : Ink;
            Navigation n = categories[i].navigation;
            n.selectOnRight = paneFirst[index];          // Right from any category goes into the one showing
            categories[i].navigation = n;
        }
    }

    private void EnterPane(int index)
    {
        ShowCategory(index);
        if (paneFirst[index] != null) EventSystem.current?.SetSelectedGameObject(paneFirst[index].gameObject);
    }

    private void ShowControls(bool keyboard)
    {
        keyboardView.SetActive(keyboard);
        gamepadView.SetActive(!keyboard);
        keyboardUnderline.enabled = keyboard;
        gamepadUnderline.enabled = !keyboard;
        keyboardUnderline.color = gamepadUnderline.color = Theme.focusText;
    }

    // ------------------------------------------------------------------ values

    private void Percent(int i, float v)
    {
        if (i < percents.Length && percents[i] != null) percents[i].text = $"{Mathf.RoundToInt(v * 100f)}%";
    }

    private void Changed(Action<SettingsData> change)
    {
        if (loading) return;
        change(SaveSystem.Data.settings);
        SaveSystem.SettingsUpdated();
    }

    // ------------------------------------------------------------------ controls (from the real bindings)

    private void FillControls()
    {
        InputActionMap map = inputActions != null ? inputActions.FindActionMap("Player") : null;
        for (int i = 0; i < Actions.Length; i++)
        {
            SetKey(p1Keys, i, Keys(map, Actions[i], "KeyboardLeft"));
            SetKey(p2Keys, i, Keys(map, Actions[i], "KeyboardRight"));
            if (i < padLabels.Length && padLabels[i] != null)
            {
                string pad = Keys(map, Actions[i], "Gamepad");
                padLabels[i].text = string.IsNullOrEmpty(pad) ? Actions[i] : $"{Actions[i]}  ·  {pad}";
            }
        }
        if (padLabels.Length > 5 && padLabels[5] != null) padLabels[5].text = "Pause  ·  Start";
    }

    // The key text, and the key cap behind it sized to fit.
    private static void SetKey(TMP_Text[] keys, int i, string text)
    {
        if (i >= keys.Length || keys[i] == null) return;
        keys[i].text = string.IsNullOrEmpty(text) ? "-" : text;
        RectTransform cap = keys[i].transform.parent as RectTransform;
        if (cap != null) cap.sizeDelta = new Vector2(Mathf.Max(48f, keys[i].GetPreferredValues(keys[i].text).x + 28f), cap.sizeDelta.y);
    }

    // A binding as shown on a key: Move uses only left / right (it's a platformer); several keys are joined with " / ".
    private static string Keys(InputActionMap map, string actionName, string group)
    {
        InputAction action = map?.FindAction(actionName);
        if (action == null) return "";
        List<string> parts = new List<string>();
        for (int b = 0; b < action.bindings.Count; b++)
        {
            InputBinding binding = action.bindings[b];
            if (binding.isComposite || string.IsNullOrEmpty(binding.groups) || !binding.groups.Split(';').Contains(group)) continue;
            if (binding.isPartOfComposite && binding.name != "left" && binding.name != "right") continue;
            string shown = action.GetBindingDisplayString(b);
            if (!string.IsNullOrEmpty(shown) && !parts.Contains(shown)) parts.Add(shown);
        }
        return string.Join(actionName == "Move" ? "  " : " / ", parts);
    }

#if UNITY_EDITOR
    public void EditorSetup(Slider m, Slider mu, Slider so, TMP_Text[] pct, CycleOption d, CycleOption r, CycleOption t, Button b,
        InputActionAsset actions, MenuTheme menuTheme)
    {
        master = m; music = mu; sound = so; percents = pct; display = d; resolution = r; tips = t; back = b; inputActions = actions; theme = menuTheme;
    }

    public void EditorSetupCategories(Button[] buttons, TMP_Text[] labels, Graphic[] markers, GameObject[] categoryPanes, Selectable[] first)
    {
        categories = buttons; categoryLabels = labels; categoryMarkers = markers; panes = categoryPanes; paneFirst = first;
    }

    public void EditorSetupControls(Button kbTab, Button padTab, GameObject kbView, GameObject padView, Graphic kbLine, Graphic padLine,
        TMP_Text[] player1, TMP_Text[] player2, TMP_Text[] pad)
    {
        keyboardTab = kbTab; gamepadTab = padTab; keyboardView = kbView; gamepadView = padView; keyboardUnderline = kbLine;
        gamepadUnderline = padLine; p1Keys = player1; p2Keys = player2; padLabels = pad;
    }
#endif
}

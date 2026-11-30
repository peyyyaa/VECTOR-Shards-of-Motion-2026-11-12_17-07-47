using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Pause menu (part of UI_Canvas). Either player opens it with Esc or a gamepad's Start button; Esc / Start / B
/// closes it again. While paused, time stops and both players' controls are switched off.
/// Layout (PaperMenuBuilder), in tiers of importance:
///   where you are: region, room, current goal (GoalNote.CurrentGoal)
///   Resume                         - the one wide green button, selected when the menu opens
///   Journal | Map                  - navigation (Journal re-reads this room's entry)
///   Settings | Restart room...     - secondary
///   Return to Village... | Quit to Title...   - small, quiet
/// Restart, Return and Quit ask "Sure? No / Yes" in place (ConfirmAction); Esc / B cancels the question first.
/// "Return to Village" only shows once a Village scene exists. Restart Room and Journal need a RoomManager;
/// Map needs the map screen on UI_Canvas (UIRoot.Map). A button whose partner is hidden moves to the centre.
///
/// Note: the pause buttons are read straight from the keyboard/gamepads (a menu key, not gameplay input).
/// Gameplay itself still reads input only through each player's PlayerInputReader.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Button resume;
    [SerializeField] private Button restartRoom;
    [SerializeField] private Button journal;
    [SerializeField] private Button map;
    [SerializeField] private Button settings;
    [SerializeField] private Button village;
    [SerializeField] private Button title;
    [SerializeField] private SettingsPanel settingsPanel;
    [Header("Confirm in place")]
    [SerializeField] private ConfirmAction restartConfirm;
    [SerializeField] private ConfirmAction villageConfirm;
    [SerializeField] private ConfirmAction titleConfirm;
    [Header("Where you are")]
    [SerializeField] private RegionMapData mapData;
    [SerializeField] private TMP_Text regionText;
    [SerializeField] private TMP_Text roomText;
    [SerializeField] private TMP_Text goalText;

    private RoomManager manager;
    private LocalCoopSpawner spawner;

    public static bool IsPaused { get; private set; }

    private void Awake()
    {
        resume.onClick.AddListener(Resume);
        restartConfirm.Confirmed += () => { Resume(); if (manager != null) manager.ResetCurrentRoom(); };
        journal.onClick.AddListener(OpenJournal);
        if (map != null) map.onClick.AddListener(OpenMap);
        settings.onClick.AddListener(() => { panel.SetActive(false); settingsPanel.Open(ShowPanel); });
        villageConfirm.Confirmed += GameFlow.ToVillage;
        titleConfirm.Confirmed += GameFlow.ToTitle;
        panel.SetActive(false);
        settingsPanel.gameObject.SetActive(false);
        IsPaused = false;
    }

    private void Start()
    {
        manager = FindFirstObjectByType<RoomManager>();
        spawner = FindFirstObjectByType<LocalCoopSpawner>();
        restartRoom.gameObject.SetActive(manager != null);
        journal.gameObject.SetActive(manager != null);
        if (map != null) map.gameObject.SetActive(MapScreen != null);
        village.gameObject.SetActive(GameFlow.VillageExists);
        CentreIfAlone(journal, map);
        CentreIfAlone(settings, restartRoom);
        CentreIfAlone(village, title);
    }

    // Buttons come in pairs, side by side; when one is hidden, the other moves to the middle of its row.
    private static void CentreIfAlone(Button a, Button b)
    {
        if (a == null || b == null) return;
        bool showA = a.gameObject.activeSelf, showB = b.gameObject.activeSelf;
        RectTransform ra = (RectTransform)a.transform, rb = (RectTransform)b.transform;
        float half = Mathf.Abs(rb.anchoredPosition.x - ra.anchoredPosition.x) * 0.5f;
        if (half < 1f) half = Mathf.Abs(ra.anchoredPosition.x);
        ra.anchoredPosition = new Vector2(showB ? -half : 0f, ra.anchoredPosition.y);
        rb.anchoredPosition = new Vector2(showA ? half : 0f, rb.anchoredPosition.y);
    }

    private void Update()
    {
        bool pressed = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                       || Gamepad.all.Any(g => g.startButton.wasPressedThisFrame);
        bool back = Gamepad.all.Any(g => g.buttonEast.wasPressedThisFrame);
        if (settingsPanel.IsOpen || Time.frameCount == SettingsPanel.ClosedFrame) return; // Settings handles its own Back
        if (CutscenePlayer.Playing) return; // a cutscene uses Esc / Start (held) to skip
        if ((MapScreen != null && MapScreen.IsOpen) || Time.frameCount == MapPanel.ClosedFrame) return; // so does the map
        if (MenuFreeze.Active || Time.frameCount == MenuFreeze.EndedFrame) return; // and the Village Fund ledger

        if (IsPaused && (pressed || back) && CancelQuestion()) return; // Esc / B first takes back "Sure?"
        JournalPanel j = UIRoot.Instance != null ? UIRoot.Instance.Journal : null;
        if (!IsPaused && pressed && (j == null || !j.IsOpen)) Pause();
        else if (IsPaused && (pressed || back)) Resume();
    }

    public void Pause()
    {
        Sfx.Play("ui_select");
        IsPaused = true;
        Time.timeScale = 0f;
        SetPlayerControls(false);
        ShowPanel();
    }

    public void Resume()
    {
        Sfx.Play("ui_back");
        IsPaused = false;
        panel.SetActive(false);
        settingsPanel.gameObject.SetActive(false);
        Time.timeScale = 1f;
        SetPlayerControls(true);
    }

    private bool CancelQuestion()
    {
        foreach (ConfirmAction c in new[] { restartConfirm, villageConfirm, titleConfirm })
            if (c != null && c.IsAsking) { c.Cancel(); return true; }
        return false;
    }

    private void ShowPanel()
    {
        panel.SetActive(true);
        ShowWhereYouAre();
        EventSystem.current?.SetSelectedGameObject(resume.gameObject);
    }

    // Region, room and current goal, read from the map data and the save (nothing stored here).
    private void ShowWhereYouAre()
    {
        if (mapData == null || roomText == null) return;
        bool inRegion = manager != null && manager.RegionId == mapData.regionId;
        string room = inRegion && manager.CurrentRoom != null ? manager.CurrentRoom.name : null;
        int i = room == null ? -1 : mapData.rooms.FindIndex(r => r.roomObject == room || (r.alsoRooms != null && r.alsoRooms.Contains(room)));
        regionText.text = inRegion ? mapData.regionName : "";
        roomText.text = i >= 0 ? $"Room {i + 1} · {mapData.rooms[i].displayName}" : inRegion ? mapData.regionName : mapData.villageName;
        goalText.text = "Goal: " + GoalNote.CurrentGoal(mapData);
    }

    private void OpenJournal()
    {
        Resume();
        if (manager == null || manager.CurrentRoom == null) return;
        JournalStone stone = manager.CurrentRoom.GetComponentsInChildren<JournalStone>(true).FirstOrDefault(s => s.HasEntry);
        if (stone != null) stone.OpenFromMenu();
    }

    private static MapPanel MapScreen => UIRoot.Instance != null ? UIRoot.Instance.Map : null;

    // The map replaces the pause card; Back returns here, travelling resumes the game.
    private void OpenMap()
    {
        if (MapScreen == null) return;
        panel.SetActive(false);
        MapScreen.Open(ShowPanel, Resume);
    }

    private void SetPlayerControls(bool on)
    {
        if (spawner == null) return;
        foreach (PlayerInput p in spawner.Players)
        {
            if (p == null) continue;
            if (on) p.ActivateInput(); else p.DeactivateInput();
        }
    }

    private void OnDestroy()
    {
        if (IsPaused) Time.timeScale = 1f; // never leave the game frozen when the scene changes
        IsPaused = false;
    }

#if UNITY_EDITOR
    public void EditorSetup(GameObject p, Button res, Button restart, Button jour, Button mapButton, Button sett, Button vil, Button tit, SettingsPanel sp)
    {
        panel = p; resume = res; restartRoom = restart; journal = jour; map = mapButton; settings = sett; village = vil; title = tit; settingsPanel = sp;
        restartConfirm = restart.GetComponent<ConfirmAction>(); villageConfirm = vil.GetComponent<ConfirmAction>(); titleConfirm = tit.GetComponent<ConfirmAction>();
    }

    public void EditorSetupWhere(RegionMapData data, TMP_Text region, TMP_Text room, TMP_Text goal)
    {
        mapData = data; regionText = region; roomText = room; goalText = goal;
    }
#endif
}

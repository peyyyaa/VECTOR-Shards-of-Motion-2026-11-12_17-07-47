using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// The row of clickable icon tiles in the top-right corner, under the shard counter (part of UI_Canvas):
///   Map | Quests | Inventory | Settings | Pause
/// Each opens an existing screen: the region map (MapPanel), the journal's Quests spread (JournalPanel.OpenQuests),
/// InventoryPanel, the settings panel
/// (SettingsPanel) and the pause menu (PauseMenu). Every one of them stops the game while open (MenuFreeze or the
/// pause menu), so only one menu is ever open and the players can't move behind it.
///
/// The bar shows only during play: it fades out (and can't be clicked) while any menu, the journal, the dialogue box
/// or the credits are up, and when there are no players in the scene (the title screen).
///
/// Mouse safety: no gameplay action is bound to the mouse, so clicks never move a player or fire an ability.
/// After a click the button is deselected, so a later Space/Enter (Submit) can't "click" it again during play.
/// The buttons have no keyboard/gamepad navigation on purpose: on gamepads, Start still opens the pause menu.
/// </summary>
public class HudMenuBar : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private Button mapButton;
    [SerializeField] private Button journalButton;
    [SerializeField] private Button inventoryButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button pauseButton;
    [Header("Screens")]
    [SerializeField] private JournalPanel journal;
    [SerializeField] private InventoryPanel inventory;
    [SerializeField] private SettingsPanel settings;
    [SerializeField] private PauseMenu pause;
    [Header("Tooltip")]
    [SerializeField] private RectTransform tooltip;
    [SerializeField] private TMP_Text tooltipText;
    [SerializeField] private float tooltipY = -62f;

    private bool settingsFroze;
    private bool playersHere;
    private float findTimer;
    private HudMenuButton hovered;

    private static MapPanel MapScreen => UIRoot.Instance != null ? UIRoot.Instance.Map : null;

    private void Awake()
    {
        mapButton.onClick.AddListener(() => Clicked(() => MapScreen?.Open()));
        journalButton.onClick.AddListener(() => Clicked(journal.OpenQuests));
        inventoryButton.onClick.AddListener(() => Clicked(inventory.Open));
        settingsButton.onClick.AddListener(() => Clicked(OpenSettings));
        pauseButton.onClick.AddListener(() => Clicked(pause.Pause));
        if (tooltip != null) tooltip.gameObject.SetActive(false);
        group.alpha = 0f;
    }

    private void Update()
    {
        if ((findTimer -= Time.unscaledDeltaTime) <= 0f)
        {
            findTimer = 1f;
            playersHere = FindFirstObjectByType<PlayerInputReader>() != null;
            mapButton.gameObject.SetActive(MapScreen != null);
        }

        bool show = playersHere && !PauseMenu.IsPaused && !MenuFreeze.Active && !CreditsRoll.Playing && !CutscenePlayer.Playing && !settings.IsOpen
                    && !(UIRoot.Instance != null && UIRoot.Instance.Dialogue != null && UIRoot.Instance.Dialogue.IsOpen)
                    && !(UIRoot.Instance != null && UIRoot.Instance.Journal != null && UIRoot.Instance.Journal.IsOpen);
        group.alpha = Mathf.MoveTowards(group.alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 6f);
        group.blocksRaycasts = group.interactable = show;
        if (!show && hovered != null) HideTooltip(hovered);
    }

    // Every button: forget the selection (see the class note), drop the tooltip, then open its screen.
    private void Clicked(Action open)
    {
        EventSystem.current?.SetSelectedGameObject(null);
        if (hovered != null) HideTooltip(hovered);
        open();
    }

    public enum Screen { Objectives, Inventory, Map, Settings }

    /// <summary>Opens one of the bar's screens from elsewhere (the Motion Journal's side tabs), as if its tile was clicked.</summary>
    public void OpenScreen(Screen screen)
    {
        switch (screen)
        {
            case Screen.Objectives: Clicked(journal.OpenQuests); break;
            case Screen.Inventory: Clicked(inventory.Open); break;
            case Screen.Map: Clicked(() => MapScreen?.Open()); break;
            case Screen.Settings: Clicked(OpenSettings); break;
        }
    }

    // Settings normally sits behind the pause menu; from the bar it opens on its own, so it freezes the game itself.
    private void OpenSettings()
    {
        settingsFroze = MenuFreeze.Freeze();
        settings.Open(() => { if (settingsFroze) { settingsFroze = false; MenuFreeze.Unfreeze(); } });
    }

    public void ShowTooltip(HudMenuButton button)
    {
        if (tooltip == null) return;
        hovered = button;
        tooltipText.text = button.Label;
        tooltip.anchoredPosition = new Vector2(button.Rect.anchoredPosition.x, tooltipY);
        tooltip.gameObject.SetActive(true);
    }

    public void HideTooltip(HudMenuButton button)
    {
        if (tooltip == null || hovered != button) return;
        hovered = null;
        tooltip.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (settingsFroze) MenuFreeze.Unfreeze(); // never leave the game frozen when the scene changes
    }

#if UNITY_EDITOR
    public void EditorSetup(CanvasGroup canvasGroup, Button[] buttons, JournalPanel journalPanel, InventoryPanel inventoryPanel,
        SettingsPanel settingsPanel, PauseMenu pauseMenu, RectTransform tip, TMP_Text tipText, float tipY)
    {
        group = canvasGroup;
        mapButton = buttons[0]; journalButton = buttons[1]; inventoryButton = buttons[2]; settingsButton = buttons[3]; pauseButton = buttons[4];
        journal = journalPanel; inventory = inventoryPanel; settings = settingsPanel; pause = pauseMenu;
        tooltip = tip; tooltipText = tipText; tooltipY = tipY;
    }
#endif
}

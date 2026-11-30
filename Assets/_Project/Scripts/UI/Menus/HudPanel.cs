using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Shared behaviour of the full-screen panels opened from the HUD menu bar (Objectives, Inventory):
///   - Open(): stops the game behind it (MenuFreeze: time stops, both players' controls off), fills itself in (Refresh)
///     and selects its Close button (so keyboard Enter / gamepad A also closes it).
///   - Close(): the Close button, Esc, or a gamepad's Start / B. The game continues exactly where it was.
/// Because the game is frozen through MenuFreeze, the pause menu ignores that same Esc press (see PauseMenu.Update).
///
/// Note: like the other menus, it reads the keyboard/gamepads directly (menu keys, not gameplay input).
/// </summary>
public abstract class HudPanel : MonoBehaviour
{
    [SerializeField] protected Button close;
    [Tooltip("Seconds after opening before Esc / B count, so one press can't open and close it.")]
    [SerializeField, Min(0f)] private float inputDelay = 0.2f;

    private bool frozeHere;
    private float openedAt;
    private bool listening;

    public bool IsOpen => gameObject.activeSelf;

    public void Open()
    {
        if (IsOpen) return;
        if (!listening) { close.onClick.AddListener(Close); OnFirstOpen(); listening = true; }
        frozeHere = MenuFreeze.Freeze();
        Sfx.Play(OpenSound);
        gameObject.SetActive(true);
        openedAt = Time.unscaledTime;
        Refresh();
        EventSystem.current?.SetSelectedGameObject(null); // so reopening on the same object still sends Select
        EventSystem.current?.SetSelectedGameObject(FirstSelection != null ? FirstSelection.gameObject : close.gameObject);
    }

    /// <summary>The sounds of opening and closing it (e.g. the satchel's cloth).</summary>
    protected virtual string OpenSound => "ui_select";
    protected virtual string CloseSound => "ui_back";

    /// <summary>What is selected when the panel opens (default: Close).</summary>
    protected virtual Selectable FirstSelection => close;

    public void Close()
    {
        if (!IsOpen) return;
        Sfx.Play(CloseSound);
        gameObject.SetActive(false);
        if (frozeHere) { frozeHere = false; MenuFreeze.Unfreeze(); }
    }

    /// <summary>Fills the panel in from the save (called each time it opens).</summary>
    protected abstract void Refresh();

    /// <summary>Hook up extra buttons here (called once, on the first Open).</summary>
    protected virtual void OnFirstOpen() { }

    private void Update()
    {
        if (Time.unscaledTime - openedAt < inputDelay) return;
        bool back = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                    || Gamepad.all.Any(g => g.startButton.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame);
        if (back) Close();
    }

    private void OnDestroy()
    {
        if (frozeHere) MenuFreeze.Unfreeze(); // never leave the game frozen when the scene changes
    }
}

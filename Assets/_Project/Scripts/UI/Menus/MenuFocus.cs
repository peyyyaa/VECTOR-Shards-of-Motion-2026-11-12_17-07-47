using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// The one selection look for Pause and Settings, on any Button / Slider / option. While the object is selected
/// (keyboard, gamepad, or the mouse over it: hovering selects, so mouse and pad never show two highlights):
///   Ring      - a ring around a block button (Pause),
///   Strip     - a pressed-in paper strip behind a row (Settings),
///   Underline - a line under a word (the No / Yes of a confirmation),
/// plus an optional small cursor, and optionally the label in the focus colour. Colours come from MenuTheme.
/// Holding the mouse button down darkens the face a little. Set the Selectable's own Transition to None.
/// </summary>
[RequireComponent(typeof(Selectable))]
public class MenuFocus : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerDownHandler, IPointerUpHandler, ISubmitHandler, IPointerClickHandler
{
    public enum Style { Ring, Strip, Underline }

    [SerializeField] private MenuTheme theme;
    [SerializeField] private Style style = Style.Ring;
    [SerializeField] private Graphic highlight;
    [SerializeField] private Graphic cursor;
    [Tooltip("The cursor sits on a green button (light cursor) rather than paper (dark cursor).")]
    [SerializeField] private bool onGreen;
    [SerializeField] private TMP_Text label;
    [Tooltip("Show the label in the theme's focus colour while selected.")]
    [SerializeField] private bool colourLabel;
    [SerializeField] private Graphic face;

    private Color labelColour;
    private bool hasLabelColour, focused;

    /// <summary>Raised when this becomes selected (Settings: a category shows its pane).</summary>
    public event Action Selected;

    private MenuTheme Theme => theme != null ? theme : MenuTheme.Default;

    private void Awake()
    {
        if (label != null) { labelColour = label.color; hasLabelColour = true; }
    }

    private void OnEnable() => Show(EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject);
    private void OnDisable() { focused = false; Pressed(false); }

    public void OnSelect(BaseEventData e) { Show(true); Selected?.Invoke(); Sfx.Play("ui_move"); }
    public void OnDeselect(BaseEventData e) { Show(false); Pressed(false); }

    public void OnPointerEnter(PointerEventData e)
    {
        Selectable s = GetComponent<Selectable>();
        if (s.IsInteractable() && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public void OnPointerDown(PointerEventData e) => Pressed(true);
    public void OnSubmit(BaseEventData e) => Sfx.Play("ui_select");
    public void OnPointerClick(PointerEventData e) => Sfx.Play("ui_select");
    public void OnPointerUp(PointerEventData e) => Pressed(false);

    private void Update()
    {
        if (focused) Show(true); // follow live theme edits
    }

    private void Show(bool on)
    {
        focused = on;
        MenuTheme t = Theme;
        if (highlight != null)
        {
            highlight.enabled = on;
            highlight.color = style == Style.Ring ? t.focusRing : style == Style.Strip ? t.focusStrip : t.focusText;
        }
        if (cursor != null) { cursor.enabled = on; cursor.color = onGreen ? t.cursorOnGreen : t.cursorOnPaper; }
        if (colourLabel && label != null && hasLabelColour) label.color = on ? t.focusText : labelColour;
    }

    private void Pressed(bool down)
    {
        if (face != null) face.color = down ? Theme.pressedTint : Color.white;
    }

#if UNITY_EDITOR
    public void EditorSetup(MenuTheme menuTheme, Style look, Graphic mark, Graphic arrow, bool green, TMP_Text text, bool tintText, Graphic buttonFace)
    {
        theme = menuTheme; style = look; highlight = mark; cursor = arrow; onGreen = green; label = text; colourLabel = tintText; face = buttonFace;
    }
#endif
}

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// One icon button of the HUD menu bar. The Button component does the click and the colour states
/// (normal / hover: lighter / pressed: darker); this adds the small extras:
///   - hover: the icon lifts 2 px and the bar shows this button's label under it (tooltip);
///   - pressed: the icon sinks 3 px, so the tile feels pushed in.
/// </summary>
[RequireComponent(typeof(Button))]
public class HudMenuButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private HudMenuBar bar;
    [SerializeField] private RectTransform icon;
    [SerializeField] private string label = "Menu";

    private Vector2 iconHome;
    private bool hover, down;

    public string Label => label;
    public RectTransform Rect => (RectTransform)transform;

    private void Awake() => iconHome = icon.anchoredPosition;

    public void OnPointerEnter(PointerEventData e) { hover = true; bar.ShowTooltip(this); Apply(); }
    public void OnPointerExit(PointerEventData e) { hover = down = false; bar.HideTooltip(this); Apply(); }
    public void OnPointerDown(PointerEventData e) { down = true; Apply(); }
    public void OnPointerUp(PointerEventData e) { down = false; Apply(); }

    private void OnDisable() { hover = down = false; Apply(); }

    private void Apply()
    {
        if (icon != null) icon.anchoredPosition = iconHome + new Vector2(0f, down ? -3f : hover ? 2f : 0f);
    }

#if UNITY_EDITOR
    public void EditorSetup(HudMenuBar menuBar, RectTransform iconRect, string text)
    {
        bar = menuBar; icon = iconRect; label = text;
    }
#endif
}

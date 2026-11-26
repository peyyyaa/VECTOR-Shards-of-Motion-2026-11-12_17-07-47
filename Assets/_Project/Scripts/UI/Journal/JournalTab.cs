using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// One of the Motion Journal's side tabs (Quests, Items, Map, Settings). While the mouse is over it, the tab slides
/// out a little and its name shows on a paper label beside it. The click itself is a Button on the same object
/// (JournalPanel wires it to close the journal and open that screen).
/// </summary>
public class JournalTab : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private GameObject label;
    [SerializeField] private float slide = 6f;

    private RectTransform rect;
    private Vector2 home;
    private bool hasHome;

    private void OnEnable() => Show(false);
    private void OnDisable() => Show(false);

    public void OnPointerEnter(PointerEventData eventData) => Show(true);
    public void OnPointerExit(PointerEventData eventData) => Show(false);

    private void Show(bool on)
    {
        if (label != null) label.SetActive(on);
        if (rect == null) rect = (RectTransform)transform;
        if (!hasHome) { home = rect.anchoredPosition; hasHome = true; }
        rect.anchoredPosition = home + (on ? new Vector2(slide, 0f) : Vector2.zero);
    }

#if UNITY_EDITOR
    public void EditorSetup(GameObject nameLabel) => label = nameLabel;
#endif
}

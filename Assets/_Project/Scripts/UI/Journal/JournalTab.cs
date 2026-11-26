using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// One of the Motion Journal's side tabs (Notes, Quests, Items, Map, Settings). The selected tab (the spread that's
/// showing) is cream and sticks out further; the others are a little darker. While the mouse is over a tab it slides
/// out a little and its name shows on a paper label beside it. The click itself is a Button on the same object
/// (JournalPanel: Notes / Quests turn the book to that spread; the others close it and open that screen).
/// </summary>
public class JournalTab : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private GameObject label;
    [SerializeField] private Image tab;
    [SerializeField] private Image icon;
    [SerializeField] private Sprite selectedSprite;
    [SerializeField] private Sprite normalSprite;
    [SerializeField] private float slide = 6f;
    [SerializeField] private float selectedOut = 24f;

    private static readonly Color Dim = new Color(0.9f, 0.9f, 0.9f), Off = new Color(0.62f, 0.6f, 0.56f);
    private RectTransform rect;
    private float baseX;
    private bool hasBase, selected, hovered, available = true;

    public bool Selected { get => selected; set { selected = value; Apply(); } }

    /// <summary>False greys the tab out and ignores clicks (e.g. Notes when there's no journal entry to show).</summary>
    public bool Available
    {
        get => available;
        set { available = value; Button b = GetComponent<Button>(); if (b != null) b.interactable = value; Apply(); }
    }

    private void OnEnable() { hovered = false; Apply(); }
    private void OnDisable() { hovered = false; if (label != null) label.SetActive(false); }

    public void OnPointerEnter(PointerEventData eventData) { hovered = true; Apply(); }
    public void OnPointerExit(PointerEventData eventData) { hovered = false; Apply(); }

    private void Apply()
    {
        if (rect == null) rect = (RectTransform)transform;
        if (!hasBase) { baseX = rect.anchoredPosition.x; hasBase = true; }
        float x = baseX + (selected ? selectedOut : 0f) + (hovered && !selected && available ? slide : 0f);
        rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
        if (tab != null)
        {
            if (selectedSprite != null && normalSprite != null) tab.sprite = selected ? selectedSprite : normalSprite;
            tab.color = selected ? Color.white : available ? Dim : Off;
        }
        if (icon != null) icon.color = selected ? Color.white : available ? Dim : Off;
        if (label != null) label.SetActive(hovered);
    }

#if UNITY_EDITOR
    public void EditorSetup(GameObject nameLabel, Image tabImage, Image iconImage, Sprite on, Sprite off)
    {
        label = nameLabel; tab = tabImage; icon = iconImage; selectedSprite = on; normalSprite = off;
    }
#endif
}

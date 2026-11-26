using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// One place on the painted map (a room, or Alderbrook): a disc with the room number (a Button), a name banner, and the
/// red pin with "you are here" on the room the players are in.
///   Reached, not solved - cream disc, ink number.   Solved - moss disc, cream number, tick badge.
///   Not reached         - faint, "?" for a name, can't be selected.
/// Selected: the disc lifts and gently pulses, the gold outlined ring and cursor show (MenuFocus on the same object),
/// the name banner turns gold and the place draws above its neighbours. Selecting a place shows it on the side card
/// (MapPanel.Describe); pressing it moves to the card's Travel button. Built by PaperMenuBuilder.Map (Create UI Prefabs);
/// placed from RegionMapData's painting positions.
/// </summary>
public class MapMarker : MonoBehaviour, ISelectHandler, IDeselectHandler
{
    [SerializeField] private Button button;
    [SerializeField] private Image disc;
    [SerializeField] private Sprite discNormal;
    [SerializeField] private Sprite discSolved;
    [SerializeField] private TMP_Text number;
    [SerializeField] private GameObject solvedMark;
    [SerializeField] private GameObject pin;
    [SerializeField] private RectTransform banner;
    [SerializeField] private TMP_Text bannerText;
    [Header("Selected")]
    [SerializeField, Min(1f)] private float lift = 1.15f;
    [Tooltip("How much the selected place grows and shrinks (pulse), and how fast (cycles per second).")]
    [SerializeField, Min(0f)] private float pulse = 0.05f;
    [SerializeField, Min(0f)] private float pulseSpeed = 1.2f;
    [SerializeField] private Color bannerSelected = new Color(1f, 0.8f, 0.42f);

    private static readonly Color Ink = new Color32(52, 40, 30, 255), Faint = new Color32(160, 146, 124, 255);
    private static readonly Color Cream = new Color32(244, 236, 216, 255), InkDark = new Color32(30, 22, 16, 255);
    private MapPanel panel;
    private int index;
    private bool reached, solved, selected;

    public Button Button => button;
    public int Index => index;

    /// <summary>index: the room (0-based), or -1 for Alderbrook.</summary>
    public void Init(MapPanel owner, int placeIndex)
    {
        panel = owner;
        index = placeIndex;
        button.onClick.AddListener(() => panel.Choose(index));
    }

    /// <summary>Shows the place's state: reached (else faint, "?", not selectable), solved, the players' current place.</summary>
    public void Show(string name, bool isReached, bool isSolved, bool current)
    {
        reached = isReached;
        solved = isReached && isSolved;
        button.interactable = reached;
        if (discSolved != null) disc.sprite = solved ? discSolved : discNormal;
        disc.color = reached ? Color.white : new Color(1f, 1f, 1f, 0.55f);
        if (number != null) number.color = !reached ? Faint : solved ? Cream : Ink;
        if (solvedMark != null) solvedMark.SetActive(solved);
        if (pin != null) pin.SetActive(current);
        if (bannerText != null)
        {
            bannerText.text = reached ? name : "?";
            banner.sizeDelta = new Vector2(bannerText.GetPreferredValues(bannerText.text).x + 36f, banner.sizeDelta.y);
        }
        SetSelected(false);
    }

    public void OnSelect(BaseEventData eventData)
    {
        SetSelected(true);
        transform.SetAsLastSibling(); // above the neighbouring places and their banners
        panel.Describe(index);
    }

    public void OnDeselect(BaseEventData eventData) => SetSelected(false);

    private void SetSelected(bool on)
    {
        selected = on;
        transform.localScale = Vector3.one * (on ? lift : 1f);
        if (bannerText == null) return;
        bannerText.color = !reached ? Faint : on ? InkDark : Ink;
        banner.GetComponent<Image>().color = !reached ? new Color(1f, 1f, 1f, 0.6f) : on ? bannerSelected : Color.white;
    }

    private void Update()
    {
        if (!selected) return;
        float s = lift + pulse * 0.5f * (1f + Mathf.Sin(Time.unscaledTime * pulseSpeed * Mathf.PI * 2f)); // unscaled: time is stopped
        transform.localScale = Vector3.one * s;
    }

    private void OnDisable() => SetSelected(false);

#if UNITY_EDITOR
    public void EditorSetup(Button b, Image discImage, Sprite normal, Sprite solvedSprite, TMP_Text num, GameObject solvedObject, GameObject pinObject,
        RectTransform bannerRect, TMP_Text bannerLabel)
    {
        button = b; disc = discImage; discNormal = normal; discSolved = solvedSprite; number = num; solvedMark = solvedObject; pin = pinObject;
        banner = bannerRect; bannerText = bannerLabel;
    }
#endif
}

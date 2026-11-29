using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The round minimap in the top-left corner (part of UI_Canvas): a circle cut from the region's painted map
/// (RegionMapData.paintedArt, the same painting as the map screen), centred on where the players are:
///   in the region   - the current room's marker position (Paint Position), also for the finale's extra rooms;
///   in the village  - Alderbrook's position (Village Paint).
/// A cyan pin marks that place; other places already reached show as small dots (moss green once solved).
/// The view glides to the new place when the players change rooms. Clicking the minimap opens the map screen.
/// Hidden while a full-screen menu or the dialogue box is up, and when the players aren't in the scene.
///
/// Inspector: Window Pixels = how much of the painting the circle shows (painting pixels across); smaller = closer.
/// </summary>
public class Minimap : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private RegionMapData map;
    [Tooltip("The circular window (with the Mask); its width is the circle's diameter.")]
    [SerializeField] private RectTransform window;
    [SerializeField] private RawImage painting;
    [SerializeField] private RectTransform pin;
    [Tooltip("Inactive template for the other places' dots (copied at start).")]
    [SerializeField] private Image dotTemplate;
    [SerializeField] private Button button;
    [Tooltip("Painting pixels shown across the circle.")]
    [SerializeField, Min(50f)] private float windowPixels = 420f;
    [Tooltip("Seconds to glide to a new room.")]
    [SerializeField, Min(0.01f)] private float glideTime = 0.35f;
    [SerializeField] private Color reachedDot = new Color32(246, 236, 210, 255);
    [SerializeField] private Color solvedDot = new Color32(134, 176, 88, 255);

    private readonly List<Image> dots = new List<Image>(); // [0] = Alderbrook, [1..] = rooms
    private RoomManager rooms;
    private bool playersHere, hasCentre;
    private float findTimer;
    private Vector2 centre, velocity;
    private Vector2 pinHome;

    private void Awake()
    {
        if (button != null) button.onClick.AddListener(() => { if (UIRoot.Instance != null && UIRoot.Instance.Map != null) UIRoot.Instance.Map.Open(); });
        if (pin != null) pinHome = pin.anchoredPosition;
        group.alpha = 0f;
        if (map == null || dotTemplate == null) return;
        for (int i = 0; i <= map.rooms.Count; i++)
        {
            Image dot = Instantiate(dotTemplate, dotTemplate.transform.parent);
            dot.name = i == 0 ? "Dot Alderbrook" : $"Dot {map.rooms[i - 1].displayName}";
            dot.gameObject.SetActive(false);
            dots.Add(dot);
        }
        if (pin != null) pin.SetAsLastSibling(); // the pin above the dots
    }

    private void Update()
    {
        if ((findTimer -= Time.unscaledDeltaTime) <= 0f)
        {
            findTimer = 1f;
            playersHere = FindFirstObjectByType<PlayerInputReader>() != null;
            rooms = FindFirstObjectByType<RoomManager>();
        }
        bool hasArt = map != null && map.paintedArt != null && painting != null;
        bool show = hasArt && playersHere && !HudRules.MenuUp;
        group.alpha = Mathf.MoveTowards(group.alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 5f);
        group.blocksRaycasts = group.interactable = show;
        if (!hasArt || group.alpha <= 0f && !show) return;

        Sprite art = map.paintedArt;
        Vector2 size = art.rect.size;
        int current = CurrentRoomIndex(out bool inRegion);
        Vector2 target = inRegion ? (current >= 0 ? map.rooms[current].paintPosition : centre) : map.villagePaint;

        // Glide the view (clamped so the circle never shows past the painting's edge).
        Vector2 clamped = Clamp(target, size);
        if (!hasCentre) { centre = clamped; hasCentre = true; }
        centre = Vector2.SmoothDamp(centre, clamped, ref velocity, glideTime, Mathf.Infinity, Time.unscaledDeltaTime);

        // The painting's sprite may sit inside a larger texture: work in texture pixels (y up) for the UVs.
        Texture tex = art.texture;
        painting.texture = tex;
        Rect tr = art.textureRect;
        float half = windowPixels / 2f;
        Vector2 texCentre = new Vector2(tr.x + centre.x, tr.y + (tr.height - centre.y));
        painting.uvRect = new Rect((texCentre.x - half) / tex.width, (texCentre.y - half) / tex.height,
                                   windowPixels / tex.width, windowPixels / tex.height);

        float scale = window.rect.width / windowPixels; // canvas pixels per painting pixel
        float radius = window.rect.width / 2f;
        if (pin != null)
            pin.anchoredPosition = pinHome + ToWindow(target, scale) + new Vector2(0f, Mathf.Sin(Time.unscaledTime * 3f) * 2f);

        for (int i = 0; i < dots.Count; i++)
        {
            bool village = i == 0;
            int room = i - 1;
            bool here = village ? !inRegion : room == current;
            bool reached = village || map.IsReached(room);
            Vector2 pos = ToWindow(village ? map.villagePaint : map.rooms[room].paintPosition, scale);
            bool visible = reached && !here && pos.magnitude < radius - 10f;
            if (dots[i].gameObject.activeSelf != visible) dots[i].gameObject.SetActive(visible);
            if (!visible) continue;
            dots[i].rectTransform.anchoredPosition = pos;
            dots[i].color = !village && map.IsSolved(room) ? solvedDot : reachedDot;
        }
    }

    // A painting position (pixels from the top left) -> canvas offset from the circle's centre.
    private Vector2 ToWindow(Vector2 paint, float scale) => new Vector2(paint.x - centre.x, centre.y - paint.y) * scale;

    private Vector2 Clamp(Vector2 p, Vector2 size)
    {
        float half = windowPixels / 2f;
        p.x = size.x <= windowPixels ? size.x / 2f : Mathf.Clamp(p.x, half, size.x - half);
        p.y = size.y <= windowPixels ? size.y / 2f : Mathf.Clamp(p.y, half, size.y - half);
        return p;
    }

    // The room the players are in (index into map.rooms), or -1; inRegion = false in the village (or another region).
    private int CurrentRoomIndex(out bool inRegion)
    {
        inRegion = rooms != null && rooms.RegionId == map.regionId;
        if (!inRegion || rooms.CurrentRoom == null) return -1;
        string room = rooms.CurrentRoom.name;
        return map.rooms.FindIndex(r => r.roomObject == room || (r.alsoRooms != null && System.Array.IndexOf(r.alsoRooms, room) >= 0));
    }

#if UNITY_EDITOR
    public void EditorSetup(CanvasGroup canvasGroup, RegionMapData regionMap, RectTransform windowRect, RawImage paintingImage,
        RectTransform pinRect, Image dot, Button clickButton)
    {
        group = canvasGroup; map = regionMap; window = windowRect; painting = paintingImage; pin = pinRect; dotTemplate = dot; button = clickButton;
    }
#endif
}

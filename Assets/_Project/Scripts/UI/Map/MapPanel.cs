using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// The map screen (part of UI_Canvas): the region's painted map on a torn parchment sheet, with a side card for the
/// selected place. Opens from the wall map in Wren's Lab, the pause menu, the HUD and the journal's Map tab.
///   Map  - the painting (RegionMapData.paintedArt) with a live layer: a dashed path from Alderbrook through the rooms,
///          a disc per room (number, moss tick once solved, name banner; "?" until reached), the red pin and
///          "you are here", a parchment haze over land not explored yet, and clouds over the locked regions.
///   Card - the selected place: name, its part of the painting, solved / shards / machine part / journal, and Travel here,
///          plus the region's totals.
/// Controls: Left / Right step along the path through the places reached (Alderbrook included); Enter / A (or a click)
/// moves to Travel here, and Enter / A again travels: both players go there (in the region directly, from the village by
/// loading the region; Alderbrook = return to the village). Esc / B goes back to the map, then closes; Start closes.
/// While open, time is stopped and both players' controls are off. Everything shown is read from the save through the
/// RegionMapData asset; places move with the asset's painting positions at once.
/// </summary>
public class MapPanel : MonoBehaviour
{
    [SerializeField] private RegionMapData map;
    [Header("Map")]
    [Tooltip("The painting's RectTransform (pivot and anchors top-left); places are positioned inside it.")]
    [SerializeField] private RectTransform painting;
    [SerializeField] private Image paintingImage;
    [SerializeField] private MapMarker village;
    [Tooltip("One marker per room, in the same order as the map asset's rooms.")]
    [SerializeField] private MapMarker[] markers = new MapMarker[0];
    [SerializeField] private SketchGraphic path;
    [SerializeField] private RawImage haze;
    [Tooltip("One per locked region, in the map asset's order.")]
    [SerializeField] private RawImage[] clouds = new RawImage[0];
    [Header("Card")]
    [SerializeField] private TMP_Text cardTitle;
    [SerializeField] private RawImage cardPicture;
    [SerializeField] private Vector2 pictureBox = new Vector2(320f, 268f);
    [SerializeField] private GameObject rows;
    [Tooltip("Solved, Motion Shards, Machine part, Journal.")]
    [SerializeField] private TMP_Text[] rowValues = new TMP_Text[4];
    [SerializeField] private Button travel;
    [SerializeField] private TMP_Text travelLabel;
    [SerializeField] private TMP_Text travelNote;
    [SerializeField] private TMP_Text totals;
    [Tooltip("Seconds after opening before presses count, so the press that opened the map doesn't also travel or close it.")]
    [SerializeField, Min(0f)] private float inputDelay = 0.25f;

    private static readonly Color Ink = new Color32(52, 40, 30, 255), Done = new Color32(62, 84, 32, 255), Soft = new Color32(92, 88, 78, 255);
    private Action onBack;
    private Action onLeave;
    private bool frozeHere;
    private float openedAt;
    private int target = int.MinValue;
    private MapMarker lastSelected;
    private Texture2D hazeTex;
    private bool cloudsMade;

    public bool IsOpen => gameObject.activeSelf;
    public RegionMapData Map => map;

    /// <summary>Frame the map last closed on, so the same Esc/B press does not also act on the menu behind it.</summary>
    public static int ClosedFrame { get; private set; } = -1;

    private void Awake()
    {
        if (village != null) village.Init(this, -1);
        for (int i = 0; i < markers.Length; i++) markers[i].Init(this, i);
        travel.onClick.AddListener(() => Travel(target));
    }

    public void Open(Action backTo = null, Action leaving = null)
    {
        if (map == null) { Debug.LogWarning("MapPanel: no RegionMapData assigned.", this); return; }
        onBack = backTo;
        onLeave = leaving;
        frozeHere = MenuFreeze.Freeze(); // stops time and controls, unless the pause menu already did
        Sfx.Play("map_open");
        gameObject.SetActive(true);
        openedAt = Time.unscaledTime;
        Refresh();
    }

    /// <summary>Back: closes the map and returns to whatever opened it.</summary>
    public void Close()
    {
        if (!IsOpen) return;
        Sfx.Play("map_close");
        Action backTo = onBack;
        Hide();
        backTo?.Invoke();
    }

    /// <summary>Both players go to room 'index' (0-based), if it has been reached; -1 = back to Alderbrook.</summary>
    public void Travel(int index)
    {
        if (!IsOpen || TooSoon) return;
        bool inRegion = InRegion(out RoomManager rooms);
        if (index == -1)
        {
            if (!inRegion) return; // already in the village
            Action leavingHome = onLeave;
            Hide();
            leavingHome?.Invoke();
            GameFlow.ToVillage();
            return;
        }
        if (index < 0 || index >= map.rooms.Count || !map.IsReached(index) || index == CurrentRoomIndex()) return;
        Action leaving = onLeave;
        Hide();
        leaving?.Invoke();
        if (inRegion) rooms.GoToRoomNumber(index + 1);
        else GameFlow.EnterRegion(map.regionId, index + 1);
    }

    /// <summary>A place was pressed (click / Enter / A): show it and move to Travel here.</summary>
    public void Choose(int index)
    {
        Describe(index);
        if (travel.interactable) EventSystem.current?.SetSelectedGameObject(travel.gameObject);
    }

    /// <summary>Shows a place on the side card (called when its marker is selected). -1 = Alderbrook.</summary>
    public void Describe(int index)
    {
        target = index;
        lastSelected = index == -1 ? village : markers[index];
        bool inRegion = InRegion(out _);
        bool current, reached;
        Rect crop;
        if (index == -1)
        {
            cardTitle.text = map.villageName;
            crop = map.villageCrop;
            reached = true;
            current = !inRegion;
            rows.SetActive(false);
        }
        else
        {
            RegionMapData.RoomInfo room = map.rooms[index];
            cardTitle.text = $"{index + 1} · {room.displayName}";
            crop = room.cardCrop;
            reached = map.IsReached(index);
            current = index == CurrentRoomIndex();
            rows.SetActive(true);
            bool solved = map.IsSolved(index);
            Value(0, solved ? "yes" : "not yet", solved);
            int found = Mathf.Min(map.ShardsFound(index), room.shards);
            Value(1, $"{found} / {room.shards}", room.shards > 0 && found >= room.shards);
            if (map.HasPart(index)) Value(2, map.PartFound(index) ? room.partName : "not found yet", map.PartFound(index));
            else Value(2, "none here", false);
            if (map.HasJournal(index)) Value(3, map.JournalRead(index) ? "read" : "not read yet", map.JournalRead(index));
            else Value(3, "-", false);
        }
        ShowPicture(crop);

        travel.interactable = reached && !current;
        travel.targetGraphic.color = travel.interactable ? Color.white : new Color(0.72f, 0.72f, 0.68f);
        travelLabel.text = current ? "You are here" : reached ? "Travel here" : "Not reached yet";
        travelNote.text = current ? "" : index == -1 ? "Both of you go home." : "Both of you go to this room.";
        Navigation nav = travel.navigation;
        nav.mode = Navigation.Mode.Explicit;
        nav.selectOnLeft = nav.selectOnUp = lastSelected != null ? lastSelected.Button : null;
        travel.navigation = nav;
    }

    private void Value(int i, string text, bool good)
    {
        if (i >= rowValues.Length || rowValues[i] == null) return;
        rowValues[i].text = text;
        rowValues[i].color = good ? Done : Soft;
    }

    // The selected place's part of the painting, fitted into the card's picture box.
    private void ShowPicture(Rect crop)
    {
        Texture tex = map.paintedArt != null ? map.paintedArt.texture : null;
        cardPicture.gameObject.SetActive(tex != null && crop.width > 0f && crop.height > 0f);
        if (!cardPicture.gameObject.activeSelf) return;
        cardPicture.texture = tex;
        cardPicture.uvRect = new Rect(crop.x / tex.width, 1f - (crop.y + crop.height) / tex.height, crop.width / tex.width, crop.height / tex.height);
        float k = Mathf.Min(pictureBox.x / crop.width, pictureBox.y / crop.height);
        cardPicture.rectTransform.sizeDelta = crop.size * k;
    }

    private void Update()
    {
        if (TooSoon) return;
        bool back = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                    || Gamepad.all.Any(g => g.buttonEast.wasPressedThisFrame);
        bool start = Gamepad.all.Any(g => g.startButton.wasPressedThisFrame);
        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        if (back && selected == travel.gameObject && lastSelected != null) EventSystem.current.SetSelectedGameObject(lastSelected.gameObject);
        else if (back || start) Close();
    }

    private bool TooSoon => Time.unscaledTime - openedAt < inputDelay;

    // ------------------------------------------------------------------ the map's live layer

    private void Refresh()
    {
        if (map.paintedArt != null) paintingImage.sprite = map.paintedArt;
        bool inRegion = InRegion(out _);
        int reachedCount = Mathf.Min(map.ReachedRooms, markers.Length);
        int current = CurrentRoomIndex();

        Place(village, map.villagePaint, map.villageLabelOffset);
        village.Show(map.villageName, true, false, !inRegion);
        for (int i = 0; i < markers.Length && i < map.rooms.Count; i++)
        {
            Place(markers[i], map.rooms[i].paintPosition, map.rooms[i].labelOffset);
            markers[i].Show(map.rooms[i].displayName, map.IsReached(i), map.IsSolved(i), i == current);
        }

        (int r, int rTotal) = map.SolvedTotals();
        (int s, int sTotal) = map.ShardTotals();
        totals.text = $"Rooms {r}/{rTotal}  ·  Shards {s}/{sTotal}";

        DrawPath(reachedCount);
        DrawHaze(reachedCount);
        if (!cloudsMade) MakeClouds();
        SetNavigation(reachedCount);

        // Start on the room the players are in, else the furthest room reached.
        MapMarker start = current >= 0 ? markers[current] : reachedCount > 0 ? markers[reachedCount - 1] : village;
        EventSystem.current?.SetSelectedGameObject(null); // so reopening on the same place still sends Select (lift, gold banner)
        EventSystem.current?.SetSelectedGameObject(start.Button.gameObject);
        Describe(start.Index); // also when the EventSystem already had it selected
    }

    private float Scale => map.paintedArt != null ? painting.rect.width / map.paintedArt.rect.width : 1f;

    // Painting pixels (0,0 = top left) -> the painting RectTransform's local space (top-left pivot).
    private Vector2 ToLocal(Vector2 p) => new Vector2(p.x * Scale, -p.y * Scale);

    private void Place(MapMarker m, Vector2 paint, Vector2 labelOffset)
    {
        RectTransform rt = (RectTransform)m.transform;
        rt.anchoredPosition = ToLocal(paint);
        Transform banner = rt.Find("Banner");
        if (banner != null) ((RectTransform)banner).anchoredPosition = new Vector2(labelOffset.x, -labelOffset.y); // y down, like the painting
    }

    private List<Vector2> PlacePoints() => new[] { map.villagePaint }.Concat(map.rooms.Select(r => r.paintPosition)).ToList();

    // Bold ink dashes along a smooth curve from Alderbrook through every room; paler past the furthest room reached.
    // Dashes stop short of each disc so the numbers stay clear.
    private void DrawPath(int reachedCount)
    {
        path.Clear(21);
        List<Vector2> pts = PlacePoints();
        Vector2 half = painting.rect.size * 0.5f;
        Vector2 P(Vector2 p) => ToLocal(p) + new Vector2(-half.x, half.y);      // -> the sketch's centre-pivot space
        List<Vector2> stops = pts.Select(P).ToList();
        for (int k = 0; k + 1 < pts.Count; k++)
        {
            bool explored = k < reachedCount;
            Color col = new Color(Ink.r, Ink.g, Ink.b, explored ? 0.92f : 0.42f);
            Vector2 p0 = pts[Mathf.Max(0, k - 1)], p1 = pts[k], p2 = pts[k + 1], p3 = pts[Mathf.Min(pts.Count - 1, k + 2)];
            Vector2 prev = P(p1);
            float run = 0f;
            for (int i = 1; i <= 40; i++)
            {
                float t = i / 40f, t2 = t * t, t3 = t2 * t;
                Vector2 q = 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
                Vector2 cur = P(q);
                bool clear = stops.All(st => (cur - st).sqrMagnitude > 26f * 26f) && stops.All(st => (prev - st).sqrMagnitude > 26f * 26f);
                if (clear && ((int)(run / 14f)) % 2 == 0) path.Line(prev, cur, col, 6f, 0.3f, 1, 1f, 0f);
                run += (cur - prev).magnitude;
                prev = cur;
            }
        }
        path.Reveal = 1f;
    }

    // A parchment haze over land far from every place reached: the map fills in as the players explore.
    private void DrawHaze(int reachedCount)
    {
        if (map.paintedArt == null) { haze.enabled = false; return; }
        const int w = 160;
        Vector2 size = map.paintedArt.rect.size;
        int h = Mathf.Max(8, Mathf.RoundToInt(w * size.y / size.x));
        if (hazeTex == null)
        {
            hazeTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
        }
        List<Vector2> seen = new List<Vector2> { map.villagePaint };
        for (int i = 0; i < reachedCount; i++) seen.Add(map.rooms[i].paintPosition);
        Color32[] px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Vector2 p = new Vector2((x + 0.5f) / w * size.x, (1f - (y + 0.5f) / h) * size.y);
                float d = seen.Min(q => (p - q).magnitude);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(150f, 300f, d)) * 0.62f;
                px[y * w + x] = new Color32(232, 216, 184, (byte)(a * 255f));
            }
        hazeTex.SetPixels32(px);
        hazeTex.Apply();
        haze.texture = hazeTex;
        haze.enabled = true;
    }

    // Soft clouds over each locked region: many overlapping translucent puffs (thicker in the middle), a faint rim.
    private void MakeClouds()
    {
        cloudsMade = true;
        for (int r = 0; r < clouds.Length && r < map.lockedRegions.Count; r++)
        {
            Rect area = map.lockedRegions[r].paintArea;
            RawImage img = clouds[r];
            if (area.width <= 0f || area.height <= 0f) { img.enabled = false; continue; }
            RectTransform rt = img.rectTransform;
            rt.anchoredPosition = ToLocal(area.position);
            rt.sizeDelta = area.size * Scale;
            int w = Mathf.Max(8, Mathf.RoundToInt(area.width * 0.3f)), h = Mathf.Max(8, Mathf.RoundToInt(area.height * 0.3f));
            float[] field = new float[w * h];
            System.Random rng = new System.Random(3 + r * 6);
            for (int n = 0; n < 22; n++)
            {
                float cx = (float)(40 + rng.NextDouble() * (area.width - 60)), cy = (float)(40 + rng.NextDouble() * (area.height - 80));
                float rad = (float)(55 + rng.NextDouble() * 50);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float px = (x + 0.5f) / w * area.width, py = (1f - (y + 0.5f) / h) * area.height;
                        float d = Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
                        if (d < rad) field[y * w + x] += 0.27f * Mathf.Clamp01((rad - d) / (rad * 0.25f));
                    }
            }
            Color32[] pix = new Color32[w * h];
            for (int i = 0; i < field.Length; i++)
            {
                float f = Mathf.Min(0.92f, field[i]);
                bool rim = f > 0.2f && f < 0.3f;
                pix[i] = rim ? new Color32(140, 126, 106, 150) : new Color32(232, 226, 214, (byte)(f * 255f));
            }
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            tex.SetPixels32(pix);
            tex.Apply();
            img.texture = tex;
        }
    }

    // Left / Down = back along the path, Right / Up = on along it: Alderbrook, then the rooms reached.
    private void SetNavigation(int reachedCount)
    {
        List<MapMarker> order = new List<MapMarker> { village };
        for (int i = 0; i < reachedCount; i++) order.Add(markers[i]);
        for (int i = 0; i < markers.Length; i++)
            if (i >= reachedCount) markers[i].Button.navigation = new Navigation { mode = Navigation.Mode.None };
        for (int i = 0; i < order.Count; i++)
        {
            Button prev = i > 0 ? order[i - 1].Button : null, next = i + 1 < order.Count ? order[i + 1].Button : null;
            order[i].Button.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit, selectOnLeft = prev, selectOnDown = prev, selectOnRight = next, selectOnUp = next,
            };
        }
    }

    private bool InRegion(out RoomManager rooms)
    {
        rooms = FindFirstObjectByType<RoomManager>();
        return rooms != null && rooms.RegionId == map.regionId;
    }

    // The room the players are in, if the map is open inside its own region; else -1.
    private int CurrentRoomIndex()
    {
        if (!InRegion(out RoomManager rooms) || rooms.CurrentRoom == null) return -1;
        string room = rooms.CurrentRoom.name;
        return map.rooms.FindIndex(r => r.roomObject == room || (r.alsoRooms != null && r.alsoRooms.Contains(room)));
    }

    private void Hide()
    {
        gameObject.SetActive(false);
        ClosedFrame = Time.frameCount;
        onBack = onLeave = null;
        if (frozeHere) { frozeHere = false; MenuFreeze.Unfreeze(); }
    }

    private void OnDestroy()
    {
        if (frozeHere) MenuFreeze.Unfreeze();
        if (hazeTex != null) Destroy(hazeTex);
    }

#if UNITY_EDITOR
    public void EditorSetup(RegionMapData data, RectTransform paintingRect, Image paintingSprite, MapMarker villageMarker, MapMarker[] roomMarkers,
        SketchGraphic pathSketch, RawImage hazeImage, RawImage[] cloudImages)
    {
        map = data; painting = paintingRect; paintingImage = paintingSprite; village = villageMarker; markers = roomMarkers;
        path = pathSketch; haze = hazeImage; clouds = cloudImages;
    }

    public void EditorSetupCard(TMP_Text title, RawImage picture, Vector2 box, GameObject rowGroup, TMP_Text[] values, Button travelButton,
        TMP_Text label, TMP_Text note, TMP_Text totalsText)
    {
        cardTitle = title; cardPicture = picture; pictureBox = box; rows = rowGroup; rowValues = values; travel = travelButton;
        travelLabel = label; travelNote = note; totals = totalsText;
    }
#endif
}

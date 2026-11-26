using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The Quests spread of Wren's journal (JournalPanel's Quests tab; the HUD's Quests tile opens the book here).
/// Everything is read from what the game already tracks; it keeps no progress of its own:
///   Left page  - the current goal (GoalNote.CurrentGoal) on the pinned note; the story so far as Wren's checklist
///                (done: ticked and crossed out; now: highlighted with a "now!" arrow; later: faded), then the optional
///                goals ("...and if there's time:").
///   Right page - where you are (region and room, or the village), a pencil route of the region's rooms (solved:
///                washed green and ticked; current: double red ring and "you are here"; not reached yet: faded),
///                progress (rooms, Motion Shards, machine parts, journal entries, village projects: RegionMapData totals
///                from the save, VillageFund), Wren's tip for this room (JournalStone.ReadyTip) and "Read this room's
///                journal" (JournalPanel turns to the Notes tab). In the village the route, tip and button are hidden.
/// Built by JournalUIBuilder; JournalPanel calls Refresh each time the spread is shown.
/// </summary>
public class QuestsSpread : MonoBehaviour
{
    [SerializeField] private RegionMapData map;
    [SerializeField, Min(1)] private int partsNeeded = 3;

    [Header("Left page")]
    [SerializeField] private TMP_Text goal;
    [SerializeField] private TMP_Text[] steps = new TMP_Text[6];
    [SerializeField] private TMP_Text[] optional = new TMP_Text[3];
    [SerializeField] private Image[] optionalDots = new Image[3];
    [SerializeField] private Sprite dotDone;
    [SerializeField] private Sprite dotOpen;
    [SerializeField] private SketchGraphic leftSketch;
    [SerializeField] private RawImage highlight;
    [SerializeField] private TMP_Text nowNote;

    [Header("Right page")]
    [SerializeField] private TMP_Text location;
    [SerializeField] private TMP_Text roomLine;
    [SerializeField] private GameObject route;
    [SerializeField] private SketchGraphic routeSketch;
    [SerializeField] private Vector2[] routePoints = new Vector2[0];
    [SerializeField] private TMP_Text[] routeNumbers = new TMP_Text[0];
    [SerializeField] private RawImage[] routeWashes = new RawImage[0];
    [SerializeField] private TMP_Text youAreHere;
    [Tooltip("Rooms solved, Motion Shards, Journal entries read, Village projects.")]
    [SerializeField] private Image[] barFills = new Image[4];
    [Tooltip("Rooms solved, Motion Shards, Machine parts, Journal entries read, Village projects.")]
    [SerializeField] private TMP_Text[] counts = new TMP_Text[5];
    [SerializeField] private Image[] partIcons = new Image[0];
    [Tooltip("For each part icon, the map room that holds that part.")]
    [SerializeField] private int[] partRooms = new int[0];
    [SerializeField] private GameObject tipCard;
    [SerializeField] private TMP_Text tip;
    [SerializeField] private Button readJournal;

    private static readonly Color Graphite = new Color32(72, 64, 56, 255), Faded = new Color32(150, 140, 124, 255);
    private static readonly Color Done = new Color32(0x3E, 0x54, 0x20, 255), Now = new Color32(178, 68, 58, 255); // done = dark moss
    private static readonly Color Ink = new Color32(34, 40, 40, 255), Soft = new Color32(92, 88, 78, 255);
    private const float BoxX = -356f, TextX = -324f;
    private const string TipHeading = "<size=90%><color=#604624>WREN'S TIP</color></size>\n";

    /// <summary>The current room's journal stone (null in the village or a room without one).</summary>
    public JournalStone RoomStone { get; private set; }
    public Button ReadJournalButton => readJournal;

    public void Refresh()
    {
        RoomManager rooms = FindFirstObjectByType<RoomManager>();
        bool inRegion = map != null && rooms != null && rooms.RegionId == map.regionId;
        int roomIndex = inRegion && rooms.CurrentRoom != null ? RoomIndex(rooms.CurrentRoom.name) : -1;
        RoomStone = inRegion && rooms.CurrentRoom != null
            ? rooms.CurrentRoom.GetComponentsInChildren<JournalStone>(true).FirstOrDefault(s => s.HasEntry)
            : null;

        goal.text = GoalNote.CurrentGoal(map, partsNeeded);
        DrawChecklist();
        DrawWhere(rooms, inRegion, roomIndex);
        FillProgress();

        tipCard.SetActive(inRegion);
        string ready = RoomStone != null ? RoomStone.ReadyTip : null;
        tip.text = TipHeading + (!string.IsNullOrEmpty(ready)
            ? ready
            : "No tip yet for this room. Keep trying: after a while Wren's tip appears at the journal stone (Settings > Wren's tips).");
        readJournal.gameObject.SetActive(RoomStone != null);
    }

    // The finale's parts share one map entry (alsoRooms).
    private int RoomIndex(string room) => map.rooms.FindIndex(r => r.roomObject == room || (r.alsoRooms != null && r.alsoRooms.Contains(room)));

    // ------------------------------------------------------------------ left page

    private void DrawChecklist()
    {
        int parts = Mathf.Min(QuestItem.Found.Count, partsNeeded);
        (bool done, string text)[] story =
        {
            (SaveSystem.HasEvent("met_Wren Alder"), "Talk to Wren outside his lab"),
            (parts >= partsNeeded, $"Find the machine parts ({parts}/{partsNeeded})"),
            (SaveSystem.HasEvent("r1_heart_engine_installed"), "Rebuild the Heart Engine (Room 8)"),
            (SaveSystem.HasEvent("r1_engine_awake"), "Wake the engine: 100 kg·m/s"),
            (SaveSystem.HasEvent("region1_complete"), "Free the Great Shard, together"),
            (SaveSystem.HasEvent(CreditsRoll.SeenEvent), "Bring the news home to Wren"),
        };

        leftSketch.Clear(5);
        highlight.gameObject.SetActive(false);
        nowNote.gameObject.SetActive(false);
        bool nowShown = false; // only the first unfinished step is NOW
        for (int i = 0; i < steps.Length && i < story.Length; i++)
        {
            TMP_Text t = steps[i];
            t.text = story[i].text;
            float y = t.rectTransform.anchoredPosition.y;
            bool now = !story[i].done && !nowShown;
            nowShown |= now;
            t.color = story[i].done ? Done : now ? Ink : Faded;
            Box(new Vector2(BoxX, y), story[i].done || now ? Graphite : Faded);
            float w = t.GetPreferredValues(t.text).x;
            if (story[i].done)
            {
                Tick(new Vector2(BoxX, y), Done);
                leftSketch.Line(new Vector2(TextX - 4f, y - 1f), new Vector2(TextX + w + 6f, y + 2f), Done, 1.6f, 0.8f, 1, 0.6f, 2f);
            }
            else if (now)
            {
                RectTransform h = highlight.rectTransform;
                h.anchoredPosition = new Vector2(TextX + w * 0.5f, y - 1f);
                h.sizeDelta = new Vector2(w + 12f, 30f);
                highlight.texture = SketchTextures.Wash;
                highlight.gameObject.SetActive(true);
                float nx = TextX + w + 70f;
                leftSketch.Curve(new Vector2(nx + 40f, y + 30f), new Vector2(nx + 10f, y + 36f), new Vector2(nx - 46f, y + 4f), Now, 2f, 11f);
                nowNote.rectTransform.anchoredPosition = new Vector2(nx + 44f, y + 40f);
                nowNote.gameObject.SetActive(true);
            }
        }

        (bool done, string text)[] extra = new (bool, string)[0];
        if (map != null)
        {
            (int s, int sTotal) = map.ShardTotals();
            (int j, int jTotal) = map.JournalTotals();
            int funded = VillageFund.All.Count(VillageFund.IsFunded);
            extra = new[]
            {
                (sTotal > 0 && s >= sTotal, $"Find every Motion Shard ({s}/{sTotal})"),
                (jTotal > 0 && j >= jTotal, $"Read every journal entry ({j}/{jTotal})"),
                (funded >= VillageFund.All.Length, $"Restore Alderbrook ({funded}/{VillageFund.All.Length} projects)"),
            };
        }
        for (int i = 0; i < optional.Length; i++)
        {
            bool has = i < extra.Length;
            optional[i].gameObject.SetActive(has);
            optionalDots[i].gameObject.SetActive(has);
            if (!has) continue;
            optional[i].text = extra[i].text;
            optional[i].color = extra[i].done ? Done : Soft;
            optionalDots[i].sprite = extra[i].done ? dotDone : dotOpen;
            if (extra[i].done)
            {
                float y = optional[i].rectTransform.anchoredPosition.y, w = optional[i].GetPreferredValues(optional[i].text).x;
                leftSketch.Line(new Vector2(TextX - 4f, y - 1f), new Vector2(TextX + w + 6f, y + 2f), Done, 1.5f, 0.8f, 1, 0.55f, 2f);
            }
        }
    }

    private void Box(Vector2 c, Color color)
    {
        Vector2 a = c + new Vector2(-9f, 9f), b = c + new Vector2(9f, 9f), d = c + new Vector2(9f, -9f), e = c + new Vector2(-9f, -9f);
        leftSketch.Line(a, b, color, 1.5f, 0.5f, 1, 0.8f, 1f);
        leftSketch.Line(b, d, color, 1.5f, 0.5f, 1, 0.8f, 1f);
        leftSketch.Line(d, e, color, 1.5f, 0.5f, 1, 0.8f, 1f);
        leftSketch.Line(e, a, color, 1.5f, 0.5f, 1, 0.8f, 1f);
    }

    private void Tick(Vector2 c, Color color)
    {
        leftSketch.Line(c + new Vector2(-7f, 0f), c + new Vector2(-1f, -7f), color, 2.6f, 0.4f, 1, 0.9f, 0f);
        leftSketch.Line(c + new Vector2(-1f, -7f), c + new Vector2(13f, 13f), color, 2.6f, 0.6f, 1, 0.9f, 1f);
    }

    // ------------------------------------------------------------------ right page

    private void DrawWhere(RoomManager rooms, bool inRegion, int roomIndex)
    {
        if (map == null) { location.text = ""; roomLine.text = ""; route.SetActive(false); return; }
        location.text = inRegion ? map.regionName : rooms == null ? map.villageName : rooms.RegionId;
        roomLine.gameObject.SetActive(inRegion && roomIndex >= 0);
        if (roomIndex >= 0) roomLine.text = $"Room {roomIndex + 1} · {map.rooms[roomIndex].displayName}";

        route.SetActive(inRegion);
        if (!inRegion) return;
        routeSketch.Clear(9);
        int n = Mathf.Min(routePoints.Length, map.rooms.Count);
        for (int k = 0; k + 1 < n; k++) routeSketch.Dashed(routePoints[k], routePoints[k + 1], Graphite, 1.6f);
        for (int k = 0; k < n; k++)
        {
            Vector2 p = routePoints[k];
            bool solved = map.IsSolved(k), current = k == roomIndex, reached = map.IsReached(k) || current;
            routeWashes[k].texture = SketchTextures.Wash;
            routeWashes[k].gameObject.SetActive(solved);
            if (solved) // a tick beside the circle: solved reads without colour too
            {
                routeSketch.Line(p + new Vector2(9f, 12f), p + new Vector2(13f, 7f), Done, 2.2f, 0.2f, 1, 0.9f, 0f);
                routeSketch.Line(p + new Vector2(13f, 7f), p + new Vector2(22f, 22f), Done, 2.2f, 0.3f, 1, 0.9f, 0f);
            }
            routeSketch.Loop(p, new Vector2(15f, 15f), reached ? Graphite : Faded, 1.6f, reached ? 0.8f : 0.6f);
            routeNumbers[k].color = reached ? Graphite : Faded;
            if (current) // a double red ring
            {
                routeSketch.Loop(p, new Vector2(21f, 21f), Now, 2f, 0.85f);
                routeSketch.Loop(p, new Vector2(26f, 25f), Now, 1.6f, 0.65f);
            }
        }
        youAreHere.gameObject.SetActive(roomIndex >= 0 && roomIndex < n);
        if (roomIndex >= 0 && roomIndex < n)
        {
            Vector2 p = routePoints[roomIndex];
            float side = roomIndex >= n - 2 ? -1f : 1f; // near the right edge, write it to the left
            youAreHere.alignment = side > 0 ? TextAlignmentOptions.Left : TextAlignmentOptions.Right;
            youAreHere.rectTransform.pivot = new Vector2(side > 0 ? 0f : 1f, 0.5f);
            youAreHere.rectTransform.anchoredPosition = p + new Vector2(side * 50f, -50f);
            routeSketch.Curve(p + new Vector2(side * 44f, -60f), p + new Vector2(side * 16f, -58f), p + new Vector2(side * 8f, -32f), Now, 1.8f, 10f);
        }
    }

    private void FillProgress()
    {
        if (map == null) return;
        (int r, int rTotal) = map.SolvedTotals();
        (int s, int sTotal) = map.ShardTotals();
        (int p, int pTotal) = map.PartTotals();
        (int j, int jTotal) = map.JournalTotals();
        int funded = VillageFund.All.Count(VillageFund.IsFunded), fTotal = VillageFund.All.Length;
        (int found, int total)[] rows = { (r, rTotal), (s, sTotal), (p, pTotal), (j, jTotal), (funded, fTotal) };
        for (int i = 0; i < counts.Length && i < rows.Length; i++)
        {
            counts[i].text = $"{rows[i].found}/{rows[i].total}";
            counts[i].color = rows[i].total > 0 && rows[i].found >= rows[i].total ? Done : Ink;
        }
        int[] barRows = { 0, 1, 3, 4 };
        for (int i = 0; i < barFills.Length && i < barRows.Length; i++)
        {
            (int found, int total) = rows[barRows[i]];
            barFills[i].fillAmount = total > 0 ? Mathf.Clamp01(found / (float)total) : 0f;
        }
        for (int i = 0; i < partIcons.Length && i < partRooms.Length; i++)
        {
            bool found = partRooms[i] >= 0 && partRooms[i] < map.rooms.Count && map.PartFound(partRooms[i]);
            partIcons[i].color = found ? Color.white : new Color(0.43f, 0.39f, 0.34f, 0.45f); // missing: a faded silhouette
        }
    }

#if UNITY_EDITOR
    public void EditorSetupLeft(RegionMapData data, TMP_Text goalText, TMP_Text[] stepTexts, TMP_Text[] optionalTexts, Image[] dots,
        Sprite done, Sprite open, SketchGraphic sketch, RawImage nowHighlight, TMP_Text now)
    {
        map = data; goal = goalText; steps = stepTexts; optional = optionalTexts; optionalDots = dots; dotDone = done; dotOpen = open;
        leftSketch = sketch; highlight = nowHighlight; nowNote = now;
    }

    public void EditorSetupRight(TMP_Text place, TMP_Text room, GameObject routeRoot, SketchGraphic sketch, Vector2[] points,
        TMP_Text[] numbers, RawImage[] washes, TMP_Text here, Image[] fills, TMP_Text[] countTexts, Image[] parts, int[] partRoomIndex,
        GameObject tipObject, TMP_Text tipText, Button journalButton)
    {
        location = place; roomLine = room; route = routeRoot; routeSketch = sketch; routePoints = points; routeNumbers = numbers;
        routeWashes = washes; youAreHere = here; barFills = fills; counts = countTexts; partIcons = parts; partRooms = partRoomIndex;
        tipCard = tipObject; tip = tipText; readJournal = journalButton;
    }
#endif
}

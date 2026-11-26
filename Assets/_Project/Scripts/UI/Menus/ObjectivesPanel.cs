using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The Objectives screen (HUD menu bar: Journal button; part of UI_Canvas). Everything is read from what the game
/// already tracks; it keeps no progress of its own:
///   - where you are: the region and room (RoomManager + RegionMapData), or the village;
///   - the current goal: the same text as the goal note in the corner (GoalNote.CurrentGoal);
///   - progress: rooms solved, Motion Shards, machine parts, journal entries read (RegionMapData totals, from the save)
///     and village projects restored (VillageFund);
///   - the story so far as a checklist (DONE / NOW / later), from the save's story events, plus optional goals;
///   - Wren's tip for this room, once its journal stone has one ready (JournalStone.ReadyTip);
///   - "Read this room's journal" opens the room's journal entry, as the pause menu's Journal button does.
/// Opening it stops the game (HudPanel); Close / Esc / B returns to play.
/// </summary>
public class ObjectivesPanel : HudPanel
{
    [SerializeField] private RegionMapData map;
    [SerializeField] private TMP_Text area;
    [SerializeField] private TMP_Text goal;
    [SerializeField] private TMP_Text progress;
    [SerializeField] private TMP_Text story;
    [SerializeField] private GameObject tipCard;
    [SerializeField] private TMP_Text tip;
    [SerializeField] private Button readJournal;
    [SerializeField, Min(1)] private int partsNeeded = 3;

    private const string DoneColor = "#3e6230", NowColor = "#b2443a";
    private JournalStone stone;

    protected override void OnFirstOpen() => readJournal.onClick.AddListener(ReadJournal);

    protected override void Refresh()
    {
        RoomManager rooms = FindFirstObjectByType<RoomManager>();
        bool inRegion = map != null && rooms != null && rooms.RegionId == map.regionId;
        area.text = AreaName(rooms, inRegion);
        goal.text = GoalNote.CurrentGoal(map, partsNeeded);
        progress.text = Progress();
        story.text = Story();

        stone = inRegion && rooms.CurrentRoom != null
            ? rooms.CurrentRoom.GetComponentsInChildren<JournalStone>(true).FirstOrDefault(s => s.HasEntry)
            : null;
        readJournal.gameObject.SetActive(stone != null);
        tipCard.SetActive(inRegion);
        string ready = stone != null ? stone.ReadyTip : null;
        tip.text = !string.IsNullOrEmpty(ready)
            ? ready
            : "No tip yet for this room. Keep trying: after a while Wren's tip appears at the journal stone (Settings > Wren's tips).";
    }

    private string AreaName(RoomManager rooms, bool inRegion)
    {
        if (map == null) return "";
        if (!inRegion) return rooms == null ? map.villageName : rooms.RegionId;
        string room = rooms.CurrentRoom != null ? rooms.CurrentRoom.name : "";
        // The finale's three parts share one map entry (alsoRooms).
        int i = map.rooms.FindIndex(r => r.roomObject == room || (r.alsoRooms != null && r.alsoRooms.Contains(room)));
        return i >= 0 ? $"{map.regionName}   ·   Room {i + 1}: {map.rooms[i].displayName}" : map.regionName;
    }

    private string Progress()
    {
        if (map == null) return "";
        StringBuilder sb = new StringBuilder();
        (int r, int rTotal) = map.SolvedTotals();
        (int s, int sTotal) = map.ShardTotals();
        (int p, int pTotal) = map.PartTotals();
        (int j, int jTotal) = map.JournalTotals();
        int funded = VillageFund.All.Count(VillageFund.IsFunded);
        Count(sb, "Rooms solved", r, rTotal);
        Count(sb, "Motion Shards", s, sTotal);
        Count(sb, "Machine parts", p, pTotal);
        Count(sb, "Journal entries read", j, jTotal);
        Count(sb, "Village projects", funded, VillageFund.All.Length);
        return sb.ToString();
    }

    // "Motion Shards        7/24" (green once complete).
    private static void Count(StringBuilder sb, string label, int found, int total)
    {
        string n = $"{found}/{total}";
        if (total > 0 && found >= total) n = $"<color={DoneColor}>{n}</color>";
        sb.AppendLine($"{label}<pos=78%>{n}");
    }

    private string Story()
    {
        int parts = Mathf.Min(QuestItem.Found.Count, partsNeeded);
        StringBuilder sb = new StringBuilder();
        bool now = false; // only the first unfinished step is NOW
        void Step(bool done, string text)
        {
            if (done) sb.AppendLine($"<color={DoneColor}><size=75%>DONE</size><pos=13%>{text}</color>");
            else if (!now) { now = true; sb.AppendLine($"<color={NowColor}><size=75%>NOW</size></color><pos=13%>{text}"); }
            else sb.AppendLine($"<alpha=#80><pos=13%>{text}");
        }
        Step(SaveSystem.HasEvent("met_Wren Alder"), "Talk to Wren outside his lab");
        Step(parts >= partsNeeded, $"Find the machine parts ({parts}/{partsNeeded})");
        Step(SaveSystem.HasEvent("r1_heart_engine_installed"), "Rebuild the Heart Engine (Room 8)");
        Step(SaveSystem.HasEvent("r1_engine_awake"), "Wake the engine: 100 kg·m/s");
        Step(SaveSystem.HasEvent("region1_complete"), "Free the Great Shard, together");
        Step(SaveSystem.HasEvent(CreditsRoll.SeenEvent), "Bring the news home to Wren");

        if (map == null) return sb.ToString();
        sb.AppendLine($"<color={DoneColor}><size=85%>OPTIONAL</size></color>");
        (int s, int sTotal) = map.ShardTotals();
        (int j, int jTotal) = map.JournalTotals();
        int funded = VillageFund.All.Count(VillageFund.IsFunded);
        Optional(sb, sTotal > 0 && s >= sTotal, $"Find every Motion Shard ({s}/{sTotal})");
        Optional(sb, jTotal > 0 && j >= jTotal, $"Read every journal entry ({j}/{jTotal})");
        Optional(sb, funded >= VillageFund.All.Length, $"Restore Alderbrook ({funded}/{VillageFund.All.Length} projects)");
        return sb.ToString();
    }

    private static void Optional(StringBuilder sb, bool done, string text) =>
        sb.AppendLine(done ? $"<color={DoneColor}><size=75%>DONE</size><pos=13%>{text}</color>" : $"<pos=13%>{text}");

    private void ReadJournal()
    {
        JournalStone s = stone;
        Close();
        if (s != null) s.OpenFromMenu();
    }

#if UNITY_EDITOR
    public void EditorSetup(RegionMapData data, TMP_Text areaText, TMP_Text goalText, TMP_Text progressText, TMP_Text storyText,
        GameObject tipObject, TMP_Text tipText, Button journalButton, Button closeButton)
    {
        map = data; area = areaText; goal = goalText; progress = progressText; story = storyText;
        tipCard = tipObject; tip = tipText; readJournal = journalButton; close = closeButton;
    }
#endif
}

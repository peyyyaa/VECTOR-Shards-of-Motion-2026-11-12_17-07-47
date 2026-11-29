using TMPro;
using UnityEngine;

/// <summary>
/// The quest tracker in the top-left corner, under the minimap (part of UI_Canvas): a gold diamond, the current quest
/// as a title, and a row of small facts under it, e.g.
///     ◆ Restore Alderbrook
///       • Projects 4/4   • Shards 24/24
/// Story order and wording follow GoalNote (the same save events). It also replaces the old shard counter card:
/// the Shards fact is always shown (with "This room x/y" in rooms that hide shards) and pulses when a shard is found.
/// Hidden while a full-screen menu or the dialogue box is up. Purely a display: it changes nothing.
/// </summary>
public class QuestTracker : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text facts;
    [SerializeField] private RegionMapData map;
    [SerializeField, Min(1)] private int partsNeeded = 3;

    private const string Bullet = "<color=#d4ac48>•</color> ";
    private float timer, findTimer, punch;
    private int lastCollected = -1;
    private RoomManager rooms;

    private void Update()
    {
        group.alpha = Mathf.MoveTowards(group.alpha, HudRules.MenuUp ? 0f : 1f, Time.unscaledDeltaTime * 5f);

        if (ShardTracker.Collected != lastCollected)
        {
            if (lastCollected >= 0 && ShardTracker.Collected > lastCollected) punch = 1f; // a shard was just found
            lastCollected = ShardTracker.Collected;
            timer = 0f;
        }
        if (punch > 0f)
        {
            punch = Mathf.Max(0f, punch - Time.unscaledDeltaTime * 3f);
            facts.transform.localScale = Vector3.one * (1f + 0.12f * punch);
        }

        if ((timer -= Time.unscaledDeltaTime) > 0f) return;
        timer = 0.25f;
        if ((findTimer -= 0.25f) <= 0f) { findTimer = 1f; rooms = FindFirstObjectByType<RoomManager>(); }

        (string quest, string fact) = Current();
        title.text = quest;
        string shards = ShardsFact();
        facts.text = Bullet + (string.IsNullOrEmpty(fact) ? shards : fact + "    " + Bullet + shards);
    }

    // The quest title and its first fact (the shard fact is added after it).
    private (string, string) Current()
    {
        if (SaveSystem.HasEvent(CreditsRoll.SeenEvent))
        {
            int funded = 0;
            foreach (VillageFund.Project p in VillageFund.All) if (VillageFund.IsFunded(p)) funded++;
            return ("Restore Alderbrook", $"Projects {funded}/{VillageFund.All.Length}");
        }
        if (SaveSystem.HasEvent("region1_complete")) return ("Return Home", "Talk to Wren at his lab");
        if (SaveSystem.HasEvent("r1_engine_awake")) return ("Free the Great Shard", "Climb up together");
        if (SaveSystem.HasEvent("r1_heart_engine_installed")) return ("Wake the Heart Engine", "Fill it to 100 kg·m/s");
        int parts = QuestItem.Found.Count;
        if (parts >= partsNeeded) return ("Rebuild the Engine", "Go to the engine hall (Room 8)");
        if (!SaveSystem.HasEvent("met_Wren Alder")) return ("Meet Wren", "Find him outside his lab");
        return ("Find the Machine Parts", $"Parts {parts}/{partsNeeded}");
    }

    private string ShardsFact()
    {
        int found = SaveSystem.Data.shards.Count, total = 0;
        if (map != null) (found, total) = map.ShardTotals();
        string text = total > 0 ? $"Shards {found}/{total}" : $"Shards {found}";
        Room current = rooms != null ? rooms.CurrentRoom : null;
        if (current != null)
        {
            (int inRoom, int got) = ShardTracker.InRoom(current);
            if (inRoom > 0) text += got == inRoom ? $"  <alpha=#B0>(this room: all {inRoom})" : $"  <alpha=#B0>(this room {got}/{inRoom})";
        }
        return text;
    }

#if UNITY_EDITOR
    public void EditorSetup(CanvasGroup canvasGroup, TMP_Text titleText, TMP_Text factsText, RegionMapData regionMap)
    {
        group = canvasGroup; title = titleText; facts = factsText; map = regionMap;
    }
#endif
}

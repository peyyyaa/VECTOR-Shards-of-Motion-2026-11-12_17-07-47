using TMPro;
using UnityEngine;

/// <summary>
/// The current goal, on a small paper card in the top-left corner (part of UI_Canvas), so the story always says what
/// to do next. Worked out from the save every half second, in story order:
///   never talked to Wren                   -> Talk to Wren outside his lab
///   fewer than 3 machine parts             -> Find the machine parts in the Shattered Grounds (n/3)
///   all parts, engine not assembled        -> Take the parts to the old engine hall (Room 8)
///   assembled, not awake                   -> Wake the Heart Engine: fill it to 100 kg·m/s
///   awake, Great Shard not freed           -> Climb to the Great Shard and free it, together
///   region complete, homecoming not heard  -> Go home and talk to Wren at his lab
///   after the credits                      -> Restore Alderbrook (projects funded) · shards found
/// Hidden while a full-screen menu or the dialogue box is up. Purely a display: it changes nothing.
/// </summary>
public class GoalNote : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text text;
    [SerializeField] private RegionMapData map;
    [SerializeField, Min(1)] private int partsNeeded = 3;

    private float timer;
    private string shown;

    private void Update()
    {
        bool hide = MenuFreeze.Active || PauseMenu.IsPaused || CreditsRoll.Playing
                    || (UIRoot.Instance != null && UIRoot.Instance.Dialogue != null && UIRoot.Instance.Dialogue.IsOpen);
        group.alpha = Mathf.MoveTowards(group.alpha, hide ? 0f : 1f, Time.unscaledDeltaTime * 5f);
        if ((timer -= Time.unscaledDeltaTime) > 0f) return;
        timer = 0.5f;
        string goal = CurrentGoal(map, partsNeeded);
        if (goal == shown) return;
        shown = goal;
        text.text = $"<size=82%><color=#3e6230>GOAL</color></size>\n{goal}";
    }

    /// <summary>The current goal text (also shown by the Objectives screen). map: for the shard total; may be null.</summary>
    public static string CurrentGoal(RegionMapData map, int partsNeeded = 3)
    {
        if (SaveSystem.HasEvent(CreditsRoll.SeenEvent))
        {
            int funded = 0;
            foreach (VillageFund.Project p in VillageFund.All) if (VillageFund.IsFunded(p)) funded++;
            int total = 0;
            if (map != null) foreach (RegionMapData.RoomInfo r in map.rooms) total += r.shards;
            string shards = total > 0 ? $" · Shards {SaveSystem.Data.shards.Count}/{total}" : "";
            return $"Restore Alderbrook: {funded}/{VillageFund.All.Length} projects{shards}";
        }
        if (SaveSystem.HasEvent("region1_complete")) return "Go home and talk to Wren at his lab";
        if (SaveSystem.HasEvent("r1_engine_awake")) return "Climb to the Great Shard and free it, together";
        if (SaveSystem.HasEvent("r1_heart_engine_installed")) return "Wake the Heart Engine: fill it to 100 kg·m/s";
        int parts = QuestItem.Found.Count;
        if (parts >= partsNeeded) return "Take the parts to the old engine hall (Room 8)";
        if (!SaveSystem.HasEvent("met_Wren Alder")) return "Talk to Wren outside his lab";
        return $"Find the machine parts in the Shattered Grounds ({parts}/{partsNeeded})";
    }

#if UNITY_EDITOR
    public void EditorSetup(CanvasGroup canvasGroup, TMP_Text goalText, RegionMapData regionMap)
    {
        group = canvasGroup; text = goalText; map = regionMap;
    }
#endif
}

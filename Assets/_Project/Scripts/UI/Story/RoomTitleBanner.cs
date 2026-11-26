using TMPro;
using UnityEngine;

/// <summary>
/// A chapter title the first time the players enter each room of a region (part of UI_Canvas): a paper ribbon fades in
/// over the upper middle of the screen with the room's number and name ("3 · Together We Move") and a line under it
/// (the region's name, or "Part 2 of 3" in a finale's later parts), holds a moment, and fades away. Never takes input.
/// Shown once per room per save ("titled_&lt;room&gt;"). Reads RoomManager.CurrentRoom; names come from the RegionMapData
/// (a room listed in another room's Also Rooms is a later part of that room). No map entry (the village): nothing.
/// </summary>
public class RoomTitleBanner : MonoBehaviour
{
    [SerializeField] private RegionMapData map;
    [SerializeField] private CanvasGroup group;
    [SerializeField] private RectTransform ribbon;
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text subtitle;
    [SerializeField, Min(0.5f)] private float holdTime = 2.6f;

    private RoomManager rooms;
    private Room shownFor;
    private float timer = -1f;

    private void Update()
    {
        if (rooms == null) rooms = FindFirstObjectByType<RoomManager>();
        Room now = rooms != null ? rooms.CurrentRoom : null;
        if (now != null && now != shownFor)
        {
            shownFor = now;
            TryShow(now);
        }
        if (timer < 0f) { group.alpha = 0f; return; }
        timer += Time.unscaledDeltaTime;
        float total = 0.45f + holdTime + 0.7f;
        group.alpha = timer < 0.45f ? timer / 0.45f : timer < 0.45f + holdTime ? 1f : Mathf.Clamp01(1f - (timer - 0.45f - holdTime) / 0.7f);
        float pop = timer < 0.45f ? Mathf.SmoothStep(0.9f, 1f, timer / 0.45f) : 1f;
        ribbon.localScale = new Vector3(pop, pop, 1f);
        if (timer >= total) timer = -1f;
    }

    private void TryShow(Room room)
    {
        if (map == null) return;
        string saveId = "titled_" + room.name;
        if (SaveSystem.HasEvent(saveId)) return;
        for (int i = 0; i < map.rooms.Count; i++)
        {
            RegionMapData.RoomInfo info = map.rooms[i];
            int part = info.roomObject == room.name ? 1 : System.Array.IndexOf(info.alsoRooms ?? new string[0], room.name) + 2;
            if (part < 1) continue;
            SaveSystem.MarkEvent(saveId);
            title.text = $"{i + 1} · {info.displayName}";
            int parts = 1 + (info.alsoRooms != null ? info.alsoRooms.Length : 0);
            subtitle.text = parts > 1 ? $"Part {part} of {parts}" : map.regionName;
            timer = 0f;
            return;
        }
    }

#if UNITY_EDITOR
    public void EditorSetup(RegionMapData regionMap, CanvasGroup canvasGroup, RectTransform ribbonRect, TMP_Text titleText, TMP_Text subtitleText)
    {
        map = regionMap; group = canvasGroup; ribbon = ribbonRect; title = titleText; subtitle = subtitleText;
    }
#endif
}

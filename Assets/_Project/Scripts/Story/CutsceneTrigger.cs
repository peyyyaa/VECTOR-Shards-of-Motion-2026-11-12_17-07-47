using System.Collections;
using UnityEngine;

/// <summary>
/// Starts a Cutscene when the scene starts, once the players have spawned, if it hasn't played in this save yet (the
/// cutscene's Seen Event) and, optionally, only while another save event is still missing (e.g. "met_Wren Alder": the
/// opening plays on a new game, not for players who already met Wren).
/// With When Event Happens set, it waits instead for that save event to be saved DURING play (e.g. "r1_engine_awake":
/// the Heart Engine wakes), then plays after Delay (if the players are in Only In Room, when set).
/// With When Entering Room set, it waits for the players to arrive in that room (its object name, e.g. R1_Room09; the
/// camera slide finished), during play or at the scene's start, then plays after Delay.
/// With When First Part Found on, it plays when the first machine part (QuestItem) of the save is picked up, handing that
/// part over to the scene as "{context}". If the save already has a part when the scene starts, the moment has passed.
/// (It doesn't wait for RoomManager.PlayersPlaced: that only fires when players are moved between rooms or respawn,
/// not when a scene simply starts in its first room.)
/// Setup: put it on any object in the scene and assign the Cutscene (Tools > Shards of Motion > Cutscenes builds them).
/// </summary>
public class CutsceneTrigger : MonoBehaviour
{
    [SerializeField] private Cutscene cutscene;
    [Tooltip("Play only while this save event is missing. Empty: no condition.")]
    [SerializeField] private string onlyWhileMissing = "";
    [Tooltip("Play only once this save event is there (e.g. region1_complete). Empty: no condition.")]
    [SerializeField] private string onlyWhenPresent = "";
    [Tooltip("Play only if the scene starts in this room (its object name, e.g. Village_Lab). Empty: any room.")]
    [SerializeField] private string onlyInRoom = "";
    [Tooltip("Optional: wait for this save event to happen during play (instead of playing when the scene starts).")]
    [SerializeField] private string whenEventHappens = "";
    [Tooltip("Optional: wait for the players to arrive in this room (its object name, e.g. R1_Room09).")]
    [SerializeField] private string whenEnteringRoom = "";
    [Tooltip("Play when the save's first machine part (QuestItem) is picked up; the part is the scene's {context}.")]
    [SerializeField] private bool whenFirstPartFound;
    [Tooltip("Seconds to wait after the players have spawned (or after the event / arriving).")]
    [SerializeField, Min(0f)] private float delay;

    private void OnEnable() { if (whenFirstPartFound) QuestItem.Collected += OnPart; }
    private void OnDisable() => QuestItem.Collected -= OnPart;

    private void OnPart(QuestItem item)
    {
        // The first part of this save: the save's list holds exactly this one now.
        if (SaveSystem.Data.questItems.Count != 1 || !ShouldPlay() || CutscenePlayer.Playing) return;
        StartCoroutine(PlayAfterDelay(item.transform));
    }

    private IEnumerator PlayAfterDelay(Transform context)
    {
        for (float t = 0f; t < delay; t += Time.unscaledDeltaTime) yield return null;
        if (ShouldPlay()) CutscenePlayer.Play(cutscene, null, context);
    }

    private IEnumerator Start()
    {
        if (whenFirstPartFound) yield break; // waits for a part instead (OnPart)
        if (!string.IsNullOrEmpty(whenEventHappens)) yield return WaitForEvent();
        if (!ShouldPlay()) yield break;
        if (!string.IsNullOrEmpty(whenEnteringRoom))
        {
            yield return WaitForRoom();
            for (float t = 0f; t < delay; t += Time.unscaledDeltaTime) yield return null;
            if (ShouldPlay() && !CutscenePlayer.Playing) CutscenePlayer.Play(cutscene);
            yield break;
        }
        // The spawner places the players on the first frame, and a requested start room is jumped to on the next:
        // wait for both, then for the players to exist (up to 3 seconds).
        yield return null;
        yield return null;
        for (float t = 0f; t < 3f && FindFirstObjectByType<PlayerInputReader>() == null; t += Time.unscaledDeltaTime) yield return null;
        for (float t = 0f; t < delay; t += Time.unscaledDeltaTime) yield return null;
        if (!ShouldPlay()) yield break;
        if (!string.IsNullOrEmpty(onlyInRoom))
        {
            RoomManager rooms = FindFirstObjectByType<RoomManager>();
            if (rooms == null || rooms.CurrentRoom == null || rooms.CurrentRoom.name != onlyInRoom) yield break;
        }
        CutscenePlayer.Play(cutscene);
    }

    // Until the players are in the room and the camera has finished sliding there (no other cutscene playing).
    private IEnumerator WaitForRoom()
    {
        yield return null;
        RoomManager rooms = null;
        while (true)
        {
            if (rooms == null) rooms = FindFirstObjectByType<RoomManager>();
            if (rooms != null && !rooms.IsTransitioning && rooms.CurrentRoom != null && rooms.CurrentRoom.name == whenEnteringRoom
                && !CutscenePlayer.Playing && FindFirstObjectByType<PlayerInputReader>() != null)
                yield break;
            yield return null;
        }
    }

    // Watches for the event; if it was saved before this scene started, the moment has passed: nothing plays.
    private IEnumerator WaitForEvent()
    {
        if (SaveSystem.HasEvent(whenEventHappens)) { enabled = false; yield break; }
        while (!SaveSystem.HasEvent(whenEventHappens)) yield return null;
    }

    private bool ShouldPlay()
    {
        if (!enabled) return false;
        if (cutscene == null || SaveSystem.HasEvent(cutscene.seenEvent)) return false;
        if (!string.IsNullOrEmpty(onlyWhenPresent) && !SaveSystem.HasEvent(onlyWhenPresent)) return false;
        return string.IsNullOrEmpty(onlyWhileMissing) || !SaveSystem.HasEvent(onlyWhileMissing);
    }

#if UNITY_EDITOR
    public void EditorSetup(Cutscene scene, string missingEvent, float wait, string presentEvent = "", string room = "", string happens = "",
        string entering = "", bool firstPart = false)
    {
        cutscene = scene; onlyWhileMissing = missingEvent; delay = wait; onlyWhenPresent = presentEvent; onlyInRoom = room; whenEventHappens = happens;
        whenEnteringRoom = entering; whenFirstPartFound = firstPart;
    }
#endif
}

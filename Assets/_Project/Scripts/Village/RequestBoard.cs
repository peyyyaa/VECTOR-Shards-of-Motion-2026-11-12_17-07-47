using System;
using System.Text;
using UnityEngine;

/// <summary>
/// Wren's Field Requests: small goals in the regions, read from the save (no inventory, no rewards yet).
/// A request is done once its progress reaches its target; it's then recorded in the save (questsDone).
/// Add requests to the list below.
/// </summary>
public static class FieldRequests
{
    public struct Request
    {
        public string id;
        public string title;
        public Func<int> progress;
        public int target;
    }

    public static readonly Request[] All =
    {
        new Request { id = "reach_aqueduct", title = "Reach the old aqueduct (Shattered Grounds, room 4)", target = 4,
                      progress = () => SaveSystem.Data.region == "Region1" ? Mathf.Min(SaveSystem.Data.furthestRoom, 4) : 0 },
        new Request { id = "parts_2", title = "Recover 2 machine parts", target = 2, progress = () => SaveSystem.Data.questItems.Count },
        new Request { id = "shards_6", title = "Collect 6 Motion Shards", target = 6, progress = () => SaveSystem.Data.shards.Count },
        new Request { id = "rubble", title = "Smash through a rubble wall", target = 1, progress = () => SaveSystem.HasEvent("wall_broken") ? 1 : 0 },
    };

    /// <summary>Each request's row for the pinned note (text, "3/6" progress, done), recording newly done ones in the save.</summary>
    public static PinnedNote.Row[] Rows(out int done)
    {
        PinnedNote.Row[] rows = new PinnedNote.Row[All.Length];
        done = 0;
        for (int i = 0; i < All.Length; i++)
        {
            Request r = All[i];
            int have = Mathf.Min(r.progress(), r.target);
            bool isDone = have >= r.target;
            if (isDone) { SaveSystem.CompleteQuest(r.id); done++; }
            rows[i] = new PinnedNote.Row { text = r.title, progress = r.target > 1 ? $"{have}/{r.target}" : "", done = isDone };
        }
        return rows;
    }

    /// <summary>The board's text, e.g. "[x] Recover 2 machine parts" / "[ ] Collect 6 Motion Shards  (3/6)".</summary>
    public static string Describe()
    {
        StringBuilder sb = new StringBuilder("<b>Field Requests</b>   <size=80%>- W. Alder</size>\n");
        foreach (Request r in All)
        {
            int have = Mathf.Min(r.progress(), r.target);
            bool done = have >= r.target;
            if (done) SaveSystem.CompleteQuest(r.id);
            sb.Append(done ? "<color=#3e6230>[x]</color> " : "[ ] ").Append(r.title);
            if (!done && r.target > 1) sb.Append($"  ({have}/{r.target})");
            sb.Append('\n');
        }
        return sb.ToString().TrimEnd();
    }
}

/// <summary>
/// The village notice board: Interact to read Wren's Field Requests (live progress); Interact again, or walk away, to close.
/// The requests show on a pinned paper note (PinnedNote: blackletter title, Wren's signature, a checklist with ticks and
/// progress) that sits above the board and grows upward, so the board's interact prompt stays visible. A scene whose
/// UI_Canvas lacks the note art gets the older plain paper label instead.
/// Setup: a trigger Collider2D on the Interactable layer, plus the board's sprite.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class RequestBoard : MonoBehaviour, IInteractable
{
    [SerializeField] private Vector2 offset = new Vector2(0f, 3.6f); // above the interact prompt
    [SerializeField, Min(1f)] private float closeDistance = 3.5f;
    [Tooltip("Pinned note: world units between the top of the board's collider and the note's bottom edge (room for the prompt).")]
    [SerializeField, Min(0f)] private float noteGap = 1.1f;

    private ScreenLabel label;
    private PinnedNote note;
    private Collider2D area;

    private bool IsOpen => label != null || note != null;

    public string InteractVerb => IsOpen ? "Close" : "Read";

    public bool CanInteract(PlayerInteractor player) => isActiveAndEnabled;

    public void Interact(PlayerInteractor player)
    {
        if (IsOpen) { Close(); return; }
        Sfx.Play("paper", transform.position);
        note = PinnedNote.Create("Field Requests");
        if (note == null) label = WorldText.CreatePaper("Field Requests", 30f, 9f); // older UI_Canvas: the plain label
        Refresh();
    }

    private void Update()
    {
        if (!IsOpen) return;
        Refresh();
        float maxSqr = closeDistance * closeDistance;
        foreach (PlayerMovement p in FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None))
            if (((Vector2)(p.transform.position - transform.position)).sqrMagnitude <= maxSqr) return;
        Close();
    }

    private void Refresh()
    {
        if (note != null)
        {
            PinnedNote.Row[] rows = FieldRequests.Rows(out int done);
            note.Show("Field Requests", "— W. Alder", rows, $"{done} of {rows.Length} done");
            if (area == null) area = GetComponent<Collider2D>();
            note.WorldPosition = new Vector3(transform.position.x, area.bounds.max.y + noteGap, 0f);
            return;
        }
        if (label == null) return;
        label.SetText(FieldRequests.Describe());
        label.WorldPosition = transform.position + (Vector3)offset;
    }

    private void Close()
    {
        if (IsOpen) Sfx.Play("paper", transform.position, 0.7f);
        if (label != null) Destroy(label.gameObject);
        if (note != null) Destroy(note.gameObject);
        label = null;
        note = null;
    }

    private void OnDisable() => Close();
}

using UnityEngine;

/// <summary>
/// A villager players can talk to (Interact). The conversation plays in the dialogue box (DialoguePanel, on UI_Canvas):
/// the villager's portrait and name, lines typed out, Interact for the next. Without a dialogue box in the scene, lines
/// appear one at a time in a speech label above the NPC instead (the talk ends after the last one or when both walk away).
/// Topics (Wren): after the everyday lines, a list of questions to ask (DialogueTopic), until "Bye". Not offered on the
/// first meeting, the homecoming or after the region (those have their own lines).
/// News Marker: a "!" over the villager while they have something new to say (never met, homecoming due, or more machine
/// parts found than when they last talked about them: saved "heard_&lt;name&gt;_&lt;parts&gt;").
/// What they say depends on progress (from the save):
///   First Visit  - the very first conversation (then never again);
///   Parts Found  - once at least one machine part is found ({parts} is replaced by the number found);
///   Idle         - otherwise.
///   Homecoming   - once the region is complete (save event "region1_complete"): one time, the next talk (saved as
///                  "home_<name>" when the last line is reached). With Credits After Homecoming (Wren), the credits roll
///                  (CreditsRoll) right after it, the first time only ("credits_seen").
///   After Region - every talk after the homecoming (instead of Parts Found / Idle), if set.
/// Opens Village Fund (Bram): after the first conversation, Interact opens the Village Fund ledger (FundPanel) instead,
/// with one of the Parts Found / Idle lines written at its top.
/// Setup: a trigger Collider2D on the Interactable layer, plus the NPC's sprite.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class NpcTalk : MonoBehaviour, IInteractable
{
    [SerializeField] private string npcName = "Wren";
    [SerializeField] private Color nameColor = new Color(0.55f, 0.85f, 0.5f);
    [SerializeField, TextArea(2, 4)] private string[] firstVisit = new string[0];
    [SerializeField, TextArea(2, 4)] private string[] partsFound = new string[0];
    [SerializeField, TextArea(2, 4)] private string[] idle = new string[0];
    [SerializeField] private Vector2 bubbleOffset = new Vector2(0f, 2.7f); // above the interact prompt
    [SerializeField, Min(1f)] private float closeDistance = 3.5f;
    [Tooltip("Bram: after the first conversation, Interact opens the Village Fund ledger.")]
    [SerializeField] private bool opensVillageFund;
    [Tooltip("Said once, the first talk after the region is complete.")]
    [SerializeField, TextArea(2, 4)] private string[] homecoming = new string[0];
    [Tooltip("Said after the homecoming (instead of Parts Found / Idle).")]
    [SerializeField, TextArea(2, 4)] private string[] afterRegion = new string[0];
    [Tooltip("Wren: the credits roll right after the homecoming talk (once).")]
    [SerializeField] private bool creditsAfterHomecoming;
    [Tooltip("Shown in the dialogue box (e.g. the villager's idle frame).")]
    [SerializeField] private Sprite portrait;
    [Tooltip("Questions players can ask after the everyday lines (Wren).")]
    [SerializeField] private DialogueTopic[] topics = new DialogueTopic[0];
    [Tooltip("The \"!\" over the villager, shown while they have something new to say.")]
    [SerializeField] private GameObject newsMarker;

    private const string RegionComplete = "region1_complete";
    private bool talkingHomecoming;

    private ScreenLabel bubble;
    private string[] lines = new string[0];
    private int line = -1;

    public string InteractVerb => OpensFundNow ? "Village Fund" : line < 0 ? "Talk" : (line < lines.Length - 1 ? "Next" : "Bye");

    // Not on the frame the ledger closed: the press that closed it must not open it again.
    public bool CanInteract(PlayerInteractor player) => isActiveAndEnabled && Time.frameCount > FundPanel.ClosedFrame + 1;

    private static FundPanel Fund => UIRoot.Instance != null ? UIRoot.Instance.Fund : null;

    // Bram, not mid-conversation, already met: the ledger instead of talk.
    private bool OpensFundNow => opensVillageFund && line < 0 && Fund != null && SaveSystem.HasEvent("met_" + npcName) && !HomecomingDue;

    private bool RegionDone => SaveSystem.HasEvent(RegionComplete);
    private bool HomecomingDue => homecoming.Length > 0 && RegionDone && !SaveSystem.HasEvent("home_" + npcName);
    private static DialoguePanel Panel => UIRoot.Instance != null ? UIRoot.Instance.Dialogue : null;
    private bool everyday; // the last lines chosen were the everyday ones (Parts Found / Idle): topics may follow

    /// <summary>Something new to say: never met, homecoming due, or more parts found than last talked about.</summary>
    public bool HasNews
    {
        get
        {
            if (firstVisit.Length > 0 && !SaveSystem.HasEvent("met_" + npcName)) return true;
            if (HomecomingDue) return true;
            int parts = QuestItem.Found.Count;
            return !RegionDone && partsFound.Length > 0 && parts > 0 && !SaveSystem.HasEvent($"heard_{npcName}_{parts}");
        }
    }

    /// <summary>This villager's homecoming lines (said once after the region; cutscenes can say them).</summary>
    public string[] HomecomingLines => homecoming;

    /// <summary>The homecoming counts as heard (a cutscene said it): Wren's then starts the credits.</summary>
    public void FinishHomecoming()
    {
        if (homecoming.Length > 0 && !SaveSystem.HasEvent("home_" + npcName)) HomecomingHeard();
    }

    /// <summary>Says these lines in the dialogue box, as this villager (name, colour, portrait). Used by cutscenes.</summary>
    public void Say(string[] say, System.Action done = null)
    {
        DialoguePanel panel = Panel;
        if (panel == null || panel.IsOpen || say == null || say.Length == 0) { done?.Invoke(); return; }
        panel.Open(npcName, nameColor, portrait, say, null, done);
    }

    public void Interact(PlayerInteractor player)
    {
        if (OpensFundNow)
        {
            string[] said = ChooseLines();
            Fund.Open(npcName, nameColor, said.Length > 0 ? said[Random.Range(0, said.Length)] : "");
            return;
        }
        DialoguePanel panel = Panel;
        if (panel != null)
        {
            if (panel.IsOpen) return;
            string[] say = ChooseLines();
            bool home = talkingHomecoming;
            panel.Open(npcName, nameColor, portrait, say, everyday && topics.Length > 0 ? topics : null, () => { if (home) HomecomingHeard(); });
            return;
        }
        if (line < 0)
        {
            lines = ChooseLines();
            if (lines.Length == 0) return;
            line = 0;
        }
        else line++;

        if (line >= lines.Length) Finish();
        else Show(lines[line]);
    }

    // The last line was read (not walked away from): a homecoming counts as heard, and Wren's starts the credits.
    private void Finish()
    {
        bool home = talkingHomecoming;
        Close();
        if (home) HomecomingHeard();
    }

    private void HomecomingHeard()
    {
        SaveSystem.MarkEvent("home_" + npcName);
        if (creditsAfterHomecoming && !SaveSystem.HasEvent(CreditsRoll.SeenEvent)) CreditsRoll.Play();
    }

    private string[] ChooseLines()
    {
        talkingHomecoming = false;
        everyday = false;
        string met = "met_" + npcName;
        if (!SaveSystem.HasEvent(met) && firstVisit.Length > 0)
        {
            SaveSystem.MarkEvent(met);
            return firstVisit;
        }
        if (HomecomingDue)
        {
            talkingHomecoming = true;
            return homecoming;
        }
        if (RegionDone && afterRegion.Length > 0) return afterRegion;
        everyday = !RegionDone;
        int parts = QuestItem.Found.Count;
        if (parts > 0 && partsFound.Length > 0)
        {
            SaveSystem.MarkEvent($"heard_{npcName}_{parts}"); // the "!" clears until another part turns up
            return System.Array.ConvertAll(partsFound, l => l.Replace("{parts}", parts.ToString()));
        }
        return idle;
    }

    private void Show(string text)
    {
        if (bubble == null) bubble = WorldText.CreatePaper($"{name} (speech)", 32f, 7f);
        if (bubble == null) return;
        bubble.SetText($"<color=#{ColorUtility.ToHtmlStringRGB(nameColor)}>{npcName}</color>\n{text}");
        bubble.WorldPosition = transform.position + (Vector3)bubbleOffset;
    }

    private void Update()
    {
        if (newsMarker != null)
        {
            bool show = HasNews && !(Panel != null && Panel.IsOpen);
            if (newsMarker.activeSelf != show) newsMarker.SetActive(show);
        }
        if (line < 0 || bubble == null) return;
        bubble.WorldPosition = transform.position + (Vector3)bubbleOffset;
        float maxSqr = closeDistance * closeDistance;
        foreach (PlayerMovement p in FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None))
            if (((Vector2)(p.transform.position - transform.position)).sqrMagnitude <= maxSqr) return;
        Close(); // everyone walked away
    }

    private void Close()
    {
        line = -1;
        if (bubble != null) Destroy(bubble.gameObject);
        bubble = null;
    }

    private void OnDisable() => Close();

#if UNITY_EDITOR
    public void EditorSetup(string who, Color color, string[] first, string[] parts, string[] idleLines)
    {
        npcName = who; nameColor = color; firstVisit = first; partsFound = parts; idle = idleLines;
    }

    public void EditorOpensVillageFund(bool on) => opensVillageFund = on;

    public void EditorSetupStory(Sprite face, GameObject marker) { portrait = face; newsMarker = marker; }

    public void EditorSetupTopics(DialogueTopic[] asks) => topics = asks;

    public void EditorSetupHomecoming(string[] home, string[] after, bool credits)
    {
        homecoming = home; afterRegion = after; creditsAfterHomecoming = credits;
    }
#endif
}

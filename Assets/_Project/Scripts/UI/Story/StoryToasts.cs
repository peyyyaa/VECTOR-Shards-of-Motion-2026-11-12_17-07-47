using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Story moments as small notes that slide in at the top right (part of UI_Canvas: under the menu icons on the overlay
/// HUD, a paper note in the old style), one at a time, then slide away:
///   Machine part found: Flywheel!          (QuestItem.Collected)
///   New journal entry: Weight of Things    (JournalStone.FirstRead)
///   Restored: Repair the well              (RestorationProject.Changed: a project newly funded)
/// Never takes input or pauses anything. Anything can also call Show(text).
/// </summary>
public class StoryToasts : MonoBehaviour
{
    [SerializeField] private RectTransform note;
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text text;
    [SerializeField, Min(0.5f)] private float holdTime = 3f;
    [SerializeField] private float slideDistance = 520f;
    [Tooltip("Colour of the 'Machine part found:' label.")]
    [SerializeField] private Color partLabel = new Color32(162, 96, 41, 255);
    [Tooltip("Colour of the 'New journal entry:' and 'Restored:' labels.")]
    [SerializeField] private Color newsLabel = new Color32(62, 98, 48, 255);

    private static StoryToasts instance;
    private readonly Queue<string> queue = new Queue<string>();
    private readonly HashSet<string> funded = new HashSet<string>();
    private Vector2 home;
    private float timer = -1f;

    /// <summary>Queues a note (shown after any already waiting).</summary>
    public static void Show(string message)
    {
        if (instance != null && !string.IsNullOrEmpty(message)) instance.queue.Enqueue(message);
    }

    private void Awake()
    {
        home = note.anchoredPosition;
        group.alpha = 0f;
    }

    private void OnEnable()
    {
        instance = this;
        QuestItem.Collected += OnPart;
        JournalStone.FirstRead += OnJournal;
        RestorationProject.Changed += OnRestored;
        funded.Clear();
        foreach (VillageFund.Project p in VillageFund.All) if (VillageFund.IsFunded(p)) funded.Add(p.id);
    }

    private void OnDisable()
    {
        if (instance == this) instance = null;
        QuestItem.Collected -= OnPart;
        JournalStone.FirstRead -= OnJournal;
        RestorationProject.Changed -= OnRestored;
    }

    private void OnPart(QuestItem item) => Show($"<color=#{ColorUtility.ToHtmlStringRGB(partLabel)}>Machine part found:</color> {item.DisplayName}!");

    private void OnJournal(JournalEntry entry) => Show($"<color=#{ColorUtility.ToHtmlStringRGB(newsLabel)}>New journal entry:</color> {entry.title}");

    private void OnRestored()
    {
        foreach (VillageFund.Project p in VillageFund.All)
            if (VillageFund.IsFunded(p) && funded.Add(p.id)) Show($"<color=#{ColorUtility.ToHtmlStringRGB(newsLabel)}>Restored:</color> {p.name}");
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime; // notes still come and go behind a menu
        if (timer < 0f)
        {
            if (queue.Count == 0) { group.alpha = 0f; return; }
            text.text = queue.Dequeue();
            Sfx.Play("toast");
            timer = 0f;
        }
        timer += dt;
        const float slide = 0.35f;
        float t = timer < slide ? timer / slide : timer < slide + holdTime ? 1f : 1f - (timer - slide - holdTime) / slide;
        t = Mathf.Clamp01(t);
        float eased = 1f - (1f - t) * (1f - t);
        note.anchoredPosition = home + new Vector2((1f - eased) * slideDistance, 0f);
        group.alpha = eased;
        if (timer >= slide * 2f + holdTime) timer = -1f;
    }

#if UNITY_EDITOR
    public void EditorSetup(RectTransform noteRect, CanvasGroup canvasGroup, TMP_Text noteText)
    {
        note = noteRect; group = canvasGroup; text = noteText;
    }

    public void EditorSetupColors(Color part, Color news) { partLabel = part; newsLabel = news; }
#endif
}

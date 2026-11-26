using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Story moments as small paper notes that slide in under the shard counter (top right, part of UI_Canvas), one at a
/// time, then slide away:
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

    private void OnPart(QuestItem item) => Show($"<color=#a26029>Machine part found:</color> {item.DisplayName}!");

    private void OnJournal(JournalEntry entry) => Show($"<color=#3e6230>New journal entry:</color> {entry.title}");

    private void OnRestored()
    {
        foreach (VillageFund.Project p in VillageFund.All)
            if (VillageFund.IsFunded(p) && funded.Add(p.id)) Show($"<color=#3e6230>Restored:</color> {p.name}");
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime; // notes still come and go behind a menu
        if (timer < 0f)
        {
            if (queue.Count == 0) { group.alpha = 0f; return; }
            text.text = queue.Dequeue();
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
#endif
}

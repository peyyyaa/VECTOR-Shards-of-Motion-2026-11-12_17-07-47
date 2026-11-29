using UnityEngine;

/// <summary>
/// The scene's UI canvas (prefab "UI_Canvas", placed under _Managers). Holds:
/// - Labels: the container that world-pinned labels (prompts, mass labels, plate readouts) are created in,
///   using the Label prefab (restyle that prefab to change how every label looks);
/// - Journal: the Motion Journal notebook panel.
/// - Map: the region map screen (opened from the lab's wall map and the pause menu).
/// - Fund: the Village Fund ledger (opened by talking to Bram).
/// - EngineAssembly: the two-player Momentum Engine assembly screen (Room 8).
/// - Prompt sprites: the key-cap and player dot used by interact prompts (InteractPrompt), and the key's text colour.
/// - Overlay text material: the HUD's font material with a soft dark shadow (prompt verbs); empty = a thin outline.
/// - Story cards: art and fonts for the full-screen story cards (StoryCardView: end of region, credits).
/// While the journal is open, the world labels (prompts, mass labels) fade out so they don't poke out around it.
///
/// One per scene. Created by Tools > Shards of Motion > Create UI Prefabs (Add To Scene).
/// </summary>
[RequireComponent(typeof(Canvas))]
public class UIRoot : MonoBehaviour
{
    [SerializeField] private RectTransform labelContainer;
    [SerializeField] private ScreenLabel labelPrefab;
    [SerializeField] private JournalPanel journal;
    [SerializeField] private MapPanel map;
    [SerializeField] private FundPanel fund;
    [SerializeField] private EngineAssemblyPanel engineAssembly;
    [SerializeField] private DialoguePanel dialogue;
    [Header("Interact prompts")]
    [SerializeField] private Sprite promptKeySprite;
    [SerializeField] private Sprite promptDotSprite;
    [Tooltip("Colour of the key name on the key cap (dark on the white HUD key cap, paper on the old wooden one).")]
    [SerializeField] private Color promptKeyTextColor = new Color32(255, 251, 240, 255);
    [Tooltip("Font material for overlay text (the HUD's shadowed Jersey 10). Empty = the font's own material with a thin outline.")]
    [SerializeField] private Material overlayTextMaterial;
    [Header("Paper style (speech, notice boards)")]
    [SerializeField] private Sprite paperSprite;
    [SerializeField] private TMPro.TMP_FontAsset paperFont;
    [Header("Story cards (end of region, credits)")]
    [SerializeField] private Sprite storyCardSprite;
    [SerializeField] private Sprite storyRibbonSprite;
    [SerializeField] private Sprite storyFlourishSprite;
    [SerializeField] private Sprite storyDotSprite;
    [SerializeField] private TMPro.TMP_FontAsset titleFont;
    [SerializeField] private TMPro.TMP_FontAsset handFont;
    [Tooltip("Checkbox sprites for pinned notes (the notice board's Field Requests).")]
    [SerializeField] private Sprite noteBoxSprite;
    [SerializeField] private Sprite noteTickSprite;

    [Tooltip("Seconds for the world labels to fade out/in when the journal opens/closes.")]
    [SerializeField, Min(0.01f)] private float labelFadeTime = 0.12f;

    private CanvasGroup labelGroup;

    public static UIRoot Instance { get; private set; }

    public RectTransform LabelContainer => labelContainer;
    public ScreenLabel LabelPrefab => labelPrefab;
    public JournalPanel Journal => journal;
    public MapPanel Map => map;
    public FundPanel Fund => fund;
    public EngineAssemblyPanel EngineAssembly => engineAssembly;
    public DialoguePanel Dialogue => dialogue;
    public Sprite PromptKeySprite => promptKeySprite;
    public Sprite PromptDotSprite => promptDotSprite;
    public Color PromptKeyTextColor => promptKeyTextColor;
    public Material OverlayTextMaterial => overlayTextMaterial;
    public Sprite PaperSprite => paperSprite;
    public TMPro.TMP_FontAsset PaperFont => paperFont;
    public Sprite StoryCardSprite => storyCardSprite;
    public Sprite StoryRibbonSprite => storyRibbonSprite;
    public Sprite StoryFlourishSprite => storyFlourishSprite;
    public Sprite StoryDotSprite => storyDotSprite;
    public TMPro.TMP_FontAsset TitleFont => titleFont;
    public TMPro.TMP_FontAsset HandFont => handFont;
    public Sprite NoteBoxSprite => noteBoxSprite;
    public Sprite NoteTickSprite => noteTickSprite;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("More than one UIRoot in the scene; using the first.", this);
            return;
        }
        Instance = this;
        if (labelContainer != null)
        {
            labelGroup = labelContainer.GetComponent<CanvasGroup>();
            if (labelGroup == null) labelGroup = labelContainer.gameObject.AddComponent<CanvasGroup>();
            labelGroup.blocksRaycasts = false;
        }
    }

    private void Update()
    {
        if (labelGroup == null) return;
        float target = (journal != null && journal.IsOpen) || CutscenePlayer.Playing ? 0f : 1f; // prompts and labels step aside
        labelGroup.alpha = Mathf.MoveTowards(labelGroup.alpha, target, Time.unscaledDeltaTime / labelFadeTime);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

#if UNITY_EDITOR
    /// <summary>Editor tool hook: wires the references after building the prefab.</summary>
    public void EditorSetupPaper(Sprite sprite, TMPro.TMP_FontAsset font) { paperSprite = sprite; paperFont = font; }

    public void EditorSetupMap(MapPanel mapPanel) => map = mapPanel;

    public void EditorSetupFund(FundPanel fundPanel) => fund = fundPanel;

    public void EditorSetupEngineAssembly(EngineAssemblyPanel panel) => engineAssembly = panel;

    public void EditorSetupDialogue(DialoguePanel panel) => dialogue = panel;

    public void EditorSetupPrompts(Sprite key, Sprite dot) { promptKeySprite = key; promptDotSprite = dot; }

    public void EditorSetupOverlay(Color keyText, Material textMaterial) { promptKeyTextColor = keyText; overlayTextMaterial = textMaterial; }

    public void EditorSetupStoryCards(Sprite card, Sprite ribbon, Sprite flourish, Sprite dot, TMPro.TMP_FontAsset title, TMPro.TMP_FontAsset hand)
    {
        storyCardSprite = card; storyRibbonSprite = ribbon; storyFlourishSprite = flourish; storyDotSprite = dot; titleFont = title; handFont = hand;
    }

    public void EditorSetupNotes(Sprite box, Sprite tick) { noteBoxSprite = box; noteTickSprite = tick; }

    public void EditorSetup(RectTransform container, ScreenLabel prefab, JournalPanel journalPanel)
    {
        labelContainer = container;
        labelPrefab = prefab;
        journal = journalPanel;
    }
#endif
}

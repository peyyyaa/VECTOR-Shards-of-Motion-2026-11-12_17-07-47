using UnityEngine;

/// <summary>
/// The menus' colours, in one place (Assets/_Project/Data/UI/MenuTheme.asset, made by Create UI Prefabs).
///   Accent  - the UI's main colour (moss green): book cover, ribbons, green buttons, progress bars, headings. Used when
///             the art and layouts are built, so after changing it run Tools > Shards of Motion > Create UI Prefabs
///             (the art is recoloured from the Humble pack's teal; the pack's own files are never changed).
///   Focus   - the selection highlight (ring, strip, text, cursors), read live by MenuFocus: changes show at once,
///             even in Play mode.
/// Selection is never shown by colour alone: the ring / strip / underline and the cursor are shapes.
/// </summary>
[CreateAssetMenu(menuName = "Shards of Motion/Menu Theme")]
public class MenuTheme : ScriptableObject
{
    [Header("Accent (rebuild UI to apply)")]
    [Tooltip("The main UI colour. The Humble pack's teal art is recoloured to this when the UI art is built.")]
    public Color accent = new Color32(0x5B, 0x7A, 0x2E, 255);
    [Tooltip("Headings and labels in the accent colour (a little darker than Accent, for reading on paper).")]
    public Color accentText = new Color32(0x4B, 0x66, 0x26, 255);

    [Header("Selection (live)")]
    [Tooltip("The ring around a selected block button (Pause).")]
    public Color focusRing = new Color32(232, 178, 70, 255);
    [Tooltip("The pressed-in paper strip behind a selected row (Settings: categories, sliders, options).")]
    public Color focusStrip = new Color32(224, 206, 170, 255);
    [Tooltip("Text of a selected row, the chosen category, and the selected No / Yes.")]
    public Color focusText = new Color32(0x4B, 0x66, 0x26, 255);
    [Tooltip("The small cursor on light (cream) buttons and rows.")]
    public Color cursorOnPaper = new Color32(34, 40, 40, 255);
    [Tooltip("The small cursor on accent-coloured buttons.")]
    public Color cursorOnGreen = new Color32(236, 221, 192, 255);
    [Tooltip("A button's face while it's held down (multiplies its colours).")]
    public Color pressedTint = new Color(0.84f, 0.8f, 0.74f);

    private static MenuTheme fallback;

    /// <summary>Used when a menu has no theme assigned: the default colours above.</summary>
    public static MenuTheme Default => fallback != null ? fallback : fallback = CreateInstance<MenuTheme>();
}

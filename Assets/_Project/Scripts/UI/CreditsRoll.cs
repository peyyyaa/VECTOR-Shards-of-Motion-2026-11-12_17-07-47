using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// The credits (the game's ending), played once after Wren's homecoming talk in the village (NpcTalk, Credits After
/// Homecoming): night falls over the screen, then a few cards: the title, the team, the physics inside, the art and
/// fonts, thank you (Regions 2 and 3 coming soon). Then the screen clears and the players are back in Alderbrook, free to
/// fund the last projects or hunt the last shards. Saved as "credits_seen".
/// Built in code on its own overlay canvas, like RegionFinale (nothing to set up), with the same StoryCardView look
/// (parchment cards, title ribbon, starry night; the game's name and "Thank you" in blackletter). Cards advance by themselves;
/// Space / Enter / gamepad South moves on sooner. Gameplay is frozen meanwhile (MenuFreeze). Menu keys are read
/// directly, like the other menus.
/// The team is listed below (Team): edit names and roles there.
/// </summary>
public class CreditsRoll : MonoBehaviour
{
    public const string SeenEvent = "credits_seen";

    // ---- EDIT HERE: one line per person, "Name: role".
    private static readonly string[] Team =
    {
        "Hannah Faye Bayno: Lead Developer",
        "Husain Al-zat Tan: Assistant Developer",
        "Jhonn Crisler Lazar: Assistant Developer",
        "Mearl Chene Ng Lin: Creative Director",
        "Justine Atillo: Level Designer",
    };

    private static readonly string Physics =
        "Newton's laws · force and acceleration (a = F ÷ m)\n" +
        "impulse and momentum (J = Δp) · friction\n" +
        "weight (W = m·g) · gravity (g = 29.43 m/s² in this world)\n" +
        "collisions and the coefficient of restitution";

    private static readonly string Art =
        "Buildings, title painting and the Momentum Engine: made by the team with PixelLab\n" +
        "\"Legacy Fantasy – High Forest\" by Anokolisa\n" +
        "\"Pixel Art Platformer – Village Props\" and \"Interactive Pixel Water\" by Cainos\n" +
        "Menus, journal and paper UI: \"Humble Gift – Paper UI System\" by Humble Pixel (humblepixel.itch.io)\n" +
        "Jersey 10, UnifrakturCook and Caveat fonts (SIL Open Font License 1.1)\n" +
        "Music by Michael Barker (juanjo_sound) – juanjosound.itch.io\n" +
        "Sound effects: \"400+ Sounds Pack\" by Chequered Ink (CC0)";

    private const float CardSeconds = 5f, Fade = 0.6f;

    private CanvasGroup group;
    private StoryCardView view;
    private bool froze;

    public static bool Playing { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() => Playing = false;

    public static void Play()
    {
        if (Playing) return;
        GameObject go = new GameObject("Credits");
        CreditsRoll c = go.AddComponent<CreditsRoll>();
        c.Build();
        c.StartCoroutine(c.Run());
    }

    private void Build()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;
        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;

        view = StoryCardView.Build(transform); // night sky + the card
    }

    private IEnumerator Run()
    {
        Playing = true;
        froze = MenuFreeze.Freeze();
        SaveSystem.MarkEvent(SeenEvent);
        yield return FadeGroup(0f, 1f, 1.5f); // night falls
        yield return Card("", "Shards of Motion", "A two-player physics adventure in the Shattered Grounds", StoryCardView.Style.Big);
        yield return Card("Made by", "", string.Join("\n", Team), StoryCardView.Style.Normal);
        yield return Card("The physics inside", "", Physics, StoryCardView.Style.Normal, 1.4f);
        yield return Card("Art and fonts", "", Art, StoryCardView.Style.Normal, 1.4f);
        yield return Card("", "Thank you for playing!",
                          "The roads to the Gravity Divide and the Mechanical Depths are still closed... for now.\n" +
                          "Regions 2 and 3: coming soon.", StoryCardView.Style.Big, 1.4f);
        yield return FadeGroup(1f, 0f, 1.2f); // morning: back in Alderbrook
        if (froze) MenuFreeze.Unfreeze();
        Playing = false;
        Destroy(gameObject);
    }

    private IEnumerator Card(string h, string t, string b, StoryCardView.Style style, float hold = 1f)
    {
        view.Show(h, t, b, style);
        yield return FadeTexts(0f, 1f);
        float timer = CardSeconds * hold;
        while (timer > 0f && !Skip()) { timer -= Time.unscaledDeltaTime; yield return null; }
        yield return null; // one press, one card
        yield return FadeTexts(1f, 0f);
    }

    private static bool Skip() =>
        (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
        || Gamepad.all.Any(g => g.buttonSouth.wasPressedThisFrame);

    private IEnumerator FadeTexts(float from, float to)
    {
        for (float t = 0f; t < Fade; t += Time.unscaledDeltaTime)
        {
            view.Alpha = Mathf.Lerp(from, to, t / Fade);
            yield return null;
        }
        view.Alpha = to;
    }

    private IEnumerator FadeGroup(float from, float to, float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(from, to, t / seconds);
            yield return null;
        }
        group.alpha = to;
    }

    private void OnDestroy()
    {
        if (!Playing) return; // left the scene mid-roll
        if (froze) MenuFreeze.Unfreeze();
        Playing = false;
    }
}

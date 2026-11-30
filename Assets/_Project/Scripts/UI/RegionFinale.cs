using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// The end-of-region sequence, played when the Great Shard is freed: the screen fades to night, then one card per room
/// ("1 · First Exchange" and the one thing it taught, in the order the players walked them), then Wren's closing
/// words, and the game returns to the village at Wren's lab (GameFlow.ToVillage, with its transition card).
/// Built in code on its own overlay canvas (nothing to set up); the cards' look is StoryCardView (parchment cards with
/// the title ribbon over a starry night; Wren's words in his handwriting). Cards advance by themselves; Space / Enter /
/// gamepad South moves on sooner. Like the other menus, it reads the keyboard and gamepads directly (menu keys, not gameplay).
/// </summary>
public class RegionFinale : MonoBehaviour
{
    private const float CardSeconds = 3.2f, Fade = 0.6f;

    private RegionMapData map;
    private string[] lessons;
    private string closing;
    private const string Heading = "What the Shattered Grounds remember";
    private CanvasGroup group;
    private StoryCardView view;

    public static void Play(RegionMapData regionMap, string[] roomLessons, string closingWords)
    {
        GameObject go = new GameObject("Region Finale");
        RegionFinale f = go.AddComponent<RegionFinale>();
        f.map = regionMap;
        f.lessons = roomLessons;
        f.closing = closingWords;
        f.Build();
        f.StartCoroutine(f.Run());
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
        yield return FadeGroup(0f, 1f, 1.5f); // night falls
        int count = Mathf.Min(lessons.Length, map.rooms.Count);
        for (int i = 0; i < count; i++)
        {
            RegionMapData.RoomInfo room = map.rooms[i];
            Texture memory = Memory(room, out Rect uv, map);
            yield return Card(Heading, $"{i + 1} · {room.displayName}", lessons[i], StoryCardView.Style.Normal, 1f, memory, uv, room.displayName);
        }
        yield return Card("Wren", "", closing, StoryCardView.Style.Wren, 2f);
        GameFlow.ToVillage(GameFlow.VillageLabScreen); // home to Wren's lab: the homecoming (NpcTalk) and the credits
    }

    /// <summary>A room's memory picture: its capture (Resources/Memories/&lt;room object&gt;, made by Tools > Shards of
    /// Motion > Story > Capture Room Memories), else its crop of the painted map; null if neither.</summary>
    public static Texture Memory(RegionMapData.RoomInfo room, out Rect uv, RegionMapData regionMap = null)
    {
        uv = new Rect(0f, 0f, 1f, 1f);
        Texture2D shot = Resources.Load<Texture2D>("Memories/" + room.roomObject);
        if (shot != null) return shot;
        Texture painted = regionMap != null && regionMap.paintedArt != null ? regionMap.paintedArt.texture : null;
        Rect c = room.cardCrop;
        if (painted == null || c.width <= 0f || c.height <= 0f) return null;
        // The crop is in painting pixels from the top left; widen it to the polaroid's 16:9 around its centre.
        float w = Mathf.Max(c.width, c.height * 16f / 9f), h = w * 9f / 16f;
        Vector2 mid = c.center;
        float uw = Mathf.Min(1f, w / painted.width), uh = Mathf.Min(1f, h / painted.height);
        uv = new Rect(Mathf.Clamp((mid.x - w / 2f) / painted.width, 0f, 1f - uw),
                      Mathf.Clamp(1f - (mid.y + h / 2f) / painted.height, 0f, 1f - uh), uw, uh); // kept inside the painting
        return painted;
    }

    private IEnumerator Card(string h, string t, string b, StoryCardView.Style style, float hold = 1f,
                             Texture memory = null, Rect uv = default, string caption = null)
    {
        view.Show(h, t, b, style, memory, uv, caption);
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
}

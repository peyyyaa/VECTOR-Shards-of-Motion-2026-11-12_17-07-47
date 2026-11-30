using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Plays sound effects by name (SfxLibrary): Sfx.Play("jump", transform.position). The sounds are 2D (no 3D falloff:
/// one shared screen), panned a little left or right by where they happen on screen. Their loudness follows the
/// Sound setting (SaveSystem settings: Sound x the entry's Volume; Master is applied to the whole game by GameFlow).
/// Loop() starts a looping sound (e.g. the Wind Tether's wind, a crate scraping) until Stop(); SetLoop() changes its level and
/// pitch as it plays (a scrape gets louder and higher the faster the crate slides). Surface() says what a collider is made of,
/// for footsteps: wood (crates, planks, decks, platforms), grass (the village), else stone (the ruins).
/// Also listens to a few game-wide events (a room solved, a machine part found) and, in every newly loaded scene, gives:
/// physics bodies an ImpactSound (thuds, crates scraping), Movers / balance lifts / chain lifts a MotionSound (creaks,
/// grinding, clanking while they move), Pixel Water areas a WaterSound (splashes, wading) and water currents a flowing
/// loop (LoopNear). So none of those need code of their own.
/// Sounds with a position fade out away from the camera (Nearness): what happens in another room stays quiet.
/// Missing library or a name it doesn't know: silently nothing (the game never depends on a sound).
/// </summary>
public static class Sfx
{
    private const int Voices = 16;
    private static SfxLibrary library;
    private static bool looked;
    private static GameObject host;
    private static AudioSource[] voices;
    private static int nextVoice;
    private static readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();

    private static SfxLibrary Library
    {
        get
        {
            if (!looked) { library = Resources.Load<SfxLibrary>("Audio/SfxLibrary"); looked = true; }
            return library;
        }
    }

    public static float SoundVolume => SaveSystem.Data != null && SaveSystem.Data.settings != null ? SaveSystem.Data.settings.soundVolume : 0.8f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() { looked = false; library = null; host = null; voices = null; lastPlayed.Clear(); }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Hook()
    {
        RoomManager.RoomSolved += _ => Play("solved");
        QuestItem.Collected -= OnPart;
        QuestItem.Collected += OnPart;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        AddSounds();
    }

    private static void OnPart(QuestItem item) => Play("part", item.transform.position);
    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => AddSounds();

    private static void AddSounds()
    {
        // Crates, carts, ore, the hammer...: any moving physics body that isn't a player.
        foreach (Rigidbody2D rb in Object.FindObjectsByType<Rigidbody2D>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (rb.bodyType == RigidbodyType2D.Dynamic && rb.GetComponent<PlayerMovement>() == null && rb.GetComponent<ImpactSound>() == null)
                rb.gameObject.AddComponent<ImpactSound>();
        // Things that move by themselves.
        foreach (Mover m in Object.FindObjectsByType<Mover>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (m.GetComponent<MotionSound>() != null) continue;
            string n = m.name;
            bool gate = n.Contains("Gate") || n.Contains("Door") || n.Contains("Wall") || n.Contains("Stop") || n.Contains("Stone");
            m.gameObject.AddComponent<MotionSound>().Setup(m.transform, gate ? "gate" : "lift", gate ? 1.2f : 2.5f);
        }
        foreach (BalanceLift b in Object.FindObjectsByType<BalanceLift>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (b.GetComponent<MotionSound>() == null && b.PanA != null) b.gameObject.AddComponent<MotionSound>().Setup(b.PanA.transform, "pulley", 2f);
        foreach (ChainLift c in Object.FindObjectsByType<ChainLift>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.GetComponent<MotionSound>() == null && c.FirstPlatform != null) c.gameObject.AddComponent<MotionSound>().Setup(c.FirstPlatform, "chain", 3f);
        // Water: splashes and wading; flowing currents.
        foreach (Cainos.InteractivePixelWater.PixelWater w in Object.FindObjectsByType<Cainos.InteractivePixelWater.PixelWater>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (w.GetComponent<WaterSound>() == null && w.GetComponent<Collider2D>() != null) w.gameObject.AddComponent<WaterSound>();
        foreach (CurrentVisual cv in Object.FindObjectsByType<CurrentVisual>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (cv.GetComponent<LoopNear>() == null) cv.gameObject.AddComponent<LoopNear>().Setup("loop_flow", cv.GetComponent<AreaEffector2D>());
    }

    /// <summary>1 near the camera (on screen), fading to 0 two-thirds of a room away: positional sounds use it.</summary>
    public static float Nearness(Vector3 at)
    {
        Camera cam = Camera.main;
        if (cam == null) return 1f;
        Vector2 d = (Vector2)(at - cam.transform.position);
        float half = cam.orthographicSize * cam.aspect;
        float x = Mathf.Abs(d.x) - half, y = Mathf.Abs(d.y) - cam.orthographicSize;
        float outside = Mathf.Max(0f, Mathf.Max(x, y)); // metres beyond the edge of the screen
        return Mathf.Clamp01(1f - outside / 7f);
    }

    /// <summary>Plays a sound once. At: where it happens (for left/right panning), or null for the middle.</summary>
    public static void Play(string id, Vector3? at = null, float volume = 1f, float pitch = 1f)
    {
        SfxLibrary lib = Library;
        SfxLibrary.Entry e = lib != null ? lib.Find(id) : null;
        AudioClip clip = Pick(e);
        if (clip == null || SoundVolume <= 0f) return;
        float now = Time.unscaledTime;
        if (e.cooldown > 0f && lastPlayed.TryGetValue(id, out float last) && now - last < e.cooldown) return;
        lastPlayed[id] = now;

        AudioSource s = NextVoice();
        if (s == null) return;
        s.clip = clip;
        s.loop = false;
        float near = at != null ? Nearness(at.Value) : 1f;
        if (near <= 0.01f) return; // too far away to hear
        s.volume = Mathf.Clamp01(SoundVolume * e.volume * volume * near);
        s.pitch = pitch * (1f + Random.Range(-e.pitchVariance, e.pitchVariance));
        s.panStereo = Pan(at);
        s.Play();
    }

    private static AudioClip Pick(SfxLibrary.Entry e)
    {
        if (e == null || e.clips == null || e.clips.Count == 0) return null;
        return e.clips[Random.Range(0, e.clips.Count)];
    }

    /// <summary>A clip of this sound and its library volume (null if it doesn't exist): for players with their own
    /// AudioSources, e.g. MusicPlayer's ambience beds.</summary>
    public static AudioClip Clip(string id, out float volume)
    {
        SfxLibrary.Entry e = Library != null ? Library.Find(id) : null;
        volume = e != null ? e.volume : 1f;
        return Pick(e);
    }

    /// <summary>Starts a looping sound (null if it doesn't exist). Stop it with Stop().</summary>
    public static AudioSource Loop(string id, float volume = 1f)
    {
        SfxLibrary lib = Library;
        SfxLibrary.Entry e = lib != null ? lib.Find(id) : null;
        AudioClip clip = Pick(e);
        if (clip == null) return null;
        EnsureHost();
        AudioSource s = host.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.clip = clip;
        s.loop = true;
        s.volume = Mathf.Clamp01(SoundVolume * e.volume * volume);
        s.Play();
        return s;
    }

    public static void Stop(AudioSource loop)
    {
        if (loop != null) Object.Destroy(loop);
    }

    /// <summary>Sets a playing loop's level (0..1 of its normal loudness) and pitch.</summary>
    public static void SetLoop(AudioSource loop, string id, float level, float pitch = 1f)
    {
        if (loop == null) return;
        SfxLibrary.Entry e = Library != null ? Library.Find(id) : null;
        loop.volume = Mathf.Clamp01(SoundVolume * (e != null ? e.volume : 1f) * level);
        loop.pitch = pitch;
    }

    /// <summary>What a surface is made of, for footsteps: "water" (wading), "wood", "grass", "wet", "gravel" or "stone".
    /// Feet: where the feet are (to tell wading); null to skip that.</summary>
    public static string Surface(Collider2D c, Vector2? feet = null)
    {
        if (feet != null && WaterSound.InWater(feet.Value + Vector2.up * 0.15f)) return "water";
        if (c == null) return "stone";
        Rigidbody2D rb = c.attachedRigidbody;
        if (rb != null && rb.bodyType == RigidbodyType2D.Dynamic) return "wood"; // standing on a crate
        for (Transform t = c.transform; t != null; t = t.parent)
        {
            string n = t.name;
            if (n.Contains("Plank") || n.Contains("Deck") || n.Contains("Platform") || n.Contains("Bridge") || n.Contains("Scaffold")
                || n.Contains("Stair") || n.Contains("Wood") || n.Contains("Crate") || n.Contains("Block") || n.Contains("Lift") || n.Contains("Balcony"))
                return "wood";
            if (n.Contains("Wet") || n.Contains("Culvert")) return "wet";
            if (n.Contains("Moss") || n.Contains("Grass")) return "grass";
            if (n.Contains("Gravel") || n.Contains("Rubble") || n.Contains("Ore")) return "gravel";
            if (n.StartsWith("Village_")) return "grass";
        }
        return SceneManager.GetActiveScene().name == "Village" ? "grass" : "stone";
    }

    private static float Pan(Vector3? at)
    {
        Camera cam = Camera.main;
        if (at == null || cam == null) return 0f;
        float half = cam.orthographicSize * cam.aspect;
        return Mathf.Clamp((at.Value.x - cam.transform.position.x) / Mathf.Max(1f, half) * 0.6f, -0.6f, 0.6f);
    }

    private static AudioSource NextVoice()
    {
        EnsureHost();
        for (int i = 0; i < Voices; i++)
        {
            AudioSource s = voices[(nextVoice + i) % Voices];
            if (!s.isPlaying) { nextVoice = (nextVoice + i + 1) % Voices; return s; }
        }
        AudioSource oldest = voices[nextVoice]; // all busy: reuse the oldest
        nextVoice = (nextVoice + 1) % Voices;
        return oldest;
    }

    private static void EnsureHost()
    {
        if (host != null) return;
        host = new GameObject("Sound Effects");
        Object.DontDestroyOnLoad(host);
        voices = new AudioSource[Voices];
        for (int i = 0; i < Voices; i++)
        {
            voices[i] = host.AddComponent<AudioSource>();
            voices[i].playOnAwake = false;
            voices[i].spatialBlend = 0f;
        }
    }
}

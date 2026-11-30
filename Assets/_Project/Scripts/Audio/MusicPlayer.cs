using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The background music (one for the whole game, kept across scenes). It plays the MusicLibrary's track for the current
/// scene and room (checked twice a second, so walking into the finale's rooms changes the music) and the credits track
/// while the credits roll, crossfading whenever the track changes (the same track just keeps playing). Its loudness
/// follows the Music setting (Master is applied to the whole game by GameFlow) and dips while the dialogue box or a
/// cutscene is up, so voices and story moments come through. No library or no track: silence. Starts by itself.
/// Under the music it plays the entry's AMBIENCE (a looping bed, crossfaded the same way, at the Sound volume, dipping a
/// little for story moments) and its CALLS now and then (birds) somewhere on screen.
/// It also makes sure every scene can be HEARD: a scene whose camera has no AudioListener (the Title and Village cameras
/// were made without one) gets one added to its main camera at load, so music and sound effects play there too.
/// </summary>
public class MusicPlayer : MonoBehaviour
{
    private const float Fade = 1.5f, Duck = 0.45f;
    private static MusicPlayer instance;

    private MusicLibrary library;
    private AudioSource a, b;       // the current track fades in on one while the old one fades out on the other
    private AudioSource current;
    private float currentVolume = 1f, duck = 1f, checkTimer;
    private RoomManager rooms;
    // The ambience bed: crossfades like the music, but follows the Sound volume (it's a sound, not music).
    private AudioSource ambA, ambB, ambCurrent;
    private string ambId = "", callId = "";
    private float ambVolume, callTimer;
    private Vector2 callInterval = new Vector2(6f, 16f);

    public static float MusicVolume => SaveSystem.Data != null && SaveSystem.Data.settings != null ? SaveSystem.Data.settings.musicVolume : 0.7f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (instance != null) return;
        GameObject go = new GameObject("Music");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<MusicPlayer>();
    }

    private void Awake()
    {
        library = Resources.Load<MusicLibrary>("Audio/MusicLibrary");
        a = NewSource();
        b = NewSource();
        ambA = NewSource();
        ambB = NewSource();
        SceneManager.sceneLoaded += OnSceneLoaded;
        EnsureListener();
        Choose();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this) instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        rooms = null;
        EnsureListener();
        Choose();
    }

    // Unity plays nothing without an enabled AudioListener; add one to the main camera if the scene has none.
    private static void EnsureListener()
    {
        foreach (AudioListener l in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
            if (l.isActiveAndEnabled) return;
        Camera cam = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
        if (cam != null && cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
    }

    private AudioSource NewSource()
    {
        AudioSource s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = true;
        s.spatialBlend = 0f;
        s.volume = 0f;
        return s;
    }

    // The track for here and now; crossfades to it if it isn't the one playing.
    private void Choose()
    {
        if (library == null) return;
        AudioClip clip;
        float volume;
        MusicLibrary.Entry e = null;
        if (CreditsRoll.Playing && library.credits != null) { clip = library.credits; volume = library.creditsVolume; }
        else
        {
            if (rooms == null) rooms = FindFirstObjectByType<RoomManager>();
            string room = rooms != null && rooms.CurrentRoom != null ? rooms.CurrentRoom.name : "";
            e = library.Find(SceneManager.GetActiveScene().name, room);
            clip = e != null ? e.clip : null;
            volume = e != null ? e.volume : 1f;
        }
        ChooseAmbience(e);
        currentVolume = volume;
        if (current != null && current.clip == clip && clip != null) return; // same track: carry on
        if (current == null && clip == null) return;
        AudioSource next = current == a ? b : a;
        next.clip = clip;
        next.volume = 0f;
        if (clip != null) next.Play(); else next.Stop();
        current = clip != null ? next : null;
    }

    // The ambience for here: crossfade the bed if it changed; the calls switch at once.
    private void ChooseAmbience(MusicLibrary.Entry e)
    {
        string calls = e != null && e.calls != null ? e.calls : "";
        if (calls != callId) { callId = calls; callTimer = Random.Range(2f, 6f); }
        if (e != null) callInterval = e.callInterval;
        string amb = e != null && e.ambience != null ? e.ambience : "";
        if (amb == ambId) return;
        ambId = amb;
        AudioClip clip = amb.Length > 0 ? Sfx.Clip(amb, out ambVolume) : null;
        AudioSource next = ambCurrent == ambA ? ambB : ambA;
        next.clip = clip;
        next.volume = 0f;
        if (clip != null) next.Play(); else next.Stop();
        ambCurrent = clip != null ? next : null;
    }

    private void Update()
    {
        if ((checkTimer -= Time.unscaledDeltaTime) <= 0f) { checkTimer = 0.5f; Choose(); }
        bool story = CutscenePlayer.Playing || (UIRoot.Instance != null && UIRoot.Instance.Dialogue != null && UIRoot.Instance.Dialogue.IsOpen);
        duck = Mathf.MoveTowards(duck, story ? Duck : 1f, Time.unscaledDeltaTime * 1.5f);
        float step = Time.unscaledDeltaTime / Fade; // a full fade (in, out, or a crossfade) takes Fade seconds
        foreach (AudioSource s in new[] { a, b })
        {
            float target = s == current ? MusicVolume * currentVolume * duck : 0f;
            s.volume = Mathf.MoveTowards(s.volume, target, step);
            if (s != current && s.volume <= 0f && s.isPlaying) s.Stop();
        }
        foreach (AudioSource s in new[] { ambA, ambB })
        {
            float target = s == ambCurrent ? Sfx.SoundVolume * ambVolume * (story ? 0.6f : 1f) : 0f;
            s.volume = Mathf.MoveTowards(s.volume, target, step);
            if (s != ambCurrent && s.volume <= 0f && s.isPlaying) s.Stop();
        }
        if (callId.Length > 0 && !story && Time.timeScale > 0f && (callTimer -= Time.unscaledDeltaTime) <= 0f)
        {
            callTimer = Random.Range(callInterval.x, Mathf.Max(callInterval.x, callInterval.y));
            Camera cam = Camera.main;
            if (cam != null) // somewhere up in the trees, left or right
                Sfx.Play(callId, cam.transform.position + new Vector3(Random.Range(-1f, 1f) * cam.orthographicSize * cam.aspect * 0.9f, cam.orthographicSize * 0.5f, 0f),
                         Random.Range(0.6f, 1f));
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// Plays one Cutscene (see Cutscene for the steps). While it plays: the players stand still (their Interact still reads
/// the dialogue), the HUD, world labels and pause menu step aside, and holding Esc / Start / gamepad B for a moment skips
/// it (a small ring fills in the corner). When it ends or is skipped, everything it changed is put back (camera position
/// and zoom, the Global Light 2D, its lights and motes, letterbox, black) and its Seen Event is saved, so it plays once.
/// Built in code on its own two overlay canvases: the letterbox under the dialogue box, the black + captions on top.
/// </summary>
[DefaultExecutionOrder(1100)] // camera after RoomManager
public class CutscenePlayer : MonoBehaviour
{
    private const float SkipHold = 0.8f;
    private static CutscenePlayer current;

    /// <summary>True while a cutscene plays (the HUD, labels and pause menu check this).</summary>
    public static bool Playing => current != null;

    private Cutscene scene;
    private Action onDone;
    private Vector3 contextPosition;
    private Sprite contextSprite;
    private float timeScaleHome = 1f;
    private Transform cam;
    private Camera camera3;
    private PixelPerfectCamera ppc;
    private Vector3 camHome, camBase;
    private int refX, refY;
    private float orthoHome, shake;
    private Light2D global;
    private float globalIntensity;
    private Color globalColor;
    private readonly Dictionary<string, (Light2D light, SpriteRenderer orb)> lights = new Dictionary<string, (Light2D, SpriteRenderer)>();
    private readonly List<GameObject> spawned = new List<GameObject>();
    private readonly List<TMP_Text> captions = new List<TMP_Text>();
    private TMP_Text subtitle;
    private readonly List<Behaviour> paused = new List<Behaviour>(); // mood scripts that would fight the cutscene's light
    private readonly Dictionary<Transform, (Vector3 position, bool flipX)> moved = new Dictionary<Transform, (Vector3, bool)>();
    private CanvasGroup black;
    private Image flash;
    private RectTransform barTop, barBottom, captionRoot;
    private CanvasGroup skipGroup;
    private Image skipRing;
    private TMP_FontAsset hand, body;
    private bool suspendedHere, finished;
    private float skipHeld;
    private int parallel;
    private Sprite glowSprite, moteSprite;

    /// <summary>Plays 'cutscene' now. Context: an object the steps can use as "{context}" (its position and sprite are
    /// taken now, so it may disappear right after). False if one is already playing (or there's none).</summary>
    public static bool Play(Cutscene cutscene, Action done = null, Transform context = null)
    {
        if (current != null || cutscene == null) return false;
        GameObject go = new GameObject("Cutscene: " + cutscene.name);
        current = go.AddComponent<CutscenePlayer>();
        current.scene = cutscene;
        current.onDone = done;
        if (context != null)
        {
            current.contextPosition = context.position;
            SpriteRenderer sr = context.GetComponentInChildren<SpriteRenderer>(true);
            current.contextSprite = sr != null ? sr.sprite : null;
        }
        current.Begin();
        return true;
    }

    private void Begin()
    {
        UIRoot ui = UIRoot.Instance;
        hand = ui != null && ui.HandFont != null ? ui.HandFont : ui != null ? ui.PaperFont : null;
        body = ui != null ? ui.PaperFont : null;

        camera3 = Camera.main;
        cam = camera3 != null ? camera3.transform : null;
        if (cam != null)
        {
            camHome = camBase = cam.position;
            orthoHome = camera3.orthographicSize;
            ppc = cam.GetComponent<PixelPerfectCamera>();
            if (ppc != null) { refX = ppc.refResolutionX; refY = ppc.refResolutionY; }
        }
        global = FindObjectsByType<Light2D>(FindObjectsSortMode.None).FirstOrDefault(l => l.lightType == Light2D.LightType.Global);
        if (global != null) { globalIntensity = global.intensity; globalColor = global.color; }
        timeScaleHome = Time.timeScale > 0f ? Time.timeScale : 1f;
        foreach (MoodDirector m in FindObjectsByType<MoodDirector>(FindObjectsSortMode.None))
            if (m.enabled) { m.enabled = false; paused.Add(m); } // it sets the Global Light every frame: off while the scene plays

        if (!PlayerInputReader.GameplaySuspended) { PlayerInputReader.GameplaySuspended = true; suspendedHere = true; }
        BuildCanvases();
        StartCoroutine(Run());
    }

    // ------------------------------------------------------------------ running

    private IEnumerator Run()
    {
        foreach (Cutscene.Step step in scene.steps)
        {
            if (step.waitUntilDone) yield return DoStep(step);
            else StartCoroutine(Parallel(step));
        }
        while (parallel > 0) yield return null;
        Finish(false);
    }

    private IEnumerator Parallel(Cutscene.Step step)
    {
        parallel++;
        yield return DoStep(step);
        parallel--;
    }

    private IEnumerator DoStep(Cutscene.Step s)
    {
        switch (s.type)
        {
            case Cutscene.StepType.Wait: yield return Wait(s.duration); break;
            case Cutscene.StepType.FadeToBlack: yield return Fade(black.alpha, 1f, s.duration); break;
            case Cutscene.StepType.FadeFromBlack: yield return Fade(black.alpha, 0f, s.duration); break;
            case Cutscene.StepType.Caption: yield return s.flag ? Caption(s.text, s.duration) : Subtitle(s.text, s.duration); break;
            case Cutscene.StepType.ClearCaptions: yield return ClearCaptions(s.duration); break;
            case Cutscene.StepType.Letterbox: yield return Letterbox(s.flag, s.duration); break;
            case Cutscene.StepType.Camera: yield return CameraTo(s.value > 1.01f ? KeepInRoom(At(s), s.value) : At(s), s.value, s.duration); break;
            case Cutscene.StepType.CameraHome: yield return CameraTo(camHome, 1f, s.duration); break;
            case Cutscene.StepType.Shake: Sfx.Play("rumble", null, Mathf.Clamp01(s.value * 8f)); yield return Shake(s.duration, s.value); break;
            case Cutscene.StepType.Light: yield return LightUp(s); break;
            case Cutscene.StepType.Flicker: Sfx.Play("flicker"); yield return Flicker(s.target, s.duration, s.flag); break;
            case Cutscene.StepType.Sparks: yield return Sparks(s); break;
            case Cutscene.StepType.Dim: yield return Dim(s.value, s.color, s.duration); break;
            case Cutscene.StepType.Face: Face(s.target, s.flag); break;
            case Cutscene.StepType.Say: yield return Speak(s.target, s.text.Split('\n').Where(l => l.Trim().Length > 0).ToArray()); break;
            case Cutscene.StepType.Talk: yield return Speak(s.target, null); break;
            case Cutscene.StepType.Place: Place(s.target, At(s), s.flag); break;
            case Cutscene.StepType.Homecoming: yield return Homecoming(s.target, s.count); break;
            case Cutscene.StepType.HomecomingDone: Npc(s.target)?.FinishHomecoming(); break;
            case Cutscene.StepType.Flash: Sfx.Play("flash"); yield return Flash(s.color, s.value, s.duration); break;
            case Cutscene.StepType.Sprite: yield return ShowSprite(s); break;
            case Cutscene.StepType.SlowMotion: Time.timeScale = Mathf.Max(0.05f, s.value); break;
            case Cutscene.StepType.Sound: Sfx.Play(s.text.Trim(), null, s.value); break;
        }
    }

    // A step's point in the world: from its Anchor object if set, else from the room's centre.
    private Vector3 At(Cutscene.Step s)
    {
        Vector3 from = camHome;
        if (s.anchor == "{context}") from = contextPosition;
        else if (!string.IsNullOrEmpty(s.anchor))
        {
            Transform a = FindNamed(s.anchor);
            if (a != null) from = a.position;
            else Debug.LogWarning($"Cutscene '{scene.name}': no '{s.anchor}' to measure from; using the room's centre.");
        }
        Vector3 p = from + (Vector3)s.point;
        p.z = 0f;
        return p;
    }

    // A close-up's centre moved so the view stays inside the current room (the view at zoom 1 is the room's size).
    private Vector3 KeepInRoom(Vector3 p, float zoom)
    {
        RoomManager rooms = FindFirstObjectByType<RoomManager>();
        Room room = rooms != null ? rooms.CurrentRoom : null;
        if (room == null || room.Size.x <= 0f) return p;
        Vector2 half = new Vector2(orthoHome * 16f / 9f, orthoHome) / zoom;
        Vector2 c = room.Center, r = room.Size * 0.5f;
        p.x = Mathf.Clamp(p.x, c.x - r.x + half.x, c.x + r.x - half.x);
        p.y = Mathf.Clamp(p.y, c.y - r.y + half.y, c.y + r.y - half.y);
        return p;
    }

    // An object by name: in the current room first (rooms reuse names like "Engine"), else anywhere in the scene.
    private static Transform FindNamed(string name)
    {
        RoomManager rooms = FindFirstObjectByType<RoomManager>();
        if (rooms != null && rooms.CurrentRoom != null)
            foreach (Transform t in rooms.CurrentRoom.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
        GameObject go = GameObject.Find(name);
        return go != null ? go.transform : null;
    }

    private static IEnumerator Wait(float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) yield return null;
    }

    private IEnumerator Fade(float from, float to, float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) { black.alpha = Mathf.Lerp(from, to, t / seconds); yield return null; }
        black.alpha = to;
    }

    private IEnumerator Caption(string text, float hold)
    {
        TextMeshProUGUI t = NewText(captionRoot, "Caption", hand, 54f, new Color32(240, 230, 206, 255));
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.Normal;
        RectTransform rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(1400f, 80f);
        rt.anchoredPosition = new Vector2(0f, 110f - captions.Count * 90f);
        t.text = text;
        t.alpha = 0f;
        Outline(t);
        captions.Add(t);
        for (float k = 0f; k < 0.8f; k += Time.unscaledDeltaTime) { t.alpha = k / 0.8f; yield return null; }
        t.alpha = 1f;
        yield return Wait(Mathf.Max(0f, hold - 0.8f));
    }

    // A subtitle low on the screen, over the scene (above the letterbox); replaces the previous one.
    private IEnumerator Subtitle(string text, float hold)
    {
        if (subtitle != null) Destroy(subtitle.gameObject);
        TextMeshProUGUI t = NewText(captionRoot, "Subtitle", hand, 46f, new Color32(246, 238, 214, 255));
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.Normal;
        RectTransform rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(1500f, 70f);
        rt.anchoredPosition = new Vector2(0f, 175f);
        t.text = text;
        t.alpha = 0f;
        Outline(t);
        subtitle = t;
        captions.Add(t);
        for (float k = 0f; k < 0.6f; k += Time.unscaledDeltaTime) { t.alpha = k / 0.6f; yield return null; }
        t.alpha = 1f;
        yield return Wait(Mathf.Max(0f, hold - 0.6f));
    }

    // A dark outline so handwriting reads over a bright scene as well as over black.
    private static void Outline(TMP_Text t)
    {
        t.outlineWidth = 0.18f;
        t.outlineColor = new Color32(14, 10, 18, 230);
    }

    private IEnumerator ClearCaptions(float seconds)
    {
        for (float k = 0f; k < seconds; k += Time.unscaledDeltaTime)
        {
            foreach (TMP_Text c in captions) if (c != null) c.alpha = Mathf.Min(c.alpha, 1f - k / seconds);
            yield return null;
        }
        foreach (TMP_Text c in captions) if (c != null) Destroy(c.gameObject);
        captions.Clear();
        subtitle = null;
    }

    private IEnumerator Letterbox(bool on, float seconds)
    {
        float from = barTop.sizeDelta.y, to = on ? 110f : 0f;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            SetBars(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds)));
            yield return null;
        }
        SetBars(to);
    }

    private void SetBars(float h)
    {
        barTop.sizeDelta = new Vector2(0f, h);
        barBottom.sizeDelta = new Vector2(0f, h);
    }

    // Zoom is applied at once (a cut: pixel-perfect zoom can't glide); the position glides over 'seconds'.
    private IEnumerator CameraTo(Vector3 to, float zoom, float seconds)
    {
        if (cam == null) yield break;
        SetZoom(zoom);
        to.z = camHome.z;
        Vector3 from = camBase;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            camBase = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
            yield return null;
        }
        camBase = to;
    }

    private void SetZoom(float zoom)
    {
        zoom = Mathf.Max(0.25f, zoom);
        if (ppc != null)
        {
            ppc.refResolutionX = Mathf.RoundToInt(refX / zoom);
            ppc.refResolutionY = Mathf.RoundToInt(refY / zoom);
        }
        else if (camera3 != null) camera3.orthographicSize = orthoHome / zoom;
    }

    private IEnumerator Shake(float seconds, float strength)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) { shake = strength * (1f - t / seconds); yield return null; }
        shake = 0f;
    }

    private void LateUpdate()
    {
        if (cam != null && !finished)
        {
            Vector3 jitter = shake > 0f ? (Vector3)(UnityEngine.Random.insideUnitCircle * shake) : Vector3.zero;
            cam.position = camBase + jitter;
        }
    }

    // A soft light (Light2D) with a glowing orb, so it shows against the sky even where nothing lit is behind it.
    private IEnumerator LightUp(Cutscene.Step s)
    {
        if (!lights.TryGetValue(s.target, out var l) || l.light == null)
        {
            GameObject go = new GameObject("Cutscene Light: " + s.target);
            go.transform.position = At(s);
            Light2D light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            float radius = s.count > 0 ? s.count : 5f;
            light.pointLightOuterRadius = radius;
            light.pointLightInnerRadius = radius * 0.1f;
            light.intensity = 0f;
            SpriteRenderer orb = new GameObject("Orb").AddComponent<SpriteRenderer>();
            orb.transform.SetParent(go.transform, false);
            orb.sprite = GlowSprite();
            orb.transform.localScale = Vector3.one * radius * 0.45f;
            orb.sortingLayerName = "Background";
            orb.sortingOrder = 100; // in front of the sky, behind the trees (BackDecor)
            l = (light, orb);
            lights[s.target] = l;
            spawned.Add(go);
        }
        l.light.color = s.color;
        float from = l.light.intensity;
        for (float t = 0f; t < s.duration; t += Time.unscaledDeltaTime)
        {
            SetLight(l, s.color, Mathf.Lerp(from, s.value, t / s.duration));
            yield return null;
        }
        SetLight(l, s.color, s.value);
    }

    private static void SetLight((Light2D light, SpriteRenderer orb) l, Color color, float intensity)
    {
        l.light.intensity = intensity;
        Color c = color;
        c.a = Mathf.Clamp01(intensity * 0.6f);
        l.orb.color = c;
    }

    // Sputters (on/off at shrinking intervals), then out.
    private IEnumerator Flicker(string name, float seconds, bool remove)
    {
        if (!lights.TryGetValue(name, out var l) || l.light == null) yield break;
        float full = l.light.intensity;
        Color color = l.light.color;
        float t = 0f;
        while (t < seconds)
        {
            float k = t / seconds;
            bool on = UnityEngine.Random.value > k * 0.8f;
            SetLight(l, color, on ? full * (1f - k * 0.6f) : full * 0.08f);
            float step = Mathf.Lerp(0.14f, 0.05f, k);
            yield return Wait(step);
            t += step;
        }
        for (float f = 0f; f < 0.4f; f += Time.unscaledDeltaTime) { SetLight(l, color, Mathf.Lerp(full * 0.3f, 0f, f / 0.4f)); yield return null; }
        SetLight(l, color, 0f);
        if (remove) { lights.Remove(name); spawned.Remove(l.light.gameObject); Destroy(l.light.gameObject); }
    }

    // A sprite shown for a while (a copy: the original may be gone): fades in, holds, fades out; optionally rising and spinning.
    private IEnumerator ShowSprite(Cutscene.Step s)
    {
        Sprite art = s.sprite;
        if (art == null && s.target == "{context}") art = contextSprite;
        if (art == null && !string.IsNullOrEmpty(s.target))
        {
            Transform t = FindNamed(s.target);
            SpriteRenderer src = t != null ? t.GetComponentInChildren<SpriteRenderer>(true) : null;
            art = src != null ? src.sprite : null;
        }
        if (art == null) { Debug.LogWarning($"Cutscene '{scene.name}': no art for a Sprite step ('{s.target}')."); yield break; }
        SpriteRenderer sr = new GameObject("Cutscene Sprite").AddComponent<SpriteRenderer>();
        sr.sprite = art;
        bool behind = s.count == 1;
        sr.sortingLayerName = behind ? "Background" : "Player";
        sr.sortingOrder = behind ? 101 : 60;
        Vector3 at = At(s);
        sr.transform.position = at;
        sr.transform.localScale = Vector3.one * Mathf.Max(0.01f, s.value);
        spawned.Add(sr.gameObject);
        float fadeIn = s.duration * 0.25f, fadeOut = s.duration * 0.3f;
        for (float t = 0f; t < s.duration; t += Time.unscaledDeltaTime)
        {
            float a = t < fadeIn ? t / fadeIn : t > s.duration - fadeOut ? (s.duration - t) / fadeOut : 1f;
            Color c = s.color;
            c.a *= Mathf.Clamp01(a);
            sr.color = c;
            if (s.flag)
            {
                float k = t / s.duration;
                sr.transform.position = at + Vector3.up * Mathf.SmoothStep(0f, 0.8f, k);
                sr.transform.rotation = Quaternion.Euler(0f, 0f, -k * 200f);
            }
            yield return null;
        }
        spawned.Remove(sr.gameObject);
        Destroy(sr.gameObject);
    }

    // Up fast (a third of the time), down slowly.
    private IEnumerator Flash(Color color, float peak, float seconds)
    {
        float up = seconds / 3f;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            float a = t < up ? t / up : 1f - (t - up) / (seconds - up);
            Color c = color;
            c.a = Mathf.Clamp01(a) * Mathf.Clamp01(peak);
            flash.color = c;
            yield return null;
        }
        flash.color = Color.clear;
    }

    // Small motes drifting up and sideways from around a point (or rising straight up, like pollen), fading out.
    private IEnumerator Sparks(Cutscene.Step s)
    {
        int n = Mathf.Max(1, s.count);
        SpriteRenderer[] motes = new SpriteRenderer[n];
        Vector3[] vel = new Vector3[n];
        Vector3 origin = At(s);
        for (int i = 0; i < n; i++)
        {
            SpriteRenderer m = new GameObject("Mote").AddComponent<SpriteRenderer>();
            m.sprite = MoteSprite();
            m.sortingLayerName = "Background";
            m.sortingOrder = 101;
            bool rise = !s.flag;
            m.transform.position = origin + (rise ? new Vector3(UnityEngine.Random.Range(-4f, 4f), UnityEngine.Random.Range(-0.5f, 0.5f), 0f)
                                                  : (Vector3)(UnityEngine.Random.insideUnitCircle * 0.8f));
            m.color = s.color;
            vel[i] = rise ? new Vector3(UnityEngine.Random.Range(-0.25f, 0.25f), UnityEngine.Random.Range(0.6f, 1.5f), 0f)
                          : new Vector3(UnityEngine.Random.Range(-1.2f, -0.2f), UnityEngine.Random.Range(0.1f, 0.7f), 0f);
            motes[i] = m;
            spawned.Add(m.gameObject);
        }
        for (float t = 0f; t < s.duration; t += Time.unscaledDeltaTime)
        {
            float k = t / s.duration;
            for (int i = 0; i < n; i++)
            {
                if (motes[i] == null) continue;
                motes[i].transform.position += vel[i] * Time.unscaledDeltaTime;
                Color c = s.color;
                c.a = (1f - k) * (0.5f + 0.5f * Mathf.Sin(t * 9f + i)); // twinkling as it fades
                motes[i].color = c;
            }
            yield return null;
        }
        foreach (SpriteRenderer m in motes) if (m != null) { spawned.Remove(m.gameObject); Destroy(m.gameObject); }
    }

    private IEnumerator Dim(float factor, Color tint, float seconds)
    {
        if (global == null) yield break;
        float fromI = global.intensity, toI = globalIntensity * factor;
        Color fromC = global.color, toC = globalColor * tint;
        toC.a = 1f;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            float k = t / seconds;
            global.intensity = Mathf.Lerp(fromI, toI, k);
            global.color = Color.Lerp(fromC, toC, k);
            yield return null;
        }
        global.intensity = toI;
        global.color = toC;
    }

    private static void Face(string name, bool right)
    {
        GameObject go = GameObject.Find(name);
        SpriteRenderer sr = go != null ? go.GetComponent<SpriteRenderer>() : null;
        if (sr != null) sr.flipX = !right; // villagers' art faces right
    }

    // Moves a character for the scene (put back in Finish).
    private void Place(string name, Vector3 at, bool right)
    {
        Transform found = FindNamed(name);
        GameObject go = found != null ? found.gameObject : null;
        if (go == null) { Debug.LogWarning($"Cutscene '{scene.name}': nothing called '{name}' to place."); return; }
        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        if (!moved.ContainsKey(go.transform)) moved[go.transform] = (go.transform.position, sr != null && sr.flipX);
        go.transform.position = new Vector3(at.x, at.y, go.transform.position.z);
        if (sr != null) sr.flipX = !right;
    }

    private NpcTalk Npc(string name)
    {
        GameObject go = GameObject.Find(name);
        NpcTalk npc = go != null ? go.GetComponent<NpcTalk>() : null;
        if (npc == null) Debug.LogWarning($"Cutscene '{scene.name}': no villager '{name}' with NpcTalk.");
        return npc;
    }

    private IEnumerator Homecoming(string name, int count)
    {
        NpcTalk npc = Npc(name);
        string[] all = npc != null ? npc.HomecomingLines : null;
        if (all == null || all.Length == 0) yield break;
        yield return Speak(name, count > 0 ? all.Take(count).ToArray() : all);
    }

    // lines == null: the villager's own conversation (NpcTalk), else these lines in their voice.
    private IEnumerator Speak(string name, string[] lines)
    {
        GameObject go = GameObject.Find(name);
        NpcTalk npc = go != null ? go.GetComponent<NpcTalk>() : null;
        DialoguePanel panel = UIRoot.Instance != null ? UIRoot.Instance.Dialogue : null;
        if (npc == null || panel == null) { Debug.LogWarning($"Cutscene '{scene.name}': no villager '{name}' with NpcTalk (or no dialogue box) to speak."); yield break; }
        if (lines != null) npc.Say(lines);
        else npc.Interact(null);
        yield return null;
        while (panel.IsOpen) yield return null;
    }

    // ------------------------------------------------------------------ skip and finish

    private void Update()
    {
        if (finished) return;
        bool held = (Keyboard.current != null && Keyboard.current.escapeKey.isPressed)
                    || Gamepad.all.Any(g => g.startButton.isPressed || g.buttonEast.isPressed);
        skipHeld = held ? skipHeld + Time.unscaledDeltaTime : Mathf.Max(0f, skipHeld - Time.unscaledDeltaTime * 2f);
        skipGroup.alpha = Mathf.MoveTowards(skipGroup.alpha, held || skipHeld > 0f ? 1f : 0f, Time.unscaledDeltaTime * 6f);
        skipRing.fillAmount = skipHeld / SkipHold;
        if (skipHeld >= SkipHold) Finish(true);
    }

    private void Finish(bool skipped)
    {
        if (finished) return;
        finished = true;
        StopAllCoroutines();
        if (skipped && UIRoot.Instance != null && UIRoot.Instance.Dialogue != null && UIRoot.Instance.Dialogue.IsOpen)
            UIRoot.Instance.Dialogue.Close();

        // Put back everything the scene changed.
        foreach (KeyValuePair<Transform, (Vector3 position, bool flipX)> m in moved)
        {
            if (m.Key == null) continue;
            m.Key.position = m.Value.position;
            SpriteRenderer sr = m.Key.GetComponent<SpriteRenderer>();
            if (sr != null) sr.flipX = m.Value.flipX;
        }
        moved.Clear();
        foreach (GameObject go in spawned) if (go != null) Destroy(go);
        spawned.Clear();
        lights.Clear();
        if (cam != null)
        {
            if (ppc != null) { ppc.refResolutionX = refX; ppc.refResolutionY = refY; }
            else if (camera3 != null) camera3.orthographicSize = orthoHome;
            cam.position = camHome;
        }
        if (global != null) { global.intensity = globalIntensity; global.color = globalColor; }
        if (!MenuFreeze.Active && !PauseMenu.IsPaused) Time.timeScale = timeScaleHome; // undo any slow motion
        foreach (Behaviour b in paused) if (b != null) b.enabled = true;
        paused.Clear();
        if (suspendedHere) PlayerInputReader.GameplaySuspended = false;
        if (!string.IsNullOrEmpty(scene.seenEvent)) SaveSystem.MarkEvent(scene.seenEvent);
        current = null;

        // What follows starts now (e.g. the end-of-region cards fade in over the last shot); the black and bars fade away.
        Action done = onDone;
        onDone = null;
        done?.Invoke();
        StartCoroutine(Outro());
    }

    private IEnumerator Outro()
    {
        float fromBlack = black.alpha, fromBars = barTop.sizeDelta.y;
        foreach (TMP_Text c in captions) if (c != null) Destroy(c.gameObject);
        for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.5f;
            black.alpha = Mathf.Lerp(fromBlack, 0f, k);
            flash.color = Color.clear;
            SetBars(Mathf.Lerp(fromBars, 0f, k));
            skipGroup.alpha = 0f;
            yield return null;
        }
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (current == this) // left the scene mid-cutscene
        {
            current = null;
            if (suspendedHere) PlayerInputReader.GameplaySuspended = false;
            foreach (Behaviour b in paused) if (b != null) b.enabled = true;
        }
    }

    // ------------------------------------------------------------------ the overlay

    private void BuildCanvases()
    {
        Canvas bars = NewCanvas("Letterbox", 95);     // under UI_Canvas (100): the dialogue box shows over the bars
        barTop = Bar(bars.transform, "Top", new Vector2(0f, 1f));
        barBottom = Bar(bars.transform, "Bottom", new Vector2(0f, 0f));
        SetBars(0f);

        Canvas cover = NewCanvas("Cover", 900);       // over everything (the scene transition card is 1000)
        Image blackImg = NewRect(cover.transform, "Black").gameObject.AddComponent<Image>();
        Stretch(blackImg.rectTransform);
        blackImg.color = new Color32(8, 8, 12, 255);
        blackImg.raycastTarget = false;
        black = blackImg.gameObject.AddComponent<CanvasGroup>();
        black.alpha = 0f;
        flash = NewRect(cover.transform, "Flash").gameObject.AddComponent<Image>();
        Stretch(flash.rectTransform);
        flash.color = Color.clear;
        flash.raycastTarget = false;
        captionRoot = NewRect(cover.transform, "Captions");
        Stretch(captionRoot);

        RectTransform skip = NewRect(cover.transform, "Skip");
        skip.anchorMin = skip.anchorMax = new Vector2(1f, 0f);
        skip.pivot = new Vector2(1f, 0f);
        skip.anchoredPosition = new Vector2(-40f, 36f);
        skip.sizeDelta = new Vector2(260f, 48f);
        skipGroup = skip.gameObject.AddComponent<CanvasGroup>();
        skipGroup.alpha = 0f;
        TextMeshProUGUI label = NewText(skip, "Label", body, 26f, new Color32(240, 230, 206, 255));
        label.text = "Hold to skip";
        label.alignment = TextAlignmentOptions.MidlineRight;
        Stretch(label.rectTransform);
        label.rectTransform.offsetMax = new Vector2(-58f, 0f);
        skipRing = NewRect(skip, "Ring").gameObject.AddComponent<Image>();
        skipRing.sprite = UIRoot.Instance != null ? UIRoot.Instance.StoryDotSprite : null;
        skipRing.type = Image.Type.Filled;
        skipRing.fillMethod = Image.FillMethod.Radial360;
        skipRing.fillOrigin = (int)Image.Origin360.Top;
        skipRing.color = new Color32(240, 230, 206, 255);
        skipRing.rectTransform.anchorMin = skipRing.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        skipRing.rectTransform.pivot = new Vector2(1f, 0.5f);
        skipRing.rectTransform.sizeDelta = new Vector2(40f, 40f);
    }

    private Canvas NewCanvas(string name, int order)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(transform, false);
        Canvas c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = order;
        CanvasScaler s = go.AddComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920f, 1080f);
        s.matchWidthOrHeight = 1f;
        return c;
    }

    private static RectTransform Bar(Transform parent, string name, Vector2 edge)
    {
        RectTransform rt = NewRect(parent, name);
        rt.anchorMin = new Vector2(0f, edge.y);
        rt.anchorMax = new Vector2(1f, edge.y);
        rt.pivot = new Vector2(0.5f, edge.y);
        rt.anchoredPosition = Vector2.zero;
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = Color.black;
        img.raycastTarget = false;
        return rt;
    }

    private static RectTransform NewRect(Transform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private static TextMeshProUGUI NewText(Transform parent, string name, TMP_FontAsset font, float size, Color color)
    {
        TextMeshProUGUI t = NewRect(parent, name).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size;
        t.color = color;
        t.raycastTarget = false;
        return t;
    }

    // A soft round glow (smooth, not pixel art: it's light), made once in code.
    private Sprite GlowSprite()
    {
        if (glowSprite != null) return glowSprite;
        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 31.5f;
                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        tex.Apply();
        glowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return glowSprite;
    }

    // A 2 x 2 pixel mote at the world's 32 px per unit.
    private Sprite MoteSprite()
    {
        if (moteSprite != null) return moteSprite;
        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        tex.Apply();
        moteSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 32f);
        return moteSprite;
    }
}

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the story cutscenes as Cutscene assets (Assets/_Project/Data/Cutscenes) and places their triggers.
/// The steps are data: after building, tweak timings, camera points, light colours or lines in the asset's Inspector.
/// Building again resets the asset to the version written here (Docs/Cutscene_Outline.md has the plan).
///   Cutscenes > Build Opening (Village): "The Light Goes Out", played on a new game outside Wren's lab. Needs the
///     Village scene open; adds a Cutscene_Opening trigger under _Managers (save the scene afterwards).
///   Dev > Cutscenes > Replay Opening (save): forgets the opening and meeting Wren, so the next Village play shows it.
/// </summary>
public static class CutsceneTool
{
    private const string Folder = "Assets/_Project/Data/Cutscenes";
    private const string OpeningPath = Folder + "/Opening.asset";
    private const string OpeningEvent = "cutscene_opening";
    private const string MetWren = "met_Wren Alder";

    private static readonly Color Cyan = new Color(0.5f, 0.92f, 1f), Dusk = new Color(0.62f, 0.68f, 1f);

    [MenuItem("Tools/Shards of Motion/Cutscenes/Build Opening (Village)")]
    public static void BuildOpening()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != "Village")
        {
            Debug.LogError("Cutscenes: open the Village scene first (the opening plays outside Wren's lab). Nothing was changed.");
            return;
        }
        GameObject wren = GameObject.Find("Wren");
        if (wren == null || wren.GetComponent<NpcTalk>() == null)
            Debug.LogWarning("Cutscenes: no 'Wren' with NpcTalk found in the Village scene: his lines in the opening will be skipped.");

        Cutscene c = LoadOrCreate(OpeningPath);
        c.seenEvent = OpeningEvent;
        c.steps = OpeningSteps();
        EditorUtility.SetDirty(c);
        AssetDatabase.SaveAssets();

        GameObject managers = GameObject.Find("_Managers");
        Transform parent = managers != null ? managers.transform : null;
        GameObject old = GameObject.Find("Cutscene_Opening");
        if (old != null) Undo.DestroyObjectImmediate(old);
        GameObject go = new GameObject("Cutscene_Opening");
        Undo.RegisterCreatedObjectUndo(go, "Add opening cutscene");
        if (parent != null) go.transform.SetParent(parent, false);
        go.AddComponent<CutsceneTrigger>().EditorSetup(c, MetWren, 0f);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeObject = c;
        Debug.Log("Cutscenes: the opening is built (" + OpeningPath + ") with its trigger in the Village scene. Save the scene (Ctrl+S), " +
                  "then Dev > Cutscenes > Replay Opening (save) to see it on the next Play.");
    }

    // "The Light Goes Out" (Docs/Cutscene_Outline.md, scene 1). Points are world units from the lab screen's centre
    // (the floor is at y -4.5; the view is 20 x 11.25 at zoom 1, 10 x 5.6 at zoom 2).
    private static List<Cutscene.Step> OpeningSteps() => new List<Cutscene.Step>
    {
        // Under black: dusk, the camera on the eastern treeline (twice as close), the shard's faint glow, Wren looking east.
        Step(Cutscene.StepType.FadeToBlack, 0f),
        Step(Cutscene.StepType.Letterbox, 0f, flag: true),
        Step(Cutscene.StepType.Dim, 0f, value: 0.55f, color: Dusk),
        Step(Cutscene.StepType.Camera, 0f, point: new Vector2(5.5f, 1.4f), value: 2f),
        Step(Cutscene.StepType.Light, 0f, target: "ShardGlow", point: new Vector2(7.2f, 1.2f), value: 1.3f, count: 6, color: Cyan),
        Step(Cutscene.StepType.Face, 0f, target: "Wren", flag: true),
        Step(Cutscene.StepType.Wait, 0.8f),

        // Wren's hand over black.
        Step(Cutscene.StepType.Caption, 3.4f, text: "The old ones built an engine to keep the forest's heart beating."),
        Step(Cutscene.StepType.Caption, 3.0f, text: "For years I've watched its light grow weaker."),
        Step(Cutscene.StepType.Caption, 2.8f, text: "Tonight, it went out."),
        Step(Cutscene.StepType.ClearCaptions, 0.9f),

        // The treeline at dusk, a slow pan; the glow sputters and dies, its last sparks drift away.
        Step(Cutscene.StepType.Camera, 5f, point: new Vector2(3.8f, 1.0f), value: 2f, wait: false),
        Step(Cutscene.StepType.FadeFromBlack, 1.6f),
        Step(Cutscene.StepType.Wait, 1.0f),
        Step(Cutscene.StepType.Flicker, 1.8f, target: "ShardGlow", flag: true),
        Step(Cutscene.StepType.Sparks, 2.8f, point: new Vector2(7.0f, 1.4f), count: 14, color: Cyan, wait: false),
        Step(Cutscene.StepType.Wait, 2.4f),

        // Cut to the whole screen: Wren staring east, then turning to his two new assistants.
        Step(Cutscene.StepType.CameraHome, 0f),
        Step(Cutscene.StepType.Wait, 1.4f),
        Step(Cutscene.StepType.Face, 0f, target: "Wren", flag: false),
        Step(Cutscene.StepType.Wait, 0.5f),
        Step(Cutscene.StepType.Say, 0f, target: "Wren",
             text: "Did you see that? The light over the forest... it's gone out.\nNever mind that now. You're here, and not a moment too soon!"),
        Step(Cutscene.StepType.Talk, 0f, target: "Wren"), // his first meeting (existing lines)

        // Dusk lifts, bars out, over to the players.
        Step(Cutscene.StepType.Dim, 1.5f, value: 1f, color: Color.white, wait: false),
        Step(Cutscene.StepType.Letterbox, 0.8f, flag: false),
    };

    private static Cutscene.Step Step(Cutscene.StepType type, float duration, string target = "", string text = "", Vector2 point = default,
        float value = 1f, int count = 0, Color? color = null, bool flag = true, bool wait = true)
    {
        return new Cutscene.Step
        {
            type = type, duration = duration, target = target, text = text, point = point, value = value, count = count,
            color = color ?? Color.white, flag = flag, waitUntilDone = wait,
        };
    }

    private static Cutscene LoadOrCreate(string path)
    {
        Cutscene c = AssetDatabase.LoadAssetAtPath<Cutscene>(path);
        if (c != null) return c;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        c = ScriptableObject.CreateInstance<Cutscene>();
        AssetDatabase.CreateAsset(c, path);
        return c;
    }

    // ------------------------------------------------------------------ dev

    [MenuItem("Tools/Shards of Motion/Dev/Cutscenes/Replay Opening (save)")]
    private static void ReplayOpening()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("Dev: stop Play mode first, then reset the opening."); return; }
        SaveSystem.Load();
        int removed = SaveSystem.Data.events == null ? 0 : SaveSystem.Data.events.RemoveAll(e => e == OpeningEvent || e == MetWren);
        SaveSystem.Save();
        Debug.Log($"Dev: opening reset ({removed} saved event(s) removed): it plays the next time the Village starts, and Wren meets you again.");
    }
}

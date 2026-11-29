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
///   Cutscenes > Build Homecoming (Village): "The Light Comes Back", played on arriving at Wren's lab after Region 1
///     (before the credits). Adds a Cutscene_Homecoming trigger.
///   Dev > Cutscenes > Replay Homecoming (save): marks Region 1 complete and forgets the homecoming talks, the credits
///     and the scene, so the next Village play (from the lab) shows it.
///   Cutscenes > Build Heart Wakes (Region 1): "The Heart Wakes", played when the Heart Engine reaches 100 in Room 8
///     part 2 (after its own flash and banner). Adds a Cutscene_HeartWakes trigger.
///   Cutscenes > Build Great Shard (Region 1): "The Great Shard", played when the shard is freed in Room 8 part 3, before
///     the end-of-region cards. Set on the scene's GreatShard (Freed Cutscene).
///   Cutscenes > Build Engine Hall (Region 1): "It Was Never Meant for One", played the first time the players enter
///     Room 8 part 2 (until the engine is awake). Adds a Cutscene_EngineHall trigger.
///   Cutscenes > Build First Part (Region 1): "A Piece of the Machine", played when the save's first machine part is
///     picked up (any room). Adds a Cutscene_FirstPart trigger.
///   Cutscenes > Build Into the Ruins (Region 1): "The Shattered Grounds", a wordless pan across Room 1 the first time
///     the players are there (after its title banner). Adds a Cutscene_IntoTheRuins trigger.
///   Dev > Cutscenes > Play Selected Cutscene (Play mode): plays the Cutscene asset selected in the Project window now,
///     whatever the save says (to review staging without replaying the puzzle).
/// </summary>
public static class CutsceneTool
{
    private const string Folder = "Assets/_Project/Data/Cutscenes";
    private const string OpeningPath = Folder + "/Opening.asset";
    private const string OpeningEvent = "cutscene_opening";
    private const string MetWren = "met_Wren Alder";

    private static readonly Color Cyan = new Color(0.5f, 0.92f, 1f), Dusk = new Color(0.62f, 0.68f, 1f), Morning = new Color(1f, 0.95f, 0.86f);
    private const string HomecomingPath = Folder + "/Homecoming.asset";
    private const string HomecomingEvent = "cutscene_homecoming";
    private const string RegionComplete = "region1_complete";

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

        AddTrigger(scene, "Cutscene_Opening").EditorSetup(c, MetWren, 0f);
        Selection.activeObject = c;
        Debug.Log("Cutscenes: the opening is built (" + OpeningPath + ") with its trigger in the Village scene. Save the scene (Ctrl+S), " +
                  "then Dev > Cutscenes > Replay Opening (save) to see it on the next Play.");
    }

    [MenuItem("Tools/Shards of Motion/Cutscenes/Build Homecoming (Village)")]
    public static void BuildHomecoming()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != "Village")
        {
            Debug.LogError("Cutscenes: open the Village scene first (the homecoming plays outside Wren's lab). Nothing was changed.");
            return;
        }
        foreach (string who in new[] { "Wren", "Bram", "Mira" })
            if (GameObject.Find(who) == null || GameObject.Find(who).GetComponent<NpcTalk>() == null)
                Debug.LogWarning($"Cutscenes: no '{who}' with NpcTalk in the Village scene: their part of the homecoming will be skipped.");

        Cutscene c = LoadOrCreate(HomecomingPath);
        c.seenEvent = HomecomingEvent;
        c.steps = HomecomingSteps();
        EditorUtility.SetDirty(c);
        AssetDatabase.SaveAssets();
        // After Region 1, before Wren's homecoming is heard, and only when arriving at his lab (where the region ends).
        AddTrigger(scene, "Cutscene_Homecoming").EditorSetup(c, "home_Wren Alder", 0f, RegionComplete, "Village_Lab");
        Selection.activeObject = c;
        Debug.Log("Cutscenes: the homecoming is built (" + HomecomingPath + ") with its trigger in the Village scene. Save the scene (Ctrl+S), " +
                  "then Dev > Cutscenes > Replay Homecoming (save) to see it on the next Play.");
    }

    private const string HeartWakesPath = Folder + "/HeartWakes.asset";

    [MenuItem("Tools/Shards of Motion/Cutscenes/Build Heart Wakes (Region 1)")]
    public static void BuildHeartWakes()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != "Region1_ShatteredGrounds")
        {
            Debug.LogError("Cutscenes: open the Region1_ShatteredGrounds scene first (the Heart Engine is in Room 8 part 2). Nothing was changed.");
            return;
        }
        Cutscene c = LoadOrCreate(HeartWakesPath);
        c.seenEvent = "cutscene_heart_wakes";
        c.steps = HeartWakesSteps();
        EditorUtility.SetDirty(c);
        AssetDatabase.SaveAssets();
        // When the engine's awakening is saved, in its hall; 2.5 s later, so its own flash and banner land first.
        AddTrigger(scene, "Cutscene_HeartWakes").EditorSetup(c, "", 2.5f, "", "R1_Room09", "r1_engine_awake");
        Selection.activeObject = c;
        Debug.Log("Cutscenes: The Heart Wakes is built (" + HeartWakesPath + ") with its trigger in the Region 1 scene. Save the scene (Ctrl+S). " +
                  "To review it: Play, select the asset, Dev > Cutscenes > Play Selected Cutscene (Play mode).");
    }

    // "The Heart Wakes" (Docs/Cutscene_Outline.md, scene 5): the flywheel close up as the surge goes through it, then the
    // camera follows the pulse into the next room (R1_Room10), where the Great Shard's glow swells; back to the players.
    private static List<Cutscene.Step> HeartWakesSteps() => new List<Cutscene.Step>
    {
        Step(Cutscene.StepType.Letterbox, 0.6f, flag: true, wait: false),
        Step(Cutscene.StepType.Camera, 0f, point: new Vector2(0f, 0.4f), value: 2f, anchor: "Engine"),
        Step(Cutscene.StepType.Shake, 2.4f, value: 0.08f, wait: false),
        Step(Cutscene.StepType.Light, 0.35f, target: "Surge", point: Vector2.zero, value: 3.2f, count: 9, color: Cyan, anchor: "Engine"),
        Step(Cutscene.StepType.Sparks, 3.5f, point: Vector2.zero, count: 30, color: Cyan, anchor: "Engine", wait: false),
        Step(Cutscene.StepType.Light, 2.2f, target: "Surge", point: Vector2.zero, value: 1.1f, count: 9, color: Cyan, anchor: "Engine", wait: false),
        Step(Cutscene.StepType.Caption, 3.4f, text: "Every push you gave it is still in there, spinning.", flag: false),

        // The whole hall, then follow the pulse into the Great Shard's chamber.
        Step(Cutscene.StepType.CameraHome, 0f),
        Step(Cutscene.StepType.Wait, 1.4f),
        Step(Cutscene.StepType.Caption, 2.6f, text: "And its pulse runs through the roots...", flag: false, wait: false),
        Step(Cutscene.StepType.Camera, 2.8f, point: Vector2.zero, value: 1f, anchor: "R1_Room10"),
        Step(Cutscene.StepType.Light, 1.6f, target: "HeartGlow", point: Vector2.zero, value: 2.4f, count: 8, color: Cyan, anchor: "Great_Shard"),
        Step(Cutscene.StepType.Caption, 3.0f, text: "...all the way to the heart.", flag: false),
        Step(Cutscene.StepType.Caption, 2.6f, text: "Go on. It's waiting for you.", flag: false),
        Step(Cutscene.StepType.ClearCaptions, 0.6f),

        // Back to the players.
        Step(Cutscene.StepType.CameraHome, 2.2f),
        Step(Cutscene.StepType.Letterbox, 0.7f, flag: false),
    };

    private const string GreatShardPath = Folder + "/GreatShard.asset";
    private const string EngineHallPath = Folder + "/EngineHall.asset";
    private const string FirstPartPath = Folder + "/FirstPart.asset";
    private const string IntoTheRuinsPath = Folder + "/IntoTheRuins.asset";

    [MenuItem("Tools/Shards of Motion/Cutscenes/Build Into the Ruins (Region 1)")]
    public static void BuildIntoTheRuins()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != "Region1_ShatteredGrounds")
        {
            Debug.LogError("Cutscenes: open the Region1_ShatteredGrounds scene first (the scene plays in Room 1). Nothing was changed.");
            return;
        }
        foreach (string n in new[] { "Shard_Float", "Shard_Ledge", "Shard_Roof", "Journal_Room01" })
            if (GameObject.Find(n) == null) Debug.LogWarning($"Cutscenes: '{n}' not found in Room 1: its glint will show at the room's centre.");
        Cutscene c = LoadOrCreate(IntoTheRuinsPath);
        c.seenEvent = "cutscene_into_the_ruins";
        c.steps = IntoTheRuinsSteps();
        EditorUtility.SetDirty(c);
        AssetDatabase.SaveAssets();
        // The first time the players are in Room 1, after its title banner (about 3.8 s).
        AddTrigger(scene, "Cutscene_IntoTheRuins").EditorSetup(c, "", 3.8f, entering: "R1_Room01");
        Selection.activeObject = c;
        Debug.Log("Cutscenes: Into the Ruins is built (" + IntoTheRuinsPath + ") with its trigger in the Region 1 scene. SAVE THE SCENE (Ctrl+S). " +
                  "To review it: Play From Room > Room 1, select the asset, Dev > Cutscenes > Play Selected Cutscene (Play mode).");
    }

    // "The Shattered Grounds" (Docs/Cutscene_Outline.md, scene 2), no words: a slow pan right to left across Room 1, each
    // shard glinting as the camera passes (the floating one, the ledge, then high in the roof corner), then down to Wren's
    // journal stone by the entrance, which pulses twice. Room 1: shards at (3.9, 1.1), (0.8, -0.4) and (-8.4, 3.25), the
    // stone at (-8.7, -4.2); at zoom 2 the camera stays within x -5..5, y -2.8..2.8.
    private static List<Cutscene.Step> IntoTheRuinsSteps()
    {
        Color warm = new Color(1f, 0.85f, 0.55f);
        List<Cutscene.Step> steps = new List<Cutscene.Step>
        {
            Step(Cutscene.StepType.Letterbox, 0.6f, flag: true),
            Step(Cutscene.StepType.Camera, 0f, point: new Vector2(4.6f, 0.7f), value: 2f),
            Step(Cutscene.StepType.Camera, 4.2f, point: new Vector2(0.4f, -0.3f), value: 2f, wait: false),
            Step(Cutscene.StepType.Wait, 0.7f),
        };
        steps.AddRange(Glint("Glint_Float", "Shard_Float", Cyan));
        steps.Add(Step(Cutscene.StepType.Wait, 1.6f));
        steps.AddRange(Glint("Glint_Ledge", "Shard_Ledge", Cyan));
        steps.Add(Step(Cutscene.StepType.Wait, 0.6f));
        // Up into the roof corner.
        steps.Add(Step(Cutscene.StepType.Camera, 3f, point: new Vector2(-5f, 2.5f), value: 2f));
        steps.AddRange(Glint("Glint_Roof", "Shard_Roof", Cyan));
        steps.Add(Step(Cutscene.StepType.Wait, 0.5f));
        // Down to the journal stone: it pulses twice.
        steps.Add(Step(Cutscene.StepType.Camera, 2.4f, point: new Vector2(-5f, -2.8f), value: 2f));
        for (int i = 0; i < 2; i++)
        {
            steps.Add(Step(Cutscene.StepType.Light, 0.45f, target: "Stone", point: new Vector2(0f, 0.6f), value: 1.8f, count: 3, color: warm, anchor: "Journal_Room01"));
            steps.Add(Step(Cutscene.StepType.Light, 0.7f, target: "Stone", point: new Vector2(0f, 0.6f), value: 0.2f, count: 3, color: warm, anchor: "Journal_Room01"));
        }
        steps.Add(Step(Cutscene.StepType.Wait, 0.4f));
        steps.Add(Step(Cutscene.StepType.CameraHome, 2f));
        steps.Add(Step(Cutscene.StepType.Letterbox, 0.6f, flag: false));
        return steps;
    }

    // A quick flare of light on an object (up fast, down slower) with a few sparks.
    private static IEnumerable<Cutscene.Step> Glint(string light, string anchor, Color color) => new[]
    {
        Step(Cutscene.StepType.Sparks, 1.2f, point: Vector2.zero, count: 6, color: color, anchor: anchor, wait: false),
        Step(Cutscene.StepType.Light, 0.25f, target: light, point: Vector2.zero, value: 2.2f, count: 2, color: color, anchor: anchor),
        Step(Cutscene.StepType.Light, 0.6f, target: light, point: Vector2.zero, value: 0f, count: 2, color: color, anchor: anchor),
    };
    private const string EngineBlueprint = "Assets/_Project/Art/Engine/Engine_Base.png";
    private static readonly Color Gold = new Color(1f, 0.84f, 0.47f);

    [MenuItem("Tools/Shards of Motion/Cutscenes/Build First Part (Region 1)")]
    public static void BuildFirstPart()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != "Region1_ShatteredGrounds")
        {
            Debug.LogError("Cutscenes: open the Region1_ShatteredGrounds scene first (the machine parts are hidden in its rooms). Nothing was changed.");
            return;
        }
        Sprite blueprint = AssetDatabase.LoadAssetAtPath<Sprite>(EngineBlueprint);
        if (blueprint == null) Debug.LogWarning("Cutscenes: " + EngineBlueprint + " not found: the scene will play without the engine's ghost.");
        Cutscene c = LoadOrCreate(FirstPartPath);
        c.seenEvent = "cutscene_first_part";
        c.steps = FirstPartSteps(blueprint);
        EditorUtility.SetDirty(c);
        AssetDatabase.SaveAssets();
        AddTrigger(scene, "Cutscene_FirstPart").EditorSetup(c, "", 0.3f, firstPart: true);
        Selection.activeObject = c;
        Debug.Log("Cutscenes: A Piece of the Machine is built (" + FirstPartPath + ") with its trigger in the Region 1 scene. SAVE THE SCENE (Ctrl+S). " +
                  "To see it: a save with no machine parts (New Game), then pick up the first one.");
    }

    // "A Piece of the Machine" (Docs/Cutscene_Outline.md, scene 3): time slows; the part (a copy: the real one is gone)
    // rises and spins in gold light while the whole engine's ghost fades in behind it; Wren's note; time back to normal.
    private static List<Cutscene.Step> FirstPartSteps(Sprite blueprint) => new List<Cutscene.Step>
    {
        Step(Cutscene.StepType.Letterbox, 0.4f, flag: true, wait: false),
        Step(Cutscene.StepType.SlowMotion, 0f, value: 0.25f),
        Step(Cutscene.StepType.Camera, 0f, point: new Vector2(0f, 0.6f), value: 2f, anchor: "{context}"),
        new Cutscene.Step
        {
            type = Cutscene.StepType.Sprite, duration = 4.4f, sprite = blueprint, anchor = "{context}", point = new Vector2(0f, 1.1f),
            value = 0.7f, color = new Color(0.62f, 0.95f, 1f, 0.32f), flag = false, count = 1, waitUntilDone = false,
        },
        Step(Cutscene.StepType.Sprite, 4.4f, target: "{context}", point: new Vector2(0f, 0.2f), value: 1.6f, flag: true, anchor: "{context}", wait: false),
        Step(Cutscene.StepType.Light, 0.6f, target: "PartGlow", point: new Vector2(0f, 0.6f), value: 2f, count: 4, color: Gold, anchor: "{context}"),
        Step(Cutscene.StepType.Sparks, 2.2f, point: new Vector2(0f, 0.6f), count: 12, color: Gold, anchor: "{context}", wait: false),
        Step(Cutscene.StepType.Wait, 1.2f),
        Step(Cutscene.StepType.Caption, 3.6f, text: "One of the engine's parts! Two more, and we'll know what it does. – W.", flag: false),
        Step(Cutscene.StepType.Light, 0.6f, target: "PartGlow", point: new Vector2(0f, 0.6f), value: 0f, count: 4, color: Gold, anchor: "{context}", wait: false),
        Step(Cutscene.StepType.ClearCaptions, 0.5f),
        Step(Cutscene.StepType.SlowMotion, 0f, value: 1f),
        Step(Cutscene.StepType.CameraHome, 0f),
        Step(Cutscene.StepType.Letterbox, 0.5f, flag: false),
    };

    [MenuItem("Tools/Shards of Motion/Cutscenes/Build Engine Hall (Region 1)")]
    public static void BuildEngineHall()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != "Region1_ShatteredGrounds")
        {
            Debug.LogError("Cutscenes: open the Region1_ShatteredGrounds scene first (the engine hall is Room 8 part 2). Nothing was changed.");
            return;
        }
        Cutscene c = LoadOrCreate(EngineHallPath);
        c.seenEvent = "cutscene_engine_hall";
        c.steps = EngineHallSteps();
        EditorUtility.SetDirty(c);
        AssetDatabase.SaveAssets();
        // The first time the players arrive in the hall, while the engine still sleeps.
        AddTrigger(scene, "Cutscene_EngineHall").EditorSetup(c, "r1_engine_awake", 0.4f, entering: "R1_Room09");
        Selection.activeObject = c;
        Debug.Log("Cutscenes: The Engine Hall is built (" + EngineHallPath + ") with its trigger in the Region 1 scene. SAVE THE SCENE (Ctrl+S). " +
                  "To review it: Play From Room > Room 8 part 2, select the asset, Dev > Cutscenes > Play Selected Cutscene (Play mode).");
    }

    // "It Was Never Meant for One" (Docs/Cutscene_Outline.md, scene 4). Room 8 part 2: floor y -4.5, the entrance
    // landing on the left at about y -1.1, the engine at x 3.5, the hall lamps at y 4.1, the far wall (and Room 10) at
    // the right. At zoom 2 the camera stays inside the hall between x -5..5 and y -2.8..2.8.
    private static List<Cutscene.Step> EngineHallSteps() => new List<Cutscene.Step>
    {
        Step(Cutscene.StepType.Letterbox, 0.6f, flag: true),
        Step(Cutscene.StepType.Wait, 0.6f),

        // From the landing along the hall to the cold flywheel.
        Step(Cutscene.StepType.Camera, 0f, point: new Vector2(-5f, -1.2f), value: 2f),
        Step(Cutscene.StepType.Camera, 5f, point: new Vector2(0f, 0.3f), value: 2f, anchor: "Engine", wait: false),
        Step(Cutscene.StepType.Caption, 2.6f, text: "The Heart Engine sleeps in this hall.", flag: false),
        Step(Cutscene.StepType.Caption, 3.6f, text: "I tried alone, years ago, and I couldn't move the cart an inch.", flag: false),

        // Up to the dark lamps, then toward the far wall, where the Great Shard's light beats faintly through the cracks.
        Step(Cutscene.StepType.Camera, 2.4f, point: new Vector2(3.5f, 2.8f), value: 2f),
        Step(Cutscene.StepType.Camera, 2.6f, point: new Vector2(5f, 0.6f), value: 2f, wait: false),
        Step(Cutscene.StepType.Light, 0.7f, target: "Heartbeat", point: new Vector2(9.7f, 0.5f), value: 0.9f, count: 4, color: Cyan),
        Step(Cutscene.StepType.Light, 0.8f, target: "Heartbeat", point: new Vector2(9.7f, 0.5f), value: 0.15f, count: 4, color: Cyan),
        Step(Cutscene.StepType.Light, 0.6f, target: "Heartbeat", point: new Vector2(9.7f, 0.5f), value: 1.1f, count: 4, color: Cyan),
        Step(Cutscene.StepType.Caption, 3f, text: "It was never meant for one.", flag: false, wait: false),
        Step(Cutscene.StepType.Light, 1.1f, target: "Heartbeat", point: new Vector2(9.7f, 0.5f), value: 0.1f, count: 4, color: Cyan),
        Step(Cutscene.StepType.Wait, 1.6f),
        Step(Cutscene.StepType.ClearCaptions, 0.6f),

        // Back to the two of you.
        Step(Cutscene.StepType.CameraHome, 2.2f),
        Step(Cutscene.StepType.Letterbox, 0.7f, flag: false),
    };

    [MenuItem("Tools/Shards of Motion/Cutscenes/Build Great Shard (Region 1)")]
    public static void BuildGreatShard()
    {
        Scene scene = SceneManager.GetActiveScene();
        GreatShard shard = Object.FindFirstObjectByType<GreatShard>(FindObjectsInactive.Include);
        if (scene.name != "Region1_ShatteredGrounds" || shard == null)
        {
            Debug.LogError("Cutscenes: open the Region1_ShatteredGrounds scene first (the Great Shard is in Room 8 part 3). Nothing was changed.");
            return;
        }
        Cutscene c = LoadOrCreate(GreatShardPath);
        c.seenEvent = "cutscene_great_shard";
        c.steps = GreatShardSteps();
        EditorUtility.SetDirty(c);
        AssetDatabase.SaveAssets();

        Undo.RecordObject(shard, "Set the Great Shard's cutscene");
        shard.EditorSetupCutscene(c);
        PrefabUtility.RecordPrefabInstancePropertyModifications(shard); // the shard sits in the R1_Room10 prefab: kept as a scene override
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeObject = c;
        Debug.Log("Cutscenes: The Great Shard is built (" + GreatShardPath + ") and set on the scene's Great Shard. Save the scene (Ctrl+S). " +
                  "To review it: Play From Room > Room 8 part 3, select the asset, Dev > Cutscenes > Play Selected Cutscene (Play mode).");
    }

    // "The Great Shard" (Docs/Cutscene_Outline.md, scene 6): close on the rising shard as its light swells and shards rise
    // like pollen; a white flash cuts to the whole chamber, the two of them in the light; the light settles and the
    // end-of-region cards' night falls over it.
    private static List<Cutscene.Step> GreatShardSteps() => new List<Cutscene.Step>
    {
        Step(Cutscene.StepType.Letterbox, 0.5f, flag: true, wait: false),
        Step(Cutscene.StepType.Camera, 0f, point: new Vector2(0f, 0.8f), value: 2f, anchor: "Great_Shard"),
        Step(Cutscene.StepType.Light, 0.8f, target: "Heal", point: Vector2.zero, value: 3f, count: 7, color: new Color(0.82f, 0.98f, 1f), anchor: "Great_Shard", wait: false),
        Step(Cutscene.StepType.Shake, 1.6f, value: 0.05f, wait: false),
        Step(Cutscene.StepType.Sparks, 5f, point: new Vector2(0f, -2.2f), count: 26, color: Cyan, flag: false, anchor: "Great_Shard", wait: false),
        Step(Cutscene.StepType.Caption, 3f, text: "The Great Shard is free.", flag: false),

        // A white flash; at its peak, cut to the whole chamber.
        Step(Cutscene.StepType.Flash, 1.4f, value: 0.9f, color: Color.white, wait: false),
        Step(Cutscene.StepType.Wait, 0.45f),
        Step(Cutscene.StepType.CameraHome, 0f),
        Step(Cutscene.StepType.Sparks, 4.5f, point: new Vector2(0f, -3.2f), count: 34, color: Cyan, flag: false, anchor: "Great_Shard", wait: false),
        Step(Cutscene.StepType.Wait, 1.0f),
        Step(Cutscene.StepType.Caption, 3.2f, text: "Its light reaches all the way to Alderbrook.", flag: false),

        // The light settles before the night of the end-of-region cards falls.
        Step(Cutscene.StepType.Light, 1.2f, target: "Heal", point: Vector2.zero, value: 0f, count: 7, color: new Color(0.82f, 0.98f, 1f), anchor: "Great_Shard", wait: false),
        Step(Cutscene.StepType.ClearCaptions, 0.8f),
        Step(Cutscene.StepType.Wait, 0.5f),
    };

    [MenuItem("Tools/Shards of Motion/Dev/Cutscenes/Play Selected Cutscene (Play mode)")]
    private static void PlaySelected()
    {
        if (!EditorApplication.isPlaying) { Debug.LogWarning("Dev: enter Play mode first, then select a Cutscene asset and play it."); return; }
        if (!(Selection.activeObject is Cutscene c)) { Debug.LogWarning("Dev: select a Cutscene asset (Assets/_Project/Data/Cutscenes) first."); return; }
        if (!CutscenePlayer.Play(c)) Debug.LogWarning("Dev: a cutscene is already playing.");
    }

    private static CutsceneTrigger AddTrigger(Scene scene, string name)
    {
        GameObject managers = GameObject.Find("_Managers");
        GameObject old = GameObject.Find(name);
        if (old != null) Undo.DestroyObjectImmediate(old);
        GameObject go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Add cutscene trigger");
        if (managers != null) go.transform.SetParent(managers.transform, false);
        EditorSceneManager.MarkSceneDirty(scene);
        return go.AddComponent<CutsceneTrigger>();
    }

    // "The Light Comes Back" (Docs/Cutscene_Outline.md, scene 7): the opening's shot of the eastern treeline, now in
    // morning light, the shard shining and shards drifting up alive; Bram and Mira have come to the lab; Wren's homecoming,
    // one line each from Bram and Mira, then the credits. Villagers stand on the floor at y -3.75 (feet at -4.5).
    private static List<Cutscene.Step> HomecomingSteps() => new List<Cutscene.Step>
    {
        // Under black: morning light, the same close-up as the opening, everyone at the lab looking east.
        Step(Cutscene.StepType.FadeToBlack, 0f),
        Step(Cutscene.StepType.Letterbox, 0f, flag: true),
        Step(Cutscene.StepType.Dim, 0f, value: 1.05f, color: Morning),
        Step(Cutscene.StepType.Camera, 0f, point: new Vector2(5.5f, 1.4f), value: 2f),
        Step(Cutscene.StepType.Light, 0f, target: "ShardGlow", point: new Vector2(7.2f, 1.2f), value: 0f, count: 7, color: Cyan),
        Step(Cutscene.StepType.Place, 0f, target: "Mira", point: new Vector2(1.9f, -3.75f), flag: true),
        Step(Cutscene.StepType.Place, 0f, target: "Bram", point: new Vector2(3.1f, -3.75f), flag: true),
        Step(Cutscene.StepType.Face, 0f, target: "Wren", flag: true),
        Step(Cutscene.StepType.Wait, 0.6f),
        Step(Cutscene.StepType.Caption, 2.6f, text: "The next morning..."),
        Step(Cutscene.StepType.ClearCaptions, 0.8f),

        // The treeline again: the light swells and holds, shards rise from the forest, alive this time.
        Step(Cutscene.StepType.Camera, 6f, point: new Vector2(3.8f, 1.0f), value: 2f, wait: false),
        Step(Cutscene.StepType.FadeFromBlack, 1.6f, wait: false),
        Step(Cutscene.StepType.Light, 2.6f, target: "ShardGlow", point: new Vector2(7.2f, 1.2f), value: 1.7f, count: 7, color: Cyan),
        Step(Cutscene.StepType.Sparks, 4.5f, point: new Vector2(7.0f, 1.0f), count: 24, color: Cyan, wait: false),
        Step(Cutscene.StepType.Wait, 3.4f),

        // Wide: Wren, Mira and Bram watching the light; then they turn to the two of you, one by one.
        Step(Cutscene.StepType.CameraHome, 0f),
        Step(Cutscene.StepType.Wait, 1.6f),
        Step(Cutscene.StepType.Face, 0f, target: "Wren", flag: false),
        Step(Cutscene.StepType.Wait, 0.35f),
        Step(Cutscene.StepType.Face, 0f, target: "Mira", flag: false),
        Step(Cutscene.StepType.Wait, 0.3f),
        Step(Cutscene.StepType.Face, 0f, target: "Bram", flag: false),
        Step(Cutscene.StepType.Wait, 0.5f),

        // Their words (existing homecoming lines): Wren's all, one each from Mira and Bram (they say the rest when talked to).
        Step(Cutscene.StepType.Homecoming, 0f, target: "Wren"),
        Step(Cutscene.StepType.Homecoming, 0f, target: "Mira", count: 1),
        Step(Cutscene.StepType.Homecoming, 0f, target: "Bram", count: 1),
        Step(Cutscene.StepType.Wait, 0.4f),

        // Wren's homecoming is heard: the credits start (night falls over the screen), and the scene ends under it.
        Step(Cutscene.StepType.HomecomingDone, 0f, target: "Wren"),
        Step(Cutscene.StepType.Letterbox, 0.6f, flag: false, wait: false),
        Step(Cutscene.StepType.Wait, 1.7f),
    };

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
        float value = 1f, int count = 0, Color? color = null, bool flag = true, bool wait = true, string anchor = "")
    {
        return new Cutscene.Step
        {
            type = type, duration = duration, target = target, text = text, point = point, value = value, count = count,
            color = color ?? Color.white, flag = flag, waitUntilDone = wait, anchor = anchor,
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

    [MenuItem("Tools/Shards of Motion/Dev/Cutscenes/Replay Homecoming (save)")]
    private static void ReplayHomecoming()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("Dev: stop Play mode first, then reset the homecoming."); return; }
        SaveSystem.Load();
        if (SaveSystem.Data.events == null) SaveSystem.Data.events = new List<string>();
        int removed = SaveSystem.Data.events.RemoveAll(e => e == HomecomingEvent || e.StartsWith("home_") || e == CreditsRoll.SeenEvent);
        if (!SaveSystem.Data.events.Contains(RegionComplete)) SaveSystem.Data.events.Add(RegionComplete);
        if (!SaveSystem.Data.events.Contains(MetWren)) SaveSystem.Data.events.Add(MetWren); // past the opening
        SaveSystem.Save();
        Debug.Log($"Dev: homecoming reset ({removed} saved event(s) removed, Region 1 marked complete). Play the Village scene: " +
                  "it starts at Wren's lab, where the homecoming plays.");
    }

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

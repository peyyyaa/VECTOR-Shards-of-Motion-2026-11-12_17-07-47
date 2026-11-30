using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A short story scene, as a list of steps played in order by CutscenePlayer (started by a CutsceneTrigger).
/// Each step does one thing and waits until it's done (Wait Until Done) or lets the next step start at once:
///   Wait          - pause for Duration seconds.
///   FadeToBlack / FadeFromBlack - the whole screen to or from black over Duration.
///   Caption       - a handwritten line (Wren's hand, Caveat), shown for Duration. Flag on: in the middle (over the
///                   black), lines stacking down until ClearCaptions. Flag off: a subtitle low on the screen over the
///                   scene, replacing the previous one.
///   ClearCaptions - fade the captions away over Duration.
///   Letterbox     - black bars in (Flag on) or out (Flag off) over Duration.
///   Camera        - move the camera to Point (world units from the current room's centre) over Duration (0 = cut),
///                   at Zoom x (1 = the normal view, 2 = twice as close; whole numbers keep the pixel art crisp).
///   CameraHome    - back to the room's normal view, over Duration (0 = cut).
///   Shake         - camera shake for Duration at strength Value (world units).
///   Light         - a soft 2D light called Target at Point (from the room's centre): Color, radius Count (units),
///                   brightening to Value over Duration. Made the first time a step names it.
///   Flicker       - the light called Target sputters for Duration, then goes out (Flag on: removed).
///   Sparks        - Count small motes of Color from around Point for Duration, then fading. Flag on: drifting up and
///                   away to the side (sparks); Flag off: rising straight up from a wide area (like pollen).
///   Flash         - a full-screen flash of Color, up to Value (0..1) and back down, over Duration.
///   Sprite        - shows art at Point for Duration (fading in and out), Value x its size, tinted Color: the Sprite
///                   set on the step, else a copy of the sprite of the object called Target ("{context}": what the
///                   trigger handed over, e.g. the machine part just picked up). Flag on: it rises and slowly spins.
///                   Count 1: behind the scene (on the sky layer); 0: in front.
///   SlowMotion    - the game's time to Value x normal (players are still anyway); back to normal when the scene ends.
///   Sound         - plays the sound effect named in Text (SfxLibrary), Value x its volume.
/// Flicker, Flash and Shake also make their own sound (flicker, flash, rumble).
///   Dim           - the scene's Global Light 2D to Value x its normal brightness, tinted Color, over Duration
///                   (Value 1 + white = back to normal).
///   Face          - turn the character called Target to face right (Flag on) or left (Flag off).
///   Say           - the villager called Target (with NpcTalk) says Text (one line per line of Text) in the dialogue
///                   box; waits until the players have read it.
///   Talk          - the villager called Target starts their own conversation (e.g. Wren's first meeting); waits until
///                   it's over.
///   Place         - put the character called Target at Point (from the room's centre), facing right (Flag on) or left.
///                   Put back where they were when the scene ends.
///   Homecoming    - the villager called Target says their own homecoming lines (Count > 0: only the first Count lines).
///   HomecomingDone - the villager called Target's homecoming counts as heard (Wren's then starts the credits).
/// Points: world units from the current room's centre, or from the object named in Anchor (e.g. "Engine", "Great_Shard",
/// "R1_Room10"; searched in the current room first) when it is set. "{context}" is what the trigger handed over.
/// Close-ups (Camera at Zoom above 1) stay inside the current room.
/// Everything a scene changes (camera, zoom, lights, global light, letterbox) is put back when it ends or is skipped.
/// </summary>
[CreateAssetMenu(menuName = "Shards of Motion/Cutscene", fileName = "Cutscene")]
public class Cutscene : ScriptableObject
{
    public enum StepType
    {
        Wait, FadeToBlack, FadeFromBlack, Caption, ClearCaptions, Letterbox, Camera, CameraHome, Shake,
        Light, Flicker, Sparks, Dim, Face, Say, Talk, Place, Homecoming, HomecomingDone, Flash, Sprite, SlowMotion, Sound,
    }

    [Serializable]
    public class Step
    {
        public StepType type = StepType.Wait;
        [Tooltip("Seconds the step takes (0 = at once).")]
        [Min(0f)] public float duration = 1f;
        [Tooltip("Off: the next step starts at the same time (e.g. a camera move under a caption).")]
        public bool waitUntilDone = true;
        [Tooltip("A character or light name (Face, Say, Talk, Light, Flicker).")]
        public string target = "";
        [TextArea(1, 4)] public string text = "";
        [Tooltip("World units from the current room's centre, or from Anchor (Camera, Light, Sparks, Place).")]
        public Vector2 point;
        [Tooltip("Optional: the object Point is measured from (searched in the current room first). Empty = the room's centre.")]
        public string anchor = "";
        [Tooltip("Camera: zoom (1 = normal, 2 = twice as close). Light: target brightness. Dim: brightness factor. Shake: strength.")]
        public float value = 1f;
        [Tooltip("Light: radius in units. Sparks: how many. Homecoming: how many lines (0 = all).")]
        public int count = 0;
        public Color color = Color.white;
        [Tooltip("Sprite: the art to show (empty = a copy of Target's sprite).")]
        public Sprite sprite;
        [Tooltip("Letterbox: in. Face: face right. Flicker: remove the light afterwards. Caption: in the middle (off: a subtitle). Sparks: drift (off: rise).")]
        public bool flag = true;
    }

    [Tooltip("Saved once the scene has played (or been skipped), so it plays once per save.")]
    public string seenEvent = "cutscene_scene";
    public List<Step> steps = new List<Step>();
}

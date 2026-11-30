using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Which music plays where (Assets/_Project/Resources/Audio/MusicLibrary.asset, set up by Tools > Shards of Motion >
/// Audio > Build Sound Effects). One entry per scene by name (Title, Village, Region1_ShatteredGrounds); an entry with Rooms
/// set plays only in those rooms of its scene (e.g. the finale's rooms) and wins over the scene's own entry there.
/// Ambience: a looping sound under the music (wind, dripping water) and occasional calls (birds), by sound id.
/// Credits: the track while the credits roll. An empty Clip = silence there. The same clip in two places keeps playing
/// across the change (no restart). MusicPlayer does the rest.
/// Tracks: "The Shimmering Expanse" by Michael Barker (juanjo_sound), bought by the team; credited in CreditsRoll.
/// </summary>
[CreateAssetMenu(menuName = "Shards of Motion/Music Library")]
public class MusicLibrary : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public string scene;
        [Tooltip("Optional: only in these rooms (object names, e.g. R1_Room10). Empty = the whole scene.")]
        public string[] rooms = new string[0];
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 0.8f;
        [Tooltip("A looping sound id (SfxLibrary) under the music, e.g. amb_forest. Empty = none. Follows the Sound volume.")]
        public string ambience = "";
        [Tooltip("A sound id played now and then at a random spot on screen, e.g. bird. Empty = none.")]
        public string calls = "";
        [Tooltip("Seconds between calls (random in this range).")]
        public Vector2 callInterval = new Vector2(6f, 16f);
    }

    public List<Entry> entries = new List<Entry>();
    [Header("Credits")]
    public AudioClip credits;
    [Range(0f, 1f)] public float creditsVolume = 0.8f;

    /// <summary>The entry for this scene and room: one listing the room first, else the scene's own (no rooms).</summary>
    public Entry Find(string scene, string room)
    {
        Entry sceneWide = null;
        foreach (Entry e in entries)
        {
            if (e == null || e.scene != scene) continue;
            if (e.rooms != null && e.rooms.Length > 0)
            {
                if (!string.IsNullOrEmpty(room) && Array.IndexOf(e.rooms, room) >= 0) return e;
            }
            else if (sceneWide == null) sceneWide = e;
        }
        return sceneWide;
    }
}

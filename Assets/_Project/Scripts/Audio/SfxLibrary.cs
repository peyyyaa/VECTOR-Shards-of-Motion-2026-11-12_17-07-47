using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Every sound effect by name (Assets/_Project/Resources/Audio/SfxLibrary.asset, built by Tools > Shards of Motion >
/// Audio > Build Sound Effects, which also makes the clips). Gameplay asks Sfx.Play("jump"); this says which clips (one
/// is picked at random each time: footsteps and thuds have several takes), how loud
/// (Volume, before the player's Sound setting), how much the pitch may vary between plays (so repeats don't sound
/// robotic) and how soon the same sound may play again. Tweak volumes here freely; rebuilding resets them.
/// </summary>
[CreateAssetMenu(menuName = "Shards of Motion/Sfx Library")]
public class SfxLibrary : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public string id;
        public List<AudioClip> clips = new List<AudioClip>();
        [Range(0f, 1.5f)] public float volume = 1f;
        [Tooltip("Random pitch change, e.g. 0.08 = up to 8% higher or lower.")]
        [Range(0f, 0.5f)] public float pitchVariance;
        [Tooltip("Seconds before the same sound can play again (0 = any time).")]
        [Min(0f)] public float cooldown = 0.03f;
    }

    public List<Entry> entries = new List<Entry>();

    private Dictionary<string, Entry> byId;

    public Entry Find(string id)
    {
        if (byId == null || byId.Count != entries.Count)
        {
            byId = new Dictionary<string, Entry>();
            foreach (Entry e in entries) if (e != null && !string.IsNullOrEmpty(e.id)) byId[e.id] = e;
        }
        return byId.TryGetValue(id, out Entry found) ? found : null;
    }
}

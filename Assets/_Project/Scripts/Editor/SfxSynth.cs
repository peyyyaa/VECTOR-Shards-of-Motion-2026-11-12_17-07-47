using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > Shards of Motion > Audio > Build Sound Effects: builds Resources/Audio/SfxLibrary.asset (name -> clips, volume,
/// pitch variance) that Sfx plays from.
///   RECORDINGS FIRST: a sound with recordings in Assets/_Project/Audio/SFX/Recorded (<id>.wav or <id>_1.wav, _2...: real
///   foley from the "400+ Sounds Pack" by Chequered Ink, CC0, picked, levelled and looped by the team's import) uses them.
///   Every other sound is synthesised in code below and written to Assets/_Project/Audio/SFX (wading, wet steps, the acid
///   hiss, the chain, the engine's surge, the Great Shard's chord...). A recorded id the synth doesn't know is still listed.
/// It also sets up Resources/Audio/MusicLibrary.asset from Assets/_Project/Audio/Music (SetUpMusic: which track where).
///
/// The sounds are modelled on the materials they come from, not beeps:
///   wood   - a few short, low resonances (modes) and a click: crates, planks, the pressure plates' slabs, levers, UI ticks;
///   stone  - many very short, gritty resonances: floors, rubble, the stone doors;
///   metal  - long, ringing, inharmonic resonances: the engine, the hammer, a machine part;
///   crystal/bell - clear, long resonances: shards, the Great Shard, the shrines;
///   air, cloth, paper - filtered noise (whooshes, gusts, rustles); friction - noise in grains (scrapes, creaks).
/// Footsteps and impacts come in several takes (variants) so repeats never sound the same. Loops are crossfaded so they
/// repeat seamlessly. Re-runnable: rebuilding resets the sounds and the library's volumes to what is written here.
/// </summary>
public static class SfxSynth
{
    private const int Rate = 22050;
    private const string SfxFolder = "Assets/_Project/Audio/SFX";
    private const string LibraryPath = "Assets/_Project/Resources/Audio/SfxLibrary.asset";
    private const string MusicPath = "Assets/_Project/Resources/Audio/MusicLibrary.asset";
    private const string RecordedFolder = "Assets/_Project/Audio/SFX/Recorded";
    private const string MusicFolder = "Assets/_Project/Audio/Music";

    private enum Wave { Sine, Noise, Clicks, Grains }
    private enum Filter { None, Low, Band, High }

    // One layer of a sound. Sine: F0 -> F1 Hz. Clicks: a train of impulses at F0 -> F1 per second (creaks). Grains: noise
    // switched on and off in random short bursts (Density 0..1: crunch, rustle, scrape). Envelope: Attack, then an
    // exponential decay with time constant Tau (0 = sustained). Filter: cutoff / centre sweeping Fc0 -> Fc1, resonance Q.
    private struct Voice
    {
        public Wave wave;
        public float f0, f1, t0, dur, vol, attack, tau;
        public Filter filter;
        public float fc0, fc1, q, tremolo, tremoloRate, density;
    }

    private static Voice Tone(float f0, float f1, float t0, float dur, float vol, float tau, float attack = 0.002f)
        => new Voice { wave = Wave.Sine, f0 = f0, f1 = f1, t0 = t0, dur = dur, vol = vol, tau = tau, attack = attack, q = 0.7f };

    private static Voice Noise(float t0, float dur, float vol, float tau, Filter filter, float fc0, float fc1, float q = 0.8f, float attack = 0.002f,
        Wave wave = Wave.Noise, float density = 0.3f, float tremolo = 0f, float tremoloRate = 0f)
        => new Voice { wave = wave, t0 = t0, dur = dur, vol = vol, tau = tau, filter = filter, fc0 = fc0, fc1 = fc1, q = q, attack = attack,
                       density = density, tremolo = tremolo, tremoloRate = tremoloRate };

    private static Voice Creak(float t0, float dur, float vol, float rate0, float rate1, float fc, float q = 6f)
        => new Voice { wave = Wave.Clicks, f0 = rate0, f1 = rate1, t0 = t0, dur = dur, vol = vol, tau = 0f, attack = 0.02f,
                       filter = Filter.Band, fc0 = fc, fc1 = fc, q = q };

    // ------------------------------------------------------------------ materials

    private static IEnumerable<Voice> Modes(float t0, float f, float amp, float[] ratios, float[] gains, float[] taus, float tauScale = 1f)
    {
        for (int i = 0; i < ratios.Length; i++)
            yield return Tone(f * ratios[i], f * ratios[i], t0, Mathf.Min(1.5f, taus[i] * tauScale * 6f), amp * gains[i], taus[i] * tauScale);
    }

    // ---- Noise-only pieces (no pitch at all: footsteps and thuds built from these can't turn into "beep boop")

    // The tiny snap of a heel or an edge striking: a few milliseconds of bright noise.
    private static Voice Click(float t0, float amp) => Noise(t0, 0.008f, amp, 0.002f, Filter.High, 2000, 2000, 0.7f, 0.0005f);

    // The weight landing: low-passed noise, a soft "thd" rather than a tone.
    private static Voice Thump(float t0, float amp, float cutoff = 250f, float tau = 0.035f)
        => Noise(t0, tau * 5f, amp, tau, Filter.Low, cutoff, cutoff * 0.7f, 0.7f, 0.001f);

    // A knock on wood: a few short modes, a click, a little body.
    private static IEnumerable<Voice> Wood(float t0, float f, float amp, float tauScale = 1f)
    {
        foreach (Voice v in Modes(t0, f, amp, new[] { 1f, 2.32f, 4.25f, 6.3f }, new[] { 1f, 0.45f, 0.25f, 0.12f }, new[] { 0.07f, 0.04f, 0.025f, 0.015f }, tauScale))
            yield return v;
        yield return Noise(t0, 0.02f, amp * 0.5f, 0.006f, Filter.Band, 2600, 2600, 1f);
        yield return Tone(f * 0.5f, f * 0.45f, t0, 0.12f, amp * 0.5f, 0.035f * tauScale);
    }

    // A knock on stone: dense, very short modes and grit.
    private static IEnumerable<Voice> Stone(float t0, float f, float amp)
    {
        foreach (Voice v in Modes(t0, f, amp * 0.7f, new[] { 1f, 1.47f, 2.09f, 2.56f, 3.6f }, new[] { 1f, 0.8f, 0.6f, 0.4f, 0.3f }, new[] { 0.03f, 0.022f, 0.018f, 0.014f, 0.01f }))
            yield return v;
        yield return Noise(t0, 0.06f, amp, 0.018f, Filter.Band, 2200, 1800, 0.9f, wave: Wave.Grains, density: 0.55f);
        yield return Tone(85, 60, t0, 0.1f, amp * 0.6f, 0.03f);
    }

    // A strike on metal: long, ringing, inharmonic.
    private static IEnumerable<Voice> Metal(float t0, float f, float amp, float tauScale = 1f)
    {
        foreach (Voice v in Modes(t0, f, amp, new[] { 1f, 2.76f, 5.4f, 8.93f }, new[] { 1f, 0.6f, 0.35f, 0.2f }, new[] { 0.5f, 0.32f, 0.2f, 0.12f }, tauScale))
            yield return v;
        yield return Noise(t0, 0.015f, amp * 0.6f, 0.004f, Filter.High, 3000, 3000);
    }

    // A glass / crystal bell: clear partials, gentle attack.
    private static IEnumerable<Voice> Bell(float t0, float f, float amp, float tau = 0.6f)
        => Modes(t0, f, amp, new[] { 1f, 2f, 3.01f, 4.17f, 5.43f }, new[] { 1f, 0.35f, 0.2f, 0.12f, 0.06f }, new[] { tau, tau * 0.7f, tau * 0.5f, tau * 0.35f, tau * 0.25f });

    // A marimba bar (tuned wood): the jingles.
    private static IEnumerable<Voice> Marimba(float t0, float f, float amp)
        => Modes(t0, f, amp, new[] { 1f, 3.93f, 9.2f }, new[] { 1f, 0.25f, 0.08f }, new[] { 0.32f, 0.06f, 0.02f });

    // ------------------------------------------------------------------ the sounds

    private class Sound
    {
        public string id;
        public Func<System.Random, IEnumerable<Voice>> make;
        public int variants = 1;
        public float volume = 1f, pitchVariance, cooldown = 0.03f;
        public float loopLength; // > 0: a seamless loop of this many seconds
    }

    private static Sound S(string id, float volume, float pitchVariance, Func<System.Random, IEnumerable<Voice>> make, int variants = 1, float cooldown = 0.03f)
        => new Sound { id = id, volume = volume, pitchVariance = pitchVariance, make = make, variants = variants, cooldown = cooldown };

    private static float Rnd(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

    private static List<Sound> AllSounds() => new List<Sound>
    {
        // ---- Footsteps: noise only (a heel click, a muffled thud, the surface's texture), four takes each. No tones, so the
        //      takes can't make a melody. Sfx picks the surface under the player.
        S("step_stone", 0.34f, 0.05f, r => new[]
        {
            Click(0, 0.5f),
            Thump(0, 0.7f, 300, 0.03f),
            Noise(0, 0.05f, 0.6f, 0.015f, Filter.Band, Rnd(r, 2500, 3500), 2500, 0.8f, 0.001f, Wave.Grains, 0.7f), // grit
            Noise(0.005f, 0.04f, 0.4f, 0.012f, Filter.Band, 1200, 1100, 0.5f, 0.002f),                            // the scuff
        }, 4, 0.05f),
        S("step_grass", 0.32f, 0.05f, r => new[]
        {
            Thump(0, 0.4f, 200, 0.025f),
            Noise(0, 0.1f, 0.9f, 0.03f, Filter.Band, Rnd(r, 3600, 4400), 3500, 0.5f, 0.004f, Wave.Grains, 0.9f),   // blades crushed
            Noise(0, 0.08f, 0.6f, 0.025f, Filter.Band, 2000, 1800, 0.6f, 0.004f, Wave.Grains, 0.85f),
            Noise(0.01f, 0.06f, 0.3f, 0.02f, Filter.High, 6000, 6000, 0.7f, 0.004f, Wave.Grains, 0.8f),
        }, 4, 0.05f),
        S("step_wood", 0.34f, 0.05f, r => new[]
        {
            Click(0, 0.6f),
            Noise(0, 0.1f, 0.8f, 0.03f, Filter.Band, Rnd(r, 420, 500), 450, 3f, 0.001f),   // the hollow of the plank (noise, not a tone)
            Noise(0, 0.05f, 0.4f, 0.015f, Filter.Band, 900, 900, 2f, 0.001f),
            Thump(0, 0.5f, 250, 0.03f),
        }, 4, 0.05f),
        S("step_gravel", 0.34f, 0.06f, r => new[]
        {
            Noise(0, 0.15f, 1f, 0.045f, Filter.Band, Rnd(r, 1700, 2100), 1800, 0.5f, 0.003f, Wave.Grains, 1f),     // stones shifting
            Noise(0, 0.12f, 0.7f, 0.035f, Filter.Band, 3500, 3200, 0.6f, 0.003f, Wave.Grains, 0.95f),
            Noise(0, 0.08f, 0.3f, 0.025f, Filter.High, 6000, 6000, 0.7f, 0.003f, Wave.Grains, 0.9f),
            Thump(0, 0.4f, 250, 0.03f),
        }, 4, 0.05f),
        S("step_wet", 0.34f, 0.05f, r => new[]
        {
            Click(0, 0.4f),
            Noise(0, 0.1f, 0.8f, 0.03f, Filter.Band, Rnd(r, 900, 1100), 900, 1.2f, 0.001f),                       // the slap
            Noise(0.01f, 0.08f, 0.4f, 0.025f, Filter.Band, 3000, 3000, 0.7f, 0.002f, Wave.Grains, 0.7f),         // spatter
            Thump(0, 0.4f, 250, 0.03f),
        }, 4, 0.05f),
        S("step_water", 0.38f, 0.06f, r => new[]
        {
            Noise(0, 0.26f, 0.9f, 0.08f, Filter.Band, Rnd(r, 550, 650), 1200, 0.8f, 0.02f),                       // sloshing through
            Noise(0.02f, 0.25f, 0.5f, 0.1f, Filter.Band, 2500, 2200, 0.7f, 0.01f, Wave.Grains, 0.7f),
            Thump(0, 0.3f, 150, 0.04f),
        }, 4, 0.05f),

        // ---- Movement
        S("jump", 0.38f, 0.08f, r => new[]
        {
            Noise(0, 0.06f, 0.6f, 0.018f, Filter.Band, 1800, 1500, 1f, wave: Wave.Grains, density: 0.5f), // the push-off scuff
            Noise(0.01f, 0.2f, 0.55f, 0.06f, Filter.Band, 500, 1500, 0.8f, 0.03f),                           // cloth and air
        }, 3),
        S("land", 0.5f, 0.06f, r => new[]
        {
            Thump(0, 1f, 220, 0.06f),                                       // the body's weight coming down
            Click(0, 0.3f),
            Noise(0, 0.1f, 0.5f, 0.03f, Filter.Low, 900, 600),
        }, 2),
        S("dash", 0.42f, 0.05f, r => new[]
        {
            Noise(0, 0.24f, 0.8f, 0.08f, Filter.Band, 600, 2400, 1.2f, 0.04f),
            Noise(0, 0.16f, 0.35f, 0.05f, Filter.Band, 900, 900, 1f, 0.01f, Wave.Grains, 0.4f),   // cloth flap
        }, 2),
        S("float", 0.28f, 0.05f, r => new[]
        {
            Noise(0, 0.45f, 0.7f, 0.2f, Filter.Band, 900, 700, 1f, 0.06f, tremolo: 0.7f, tremoloRate: 16), // a cloak fluttering
        }, 2),
        S("hurt", 0.5f, 0.04f, r => new[]
        {
            Thump(0, 1f, 260, 0.06f),
            Noise(0, 0.3f, 0.6f, 0.08f, Filter.Band, 1800, 400, 1f, 0.01f),
        }),
        S("whoosh", 0.18f, 0.05f, r => new[] { Noise(0, 0.42f, 0.7f, 0.15f, Filter.Band, 800, 300, 0.9f, 0.12f) }),

        // ---- Abilities
        S("burst", 0.7f, 0.05f, r => Join(new[]
        {
            Tone(65, 35, 0, 0.4f, 1f, 0.12f),                                         // the shove of air
            Noise(0, 0.4f, 0.9f, 0.12f, Filter.Low, 5000, 400, 0.8f, 0.004f),
        }, Bell(0, 1800, 0.08f, 0.2f)), 2),
        S("tether_attach", 0.42f, 0.04f, r => new[]
        {
            Noise(0, 0.36f, 0.8f, 0.12f, Filter.Band, 300, 1400, 1.5f, 0.08f),        // a gust gathering
            Tone(900, 1400, 0.02f, 0.25f, 0.06f, 0.1f, 0.05f),                        // a thin whistle in it
        }),
        S("tether_release", 0.38f, 0.04f, r => new[] { Noise(0, 0.32f, 0.8f, 0.1f, Filter.Band, 1400, 300, 1.5f, 0.02f) }),
        S("tether_miss", 0.28f, 0.05f, r => new[] { Noise(0, 0.16f, 0.6f, 0.04f, Filter.Band, 800, 600, 1f, 0.01f) }),
        new Sound
        {
            id = "tether_loop", volume = 0.3f, cooldown = 0f, loopLength = 2f, // wind while pulling
            make = r => new[]
            {
                Noise(0, 2.4f, 0.7f, 0f, Filter.Band, 500, 500, 0.7f, 0f, tremolo: 0.5f, tremoloRate: 1f),
                Noise(0, 2.4f, 0.35f, 0f, Filter.Band, 1300, 1300, 1.2f, 0f, tremolo: 0.6f, tremoloRate: 1.5f),
            },
        },

        // ---- Pickups and progress
        S("shard", 0.5f, 0.03f, r => Join(Bell(0, 2093, 0.8f, 0.35f), Bell(0.05f, 3136, 0.5f, 0.3f), Bell(0.1f, 4186, 0.25f, 0.2f))),
        S("part", 0.6f, 0f, r => Join(Metal(0, 1200, 0.5f, 0.4f), Bell(0.08f, 523, 0.6f, 0.7f), Bell(0.16f, 784, 0.5f, 0.7f), Bell(0.24f, 1047, 0.5f, 0.8f))),
        S("solved", 0.6f, 0f, r => Join(Marimba(0, 784, 0.8f), Marimba(0.1f, 1047, 0.8f), Marimba(0.2f, 1319, 0.8f), Marimba(0.3f, 1568, 0.8f),
                                         Marimba(0.45f, 2093, 0.9f), Bell(0.45f, 2093, 0.25f, 0.6f))),
        S("reset", 0.45f, 0f, r => Join(Bell(0, 1760, 0.6f, 0.5f), Bell(0.08f, 1319, 0.5f, 0.5f), Bell(0.16f, 880, 0.5f, 0.7f))),

        // ---- World
        S("thud_wood", 0.7f, 0.1f, r => Join(Wood(0, Rnd(r, 100, 130), 1f, 1.5f),
            new[] { Tone(70, 50, 0, 0.2f, 0.7f, 0.07f), Noise(0, 0.07f, 0.35f, 0.02f, Filter.Band, 1200, 1200, 1f, wave: Wave.Grains, density: 0.5f) }), 3),
        S("thud_stone", 0.7f, 0.1f, r => Stone(0, Rnd(r, 420, 600), 1f), 3),
        S("thud_metal", 0.55f, 0.08f, r => Join(Metal(0, Rnd(r, 300, 380), 0.8f, 0.8f), new[] { Tone(80, 60, 0, 0.15f, 0.6f, 0.05f) }), 3),
        new Sound
        {
            id = "scrape_wood", volume = 0.45f, cooldown = 0f, loopLength = 1.2f, // a wooden crate sliding on stone
            make = r => new[]
            {
                Noise(0, 1.4f, 0.8f, 0f, Filter.Band, 900, 900, 0.9f, 0f, Wave.Grains, 0.75f),   // stick-slip grit
                Noise(0, 1.4f, 0.5f, 0f, Filter.Band, 220, 220, 0.8f, 0f),                         // the low rumble of the box
                Creak(0, 1.4f, 0.15f, 28, 34, 650, 4f),
            },
        },
        S("plate_on", 0.55f, 0.04f, r => Join(Wood(0, 160, 0.8f), new[]
        {
            Creak(0.02f, 0.28f, 0.5f, 45, 20, 700),                                   // the plank creaks as it sinks
        }, Metal(0.2f, 2400, 0.25f, 0.15f))),                                         // the mechanism underneath clicks
        S("plate_off", 0.45f, 0.04f, r => Join(new[] { Creak(0, 0.2f, 0.4f, 20, 45, 800) }, Wood(0.12f, 220, 0.5f))),
        S("door", 0.55f, 0.03f, r => Join(new[]
        {
            Noise(0, 0.9f, 0.8f, 0f, Filter.Band, 280, 240, 1.2f, 0.1f, Wave.Grains, 0.8f),   // stone grinding on stone
            Creak(0, 0.85f, 0.3f, 18, 14, 350, 3f),
        }, Stone(0.85f, 300, 0.8f))),
        S("wall_break", 0.85f, 0.04f, r =>
        {
            var v = new List<Voice> { Noise(0, 1f, 0.8f, 0.3f, Filter.Low, 300, 200), Tone(50, 35, 0, 0.6f, 0.9f, 0.2f) };
            for (int i = 0; i < 26; i++) v.AddRange(Stone(Rnd(r, 0, 0.7f), Rnd(r, 350, 1200), 0.9f - i * 0.025f));
            return v;
        }),
        S("lever", 0.45f, 0.04f, r => Join(Wood(0, 260, 0.8f), Metal(0.06f, 1800, 0.3f, 0.12f))),

        // ---- UI (soft wood ticks, paper)
        S("ui_move", 0.22f, 0.04f, r => Wood(0, 1600, 0.5f, 0.3f)),
        S("ui_select", 0.28f, 0f, r => Join(Wood(0, 1400, 0.5f, 0.35f), Wood(0.05f, 2100, 0.5f, 0.35f))),
        S("ui_back", 0.26f, 0f, r => Join(Wood(0, 1400, 0.5f, 0.35f), Wood(0.05f, 1000, 0.5f, 0.35f))),
        S("page", 0.42f, 0.08f, r => new[]
        {
            Noise(0, 0.3f, 0.7f, 0.1f, Filter.Band, 3500, 3500, 0.7f, 0.04f, Wave.Grains, 0.6f),
            Noise(0, 0.25f, 0.4f, 0.08f, Filter.Band, 2000, 5000, 0.8f, 0.03f),
        }, 3),
        S("blip", 0.12f, 0.12f, r => Wood(0, 1100, 0.4f, 0.3f)),
        S("toast", 0.32f, 0f, r => Join(Bell(0, 1568, 0.5f, 0.3f), Bell(0.05f, 2093, 0.35f, 0.3f))),
        S("stamp", 0.6f, 0.05f, r => new[] { Tone(120, 70, 0, 0.15f, 1f, 0.05f), Noise(0, 0.09f, 0.6f, 0.02f, Filter.Low, 1500, 1500) }),

        // ---- Water
        S("splash_small", 0.55f, 0.08f, r => new[]
        {
            Noise(0, 0.3f, 0.9f, 0.08f, Filter.Band, 900, 2500, 1f, 0.004f),
            Noise(0.02f, 0.35f, 0.5f, 0.12f, Filter.Band, 3500, 3500, 0.8f, 0.004f, Wave.Grains, 0.7f), // droplets
            Tone(Rnd(r, 400, 600), 1300, 0.04f, 0.06f, 0.07f, 0.025f),
        }, 3),
        S("splash_big", 0.7f, 0.06f, r => new[]
        {
            Tone(120, 60, 0, 0.3f, 0.8f, 0.1f),                                       // the plunge
            Noise(0, 0.6f, 1f, 0.18f, Filter.Low, 3000, 800, 0.8f, 0.004f),
            Noise(0.05f, 0.7f, 0.5f, 0.25f, Filter.Band, 4000, 3000, 0.8f, 0.01f, Wave.Grains, 0.7f),
        }, 3),
        S("drip", 0.25f, 0.1f, r => new[]
        {
            Tone(Rnd(r, 700, 1300), Rnd(r, 1600, 2200), 0, 0.08f, 0.8f, 0.025f),    // the rising plink of a drop
            Noise(0, 0.012f, 0.2f, 0.004f, Filter.Band, 3000, 3000, 1f),
        }, 4, 0.08f),
        new Sound
        {
            id = "loop_flow", volume = 0.35f, cooldown = 0f, loopLength = 2f, // a current: rushing water and a burble
            make = r => new[]
            {
                Noise(0, 2.4f, 0.6f, 0f, Filter.Band, 600, 600, 0.5f, 0f),
                Noise(0, 2.4f, 0.4f, 0f, Filter.Band, 2500, 2500, 0.8f, 0f, Wave.Grains, 0.6f),
                Noise(0, 2.4f, 0.4f, 0f, Filter.Band, 300, 300, 0.7f, 0f, tremolo: 0.3f, tremoloRate: 1f),
            },
        },
        S("hiss", 0.5f, 0.06f, r => new[]
        {
            Noise(0, 0.6f, 0.8f, 0.25f, Filter.High, 4000, 4000, 0.7f, 0.02f),
            Noise(0, 0.6f, 0.4f, 0.25f, Filter.Band, 5000, 5000, 1f, 0.02f, Wave.Grains, 0.7f),           // sizzle
            Noise(0, 0.15f, 0.5f, 0.04f, Filter.Band, 1500, 1500, 1f),
        }, 2),
        S("thorn", 0.5f, 0.06f, r => Join(new[]
        {
            Noise(0, 0.25f, 0.9f, 0.08f, Filter.Band, 3000, 3000, 1.5f, 0.004f, Wave.Grains, 0.9f),       // scratching
            Creak(0, 0.2f, 0.3f, 80, 40, 2000, 3f),                                                      // twigs snapping
        }, Wood(0, 900, 0.3f, 0.4f)), 2),

        // ---- Gates and lifts (loops while moving, a knock when they start or stop)
        new Sound
        {
            id = "loop_lift", volume = 0.4f, cooldown = 0f, loopLength = 1.6f, // a wooden platform on its ropes and runners
            make = r => new[]
            {
                Creak(0, 2f, 0.5f, 6, 8, 500, 5f),
                Noise(0, 2f, 0.7f, 0f, Filter.Band, 180, 180, 0.8f, 0f),
                Noise(0, 2f, 0.25f, 0f, Filter.Band, 900, 900, 0.8f, 0f, Wave.Grains, 0.4f),
            },
        },
        S("stop_lift", 0.5f, 0.06f, r => Join(Wood(0, 140, 0.9f, 1.2f), new[] { Tone(70, 55, 0, 0.12f, 0.6f, 0.04f) }), 2, 0.15f),
        new Sound
        {
            id = "loop_gate", volume = 0.45f, cooldown = 0f, loopLength = 1.5f, // stone grinding on stone
            make = r => new[]
            {
                Noise(0, 1.9f, 0.9f, 0f, Filter.Band, 300, 300, 1f, 0f, Wave.Grains, 0.85f),
                Noise(0, 1.9f, 0.5f, 0f, Filter.Low, 150, 150, 0.8f, 0f),
                Creak(0, 1.9f, 0.25f, 14, 14, 380, 3f),
            },
        },
        S("stop_gate", 0.6f, 0.05f, r => Join(Stone(0, 260, 1f), new[] { Tone(60, 45, 0, 0.2f, 0.8f, 0.08f) }), 2, 0.15f),
        new Sound
        {
            id = "loop_chain", volume = 0.4f, cooldown = 0f, loopLength = 1f, // chain links clanking over the sprockets
            make = r => new[]
            {
                Creak(0, 1.4f, 0.7f, 10, 10, 2200, 10f),
                Creak(0, 1.4f, 0.5f, 7, 7, 1400, 8f),
                Noise(0, 1.4f, 0.3f, 0f, Filter.Band, 400, 400, 0.8f, 0f),
            },
        },
        new Sound
        {
            id = "loop_engine", volume = 0.45f, cooldown = 0f, loopLength = 2f, // the Momentum Engine's flywheel spinning
            make = r => new[]
            {
                Hum(55, 0.7f, 0.25f, 2f), Hum(110, 0.35f, 0.3f, 3f),            // the low drone of the wheel
                Noise(0, 2.4f, 0.35f, 0f, Filter.Band, 180, 180, 0.8f, 0f, tremolo: 0.4f, tremoloRate: 4f),
                Creak(0, 2.4f, 0.25f, 12, 12, 1500, 8f),                     // gear teeth ticking over
            },
        },
        new Sound
        {
            id = "loop_hum", volume = 0.35f, cooldown = 0f, loopLength = 2f, // a pedestal's beam feeding the Great Shard
            make = r => new[] { Hum(220, 0.6f, 0.3f, 1.5f), Hum(440, 0.25f, 0.4f, 2.5f), Hum(660, 0.12f, 0.5f, 3.5f) },
        },
        S("stop_chain", 0.5f, 0.05f, r => Join(Metal(0, 600, 0.6f, 0.3f), Metal(0.04f, 900, 0.4f, 0.2f)), 2, 0.15f),
        new Sound
        {
            id = "loop_pulley", volume = 0.35f, cooldown = 0f, loopLength = 1.2f, // a rope creaking over the pulley
            make = r => new[]
            {
                Creak(0, 1.6f, 0.6f, 18, 22, 900, 7f),
                Creak(0, 1.6f, 0.3f, 5, 5, 300, 4f),
                Noise(0, 1.6f, 0.2f, 0f, Filter.Band, 250, 250, 0.8f, 0f),
            },
        },
        S("stop_pulley", 0.4f, 0.06f, r => Wood(0, 180, 0.7f), 2, 0.15f),
        S("rune_on", 0.45f, 0.04f, r => Join(Stone(0, 300, 0.5f), new[] { Tone(110, 110, 0, 0.8f, 0.5f, 0.4f, 0.1f) }, Bell(0.05f, 880, 0.3f, 0.5f))),
        S("rune_off", 0.35f, 0.04f, r => Join(new[] { Tone(110, 80, 0, 0.4f, 0.4f, 0.2f) }, Stone(0, 400, 0.3f))),
        S("gate_whoosh", 0.7f, 0f, r => Join(new[] { Noise(0, 1.2f, 0.9f, 0.3f, Filter.Band, 300, 2500, 1f, 0.4f) },
                                              Bell(0.3f, 1320, 0.3f, 0.8f), Bell(0.4f, 1760, 0.25f, 0.8f))),

        // ---- Paper, books, cloth
        S("book_open", 0.5f, 0.05f, r => new[]
        {
            Tone(130, 100, 0, 0.1f, 0.8f, 0.03f),                                                        // the cover
            Noise(0.02f, 0.3f, 0.8f, 0.1f, Filter.Band, 3000, 3000, 0.8f, 0.05f, Wave.Grains, 0.7f),     // pages fluttering
            Noise(0, 0.15f, 0.4f, 0.05f, Filter.Band, 1500, 1500, 0.8f),
        }, 2),
        S("book_close", 0.5f, 0.05f, r => new[] { Tone(110, 80, 0, 0.12f, 1f, 0.04f), Noise(0, 0.08f, 0.7f, 0.02f, Filter.Low, 2000, 2000) }, 2),
        S("map_open", 0.5f, 0.05f, r => new[]
        {
            Noise(0, 0.45f, 0.9f, 0.15f, Filter.Band, 3500, 3000, 0.7f, 0.05f, Wave.Grains, 0.7f),       // unfolding
            Creak(0.05f, 0.3f, 0.2f, 30, 22, 2500, 2f),                                                  // crinkle
        }, 2),
        S("map_close", 0.45f, 0.05f, r => new[] { Noise(0, 0.3f, 0.8f, 0.1f, Filter.Band, 3000, 2500, 0.7f, 0.03f, Wave.Grains, 0.7f), Tone(120, 90, 0.2f, 0.08f, 0.4f, 0.03f) }, 2),
        S("satchel", 0.45f, 0.06f, r => Join(new[]
        {
            Noise(0, 0.3f, 0.9f, 0.1f, Filter.Band, 1200, 1000, 0.8f, 0.03f, Wave.Grains, 0.8f),         // leather and cloth
        }, Metal(0.1f, 2600, 0.2f, 0.1f)), 2),                                                          // the buckle
        S("paper", 0.45f, 0.06f, r => new[]
        {
            Noise(0, 0.25f, 0.8f, 0.08f, Filter.Band, 4000, 3500, 0.8f, 0.02f, Wave.Grains, 0.7f),
            Noise(0, 0.15f, 0.5f, 0.05f, Filter.Band, 2500, 2500, 0.8f),
        }, 3),
        S("paper_slide", 0.35f, 0.05f, r => new[]
        {
            Noise(0, 0.22f, 0.7f, 0.08f, Filter.Band, 2500, 1500, 0.8f, 0.04f),
            Noise(0, 0.2f, 0.3f, 0.07f, Filter.Band, 3500, 3500, 0.8f, 0.03f, Wave.Grains, 0.6f),
        }, 2),

        // ---- Story
        S("engine_hit", 0.6f, 0.05f, r => Join(Metal(0, 180, 0.8f, 2f), Wood(0, 120, 0.5f), new[] { Tone(60, 45, 0, 0.2f, 0.6f, 0.06f) })),
        S("lamps", 0.4f, 0f, r => Join(Bell(0, 784, 0.4f, 0.5f), Bell(0.12f, 1047, 0.4f, 0.5f), Bell(0.24f, 1319, 0.4f, 0.7f))),
        S("surge", 0.85f, 0f, r => new[]
        {
            Noise(0, 1.8f, 0.8f, 0f, Filter.Low, 200, 300, 0.8f, 0.6f),
            Noise(0, 1.8f, 0.6f, 0f, Filter.Band, 200, 1500, 1f, 0.8f),
            Tone(40, 80, 0, 1.8f, 0.6f, 0f, 0.6f),
        }),
        S("shard_free", 0.8f, 0f, r => Join(Bell(0, 523, 0.5f, 1.4f), Bell(0.02f, 659, 0.45f, 1.4f), Bell(0.04f, 784, 0.45f, 1.4f), Bell(0.06f, 1047, 0.4f, 1.4f),
                                             Bell(0.4f, 2093, 0.2f, 0.6f), Bell(0.6f, 2637, 0.2f, 0.6f), Bell(0.8f, 3136, 0.2f, 0.6f))),
        S("flash", 0.5f, 0f, r => Join(new[] { Noise(0, 0.9f, 0.8f, 0.3f, Filter.Band, 3000, 600, 0.9f, 0.03f) }, Bell(0, 2637, 0.12f, 0.5f))),
        S("rumble", 0.6f, 0f, r => new[] { Noise(0, 1.3f, 0.9f, 0.6f, Filter.Low, 120, 120, 0.8f, 0.15f), Tone(42, 38, 0, 1.3f, 0.6f, 0.5f, 0.1f) }),
        S("flicker", 0.5f, 0f, r =>
        {
            var v = new List<Voice>();
            for (int i = 0; i < 14; i++) v.Add(Noise(Rnd(r, 0, 0.7f), 0.03f, 0.7f - i * 0.03f, 0.008f, Filter.Band, 2500, 2500, 1.5f));
            v.AddRange(Bell(0.1f, 2637, 0.15f, 0.2f));
            return v;
        }),
    };

    private static IEnumerable<Voice> Join(params IEnumerable<Voice>[] parts)
    {
        foreach (IEnumerable<Voice> p in parts) foreach (Voice v in p) yield return v;
    }

    // ------------------------------------------------------------------ building

    [MenuItem("Tools/Shards of Motion/Audio/Build Sound Effects")]
    public static void Build()
    {
        Directory.CreateDirectory(SfxFolder);
        Directory.CreateDirectory(Path.GetDirectoryName(LibraryPath));
        foreach (string old in Directory.GetFiles(SfxFolder, "*.wav")) AssetDatabase.DeleteAsset(old.Replace('\\', '/')); // no stale takes
        List<Sound> sounds = AllSounds();
        var files = new Dictionary<string, List<string>>();
        Dictionary<string, List<string>> recorded = Recordings();
        foreach (Sound s in sounds)
        {
            files[s.id] = new List<string>();
            if (recorded.TryGetValue(s.id, out List<string> takes)) { files[s.id].AddRange(takes); continue; } // the real thing
            for (int k = 0; k < s.variants; k++)
            {
                string path = s.variants > 1 ? $"{SfxFolder}/{s.id}_{k + 1}.wav" : $"{SfxFolder}/{s.id}.wav";
                WriteWav(path, Render(s, k));
                files[s.id].Add(path);
            }
        }
        foreach (KeyValuePair<string, List<string>> r in recorded) // recorded sounds the synth has no recipe for
            if (!files.ContainsKey(r.Key))
            {
                files[r.Key] = r.Value;
                (float v, float pv, float cd) = RecordedOnly.TryGetValue(r.Key, out var d) ? d : (0.5f, 0.06f, 0.03f);
                sounds.Add(new Sound { id = r.Key, volume = v, pitchVariance = pv, cooldown = cd });
            }
        AssetDatabase.Refresh();

        SfxLibrary lib = AssetDatabase.LoadAssetAtPath<SfxLibrary>(LibraryPath);
        if (lib == null) { lib = ScriptableObject.CreateInstance<SfxLibrary>(); AssetDatabase.CreateAsset(lib, LibraryPath); }
        lib.entries.Clear();
        foreach (Sound s in sounds)
        {
            var entry = new SfxLibrary.Entry { id = s.id, volume = s.volume, pitchVariance = s.pitchVariance, cooldown = s.cooldown };
            foreach (string path in files[s.id])
            {
                AudioImporter importer = (AudioImporter)AssetImporter.GetAtPath(path);
                if (importer != null)
                {
                    AudioImporterSampleSettings ss = importer.defaultSampleSettings;
                    ss.loadType = AudioClipLoadType.DecompressOnLoad; // short sounds: ready at once, no stutter
                    ss.compressionFormat = AudioCompressionFormat.PCM;
                    importer.defaultSampleSettings = ss;
                    importer.forceToMono = true;
                    importer.SaveAndReimport();
                }
                entry.clips.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(path));
            }
            lib.entries.Add(entry);
        }
        EditorUtility.SetDirty(lib);

        SetUpMusic();
        AssetDatabase.SaveAssets();
        Selection.activeObject = lib;
        Debug.Log($"Audio: {sounds.Count} sound effects written to {SfxFolder} and listed in {LibraryPath}. Music: assign tracks in {MusicPath}.");
    }

    // Recorded sounds with no recipe here: (volume, pitch variance, cooldown s). Others get (0.5, 0.06, 0.03).
    private static readonly Dictionary<string, (float, float, float)> RecordedOnly = new Dictionary<string, (float, float, float)>
    {
        { "push_wood", (0.5f, 0.06f, 0.03f) },
        { "cord_creak", (0.45f, 0.1f, 0.12f) }, { "cord_home", (0.5f, 0.08f, 0.2f) },
        { "ratchet", (0.5f, 0.08f, 0.04f) }, { "hammer_release", (0.6f, 0.05f, 0.3f) }, { "hammer_hit", (0.9f, 0.05f, 0.1f) },
        { "ore_drop", (0.7f, 0.08f, 0.1f) }, { "cart_roll", (0.55f, 0f, 0f) }, { "cart_drop", (0.8f, 0.03f, 0.5f) },
        { "tick", (0.4f, 0.02f, 0.05f) }, { "tock", (0.4f, 0.02f, 0.05f) }, { "cue_bell", (0.45f, 0.03f, 0.4f) },
        { "wall_crack", (0.6f, 0.08f, 0.15f) }, { "restore", (0.6f, 0f, 0.5f) },
        { "bird", (0.35f, 0.12f, 0.3f) }, { "bird_far", (0.3f, 0.1f, 1f) },
        { "amb_forest", (0.35f, 0f, 0f) }, { "amb_village", (0.25f, 0f, 0f) }, { "amb_cave", (0.5f, 0f, 0f) },
    };

    // A steady tone that can carry a tremolo (for the hums).
    private static Voice Hum(float f, float vol, float tremolo = 0f, float rate = 0f)
        => new Voice { wave = Wave.Sine, f0 = f, f1 = f, t0 = 0f, dur = 2.4f, vol = vol, tau = 0f, attack = 0.002f, q = 0.7f,
                       tremolo = tremolo, tremoloRate = rate };

    // The recordings by id: Recorded/<id>.wav or <id>_<n>.wav.
    private static Dictionary<string, List<string>> Recordings()
    {
        var map = new Dictionary<string, List<string>>();
        if (!Directory.Exists(RecordedFolder)) return map;
        foreach (string f in Directory.GetFiles(RecordedFolder, "*.wav"))
        {
            string name = Path.GetFileNameWithoutExtension(f);
            int u = name.LastIndexOf('_');
            string id = u > 0 && int.TryParse(name.Substring(u + 1), out _) ? name.Substring(0, u) : name;
            if (!map.TryGetValue(id, out List<string> list)) map[id] = list = new List<string>();
            list.Add(f.Replace('\\', '/'));
        }
        foreach (List<string> list in map.Values) list.Sort();
        return map;
    }

    // Which track plays where (by the tracks' titles): the title screen above the clouds, home in Alderbrook, lost in the
    // woods of the Shattered Grounds, a difficult choice in the Heart of the Forest's descent and engine hall, hope at the
    // Great Shard, and a new dawn over the credits. Music imports as compressed, streamed loops.
    [MenuItem("Tools/Shards of Motion/Audio/Set Up Music")]
    public static void SetUpMusic()
    {
        AudioClip Track(string title)
        {
            string path = $"{MusicFolder}/{title}.wav";
            AudioImporter importer = (AudioImporter)AssetImporter.GetAtPath(path);
            if (importer == null) { Debug.LogWarning("Audio: music track not found: " + path); return null; }
            AudioImporterSampleSettings ss = importer.defaultSampleSettings;
            if (ss.loadType != AudioClipLoadType.Streaming || ss.compressionFormat != AudioCompressionFormat.Vorbis)
            {
                ss.loadType = AudioClipLoadType.Streaming;
                ss.compressionFormat = AudioCompressionFormat.Vorbis;
                ss.quality = 0.7f;
                importer.defaultSampleSettings = ss;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        MusicLibrary music = AssetDatabase.LoadAssetAtPath<MusicLibrary>(MusicPath);
        if (music == null) { Directory.CreateDirectory(Path.GetDirectoryName(MusicPath)); music = ScriptableObject.CreateInstance<MusicLibrary>(); AssetDatabase.CreateAsset(music, MusicPath); }
        music.entries.Clear();
        music.entries.Add(new MusicLibrary.Entry { scene = "Title", clip = Track("Above The Clouds"), volume = 0.8f });
        // Ambience under the music (sound ids): a breeze and songbirds at home, wind and far-off crows in the forest, dripping
        // water down in the roots of the finale.
        music.entries.Add(new MusicLibrary.Entry { scene = "Village", clip = Track("Our Home"), volume = 0.7f, ambience = "amb_village", calls = "bird" });
        music.entries.Add(new MusicLibrary.Entry { scene = "Region1_ShatteredGrounds", clip = Track("Lost in The Woods"), volume = 0.7f, ambience = "amb_forest", calls = "bird_far" });
        music.entries.Add(new MusicLibrary.Entry { scene = "Region1_ShatteredGrounds", rooms = new[] { "R1_Room08", "R1_Room09" }, clip = Track("A Difficult Choice"), volume = 0.7f, ambience = "amb_cave" });
        music.entries.Add(new MusicLibrary.Entry { scene = "Region1_ShatteredGrounds", rooms = new[] { "R1_Room10" }, clip = Track("Hope Will Prevail"), volume = 0.75f, ambience = "amb_cave" });
        music.credits = Track("Imperial Dawn");
        music.creditsVolume = 0.85f;
        EditorUtility.SetDirty(music);
        AssetDatabase.SaveAssets();
        Debug.Log("Audio: music set up in " + MusicPath + " (Title, Village, Shattered Grounds, the finale's rooms, the credits).");
    }

    private static float[] Render(Sound s, int variant)
    {
        System.Random r = new System.Random(s.id.GetHashCode() * 31 + variant * 7919);
        List<Voice> voices = new List<Voice>(s.make(r));
        bool loop = s.loopLength > 0f;
        float cross = loop ? 0.25f : 0f;
        float length = loop ? s.loopLength + cross : 0f;
        if (!loop) foreach (Voice v in voices) length = Mathf.Max(length, v.t0 + v.dur);
        int n = Mathf.CeilToInt(length * Rate);
        float[] buf = new float[n];
        int vi = 0;
        foreach (Voice v in voices) Mix(buf, v, new System.Random(r.Next() + vi++));

        if (loop) // crossfade the tail into the head: a seamless repeat
        {
            int L = Mathf.RoundToInt(s.loopLength * Rate), X = n - L;
            float[] outBuf = new float[L];
            for (int i = 0; i < L; i++) outBuf[i] = buf[i];
            for (int i = 0; i < X && i < L; i++) { float k = i / (float)X; outBuf[i] = buf[i] * k + buf[L + i] * (1f - k); }
            buf = outBuf;
            n = L;
        }

        float peak = 0.0001f;
        foreach (float x in buf) peak = Mathf.Max(peak, Mathf.Abs(x));
        float gain = 0.9f / peak;
        int fade = loop ? 0 : Mathf.Min(n / 4, Rate / 200);
        for (int i = 0; i < n; i++)
        {
            float g = gain;
            if (fade > 0 && i > n - fade) g *= (n - i) / (float)fade;
            buf[i] = Mathf.Clamp(buf[i] * g, -1f, 1f);
        }
        return buf;
    }

    private static void Mix(float[] buf, Voice v, System.Random rnd)
    {
        int start = Mathf.FloorToInt(v.t0 * Rate), count = Mathf.CeilToInt(v.dur * Rate);
        double phase = 0;
        float x1 = 0, x2 = 0, y1 = 0, y2 = 0; // filter state
        float grain = 0f, grainTarget = 0f;
        for (int i = 0; i < count && start + i < buf.Length; i++)
        {
            float t = i / (float)Rate, k = t / Mathf.Max(0.0001f, v.dur);
            float x;
            switch (v.wave)
            {
                case Wave.Sine:
                {
                    float ratio = v.f0 > 0f ? v.f1 / v.f0 : 1f;
                    phase += v.f0 * Mathf.Pow(Mathf.Max(0.0001f, ratio), k) / Rate;
                    x = Mathf.Sin(2f * Mathf.PI * (float)(phase - Math.Floor(phase)));
                    break;
                }
                case Wave.Clicks:
                {
                    double before = phase;
                    phase += Mathf.Lerp(v.f0, v.f1, k) * (0.85f + 0.3f * (float)rnd.NextDouble()) / Rate; // a little irregular
                    x = Math.Floor(phase) > Math.Floor(before) ? 1f : 0f;
                    break;
                }
                case Wave.Grains:
                {
                    if (rnd.NextDouble() < 0.004) grainTarget = rnd.NextDouble() < v.density ? 1f : 0.1f; // bursts switch on/off
                    grain += (grainTarget - grain) * 0.05f;
                    x = (float)(rnd.NextDouble() * 2.0 - 1.0) * grain;
                    break;
                }
                default: x = (float)(rnd.NextDouble() * 2.0 - 1.0); break;
            }

            if (v.filter != Filter.None)
            {
                float fc = Mathf.Clamp(Mathf.Lerp(v.fc0, v.fc1, k), 20f, Rate * 0.45f);
                Biquad(v.filter, fc, Mathf.Max(0.3f, v.q), out float b0, out float b1, out float b2, out float a1, out float a2);
                float y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1; x1 = x; y2 = y1; y1 = y;
                x = y;
            }

            float env = t < v.attack ? t / Mathf.Max(0.0001f, v.attack) : v.tau > 0f ? Mathf.Exp(-(t - v.attack) / v.tau) : 1f;
            if (v.tremolo > 0f) env *= 1f - v.tremolo * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * v.tremoloRate * t));
            buf[start + i] += x * env * v.vol;
        }
    }

    // RBJ cookbook biquad coefficients (normalised).
    private static void Biquad(Filter type, float fc, float q, out float b0, out float b1, out float b2, out float a1, out float a2)
    {
        float w = 2f * Mathf.PI * fc / Rate, cos = Mathf.Cos(w), alpha = Mathf.Sin(w) / (2f * q);
        float a0;
        switch (type)
        {
            case Filter.Low: b0 = (1 - cos) / 2; b1 = 1 - cos; b2 = (1 - cos) / 2; break;
            case Filter.High: b0 = (1 + cos) / 2; b1 = -(1 + cos); b2 = (1 + cos) / 2; break;
            default: b0 = alpha; b1 = 0; b2 = -alpha; break; // band-pass (constant peak gain)
        }
        a0 = 1 + alpha; a1 = -2 * cos; a2 = 1 - alpha;
        b0 /= a0; b1 /= a0; b2 /= a0; a1 /= a0; a2 /= a0;
    }

    private static void WriteWav(string path, float[] samples)
    {
        using (var w = new BinaryWriter(File.Create(path)))
        {
            int bytes = samples.Length * 2;
            w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + bytes); w.Write(new[] { 'W', 'A', 'V', 'E' });
            w.Write(new[] { 'f', 'm', 't', ' ' }); w.Write(16); w.Write((short)1); w.Write((short)1);
            w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(bytes);
            foreach (float s in samples) w.Write((short)Mathf.RoundToInt(s * 32767f));
        }
    }
}

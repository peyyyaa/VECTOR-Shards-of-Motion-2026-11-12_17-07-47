# Cutscene Outline — Shards of Motion

A first outline of short story scenes ("cutscenes") to shape the story.

**Status (Nov 30): all seven scenes are built** (Tools > Shards of Motion > Cutscenes > Build …; assets in
`Assets/_Project/Data/Cutscenes`, steps editable in the Inspector; Dev > Cutscenes > Play Selected Cutscene reviews one).
Changes from the plan below: in the opening Wren is already outside (no walk animation) and turns instead of bursting
out; close-ups cut rather than zoom (pixel-perfect camera); the homecoming opens with "The next morning..."; the
Great Shard's roots still vanish at once; the questions at the end are still open (defaults: the light goes out on
the night the game starts; the players stay unnamed).

Lines marked **(existing)** are already in the game; lines marked **(new)** are drafts. Story facts marked **(new lore)**
are not in the game yet: check them before they become canon.

## How the scenes play

- **Short:** 20–60 seconds each. The game is about playing together; scenes set up and reward, they don't lecture.
- **Played in the game itself:** the real rooms, characters, engine and shard, with camera moves, lighting and effects.
  No video, no new big illustrations (we can drop in a PixelLab painting later where one is marked *optional still*).
- **Black letterbox bars** slide in while a scene plays; the HUD steps aside.
- **The players stay silent** (Wren calls them "my two field assistants"). Wren, Bram and Mira speak in the existing
  dialogue box with their portraits; Wren's written words use his handwriting (Caveat), as in the journal.
- **Once per save**, triggered by a place or a story event. **Hold Start / Esc to skip** (a small ring fills while held),
  so a second playthrough is never slowed down. A Dev menu item replays any scene.
- **Physics stays the focus:** a scene can show a law happening (the cart's momentum, the engine's spin) but never
  replaces a puzzle.

## The story in one paragraph

Long ago, the old ones of the forest built the **Heart Engine** deep in the Shattered Grounds, not to make power but
"to keep the heart beating": its spinning flywheel kept the **Great Shard** alive, and the shard's light filled the land
with **Motion Shards** that drifted through Alderbrook like pollen (existing: Mira). The engine fell silent and lost its
parts; the Great Shard began to crack, and the shards scattered into the ruins (existing: Wren's note). Wren tried to
restart it alone, years ago, and couldn't move the cart an inch: **"It was never meant for one."** (existing). Now the
shard's light is going out **(new lore: this happens on the night the game starts)**, and two field assistants arrive in
Alderbrook. Together they find the three parts, wake the engine, free the shard, and bring the light home.

## The scenes

Priority: **★★★** = the story needs it, **★★** = big moment worth a scene, **★** = nice to have.
The opening and the homecoming are a pair: **the same shot of the eastern sky**, dark at the start, shining at the end.

---

### 1. Opening — "The Light Goes Out" ★★★

- **Trigger:** New Game, before control is given (Village, outside Wren's lab).
- **Length:** ~45 s.
- **Shots:**
  1. Black. Wren's handwriting fades in, one line at a time (new):
     *"The old ones built an engine to keep the forest's heart beating."*
     *"For years I've watched its light grow weaker."*
     *"Tonight, it went out."*
  2. Fade in on Alderbrook at dusk (the village sky, tinted darker). Camera looks east over the forest: a faint
     cyan glow on the horizon (the Great Shard) **flickers twice and goes dark**. A few Motion Shards drift past like
     dying sparks and blink out.
  3. Camera glides down to the road. The two players walk in from the screen edge and stop near the lab.
  4. Wren bursts out of his lab door, looks east, then at them. The **existing first-meeting dialogue** starts on its
     own ("Oh! You must be my two new field assistants…"), with one new line first (new):
     *"Did you see that? The light over the forest… Never mind. You're here, and not a moment too soon!"*
  5. Letterbox out, control to the players. The quest tracker's first goal appears.
- **Uses:** village scene and sky, Wren's sprite and portrait, the shard glow (a glow FX on the horizon), the existing
  FX library (drifting sparkles).
- **New small pieces:** horizon glow and flicker effect, dusk tint, Wren's door-burst move (a short walk + flip).

---

### 2. Into the Ruins — "The Shattered Grounds" ★

- **Trigger:** first time entering Room 1.
- **Length:** ~20 s.
- **Shots:** after the existing region title card, the camera pans slowly across Room 1 from right to left: broken
  stone, a Motion Shard glinting in a corner, Wren's journal stone pulsing. Back to the players.
- **Lines:** none spoken; the journal stone glows twice to say "read me".
- **Why:** teaches "look around: shards hide in corners, stones hold notes" without text. Cut first if short on time.

---

### 3. A Piece of the Machine ★

- **Trigger:** the first machine part picked up (any room).
- **Length:** ~10 s.
- **Shots:** time slows; the part lifts and spins with a gold glow; a ghostly outline of the Heart Engine flashes behind
  it for a moment (the blueprint from the assembly screen); normal speed. The existing toast "Machine part found" shows.
- **Lines:** a handwritten note card (new): *"One of the engine's parts! Two more, and we'll know what it does. – W."*
- **Why:** plants the engine before players meet it. Very cheap: reuses the blueprint art.

---

### 4. The Engine Hall — "It Was Never Meant for One" ★★

- **Trigger:** first time entering Room 8 part 2 (the Heart Engine hall), after the parts are found.
- **Length:** ~30 s.
- **Shots:**
  1. Camera starts on the players at the entrance, then travels along the hall: the cold flywheel, the silent striker,
     the hammer, up to the dark lamps.
  2. Beyond the far wall, the Great Shard's light pulses weakly through the cracks (existing room dressing: rune glow).
  3. Back to the players. Wren's handwriting, the existing note's key line (existing):
     *"I tried alone, years ago, and I couldn't move the cart an inch. It was never meant for one."*
- **Why:** sets the stakes for the finale and says, in the story's own words, why two players matter.

---

### 5. The Heart Wakes ★★★

- **Trigger:** the engine reaches 100 kg·m/s (save event `r1_engine_awake`), replacing the instant switch-on.
- **Length:** ~25 s.
- **Shots:**
  1. Letterbox in. The last strike: slow motion as the striker hits the flywheel.
  2. The flywheel spins up (its spin speed rises), a rumble (camera shake), dust falls.
  3. The hall lamps light **one by one** from the engine outward (the existing 30 / 60 / 100 lamp stages, played in
     sequence).
  4. The lifts in the next room rise (cut to them), and the shard's light beyond the wall brightens a step.
  5. A physics card in Wren's handwriting (new): *"All that momentum, kept spinning. Friction steals a little every
     second, so the engine never stops pushing back. Now go — the heart is waiting."*
- **Why:** the payoff of the whole engine puzzle. The players should *feel* the momentum they built.

---

### 6. The Great Shard ★★★

- **Trigger:** both players finish the 3-second hold on the pedestals (where the shard heals today), before the
  existing end-of-region cards.
- **Length:** ~30 s, then the existing cards.
- **Shots:**
  1. The rune ring flares; the binding roots and purple thorns pull back (they already vanish when the shard heals:
     slowed down and staged).
  2. The shard cracks *close* (glow along the cracks, then smooth), lifts slightly, and pulses.
  3. A white flash. When it clears, light streams from the shard; Motion Shards rise from the floor and drift upward
     like pollen (Mira's image, existing).
  4. The two players stand side by side, silhouetted against the light.
  5. Fade to night sky → the **existing** end-of-region cards ("What the Shattered Grounds remember…", Wren's words).
- **Optional still:** a painted close-up of the healed Great Shard (PixelLab), shown during the white flash.

---

### 7. Homecoming — "The Light Comes Back" ★★★

- **Trigger:** arriving at Wren's lab after the region (where the homecoming talk is today).
- **Length:** ~40 s, then the existing credits.
- **Shots:**
  1. **The same shot as the opening**, but morning: camera looks east over the forest, and the Great Shard's light is
     shining steadily on the horizon. Shards drift over the village again, alive this time.
  2. Mira and Bram are standing in front of the lab (they walk in if needed), looking east.
  3. Wren comes out, sees the players, and the **existing homecoming lines** play ("You're back! Look over the forest,
     east: that light is the Great Shard. Whole again!" …).
  4. One line each from Bram and Mira from their existing homecoming lines ("So the old engine roared back to life…",
     "Can you feel it, dears? The soil is humming again…").
  5. Letterbox out → the existing credits.
- **Why:** bookends the opening. The player sees exactly what they changed.

---

## Build plan

1. **Cutscene system** (~1–2 h): a `Cutscene` asset (a list of steps: fade, letterbox, camera move, shake, character
   walk / flip / animation, dialogue line, handwritten card, story card, glow / FX, sound, wait), a player that runs it
   with the game paused for the players, once per save, hold-to-skip, and a Dev menu to replay.
2. **Scenes in priority order:** 1 Opening → 7 Homecoming → 5 The Heart Wakes → 6 The Great Shard → 4 Engine Hall →
   3 Machine part → 2 Into the Ruins. About 30–60 min each once this outline is agreed; each one tested in Unity
   before the next.
3. **Before Dec 1:** the system + scene 1 (the opening). The rest after the deadline.

## Questions for the team

1. **New lore:** is "the light goes out on the night the game starts" OK, or should the shard have been dark for years?
2. **The players:** keep them unnamed ("my two field assistants"), or give them names Wren can say?
3. **Tone of Wren's lines:** the drafts above keep his voice warm and a little breathless. Too much, too little?
4. **Optional painted stills** (scene 6, maybe scene 1): worth a PixelLab request, or keep everything in-engine?
5. **Which scenes to cut** if time is short after Dec 1? (Suggested order to cut: 2, 3, 4.)

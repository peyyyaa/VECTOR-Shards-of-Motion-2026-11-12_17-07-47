# UI & Menu Plan — The Little Laws

How the game's menus and HUD are organised and how they share one visual identity. **Last updated: Nov 29.**
Built and committed: every screen in this plan (Journal, Pause, Settings, Title, Map, game HUD, Inventory) and the
screens in section 5. Nothing left to restyle.

## 1. Menu structure

| Interface | What it is | Layout | Status |
|---|---|---|---|
| **Journal** | Wren's field journal | Physical open book: cover, two pages, rings, title ribbon, side tabs | Built |
| ↳ Notes | Physics concepts, discoveries, sketches, ability explanations, Wren's notes (one entry per room) | Book spread | Built |
| ↳ Quests | Current goal, story checklist, optional goals, where we are, region progress, Wren's tip | Book spread | Built |
| ↳ Profile / Achievements | Milestones, accomplishments, things earned or unlocked | Book spread | **Dropped** (Nov 29) |
| **Map** | The region map (Keeper's map) | Standalone map screen, **not** in the book: painted map + side card (concept A) | Built |
| **Settings** | Sound, Display, Controls, Game (Wren's tips) | Standalone panel: **sidebar of four categories + content pane** | Built (`9c1ac8e`; title screen `5fba093`) |
| **Inventory** | Items carried (Motion Shards, machine parts, key items) | Standalone interface: Settings-style card, 3 × 2 grid of holders + detail card | Built (PaperMenuBuilder.Inventory) |
| **Pause** | Resume, restart room, journal, map, settings, return to village, quit | **Compact centred panel in grouped tiers** (see below) | Built (`9c1ac8e`) |
| **Game HUD** | Minimap, quest tracker, menu icons, ability medallions | Floating overlay, no paper (see section 2) | Built (`ea994e1`) |

Progress statistics live in Quests (region progress).

### Final layout decisions (agreed after low-fidelity wireframes)
- **Pause: grouped tiers in a compact centred panel.** From the top: region, room and one line of the current goal;
  **Resume** as the one wide primary button; **Journal | Map** side by side (navigation); **Settings | Restart room…**
  side by side as plain text (secondary); then **Return to Village… · Quit to Title…** small and quiet at the bottom.
  Up / Down moves between tiers and Left / Right moves within a row. Restart, Return and Quit ask to confirm in place
  ("Restart this room? No / Yes"); focus starts on No, and Esc / B cancels.
- **Settings: sidebar and content pane.** Four categories (Sound, Display, Controls, Game) sit on the left, and the
  chosen category's settings on the right. Moving through the list shows each category at once; Right / Enter goes into
  the pane, and Left / B goes back to the list.
- **Controls:** the keyboard view compares the two players, with Player 1's keys on the left, the action in the middle
  and Player 2's keys on the right (like the shared keyboard). The gamepad view is its own controller diagram with labels.
- **Wren's tips** lives in the Game category.
- **One focus state everywhere:** a slightly pressed-in paper strip behind the focused row or button, accent-coloured text, and a
  small chevron cursor. It never relies on colour alone.

**How you get there:** the HUD menu bar (top right) has one icon per interface. Esc / Start opens Pause, and Journal
stones open the Journal on Notes.

## 2. One identity, different layouts

**Two families (agreed Nov 29):**
- **Paper** for screens you stop and read or choose in (they pause the game): Journal, Map, Pause, Settings,
  Inventory, and the full-screen story screens in section 5. Everything below in this section applies to them.
- **Floating overlay** for what stays on screen while you play: no paper cards; cream Jersey 10 text with a soft dark
  shadow (`Jersey10 SDF - HUD Shadow.mat`), gold accents (diamond, ring), soft dark fades, round medallions, white key
  caps (`Hud_KeyCap`). Art: `HudArt` (Art/UI/Hud). Built by `ModernHudBuilder`; `UIPrefabBuilder.ModernHud = false`
  brings back the old paper cards.

Every interface uses the same **materials, palette, type, components and behaviour**, but its **container and layout**
suit its job. The Journal is a book because you read it. The Map is a map because you look at it. Settings is a clear
panel because you change things in it. None of them copies the book's binding, pages or tabs.

### Shared: art materials
- **Humble Paper UI** pixel art at 2x (50 PPU on the 1080p canvas, 1 art px = 2 screen px), point filtered, never
  stretched except plain 9-slice edges. Cream paper, darker paper, flourish frames, ribbons, holders, tags, buttons,
  progress bars, close button.
- **Distressed paper used selectively:** torn edges and scraps where something is pinned or inserted, not on every
  panel. Structural parts (frames, buttons, sliders) stay clean.
- **Hand-drawn illustration** (pencil and watercolour, not pixel art) belongs to the Journal's content. The Map may
  use it for its illustrated parts (terrain, route lines). Settings and Inventory don't.

### Shared: palette
| Role | Colour |
|---|---|
| Paper | cream `#ECDDC0`, shadow paper `#BAA076` |
| Primary accent | moss green `#5B7A2E` (book, ribbons, buttons, bars); text `#4B6626`; done marks dark moss `#3E5420`. Set in `MenuTheme`; the pack's teal art is recoloured to it on build |
| Ink | `#222828` (text), soft ink `#5C584E` (secondary text) |
| Done / positive | green `#3E6230` |
| Attention / current | red `#B2443A` |
| Highlight | warm gold `#E8B246` |
| Players | P1 orange `#C4641C`, P2 cyan `#208096` |
| Behind menus | warm dark dim over the paused game |

### Shared: typography
- **UnifrakturCook** (blackletter): titles and section headings only.
- **Jersey 10** (pixel): all body text, labels, numbers, buttons, settings rows.
- **Caveat** (handwriting): only for Wren's handwriting in the Journal (and map annotations if the Map uses them).
  Never for controls or settings.

### Shared: components and states
- **Title ribbon**, **close button** (round holder and X, top right), **paper label tooltip**, **key caps** showing each
  player's real buttons, **arrow-tag button**, **progress bar** (the pack's thin bar, taller inside).
- **States** look the same everywhere: hover = lifts / lightens; pressed = darker; selected = cream and
  sticks out (tabs) or accent-coloured (toggles); unavailable = faded; gamepad / keyboard focus = a clear outline (needed by
  Settings and Map, which are navigated, not just read).

### Shared: behaviour
- Every interface pauses the game (MenuFreeze or the pause menu), hides the HUD menu bar, dims the game behind,
  and draws above the HUD.
- Only one interface is open at a time. Esc / gamepad B closes it, and that press never also opens Pause.
- Mouse clicks never reach gameplay. After a click, nothing stays selected, so Enter (P2's Interact) can't re-click it.

### Per-interface layout (planned)
- **Journal:** the approved book. Its tabs are the book's own sections (Notes, Quests, and Profile / Achievements if added).
- **Map (built, concept A):** a framed paper panel with the "Map" ribbon. Left: the region's painting on a torn
  parchment sheet, with a live layer drawn from the save (dashed path from Alderbrook, numbered cream discs, moss ticks
  for solved rooms, paper name banners, "?" until reached, red pin and "you are here", a parchment haze over unexplored
  land, clouds over locked regions, Wren's Caveat notes, a blackletter title scroll). Right: a darker torn card for the
  selected place (its part of the painting, solved / shards / machine part / journal with large icons, Travel here, totals).
  Left / Right step along the path; Enter / A goes to Travel here, again travels; Esc / B steps back, then closes.
- **Settings:** a single framed paper panel (flourish frame) with a ribbon header. Category tags sit along the top, and
  each row reads clearly as label, then control. Controls are pixel sliders, toggles and arrow selectors built from the
  pack's button and bar pieces. It must work fully with keyboard, gamepad and mouse.
- **Inventory:** a paper card with a grid of item holders (pack slots) and a detail card for the selected item.
- **Pause:** a small framed card with a column of buttons in the same style as Settings.

## 3. Code and art structure
- `JournalArt` already composes the shared Humble pieces (gitignored PNGs, committed metas). When the next interface
  is built, its pieces join the same pipeline, renamed to a shared paper kit if that reads better.
- Each interface keeps its own builder (`JournalUIBuilder`, then Map, Settings, ...) and its own runtime script. Shared
  behaviour (freeze, close keys, deselect) goes in one helper instead of being copied.
- No interface stores progress of its own. They all read the save, `RegionMapData`, `QuestItem`, `VillageFund` and story events.

## 4. Order and open decisions
- **Done:** Journal, Quests, Pause, Settings, Title, Map, Game HUD.
- **Decided (Nov 29):** Profile / Achievements is dropped. Inventory stays a separate screen, restyled last, and is
  the first thing cut if time runs out. The Dec 1 schedule comes first: playthrough (Nov 29), Windows build and
  controller test (Nov 30). Restyles fit around it.
- **Open: journal tabs.** The book also has Items, Map and Settings tabs as shortcuts that close it and open those
  screens. Recommendation: keep them (they work and cost nothing).

## 5. Screens outside the first plan (to restyle)

These were built before the identity above and never planned for a restyle. Each joins one of the two families.
The direction below is a proposal and still needs approval before any code is written.

| Screen | Now | Family | Proposed restyle |
|---|---|---|---|
| **Interact prompts, world labels** (`Label` prefab: mass labels, plate readouts, signs, float hint) | Dark rounded Unity panel, plain text | Overlay | **Built** (batch 1, `ac54467`): dark pixel plate with a gold edge (`Hud_Plate`), Jersey 10 with the HUD shadow (Font Scale 1.15), white key caps on prompts; callers keep their text colours (plate readouts stay green when pressed) |
| **Room title** (`RoomTitleBanner`) | Humble curved ribbon | Overlay | **Built** (batch 2): large cream title, gold flourish (`Hud_Flourish`), region or "Part n of 3" under it, on a soft band (`Hud_Band`) |
| **Room solved** (`SolvedBanner`) | Journal ribbon + paper card | Overlay | **Built** (batch 2): "Solved!" in gold + room name, flourish, takeaway and shard line on the band; gold flash kept |
| **Story toasts** (`StoryToasts`) | Paper note sliding in | Overlay | **Built** (batch 2): gold diamond and cream text on a dark fade from the screen edge; gold / light-moss labels |
| **Dialogue box** (`DialogueUIBuilder`) | Humble parchment sheets, portrait, ribbon name | Paper | **Built** (batch 3): topic choices with the Settings focus strip, cursor and focus colour (MenuTheme); "next" shows a white key cap per player with their colour dot; arrow in the accent colour |
| **Village Fund ledger** (`FundUIBuilder`) | Kit page (`UI_Page`), button rows | Paper | **Built** (batch 4): the Settings card and blackletter ribbon (PaperMenuBuilder.Fund), Bram's line, shard balance, ledger rows with price badge, green Fund / cream Need n more, moss tick + Funded; key hints footer; later: tilted moss "FUNDED" rubber stamp on funded rows and a faint anvil sketch in the corner (`Ledger_Stamp`, `Ledger_Anvil`). A torn-paper version was tried and dropped |
| **Engine assembly** (`EngineAssemblyBuilder`) | Kit page with the blueprint | Paper | **Built** (`9889247` + guide): menus' framed card and ribbon, drafting mat, cream slots, key-cap controls; one step at a time (slot glow, locks, gold target ring with tag), prompts at the cursor, 1/2 → 2/2 on heavy parts, step row; cursors are the players' head badges (bob, sweat when straining, sparkles on a fit). Mockups: Engine Assembly Screen – Mockups canvas |
| **Scene transition** (`SceneTransition`) | Black card, glow title, ink flourish | (its own) | **Built** (batch 5): blackletter title, the gold pixel flourish drawing in, progress as shard / part / room icon groups |
| **End-of-region cards** (`RegionFinale`), **Credits** (`CreditsRoll`) | Text cards over night, built in code | Paper | **Built** (batch 5): `StoryCardView` — parchment card + back sheet, title ribbon with blackletter heading, gold flourish, starry night; Wren's closing words in Caveat, signed; credits titles in blackletter |

**Suggested order** (most seen first, cheapest first): prompts and labels → room title, solved, toasts → dialogue
pass → Village Fund → transition, finale cards, credits → engine assembly → Inventory.

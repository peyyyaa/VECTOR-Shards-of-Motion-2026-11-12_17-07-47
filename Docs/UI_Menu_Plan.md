# UI & Menu Plan — The Little Laws

How the game's menus are organised and how they share one visual identity. The Journal and its Quests spread are
built and approved; everything else here is planned, not built yet.

## 1. Menu structure

| Interface | What it is | Layout | Status |
|---|---|---|---|
| **Journal** | Wren's field journal | Physical open book: cover, two pages, rings, title ribbon, side tabs | Built |
| ↳ Notes | Physics concepts, discoveries, sketches, ability explanations, Wren's notes (one entry per room) | Book spread | Built |
| ↳ Quests | Current goal, story checklist, optional goals, where we are, region progress, Wren's tip | Book spread | Built |
| ↳ Profile / Achievements | Milestones, accomplishments, things earned or unlocked (only if needed) | Book spread | Later, if needed |
| **Map** | The region map (Keeper's map) | Standalone map screen, **not** in the book: painted map + side card (concept A) | Built |
| **Settings** | Sound, Display, Controls, Game (Wren's tips) | Standalone panel: **sidebar of four categories + content pane** | Designing |
| **Inventory** | Items carried (Motion Shards, machine parts, key items) | Standalone interface, if kept | Planned (old panel works meanwhile) |
| **Pause** | Resume, restart room, journal, map, settings, return to village, quit | **Compact centred panel in grouped tiers** (see below) | Designing |

Progress statistics live in Quests (region progress), or in a Profile / Achievements spread if one is added later.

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

**How you get there:** the HUD menu bar (top right) has one tile per interface. Esc / Start opens Pause, and Journal
stones open the Journal on Notes.

## 2. One identity, different layouts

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
- **Order:** Settings and Pause, then Map, then Profile / Achievements (if needed), then Inventory.
- **Open: journal tabs.** The book also has Items, Map and Settings tabs as shortcuts that close it and open those
  screens. Keep them, or leave only the book's own sections?
- **Open: Inventory.** With few items, it could fold into Quests or a Profile / Achievements spread.

# Blind Delivery — Game Design Document (v2.0)

*Lemmings-style indirect control. A blindfolded courier carries up to 5 crates from point A to point B.*

> **Implementation update (Phase 8 + audio pass):** this document records what is actually built. The playable slice, fixed-step simulation, placement system, haptic patterns, accessibility settings, shop and a complete procedural sound-design layer are in code; bespoke level layouts, real SDK providers and leaderboard integration are still planned. Items marked *planned* are design intent, not shipped behaviour.

## 1. Core Concept

**Genre:** 2D vertical puzzle-platformer with indirect control (Lemmings-inspired) **Platform:** Mobile (iOS/Android), portrait orientation, one-handed play **Session Length:** 2–5 minutes per run **Target Audience:** Casual/puzzle players, accessibility-conscious gamers

**Elevator Pitch:** A blindfolded courier walks automatically from point A to point B, carrying a stack of crates in his hands. You can't control him. Instead, you place and move Guidance Objects (ramps, bridges, jump pads, cardboxes, crates, bubble gum, oil) to build his route, while Level Objects (audio beacons, wind breaks, spikes, falling objects) are authored into the level. Every crate that survives the trip earns you stars.

**Key design pillars:**

- One thumb, one screen: the whole level is always visible. No pan, no zoom.
- Constant juggling: items can be picked up and moved at any time, so the player is always doing something.
- Two layers of success: stars for delivering crates, points for playing efficiently.
- Blind identity: audio and haptics are the courier's world, and a first-class part of the experience.

## 2. Core Loop

1. **Level start:** the whole level is shown on one portrait screen. A prep countdown begins.
2. **Prep phase:** the player can already place items while the countdown runs. When it ends, the deliveryman starts walking from point A.
3. **Run:** the deliveryman walks automatically. The player places, grabs and moves items to guide him toward point B.
4. **Hazards and crates:** gaps, spikes, wind and traffic threaten the crates he carries.
5. **Arrival:** reaching point B ends the run. Stars are awarded for crates delivered, a points score and the run time are recorded for the leaderboard.
6. **Meta:** stars unlock upgrade tiers, credits buy them, then the next level in the route.

**Win condition:** reach point B with at least 1 crate. **Fail condition:** all crates are lost, or the deliveryman is destroyed by a hazard.

**Timer:** there is no fail timer. The only timer is the prep countdown at the start of the level, which gives the player time to read the map and place the first items. Its length is set per level.

## 3. The Deliveryman (AI Character)

### Movement

- Constant forward velocity, configurable per level (1.5–3.5 m/s).
- Turns around 180° when he bumps into a wall or a blocking object.
- Cliff behaviour: he walks off ledges and falls under gravity.
- Levels run top to bottom, or in some levels bottom to top. Jump pads and Wind Breaks are the main tools for going up.

**Implementation status:** the flat A→B walk, wall turns, ledge falls and delivery state work in `MountainsTraining1` and `MountainsTraining2`. Speed lives in per-level `LevelData` (`deliverymanSpeed`), falling back to `GameBalance.DeliverymanSpeed` only for scenes with no LevelData. Crate loss on long falls is wired through the fixed-step simulation.

### Crates

- Every run starts with 3 crates. The Box Capacity upgrade raises this to up to 5.
- Crates are carried in his hands at a fixed point, stacked one on top of another. Stack height equals the number of crates he carries (max 5).
- **Fall rule:** a fall of **at least** the Safe Fall Height loses 1 crate from the top of the carried stack. Safe Fall Height is a single global value stored in the game data, currently 3 cells. It is the same for every level and can be changed to 2 later as a balance decision. Cardboxes and ramps are the designed way to survive longer drops. Losing one flashes the courier three times while the top box falls through the map and disappears; no crate is left on the floor.
- The safe fall height is shown in-game with a faint marker at platform edges so players can read it at a glance.

| State | Behaviour | Visual |
| --- | --- | --- |
| Carried | Stacked on head, moves with deliveryman | Stacked crates |
| Dropped | Top box falls through the map and disappears; no floor crate is created | Courier flashes 3 times; box falls away |
| Lost | Falls off-screen or destroyed | Poof + sound |
| Delivered | Reaches point B with the deliveryman | Confetti + score + run time |

### Sensory Model (the "blind" mechanic)

- **Passive echolocation (always on):** a continuous forward scan cone that updates at the refresh rate.
- **Footstep rhythm:** audio pitch changes with surface (concrete, wood, metal, grass).
- **Edge warning:** a rising tone when approaching a cliff.
- **Beacon ping:** directional audio toward level-authored audio beacons.
- **Haptic compass:** vibration intensity shows proximity to the next guidance object.

### Ledge Slow-Down (unlockable)

- Not active at the start of the game. **Level 1 of the Echolocation Slow-Down upgrade unlocks it**, and levels 2 and 3 make it stronger.
- When the scan detects a ledge within range, the deliveryman automatically slows for a short time.
- Feedback: a brief focus vignette, a low hum, and a steady slow haptic pulse while slowed.
- Early levels must be forgiving without this ability, since players won't have it yet.
- Stacks with the Haptic Sensitivity upgrade for earlier detection.

## 4. Guidance Objects (Player Tools)

### Placement and movement

- **One-handed flow:** tap an item in the toolbar, then tap the map to place it anywhere. No dragging from the toolbar is needed.
- **Select a placed item:** tap it. It highlights; tap a valid map spot to move it there (same point cost as a drag), tap it again to deselect, or tap another item to switch. This also works after the item has already been repositioned.
- Items can be placed anywhere on the map as long as the spot is valid. Green ghost means valid. Red ghost means invalid (overlapping the floor, a wall or another object). There is no rectangular map boundary: the only rejections are overlapping solids/objects and taps on the UI/HUD.
- **Move at any time:** the player can press and hold a placed item and drag it to a new spot, including while the deliveryman is walking. This keeps the player constantly engaged.
- **Item cooldown:** after an item is placed or moved, a small cooldown ring shows under the item. It cannot be moved again until the cooldown ends. This stops last-instant teleporting of a ramp under the deliveryman. Selecting it during the cooldown is allowed, but the move is blocked and the selected item is tinted red so the wait is legible.
- **Tool set per level:** each level grants a fixed set of tool *types* (for example, Crate, Jump Pad and Cardbox). The player has exactly **one instance of each** granted type. Copies beyond the first come only from the **Items on Map** upgrade (§7), assigned in the pre-level menu.
- **Cardbox side contact:** walking into the side of a cardbox squashes it flat so the deliveryman keeps walking in the same direction. A flat cardbox is inert and stays in the world as a grabbable item; picking it up and placing it again restores it to a full, functional cardbox. Landing on top still cushions the fall as before.
- Cancel a placement with a long press on the ghost.

**Arrival presentation:** every guidance object shows `uiSprite` while dragging, plays shared `destroyCrate` when placed/moved and settled on the floor, then swaps to `inGameSprite`. `Gameplay/Items/ItemArrivalAnimation` triggers Unity `Animator`; `Assets/Animations/destroyCrate.anim` drives `SpriteRenderer.m_Sprite`, and its Unity Animation Event calls `ShowInGameSprite`. `ItemAnimationBuilder.Rebuild` (menu `BlindDelivery/Items/Rebuild Arrival Animation`) rebuilds `crateDestroyAnimation` frames, `destroyCrate`, `ItemArrival` / existing `Cardbox` controllers, and prefab wiring. Gameplay and physics are unchanged.

**Implementation note:** all world physics uses the new 2D Physics Core (`Unity.U2D.Physics`), never legacy `Rigidbody2D`/`Collider2D`/`Physics2D`. The toolbar item icons (`sprite_crate*`) are UI-only and have no physics bodies.

### Object types

Objects fall into two categories:

- **Guidance Objects** — player tools. The player taps one in the toolbar, then drags and drops it in the world (GDD §4 placement rules). These are the only objects that appear in the HUD.
- **Level Objects** — authored into a level by the designer. They are part of the level layout and can never be selected or moved by the player. They never appear in the HUD.

#### Guidance Objects

| Object | Effect | Physics |
| --- | --- | --- |
| Ramp | Bridges a 1-cell height gap | Static, friction 0.8 |
| Bridge | Bridges a 1-cell width gap | Static |
| JumpPad | Sends the deliveryman 5 cells upward | Impulse force |
| Cardbox | Prevents crate loss on long drops | Soft body, deforms |
| Crate | Closes a 1-cell gap or blocks a path so the player can change direction | Static |
| Bubble Gum | Slows down the deliveryman | Trigger zone |
| Oil | Speeds up the deliveryman | Trigger zone |

#### Level Objects

| Object | Effect | Physics |
| --- | --- | --- |
| Ramp | Bridges a 1-cell height gap, authored into the level | Static, friction 0.8 |
| Audio Beacon | Emits a directional ping (1s) | Audio only |
| Wind Break | A wall of wind that sends the deliveryman 5 cells upward | Trigger zone |
| Spikes | Kills the deliveryman | Hazard trigger |
| Falling Objects | When the deliveryman passes the trigger, they fall on him and make him lose one delivery box | Trigger + falling body |

## 5. Scoring: Stars and Points

### Stars (crates delivered)

- Every level has a target of 3 crates.
- 3 crates delivered = 3 stars. 2 crates = 2 stars. 1 crate = 1 star. 0 crates = fail.
- **Bonus stars:** with the Box Capacity upgrade the deliveryman can start with up to 5 crates. Delivering 4 gives a bonus star, and delivering all 5 gives the top **"3 stars plus plus"** rating.
- Bonus stars are shown in gold, separate from the normal three, so players without the upgrade never feel punished.
- Stars come only from crates. Nothing else affects them.

### Points (efficiency, leaderboard)

- Each level has its own **fixed starting point pool**, set by the designer. Puzzle-style levels can have bigger pools than fast-paced ones, which makes the pool a level balancing tool.
- Moving or placing an item drains a small fixed amount from the pool. The first placement of each item is free, and only moving it costs points.
- Costs are fixed per item type and authored on the item definition; levels only choose which types exist, never their price.
- Points floor at zero. They never cause a fail, and nothing adds points back.
- The final score is whatever is left when the deliveryman reaches point B. Crates do not add points.
- The pool is shown as a visible meter on the HUD.
- Points feed the **points leaderboard** (planned). Run seconds feed a separate **speedrun leaderboard** (planned). A daily route is out of scope.

### Run timer

- Every run records a **run time**: how long the player takes to complete the level.
- The timer starts when the prep countdown ends and the deliveryman starts walking; it stops when the run ends, delivered or failed.
- The elapsed time is displayed on the end-of-run result screen alongside stars and score.
- **Scoring impact is deferred:** the timer is recorded as a level result but does not change stars or points yet. It is the intended ranking key for the speedrun leaderboard; no score bonus is applied.

### Replay loop (three passes per level)

The same level is replayed with a different goal each time. Players are free to replay any level at any point; this is the intended progression, not a forced sequence.

1. **First pass — normal run.** Complete the level with the base tool set and deliver the target crates. The goal is to finish and earn stars.
2. **Second pass — more deliveries.** After unlocking the **Box Capacity** upgrade, replay the level to carry more crates and finish with more stars: 4 crates adds a gold bonus star, 5 gives the **"3 stars plus plus"** rating. This is how a cleared level is improved without changing the level itself.
3. **Third and later passes — speedrun.** Replay to finish in the shortest time and by the shortest route possible. The run timer is the feedback; players try to beat their own best time.

Only the best result per level counts toward the star total used by upgrade gates, so replaying never double counts stars and never takes stars away. Best time is recorded as a separate per-level result alongside best stars and best score; it does not affect stars or points yet (see Run timer above). The result screen offers a bottom-bar **NEXT** action that follows the tutorial route.

## 6. Level Structure

Every level fits on one portrait screen. The grid is narrow and tall, roughly 8–10 cells wide and 14–20 cells tall, so the deliveryman zigzags between platforms like a pinball. Most levels run from A at the top to B at the bottom. Some run from the bottom up, using JumpPads and Wind Breaks.

**Level data (per level):**

- seed
- width and height in cells
- start point A and end point B
- crate target: always 3
- prep countdown length (seconds)
- tool set: the items granted for this level
- point pool: the fixed starting points for this level
- deliveryman speed
- hazards and wind configuration

**Game data (global, not per level):**

- Safe Fall Height: 3 cells (may become 2 after balance testing)
- point cost per item type, authored once on each item definition (no per-level override)

### Progression

Each mechanic is introduced exactly once. Later worlds combine or intensify it.

| World | Levels | New mechanics introduced |
| --- | --- | --- |
| Tutorial | MountainsTraining1, MountainsTraining2 (authored) | Ramp, Bridge, JumpPad, Cardbox, basic audio (footsteps, edge warning) |
| Downtown | 6–15 | Audio beacons, Wind Breaks, spikes, falling objects |
| Industrial | 16–30 | Cardboxes, moving platforms |
| Harbor | 31–50 | Fog (limits echolocation), currents |
| Skyline | 51+ | Verticality, multi-path, time dilation |

Each world must award enough stars to unlock the upgrades players need next.

**Implementation status:** `MountainsTraining1` and `MountainsTraining2` are the authored levels — two entries in the
Mountains Training world's `levelIds`. Their runtime prefabs are `Assets/Resources/Levels/MountainsTraining1.prefab` and
`MountainsTraining2.prefab`; tuning lives in `Assets/Data/Levels/MountainsTraining 1.asset` and `MountainsTraining 2.asset`.
The other worlds in the table are future design
work, not shipped data. A/B and the intermediate `Point2`–`Point5` markers drive the platform
generator described in the Technical Architecture plan.

**What `WorldData` is for:** it is the designer-authored table of contents for a world — an ordered
list of level ids, the star total that gates the world, the mechanic it introduces and a background
sprite. It is not a level, a save file, or a layout: layouts live in level prefabs under `Resources/Levels` (the
authoring is done directly on the level prefab in `Resources/Levels`; scoring lives in Core, and best results
live in the save service. Runtime reads the world assets (`Resources/Worlds`) to decide which level
**NEXT** leads to and which background to draw, and the validator rejects worlds that reference
unknown or double-claimed levels. Adding a world or swapping its art is an Inspector edit, not a
code change.

Phase 9 added one `WorldData` asset (`Assets/Resources/Worlds/Mountains Training.asset`, id `MountainsTraining`) with `MountainsTraining1` and `MountainsTraining2` as its level ids, plus a stored reference solution on its LevelData. `BlindDelivery/Validate/Solvable Levels` runs each solution
through the real SimulationRunner headlessly; the build gate and CI run both validators. The level
authoring window clones the template level prefab into `Resources/Levels` and opens the Editor host
scene with that level selected, and draws A/B plus the safe-fall limit in the Scene view. Final hand-authored layouts for the full 50-level roster remain designer work.

Runtime now uses two host scenes: `Gameplay` (the boot target) loads level prefabs from
`Resources/Levels` by id, and `Editor` is the same host with a configurable start level for authoring
and Play Mode testing. The result screen is opaque and full-screen and stays up until the old level
is unloaded and the next one instantiated.

### Leaderboard (planned)

- Two rankings on the same levels: **most points** (efficiency) and **fewest seconds** (speedrun).
- No date-based rotation and no daily route; this feature was cut from scope.
- Ghost replay and platform leaderboard integration remain planned (Phase 10).

## 7. Upgrade System (Persistent)

Every upgrade tier has two requirements. **Stars** act as a gate: the player must have a total number of stars to unlock the tier, and stars are never spent. **Credits** are the spending currency that buys the tier. The star total counts the best result per level, summed, so replaying a level never counts twice. The shop shows the requirement clearly, such as "needs 30 stars" with a progress bar.

| Upgrade | Max level | Effect | Credit cost curve |
| --- | --- | --- | --- |
| Items on Map | 5 | +1 instance of a tool chosen in the pre-level menu per tier (one instance of each granted tool is free) | 100/250/500/1000/2000 |
| Echolocation Range | 4 | +1.5m scan radius per level | 150/400/800/1600 |
| Echolocation Refresh Rate | 4 | −0.25s scan interval per level (base 1.0s) | 150/400/800/1600 |
| Echolocation Slow-Down | 3 | Lv1 unlocks the ledge slow. Lv2 and Lv3 make it stronger and longer | 200/600/1800 |
| Box Capacity | 2 | Start with 4, then 5 crates. Extra crates are bonus-star crates | 500/1500 |
| Prep Time | 3 | +15s prep countdown per level | 200/600/1800 |
| Haptic Sensitivity | 3 | Detects ledges 1 cell earlier per level | 100/300/900 |
| Beacon Duration | 3 | +2s ping duration on top of the 1s base | 100/300/900 |
| Cargo Insurance | 3 | 1 crate survives loss per run | 300/900/2700 |

**Pre-level allocation:** Items on Map is owned globally but spent per level. Every level start
(including replay and NEXT) opens a compact menu listing only the tool types that level grants.
The player assigns exactly the number of purchased tiers as extra instances, may stack several on
one type, and confirms with START at the bottom. The choice is saved globally and applies to every
level granting that type; the menu always opens with the saved choice pre-selected so a replay is
a quick confirm.

**Star gates (implemented, starting values):** all star totals count the best result per level.
Tier gates are 0/5/12/24/40 (Items on Map), 0/8/18/30 (Range and Refresh), 3/10/24 (Slow-Down,
Prep Time, Haptic Sensitivity), 6/20 (Box Capacity), 5/14/30 (Beacon Duration) and 8/20/40
(Cargo Insurance). These are tuning values, not final balance.

**Currency (implemented):** a level's first completion grants 100 credits; replays grant nothing.
Daily bonuses, rewarded-ad credit boosts and purchases are planned but not implemented. Stars are
never spent — they only gate tiers.

## 8. Controls & UI

The whole level is always visible in portrait. There is no pan and no zoom. Everything is reachable with one thumb in the lower 60% of the screen.

| Action | Gesture |
| --- | --- |
| Select item | Tap it in the toolbar, or tap a placed item to select it again |
| Place item | Tap a valid spot on the map |
| Move placed item | Press and hold it, then drag to a new spot; or select it with a tap and tap a valid spot |
| Cancel placement | Long-press the ghost |
| Settings / Shop | **SETTINGS** in the Main Menu; **SHOP** in the bottom action bar |

**Toolbar (bottom):** shows the level's tools with icon, a cooldown ring under each placed item
and the number of instances still available in each slot. A slot showing 0 is greyed out.
Locked objects are greyed out, and tapping one opens the upgrade screen.

**Carried boxes:** the three box sprites stack on the courier and mirror with him when he turns —
both the sprite flip and the stack's horizontal offset follow the state machine's facing.

**Implementation note:** every actionable button (toolbar tools, SHOP, CLOSE, REPLAY, NEXT)
lives in one bottom action bar pinned near the bottom of the portrait screen. Verified in the live
Editor at ~95% of document height for primary buttons and ~86% for tool buttons. No action control
belongs in the top HUD: one-handed reach is a requirement, not a preference.

**HUD (top):**

- Crate counter (icons: carried, lost)
- Prep countdown, shown only before the deliveryman starts
- Point pool meter, draining as items are moved
- Echolocation status (sweep indicator showing the refresh rate)

## 9. Audio & Haptics (The "Blind" Identity)

| Layer | Implementation |
| --- | --- |
| Footsteps | 4 surface types × 3 speeds × 2 weights (light/loaded) |
| Passive echolocation | Continuous low hum, pitch rises near ledges, spatialized, with occlusion |
| Beacon ping | 880Hz pulse, Doppler if moving |
| Edge warning | Rising Shepard tone, volume = proximity |
| Crate events | Distinct sounds for pickup, drop, loss and delivery |
| Item placement | Satisfying "thock", pitch = object type |
| Ambient | District-specific (traffic, wind, machinery) |

**Implementation status:** passive echolocation is a procedural hum in `EcholocationAudio` (pitch
rises with proximity) and the haptic vocabulary below is authored as engine-free pattern data in
`HapticPatterns`. Playback is currently a timed sequence through `Handheld.Vibrate` with intensity
scaling and cue supersession; native per-motor amplitudes (iOS Taptic / Android VibrationEffect)
are planned. Footsteps (4 surfaces × 3 speeds × 2 weights), the rising edge tone, beacon ping, crate
events, per-item placement thocks and three district ambience loops are present as deterministic
layered synthesised clips in `Assets/Audio`, keyed by `AudioCueKeys`, generated by
`Tools/generate_audio.py`, and played by `AudioCueBridge`. Additional wired cues cover jump-pad and
wind launches, cushioned landings, cardbox breaking, hazard hits/crate loss, speed-up/slow-down,
prep-countdown ticks and GO, and result failure. Keys are stable so recorded replacement takes can be
swapped in without touching gameplay. Haptic-only mode silences both audio buses and the hum while
keeping haptics.

**Haptic patterns (target backend: iOS Taptic / Android VibrationEffect):**

| Event | Pattern |
| --- | --- |
| Edge warning | 3 rapid pulses, increasing intensity |
| Crate lost | Heavy double-thud |
| Crates delivered | Crisp triple-tap |
| Item placed or moved | Light tap |
| Beacon ping direction | Left/right motor differential |
| Ledge slow active | Steady slow pulse (1Hz) while slowed |
| Ledge detected | Single sharp tap when the passive scan finds a ledge |

## 10. Accessibility (First-Class)

| Feature | Implementation |
| --- | --- |
| Screen reader | Full UI narration, grid coordinates announced |
| Haptic-only mode | All audio translated to haptics, zero audio required |
| High contrast | 4.5:1 minimum, toggleable outlines |
| Colour blind | Deuteranope, Protanope and Tritanope palettes |
| One-hand mode | Default design. All UI reachable in the lower 60% of the screen |
| Reduced motion | Disable camera shake, parallax and particles |
| Text scaling | 100%–200% Dynamic Type support |
| Audio description | Optional narrator for level events |
| Assist mode | Optional slow-motion or pause-and-place for item placement |

**Implementation status:** haptic-only, high contrast, assist mode, text scaling (100–200%) and the
three colour-blind palettes are persisted settings with a **SETTINGS** screen reached from the Main Menu. A presenter
applies high-contrast/palette/assist styling and scales labels; the palettes currently change panel
colours only, and assist mode has no slow-motion behaviour yet. Screen reader, audio description
and reduced motion remain planned.

## 11. Monetization

| Vector | Implementation |
| --- | --- |
| IAP | Credit bundles, upgrade bundles, cosmetic packs, no-ads |
| Rewarded ads | Retry a failed level, credit boost, extra prep time |
| Battle pass (seasonal) | Cosmetic trail, exclusive item skins, bonus credits |
| No forced ads | Opt-in only, respects consent |

Stars gate upgrades and cannot be bought, so progression stays skill-based.

**Implementation status:** all providers are stubs behind service seams (`IAdService`,
`IPurchaseService`, `IGameServices`, `INotificationService`). No store, ad SDK or battle pass is
integrated; no rewarded retry flow is wired.

## 12. Risks & Mitigations

| Risk | Likelihood | Impact | Mitigation |
| --- | --- | --- | --- |
| Blind mechanic too frustrating | Medium | High | Extensive tutorial, generous echolocation, assist modes |
| Tap-and-move controls fiddly on a small tall screen | Medium | High | Large hit targets, snap-to-grid, generous touch tolerance, item cooldown ring |
| Audio/haptics not distinctive enough | Medium | High | Iterative playtesting with blind and low-vision consultants |
| Levels unsolvable or too hard | Low | Medium | Validator pass plus manual curation for the first 50 levels |
| Point pool and star gates poorly balanced | Medium | Medium | Per-level playtesting of pools, tune star thresholds per world |
| Accessibility scope creep | Medium | Medium | Define MVP accessibility first, iterate post-launch |

## 13. Open Questions

- Final balance of the tier star gates and credit costs (current values are starting points).
- Point pool size and per-item move costs for each bespoke level; defaults live in `GameBalance`.
- Cooldown length per item type (defaults live in `GameBalance`).
- Whether Safe Fall Height changes from 3 to 2 after balance testing.
- Layout of tutorial levels 1–5 and the later worlds (designer-authored).
- Audio layer authoring and native haptic backend.
- Platform leaderboard integration for points and seconds; no daily route.
- Launch checklist and technical architecture, moved to a separate tech doc.

*End of Design Document — v2.0*

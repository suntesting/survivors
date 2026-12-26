# Survivors — Game Design Document

*Working title: "Survivors" (placeholder, to be renamed). Draft v0.6 — 2026-12-26.*

## 1. Vision

Survivors is a co-op, top-down survival shooter that combines the moment-to-moment combat and multiplayer structure of **The Horde Wants You Dead** with the build variety and long-term progression of **Yet Another Zombie Survivors**. Players choose a class, fight off escalating waves of enemies for the length of a round, and build a run out of upgrades chosen on the fly, while a persistent meta-progression layer (XP → skill points → skill trees) carries over between games.

The pitch in one line: *the tight, skill-based dodge-and-shoot combat of Horde, with the class variety, build depth, and replayable maps of YAZS.*

**Theme (v0.6):** the fights are a wild, deadly TV game show, in the spirit of the arcade classic *Smash TV*: contestants are sent into studio arenas to survive and win cash and prizes, in front of a roaring audience. Names, characters and art are our own.

## 2. Genre & Platform

- Genre: Top-down survival action / "bullet heaven," co-op.
- Platform: PC via Steam at launch, with Steam Workshop support for mods.
- Players: 1–4, online co-op (matching The Horde Wants You Dead's player count).
- Input: keyboard/mouse focus for v1; controller support is a stretch goal, not blocking for the first playable build.
- Engine: Godot 4.6 (C#/.NET), Jolt Physics, Forward+ renderer — already scaffolded in the project (see §13).

## 3. Core Gameplay Loop

The moment-to-moment loop is inherited from both reference games and stays intentionally simple:

1. Players drop into a map and enemies begin spawning continuously, growing tougher as the round timer advances.
2. Players move, aim, shoot, and use **spacebar to dodge/roll** away from danger — the core skill-expression mechanic carried over from The Horde Wants You Dead.
3. Enemies drop **coins** (v0.6; this replaces the 30-second clock). Coins a player picks up fill that player's **XP bar**. When it is full, the game freezes for everyone while that player picks **1 of 3 random upgrades**, which last for the rest of the round (§3.1).
4. The money is also the show's prize money, shown as cash on the scoreboard.
5. **Surviving a full round** pays **skill points** (currently 5, in any mode), spent between rounds on the permanent tree of the class that was played. Losing pays nothing.
6. The round ends when the timer expires (a win, if players survive) or the party is wiped (a loss).

This gives Survivors two progression tracks per the "Zombie Survivors" genre convention:

| Track | Trigger | Granted by | Spent on | Persistence |
|---|---|---|---|---|
| In-run build | XP bar full | Coins picked up, per player | 1 of 3 upgrades | Resets every round |
| Meta progression | Surviving a full round | Skill points | The played class's skill tree, which also opens stages (§9) | Persists across all rounds |

### 3.1 Upgrade Cadence

Each level costs a little more XP than the last. The curve is tuned so that a full round gives about 40 upgrades when most coins are picked up. Every mode sends out the same number of enemies (§9.1), so every mode gives about the same number of upgrades.

**Needs playtesting for co-op:** the freeze stops everyone while one player chooses, so four players levelling separately could mean up to four times as many pauses.

## 4. Controls & Movement

- Movement: WMASD / left stick, standard twin-stick-style aiming (mouse or right stick).
- **Dodge/Roll: Spacebar** — a short-distance, likely-invulnerable-frames dash, directly carried over from The Horde Wants You Dead. This is the primary defensive tool and should remain skill-expressive (limited by a cooldown, not a resource, so it stays readable and fair in co-op).
- **Aim: manual** (Horde-style, not YAZS's auto-aim) — locked in to preserve Horde's skill-based identity, which is the gameplay feel Survivors is keeping. Weapons fire via mouse button/trigger, aimed by the player.
- Deployable abilities: bound to dedicated ability keys (e.g., Q/E/R), on cooldown, separate from weapons — this is the YAZS-style addition.

## 5. Classes

**First roster (v0.6):** Soldier (playable now), then Pyro, Huntress, Knight and Mercenary. Each has its own permanent tree of stat boosts and unlockable abilities.

YAZS ships with 9 unlockable survivors (SWAT, Engineer, Tank, Huntress, Ghost, Medic, Mechanic, Pyro, Ranger), each with distinct weapons, stats, and cross-class synergies. Survivors should launch with a smaller roster and grow it post-launch rather than trying to match that count on day one.

Recommended launch scope: **4–6 classes**, one archetype each, so every class feels distinct and multiplayer parties naturally cover different roles:

| Archetype | Combat role | Notes |
|---|---|---|
| Assault | Generalist, balanced damage/survivability | Easiest onboarding class |
| Heavy/Tank | High HP, crowd control, slow | Front-line, absorbs aggro |
| Ranger/Sharpshooter | High single-target damage, low HP | Rewards positioning + dodge timing |
| Engineer/Support | Deployables-focused (turrets, traps) | Leans into the deployable-ability system |
| Medic (stretch) | Team sustain, buffs | Strongest in co-op, weak solo |
| Pyro/Demolitions (stretch) | AoE, area denial | Grenade/fire-focused, echoes Horde's grenade play |

Each class needs: a starting weapon, a unique deployable ability, a class-specific skill tree (§7), and at least one passive that encourages a distinct playstyle so classes feel different even before skill points are spent.

**Class choice is freely swappable between rounds** (not locked per session like YAZS survivors) — since skill points are earned per class, swapping lets a player build toward whichever class they're currently investing in.

## 6. Weapons & Deployable Abilities

Two distinct systems, matching YAZS's separation of weapons from abilities:

- **Weapons**: the class's core damage dealer(s). In YAZS, weapons can be upgraded through several tiers (damage, cooldown, and eventually an "evolution"). Survivors should support in-run weapon upgrades (via the timed choice-of-3 upgrade offers, §3.1) plus permanent weapon upgrades unlocked through skill points, echoing both games. Target 8–12 weapon types at launch across all classes (some class-exclusive, some shared).
- **Deployable abilities**: turrets, traps, elemental effects (fire/electric/chemical per YAZS), buffs, or timed team-wide effects (YAZS's "frenzy" burst is a good reference point). These are the clearest opportunity to differentiate Survivors from Horde, which intentionally avoids "overpowered survivors-like abilities." Recommend 1–2 deployables per class at launch, expandable via the skill tree.

Both weapons and abilities should be moddable in principle (data-driven definitions) to support Steam Workshop content later (§12).

## 7. Skill Trees

Meta-progression layer, spent between rounds using skill points earned by surviving rounds:

- One **shared/general tree** covering account-wide stats (health, move speed, XP gain) — mirrors YAZS's general tree.
- One **per-class tree** customizing that class's weapons, deployables, and passives.
- Points should be **freely respec-able** (YAZS convention) so players can experiment without punishment — this matters more in Survivors than YAZS since classes are meant to be swappable.
- Skill trees are the main reason a player returns to a map they've already beaten (see §11's replay design) — they should have enough depth that a fully-cleared 20-minute round still leaves obviously unspent power on the table.

## 8. Enemies & Difficulty

- Continuous spawning, ramping in both quantity and enemy toughness over the course of a round — same escalation shape as both reference games.
- Recommend defining a **spawn schedule** as a difficulty curve over the round's total duration (enemy types + counts per time bucket), since this schedule is also what gets scaled for the shorter game modes (§9.1).
- Boss or elite spawns at fixed intervals (e.g., end-of-round boss, mirroring YAZS's Boss Rush and Horde's escalating waves) are recommended but not yet scoped.
- **Enemy count scaling by player count is an open question that needs playtesting, not a design decision to lock in from theory.** The spawn schedule already has one multiplier axis (the mode's round-length ratio, §9.1); player count is a second, independent axis on the same schedule, and the two need to compose sensibly (e.g., a 4-player Blitz round is scaled on both axes at once). Naive linear scaling (4× enemies for 4 players) risks producing wave sizes that are unreadable or unfair to fight through at once, especially layered on top of the faster spawn-rate modes — this needs to be tuned empirically once there's a playable build, not decided on paper. Treat the initial multiplier as a placeholder to be replaced by playtest data.

## 9. Maps & Game Modes

**Stages (v0.6).** Each stage has its own look and enemies. The first is open from the start; every 10 skill points invested in one class's tree open the next: 1. zombies, 2. werewolves and vampires, 3. robots, 4. high fantasy (slimes, gryphons), 5. aliens (little green men, saucers), 6. cosmic horrors (fish-men, tentacle monsters). More later.

Multiple maps, each supporting all game modes described below (YAZS ships 5 maps with multiple difficulty modes; Horde ships 5 campaign levels + Endless). Recommend launching with 2–3 maps and expanding post-launch, same reasoning as the class roster.

### 9.1 Session length and the 20 / 15 / 10 minute structure

The core game mode is a **20-minute round**: survive the full spawn schedule and the round ends in a win.

After a party **wins** the 20-minute round on a map, that map unlocks two shorter variants, intended for replayability once players know the map and want a faster, denser run for the same XP payout:

| Mode | Round length | Spawn rate vs. 20-min baseline | Enemy count |
|---|---|---|---|
| Standard | 20:00 | 1.0× (baseline) | N (full schedule) |
| Fast | 15:00 | 1.33× faster (33% faster) | N (same as baseline) |
| Blitz | 10:00 | 2.0× faster (100% faster) | N (same as baseline) |

**Math, confirmed:** the spawn-rate multiplier is derived directly from the round-length ratio, so the full enemy schedule finishes exactly as the clock runs out on every mode:

- Fast (15:00 = 75% of the 20:00 baseline) needs the spawn rate at **1 ÷ 0.75 = 1.333× (33% faster)** to fit the same enemy count N into 900s instead of 1200s.
- Blitz (10:00 = 50% of the 20:00 baseline) needs the spawn rate at **1 ÷ 0.5 = 2.0× (100% faster)** to fit the same enemy count N into 600s instead of 1200s.

This replaces the originally-specified +25%/+50% figures, which would have left the last ~1/3 (Fast) to ~1/3+ (Blitz) of the enemy schedule unspawned when the shorter round's clock ran out. With 33%/100%, every mode plays through the identical enemy count and full difficulty curve — just compressed into less time — which is the cleaner design for "same XP payout, faster once you know the map."

### 9.2 Other modes (post-launch)

YAZS's mode roster (Hardcore, Endurance/Infinite, Extermination, One Hit, Boss Rush) and Horde's Endless mode are good references for modes to add after the core 20/15/10 structure ships: an Endless mode (no win condition, pure high-score survival) is the most natural next addition given the existing spawn-schedule system.

## 10. Multiplayer

- 4-player online co-op, matching The Horde Wants You Dead.
- Shared world, shared enemy spawns (not per-player instanced), consistent with both reference games' "everyone fights the same horde" structure.
- **Coins and XP bars are per player** (v0.6, §3). Everyone freezes while one player picks an upgrade.
- **Skill points are shared success**: everyone who took part is paid when the squad survives the round.
- **Needs playtesting**: how enemy count and/or per-kill XP should scale with player count (§8) — e.g., whether a 4-player party should face 4× the enemies of a solo run, or something sub-linear to keep wave density manageable, and whether XP-per-kill should adjust inversely if enemy count scales up so total XP earned per round stays balanced across party sizes.

## 11. Steam & Steam Workshop

- Steam release with Steam achievements/stats.
- Steam Workshop support for mods — implies weapons, enemies, maps, and possibly classes should be defined in data (resources/JSON) rather than hardcoded, so the same authoring path modders use is the one the game ships with. This is a foundational architecture decision and should be locked in early rather than retrofitted.

## 12. Art & Audio Direction

Not yet defined — flagged as open. Both reference games use a 3D top-down perspective (YAZS: "grungy," Call of Duty–esque aesthetic with varied enemy designs; Horde: visceral top-down shooter with toggleable gore). Survivors' "better graphics" goal (relative to Horde specifically) suggests targeting a higher fidelity 3D top-down look; needs its own art-direction pass before asset production starts.

## 13. Technical Foundation

Already scaffolded in the project:

- **Engine**: Godot 4.6, "Forward Plus" rendering.
- **Language**: C#/.NET.
- **Physics**: Jolt Physics (3D) — confirms the 3D top-down direction rather than 2D sprites.
- **Rendering backend**: Direct3D 12 on Windows.

Recommended near-term technical decisions to make alongside this GDD: data-driven definitions for weapons/enemies/abilities (for Workshop support, §11), a networking approach for 4-player co-op, and a spawn-schedule system that can be scaled by the mode multipliers in §9.1.

## 14. Open Questions

Resolved so far: manual aim (§4), freely swappable classes (§5), coins fill a per-player XP bar for upgrades, and skill points come from surviving rounds (§3, v0.6), the 20/15/10-minute spawn-rate math (§9.1 — 33%/100% faster), and launch roster scope (§5–§9 — 4–6 classes, 8–12 weapons, 2–3 maps, confirmed as the starting target).

Still open:

- **Needs playtesting, flagged as a real risk, not just a detail**: enemy count (and possibly per-kill XP) scaling by player count (§8, §10). Whether a 4-player party should fight 4× the enemies of a solo run, or a sub-linear scale to avoid unmanageable wave density, can't be settled on paper — treat whatever multiplier ships first as a placeholder to be tuned from playtest data.
- Deployable ability specifics per class (turret/trap/elemental/buff — §6) — concepted at a high level, not yet designed individually.
- Boss/elite spawn cadence within the 20-minute schedule (§8) — recommended but not scoped.
- Art & audio direction (§12) — not yet defined.
- Networking approach for 4-player co-op and the data-driven content format for Workshop support (§13) — foundational, needs to be locked in early.

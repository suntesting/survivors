# Survivors — Alpha Build Notes (v0.3)

**The sections up to "How to test" describe the first builds from August 2026 and are partly out of date. The dated sections from "Character models" on are current, and the game-show update at the end replaces the 30-second upgrades, XP-based skill points and shared skill tree described earlier.**

*Companion to [game-design-document.md](./game-design-document.md) and [testing.md](./testing.md). Written 2026-08-21, updated 2026-08-22.*

## What this is

A first playable vertical slice of the core loop from the GDD: one class (grey-box, no art), one arena, manual-aim shooting, spacebar dodge/roll, one enemy type with a ramping spawner, the shared XP pool, and the resolved 30-second upgrade-choice cadence (including the Fast/Blitz doubled-payload math). It is **single-player only** — 4-player co-op networking (GDD section 10) is deliberately out of scope for this pass; the code is structured so multiplayer can be layered in later (see "Known gaps" below) rather than built now.

**2026-08-22 update:** meta-progression (GDD section 7) is now implemented — round XP converts to skill points and persists to disk between sessions, and there's a real skill-tree spend screen shown before and after every run. See "What's implemented" and "Persistence & skill trees" below. This is new, unverified code (same caveat as ever — see next section).

## Important: this code is unverified — I could not build or run it

I still don't have Godot or the .NET SDK available in my own cloud workspace, and the bridge that would let me run commands on your PC directly has been unavailable every time I've tried this session. Everything below was written by hand and has **not been compiled or run**.

### You'll need the .NET build of Godot, not the Standard build

The first headless run (2026-08-21) failed with `No loader found for resource: ...cs (expected type: unknown)` on every script. That's not a bug in this code — it means the Godot executable being used (`Godot_v4.7.2-stable_win64.exe`) is the **Standard** build, which has no C# support at all and doesn't know how to load `.cs` files as scripts. Godot ships two separate Windows downloads:

- **Standard** — no C# support. This is what's currently in the project folder.
- **.NET** — labeled "Godot Engine – .NET" on [godotengine.org/download/windows](https://godotengine.org/download/windows/), filename pattern `Godot_v4.7.2-stable_mono_win64.zip`. This is a zip, not a single exe (it comes with the `GodotSharp` support files C# needs) and also requires the **.NET SDK** installed separately (this project's `Survivors.csproj` targets `net8.0`, so the .NET 8 SDK is the safe one to grab if you don't already have a `dotnet` SDK installed).

Once you've got the .NET build extracted somewhere and re-run the same headless command against it, that's the real first test of this code:

- **Fastest check (no editor UI needed):**
  ```
  .\Godot_v4.7.2-stable_mono_win64.exe --path "C:\Temp\survivors" --headless --quit
  ```
  (adjust the exe name/path to wherever you extract the .NET build). This imports the project, compiles the C# scripts, and exits immediately — any script/build errors print straight to the console.
- **Full test:** open that same .NET build's editor normally, let it generate/restore the C# project if prompted, and press Play (F5) with `Main.tscn` as the entry scene (already set in `project.godot`).

Report back whatever either of those shows — a build error, a script error, or just "it ran but nothing happened" — and I'll fix it immediately. Given I still can't test this myself, expect at least one or two more rounds of fixes even after the right build is in place.

### The C# project needs to be built once before Godot can load any script

The second headless run (2026-08-21, with the correct .NET build) failed differently: `does not inherit from 'Node'` on every autoload, and `Cannot instantiate C# script because the associated class could not be found` for `Main.cs`. That's Godot's standard (somewhat misleading) error for **a C# project that has never been compiled** — with no built assembly to inspect, Godot can't confirm what any script's class actually is or inherits from, so every script fails these checks even though the code itself may be fine. This is a one-time step, not something specific to this project. Fix, in order of preference:

1. From `C:\Temp\survivors`, run `dotnet build` (needs the .NET SDK installed — `dotnet --info` should show an `x64` SDK; grab the .NET 8 SDK from Microsoft if it's missing). The first build restores some NuGet packages over the internet (Godot.NET.Sdk, GodotSharp) — that's expected and only happens once.
2. Re-run the headless check from the `.NET` Godot build. If the build succeeded, script errors (if any) should now be real ones rather than "never built" noise.
3. Alternative to (1): open the project in the .NET build's editor GUI once and let it build (there's a Build button in the top-right of the editor, or it builds automatically the first time you press Play) — equivalent to running `dotnet build` yourself, just through the UI instead of a terminal.

## Design choice: almost everything is built in code, not hand-authored scenes

Normally in Godot you'd build scenes (`.tscn` files) visually in the editor. Since I can't open the editor to do that or verify a hand-written `.tscn` parses correctly, I took a different approach for this alpha: there is exactly **one** scene file, `Main.tscn`, which is just an empty root node with a script attached. Everything else — the player, the arena geometry, enemies, the camera, and the UI — is constructed at runtime in C# (`AddChild()`, procedural boxes/capsules/planes for meshes). This is a common "grey-box" way to build a prototype before an art pass, and it also means there was only one small scene file for me to get wrong by hand instead of a dozen.

The tradeoff: this code-first approach isn't how you'd want the game to stay long-term — once art direction (GDD section 12) is locked in, the player/enemy visuals and the UI should move into real scenes you can edit visually in the editor. Consider this alpha a functional skeleton, not the final architecture.

## Persistence & skill trees (new, 2026-08-22)

GDD section 7's meta-progression loop is now real instead of a console-log stub:

- **Saving:** a new `SaveManager` autoload writes a small JSON file to `user://save.json`, which on Windows lands at `%APPDATA%\Godot\app_userdata\Survivors\save.json`. It holds available (unspent) skill points, lifetime XP earned, and how many ranks are bought in each skill node. It loads automatically on launch and saves automatically every time points are earned or spent — there's no manual "save game" step.
- **Earning points:** at round end, the shared XP total (already tracked all along) is converted to skill points at a placeholder rate of 10 XP = 1 skill point (`SkillTreeData.XPPerSkillPoint` — easy to retune later, nothing else depends on the exact number).
- **Spending points:** a new skill tree screen (`SkillTreeUI`) now appears **before your first run and again after every round ends**, instead of the game just restarting immediately. It lists 6 nodes (Vitality, Swift, Marksmanship, Reflexes, Trigger Discipline, Scholar — see `SkillTreeData.cs` for exact numbers), each with a rank counter and a "+" button that spends one point if you can afford it and it isn't maxed. A "Start Run" button builds a fresh arena and begins the round.
- **Applying bonuses:** whenever a run starts, `SkillTreeEffects.ApplyPersistentBonuses` reads your current ranks and applies them to the fresh `PlayerStats` (more max HP, faster move speed, more damage, shorter dodge cooldown, faster fire rate) *before* the in-round 30-second upgrade picks start stacking on top. The Scholar node (+XP gain) isn't a stat on the player — `XPManager` checks it directly whenever XP is added, so it also boosts the "how many skill points do I earn" side of the loop.
- **This is a general/account-wide tree, not per-class** — matches the GDD's note that a per-class tree doesn't make sense yet with only one class implemented.

To verify it works: earn some XP in a run, let the round end (or die), spend the resulting points on the skill tree screen, and press Start Run — the bonuses should be noticeably applied (e.g. spend into Vitality and your max HP shown in the HUD should be higher than the base 100). Then close and reopen the game entirely — your spent points and remaining points should still be there, proving the save file round-trips correctly. That full loop hasn't been tested yet (see the unverified-code caveat above).

## What's implemented, file by file

New/changed files (all under the project root, `C:\Temp\survivors\`):

- `project.godot` — added `run/main_scene="res://Main.tscn"` and an `[autoload]` section registering the five singletons below (`SaveManager` first, so it's loaded before anything reads it). `config/features` now reads `"4.7"` to match the installed 4.7.2.
- `Survivors.csproj` — the C# project file. Targets `net8.0` and `Godot.NET.Sdk/4.7.2`, matching the installed engine exactly — confirmed working now that `dotnet build` has succeeded. Now also excludes `Tests/**/*.cs` from the build (that folder is its own standalone test project, see below).
- `Main.tscn` — the one hand-authored scene (see above).
- `Scripts/Core/Main.cs` — entry point; shows the skill tree screen first, and on "Start Run" builds a fresh arena, spawns the player (applying persistent skill-tree bonuses), and starts the round. On round end, tears the arena down and shows the skill tree screen again.
- `Scripts/Core/UpgradeDefinition.cs` — plain data class for one pickable upgrade.
- `Scripts/Core/RoundModeMath.cs` — the Standard/Fast/Blitz math (round length, spawn-rate multiplier, upgrade-payload-per-interruption) pulled out into a plain C# class with zero Godot dependency, specifically so it's unit-testable without the engine. See [testing.md](./testing.md).
- `Scripts/Core/SkillTreeData.cs` — **new.** Pure data (no Godot dependency) defining the 6 skill-tree nodes: id, display name, description, max rank, cost per rank. Unit-tested the same way `RoundModeMath.cs` is. See [testing.md](./testing.md).
- `Scripts/Autoload/GameModeConfig.cs` — thin Node/autoload wrapper that delegates its numbers to `RoundModeMath` above (straight from GDD sections 9.1 and 3.1 — the resolved 33%/100% spawn math and the 1-in-3-doubles / always-doubles upgrade math).
- `Scripts/Autoload/SaveManager.cs` — **new.** Autoload that persists skill points/ranks/lifetime XP to `user://save.json` and exposes `GetRank`, `TrySpendPoint`, `AwardSkillPointsFromXP`, `XPGainMultiplier`. See "Persistence & skill trees" above.
- `Scripts/Autoload/XPManager.cs` — the shared, party-wide XP pool (GDD section 3/10). Now scales XP gains by `SaveManager.XPGainMultiplier` (the Scholar node) and hands the round-end total to `SaveManager.AwardSkillPointsFromXP` instead of just logging it.
- `Scripts/Autoload/RoundManager.cs` — round countdown, win/lose, exposes elapsed-time fraction for the spawner's difficulty ramp.
- `Scripts/Autoload/UpgradeManager.cs` — the 30-second interruption timer and the choice-of-3 flow, including presenting 2 back-to-back offers on the interruptions that call for it.
- `Scripts/Player/PlayerStats.cs` — HP, move speed, dodge cooldown, damage/fire-rate multipliers; upgrades mutate this.
- `Scripts/Player/PlayerController.cs` — WASD movement, spacebar dodge/roll (cooldown + brief invulnerability), mouse aim, left-click fire.
- `Scripts/Player/SkillTreeEffects.cs` — **new.** Applies the gameplay effect of each skill-tree node's current rank onto a fresh `PlayerStats` at the start of a run. Kept separate from `SkillTreeData.cs` since this one touches `PlayerStats`/Godot and isn't unit-testable the same way.
- `Scripts/Combat/Projectile.cs` — straight-line shot, damages the first enemy it touches.
- `Scripts/Enemies/EnemyBase.cs` / `Scripts/Enemies/ZombieBasic.cs` — chases the player, contact damage, HP, grants XP on death.
- `Scripts/Spawning/EnemySpawner.cs` — spawns enemies around the player on a ramping timer, scaled by the active mode's spawn multiplier.
- `Scripts/UI/HUD.cs` — round timer, HP, XP display.
- `Scripts/UI/UpgradeChoiceUI.cs` — the choice-of-3 popup; pauses gameplay while shown.
- `Scripts/UI/SkillTreeUI.cs` — **new.** The between-rounds skill tree spend screen (see "Persistence & skill trees" above).
- `Tests/` — standalone xUnit test project (`Survivors.Tests.csproj`) regression-testing the round-mode math (`RoundModeMathTests.cs`) and now also the skill tree data (`SkillTreeDataTests.cs` — **new**). Doesn't affect the game build. See [testing.md](./testing.md).
- `test-smoke.ps1` — one-command build + headless boot check. See [testing.md](./testing.md).

## Controls (alpha)

- **WASD** — move
- **Mouse** — aim (fires toward wherever the cursor points on the ground)
- **Left click** (hold or tap) — fire
- **Spacebar** — dodge/roll in your current move direction (or your aim direction if standing still)

These are hardcoded key checks rather than a rebindable Input Map — deliberately, since hand-editing `project.godot`'s Input Map section by hand is another place I could get the syntax wrong without the editor. Rebindable controls are a good editor-side follow-up once this is confirmed working.

## Known gaps / deliberately out of scope for this pass

- **No multiplayer networking.** Single local player only. The code (shared XP pool keyed by player ID, "credit every participating player" language) is shaped to extend into co-op, but no networking layer exists yet.
- **One class, one weapon, one enemy type, one map.** Matches the "prove the core loop first" goal of an alpha; the class roster, weapon variety, and multiple maps (GDD sections 5, 6, 9) come after.
- **Placeholder upgrade pool** (6 generic stat upgrades) rather than real per-class/per-weapon upgrades.
- **Enemy count doesn't yet scale by player count** — moot for now since there's only one player, but flagged in the GDD (section 14) as needing playtesting once co-op exists.
- **No art** — grey-box capsules and boxes throughout, per GDD section 12 still being open.
- Mode selection (Standard/Fast/Blitz) currently defaults to Standard; there's no menu to pick a mode yet — `GameModeConfig.CurrentMode` would need to be set before `Main._Ready()` runs (e.g., from a future main menu).

## How to test

**Automated (do this first, every time):** see [testing.md](./testing.md) — `.\test-smoke.ps1` from `C:\Temp\survivors` runs `dotnet build` plus a headless boot check in one step, and `dotnet test` in `Tests\` regression-checks the round-mode math in under a second. Both catch a real class of bugs (build/wiring errors, logic regressions) without needing to open the editor at all.

**Manually, in the editor:**

1. Open the project in the Godot 4.7.2 **.NET** editor (`Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe`). If prompted to build/create the C# solution, let it.
2. Confirm `Main.tscn` is set as the main scene (Project Settings → Application → Run — should already show `res://Main.tscn` since I set it in `project.godot`, but worth double-checking after the editor's first import pass).
3. Press Play. Expect: **the skill tree screen first** (0 points available on a fresh save — that's correct, you haven't earned any yet), with a "Start Run" button. Press it. You should then see a flat grey-green arena, a blue capsule (you) with a yellow aim indicator, WASD movement, mouse-aim, left-click firing yellow projectiles, spacebar dodging, red capsule zombies spawning and closing in from the edges, an HP/XP/timer HUD top-left, and a choice-of-3 popup roughly every 30 seconds that pauses the action.
4. Let the round end (win by surviving the timer, or lose by dying). You should land back on the skill tree screen, now with skill points available (round XP ÷ 10, rounded down). Spend a few, press Start Run again, and confirm the bonus is visible (e.g. Vitality should raise the max HP shown in the HUD above 100).
5. Whatever breaks first — tell me the exact error text (or what you saw instead) and I'll fix it.

## Character models, animations and effects (2026-12-23)

The grey-box capsules are replaced by low-poly characters built and animated in code (`Scripts/Visuals/`):

- `CharacterRig.cs` holds the joints and shared animations (walk, dodge roll, hit, death). `SurvivorRig.cs` and `ZombieRig.cs` add each character's look and its own moves. Gameplay code only sets `Velocity` and calls `Play...` methods, so modelled characters can replace these later.
- `Effects.cs` holds the combat effects and one effect per upgrade id.
- `LowPoly.cs` and `Arena.cs` hold the shared meshes, materials, lighting and ground.

**Animation lab:** run Godot with `--path . res://AnimationLab.tscn` to view the models and trigger every animation and effect with buttons.

## Arena: walls, cover and scenery (2026-12-24)

- `Scripts/Core/ArenaLayout.cs` lists every prop and its position. Add or move cover there; collision, pathfinding, spawning and visuals all follow it, and `Tests/ArenaLayoutTests.cs` checks nothing overlaps or gets sealed off.
- **Low cover** (sandbags, barriers, planters, rubble) stops zombies but can be fired over. **Tall cover** (cars, containers, crates, dumpsters, walls) also stops shots.
- `Scripts/Core/FlowField.cs` guides the whole horde around obstacles with one shared search from the player.
- **Don't use real-time lamp lights (`OmniLight3D`).** They repeatedly crashed the graphics driver on an Intel HD 520 (Windows event 4101). `LowPoly.SoftDisc` paints the lamp glow instead.

## Deployable skills (2026-12-24)

- **Q: turret**, **E: spike trap**, **R: shockwave**. Every balance number is in `Scripts/Core/AbilityData.cs`; the skills themselves are in `Scripts/Abilities/`. All damage scales with the player's damage upgrades.
- To add a skill that sits on the ground, extend `Deployable`, add it to `AbilityData.All`, and create it in `PlayerAbilities.Use`. The ability bar picks it up by itself.
- **New kinds of material need warming up.** The first use of a material can freeze the game for over a second on older graphics drivers. Use `LowPoly.BlockMaterial` where possible, and add anything new to `Effects.WarmUp`, which runs behind the start screen.

## Runner and brute (2026-12-24)

- Three kinds of enemy: **walker**, **runner** (fast, fragile) and **brute** (slow, tough, hits hard, barely moved by the shockwave). Stats and the spawn mix over a round are in `Scripts/Core/EnemyData.cs`. Runners start at 5% of the round and brutes at 12%.
- Every stage fills the same three roles with its own cast. See the next section to add one.
- Brutes use their own flow field with wider margins. A margin must be at least the body radius plus 0.25 m (half a grid cell), or the enemy catches on corners.

## Stages: enemies, moves, scenery and the studio (2026-12-26)

- **Cast:** numbers in `EnemyData.Casts`; models in `Scripts/Visuals/Rigs/`, one file per stage, returned by `EnemyRig.Create`. Two-legged ones extend `HumanoidRig`; the rest turn `HasLimbs` off and add their own joints. Voices, blood and warning colours are in `Scripts/Enemies/EnemyFlavour.cs`.
- **Special moves:** `Scripts/Enemies/SpecialMove.cs` (leap, shoot, blink). Each has a wind-up with a closing ring, and leaps and blinks mark where they will land. Split is in `EnemyBase`. Enemy shots (`EnemyShot`) stop at tall cover.
- **Scenery:** `Scripts/Visuals/Stages/StageLook.cs` holds each stage's colours and lighting, and names the functions that build its props. All stages share `ArenaLayout`, so a prop must fill the footprint and height of its kind.
- **Studio:** `Scripts/Visuals/Studio.cs` builds the walls, gates, stands, screens and cranes. The audience is one MultiMesh per side, animated in its shader.
- **Gates:** three quarters of new enemies come in at `ArenaLayout.Gates`; the rest appear around the player.

## Sound (2026-12-24)

- All sounds are made in code at launch by `Scripts/Audio/SoundSynth.cs`; there are no audio files. `Scripts/Audio/Sfx.cs` (autoload) plays them: `Sfx.Play(SoundId.Shot, position)`, or without a position for menus.
- Each sound's volume, minimum gap and overlap limit are in `Sfx.RuleFor`. `MixDecibels` moves the whole mix. A limiter on the master bus stops busy fights from distorting.
- Volume and mute (M) are kept in `user://settings.cfg`. Runs with `--save-file` don't read or change it.
- To listen to sounds one at a time, use "Play a sound..." in the animation lab.
- To measure loudness, record the bus with `AudioEffectRecord`. The bus peak meter misses short sounds. Add `--audio-driver Dummy` to test silently.
- No music yet.

## Skill upgrades (2026-12-24)

- Eight upgrades for the turret, spike trap and shockwave join the level-up choices. Names, ranks and effects are in `Scripts/Core/SkillUpgrades.cs`; base numbers stay in `AbilityData.cs`.
- Each choice of three has at least one skill upgrade until all 22 ranks are taken. Stat upgrades never run out, so there are always three choices.
- Upgrades last for the round. They apply to skills used afterwards, not to a turret or trap already on the ground.
- To add one: add it to `SkillUpgrades.All`, add what it changes, and update `SKILL_RANKS` in `Tests/smoke_play.gd`.

## Round summary (2026-12-24)

- Every round now ends on `Scripts/UI/RoundSummaryUI.cs`: won or lost, time, kills by kind, prize money, level, skill points earned, and upgrades taken. Continue leads to the skill tree.
- `RoundManager.Record` (`Scripts/Core/RoundRecord.cs`) collects kills and upgrades, and starts afresh each round. Add new statistics there.

## The game-show update (2026-12-26)

- **Flow** (`Scripts/Core/Main.cs`): title, character select, stage select, round, summary, skill tree, stage select. Full-window screens extend `Scripts/UI/MenuScreen.cs` and use `MenuTheme`. Lay them out for 1152x648; the project's stretch setting scales all UI to the window.
- **Classes**: `Scripts/Core/ClassData.cs` lists them, `SkillTreeData.cs` holds each tree, `SkillTreeEffects.cs` applies the nodes. To make another class playable: give it a tree, set `Playable`, and give it a rig and weapon (the player always uses `SurvivorRig` and the rifle so far).
- **Coins and levels**: `Scripts/Combat/Coin.cs` drops and collects them, `XPManager` turns them into XP and cash, `LevelProgress` holds the curve, and `UpgradeManager` freezes the game and offers three prizes.
- **Skill points**: `SkillTreeData.PointsPerWin` for surviving a full round, nothing for losing. The clock stops when the player dies, so dying at the very end is still a loss.
- **Stages**: `StageData.cs` has names and unlock costs, `EnemyData.cs` each stage's three enemies, `Scripts/Visuals/Stages` and `Rigs` their looks. All stages share `ArenaLayout`.
- **Settings** (`Scripts/Autoload/GameSettings.cs`) are kept in `user://settings.cfg`. Test runs don't touch them unless given `--settings-file=`.
- **Saves** (version 2) are written to a `.new` file and swapped in, so a crash can't destroy progress. Version 1 saves are converted, with a copy kept.

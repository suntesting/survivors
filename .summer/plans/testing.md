# Survivors — Automated Testing

*Companion to [alpha-notes.md](./alpha-notes.md) and [game-design-document.md](./game-design-document.md). Written 2026-08-21, updated 2026-08-22.*

## Why three tiers

Getting the alpha running surfaced two very different kinds of problem: a wrong Godot build (no C# support at all) and a project that had simply never been compiled. Neither of those is something a unit test would have caught — they're "does the whole thing even boot" problems. Separately, the round-mode math (spawn-rate multipliers, the 40-upgrades-per-mode cadence) is exactly the kind of subtle arithmetic a future code change could silently break without either of us noticing at a glance. Those two failure modes need two different kinds of automated test, so this project has both:

1. **Unit tests** (`Tests/`) — fast, no Godot engine involved, check the game's *logic* is correct.
2. **Headless smoke test** (`test-smoke.ps1`) — slower, boots the actual engine, checks the project *builds and runs* at all.

Run both after any non-trivial change. The unit tests take under a second; the smoke test takes a few seconds longer since it launches the engine.

As of 2026-08-22, there's also:

3. **GitHub Actions CI** (`.github/workflows/ci.yml`) — runs both of the above automatically on every push, on GitHub's own runners. This exists specifically because the cloud sandbox I (Claude) work from can't install Godot or the .NET SDK itself (its network access is locked to a narrow allowlist), and the bridge that would let me run commands on your PC directly hasn't been reliable this session. A public GitHub repo's Actions page is something I *can* read myself (via the WebFetch tool), so pushing to CI is how I get to see real pass/fail results going forward without you needing to paste terminal output back every time. See "Tier 3" below.

## Tier 1: unit tests (`dotnet test`)

`Tests/Survivors.Tests.csproj` is a small, standalone xUnit test project — deliberately **not** a Godot project. It references pure-logic files directly by path: `Scripts/Core/RoundModeMath.cs` and, as of 2026-08-22, `Scripts/Core/SkillTreeData.cs` — the two files in this codebase written with zero dependency on GodotSharp (`GameModeConfig.cs` and `SkillTreeEffects.cs`, the actual Godot-facing wrappers around each, delegate their numbers to these). Because there's no Godot dependency, these tests run instantly with the plain .NET test tooling — no engine boot, no `GODOT_BIN` environment variable, nothing Godot-specific to configure.

**Run it:**
```
cd C:\Temp\survivors\Tests
dotnet test
```

**What it covers right now:**
- `Tests/RoundModeMathTests.cs`: round lengths and spawn rates of each mode (GDD section 9.1).
- `Tests/SkillTreeDataTests.cs`: each playable class's tree is sane, every node can be reached, and it is big enough to open every stage.
- `Tests/StageDataTests.cs`: stages open 10 points apart, and a full round gives about 40 levels.
- The other files there cover enemies, skills, arena layout, pathfinding, sounds and round records.

If a future change to this math breaks any of those, `dotnet test` fails immediately and tells you exactly which assumption broke.

**What it deliberately does not cover:** anything that touches the actual Godot engine — player movement, collisions, the enemy spawner's timing against a real clock, UI behavior. That's what the smoke test (and, longer-term, an in-engine test framework — see below) are for.

**Extending it:** as more pure logic gets written (damage formulas, XP-to-skill-point conversion, difficulty curves), pull the math into its own Godot-independent class the same way `RoundModeMath` was split out of `GameModeConfig`, and add it to `Survivors.Tests.csproj`'s `<Compile Include>` list. Keeping "logic" and "Godot glue" in separate files is what makes this kind of fast, engine-free testing possible at all.

## Tier 2: headless smoke test (`test-smoke.ps1`)

This automates the exact two-step process we did by hand to get the alpha running: build the C# project, then boot it headless for a few frames and check for errors.

**Run it** (from `C:\Temp\survivors`, PowerShell):
```
.\test-smoke.ps1
```

It runs `dotnet build`, and if that succeeds, launches the Godot .NET build headless (`--headless --quit-after 5` — 5 frames rather than 1, since Godot has a known quirk where `--quit-after 1` can fail to import resources correctly) and scans the output for `ERROR:`/`SCRIPT ERROR:` lines. Exit code 0 means both steps were clean; exit code 1 means something needs fixing, with the relevant lines printed.

It defaults to looking for Godot at `Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe` right next to it (matching where you extracted it) — pass `-GodotExe <path>` if you ever move it. Always use the `_console.exe` build: the plain one's output can't be captured reliably, and the test now fails if it sees no output from Godot.

It then runs `Tests/smoke_play.gd` inside the engine, which starts a run, shoots, kills a zombie, takes an upgrade, dodges, uses all three skills, meets each kind of enemy, takes every skill upgrade and dies, then checks the round summary and that the sounds for all of that were played. It fails if any step goes wrong or any error is printed. Last, `Tests/smoke_save.gd` plays a 2-second round, buys a Vitality rank, restarts the game and checks the points and bonus are still there. It uses its own throwaway save file.

It then runs `Tests/smoke_save.gd` three times (progress survives a restart, old saves are converted) and `Tests/smoke_stages.gd`, which plays every stage from the menus.

**Trying the later stages:** add `-- --unlock-all` to open every stage and mode without changing the save.

**Looking for visual problems:** `Tests/capture.gd` takes a burst of screenshots; its options are described at the top of the file.

**Short rounds for manual testing:** add `-- --round-seconds=30` to the end of the Godot command to play 30-second rounds. The real mode lengths are unchanged, and release exports ignore the option.

**What it catches that the unit tests can't:** exactly the two problems we hit getting here — a Godot build without C# support, a project that's never been built — plus anything that only fails at runtime inside the engine: a bad autoload reference, a node that doesn't exist where a script expects it, a null reference in `_Ready()`, and so on. It does **not** verify gameplay actually behaves correctly (the player moves, dodging grants invulnerability, enemies spawn on schedule) — 5 frames headless with no input is enough to catch "does it crash on boot," not "does it play right."

## Tier 3: GitHub Actions CI (`.github/workflows/ci.yml`)

Runs on every push and pull request to `main` (and can be triggered manually from the Actions tab — `workflow_dispatch`). Does exactly what `test-smoke.ps1` does, just on a Linux GitHub-hosted runner instead of your Windows machine: `dotnet test` in `Tests/`, `dotnet build` on `Survivors.csproj`, then a headless Godot boot check for 5 frames scanning for `ERROR:`/`SCRIPT ERROR:` lines.

**Why it exists / why it's not redundant with tiers 1-2:** it's not about catching anything new — it's about *who* can see the result. Tiers 1-2 need you to run them locally and (until now) tell me what happened. This tier means every push gets tested automatically, and if the repo is public, I can check the Actions page myself and see real pass/fail without a round trip through you.

**Setup this required:** a GitHub repo for the project (this doc assumes a public repo named `survivors`, per the setup done 2026-08-22), plus a `.gitignore` (new, also added 2026-08-22) so the multi-gigabyte Godot engine download, `.godot/` import cache, and `bin/`/`obj/` build output don't get committed.

**Update (2026-08-23):** the first real CI run confirmed the download URL/filename (`Godot_v4.7.2-stable_mono_linux_x86_64.zip`) was correct — it downloaded fine (~102MB) — but the step then failed trying to `chmod +x` an executable at a hardcoded guessed path inside the extracted folder, because Godot's Linux mono build doesn't name the binary inside the zip exactly the same as the zip/folder name. Fixed by having the step find the binary dynamically (first regular file directly inside the extracted folder) instead of guessing its name, and print the folder's contents either way so any future break here is diagnosable straight from the CI log without another round trip.

## What's not set up (and when it'd be worth it)

For deeper in-engine testing — actually simulating input, spawning enemies, and asserting on gameplay behavior — the natural next step is [gdUnit4Net](https://github.com/godot-gdunit-labs/gdUnit4Net), a C# testing framework built specifically for Godot 4 that can drive real scenes and nodes inside the engine. It's a heavier addition (its own NuGet packages, a `GODOT_BIN` environment variable pointing at the engine, a "scene runner" API), which is why it's not part of this pass — the current two tiers already cover both failure modes we've actually hit, at much lower cost. Worth revisiting once there's enough real gameplay logic (weapon behavior, skill tree effects, spawner tuning) that "boots without erroring" stops being a strong enough signal.

## Suggested workflow going forward

1. Make a code change.
2. `cd Tests`, then `dotnet test` — instant feedback on the math/logic layer.
3. `cd ..`, then `.\test-smoke.ps1` — confirms it still builds and boots. (Note: `cd Tests && dotnet test`-style chaining only works in PowerShell 7+; use separate commands, or `;` instead of `&&`, if you're on Windows PowerShell 5.1 — `cd Tests; dotnet test` works in both.)
4. `git add -A`, `git commit`, `git push` — triggers tier 3 (CI) automatically; I can check the result myself from here if the repo's public.
5. Only then, if you want to see/feel the change, open the editor and press Play.

This won't catch everything (see "what's not set up" above), but it turns most of the last hour's back-and-forth into a few seconds of local feedback instead of a round trip through me.

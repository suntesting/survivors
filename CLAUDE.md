# Survivors: how to work on this project

A top-down co-op survival shooter in Godot 4.7.2 .NET (C#, net8.0), themed as a wild, deadly TV game show (in the spirit of
"Smash TV", without using its names or art). Start with `.summer/plans/handoff.md` for the current state and open decisions.
`game-design-document.md` is the design, `alpha-notes.md` explains each system, `testing.md` the tests (all in `.summer/plans/`).

## Before building
- For anything substantial, write down what "done" means first, and tell the user about conflicts or gaps in the request that
  would be expensive to get wrong. Small gaps: pick a sensible default and say so in the report.
- Prove the riskiest part with a small working version, then build out in milestones. The user wants to see and play things early.

## Splitting work between agents
- The lead writes the shared data and interfaces, commits them, then gives workers pieces that touch **different files**. Workers
  that run at the same time each use their own git worktree.
- Every brief says: what to build, which files may change, what not to touch, and how to prove it works.
- Use the cheapest model that can do the job: haiku for lookups and mechanical edits, sonnet for well-specified features and
  exploring code, opus for tricky design, visual or cross-system work. Move up a level if a worker keeps failing.
- Small jobs are quicker done by the lead. At most four workers at once on this PC (2 cores).
- Workers report briefly: what changed, evidence that it works, what is unresolved. They don't push or open pull requests.

## Checking work
- Passing tests is not enough. Run the game and look at it. `Tests/capture.gd` takes a burst of screenshots; look at several in a
  row to catch flicker, z-fighting, popping and bad animation that a single picture hides.
- Match the checking to the size of the change. Give numbers: at least 60 fps with 60 enemies on this PC, no `ERROR:` lines.
- After a substantial change, a **separate** agent reviews it against the user's original request and the real code, trying to
  find what is wrong. Fix verified major problems and review again, at most three rounds, then tell the user what remains.
- If the same problem survives two fixes, stop and rethink the approach.

## Keeping track
- Update `handoff.md` with each milestone: done, next, decisions and why, unresolved problems.
- Branch, test, open a pull request, and ask the user before each merge.

## Commands (Git Bash)
```
export PATH="/c/Program Files/dotnet:$PATH"
G=/c/temp/survivors/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe
dotnet build Survivors.csproj          # build before running Godot
(cd Tests && dotnet test)              # unit tests: code with no Godot dependency
$G --path . --headless --fixed-fps 60 --script res://Tests/smoke_play.gd -- --save-file=user://smoke-play.json
./test-smoke.ps1                       # everything, from PowerShell
```
A new worktree needs one `$G --path . --headless --import` after its first build.

## Rules learned the hard way
- **No `OmniLight3D` or other real-time lamps**: they crash the graphics driver here. Paint glow with `LowPoly.SoftDisc`.
- The first use of a new kind of material can freeze the game for over a second. Use `LowPoly.BlockMaterial`, or add it to `Effects.WarmUp`.
- Set `GlobalPosition` only after the node is in the tree.
- Always pass `--save-file=user://something.json` in tests, so the player's own save is never touched, and
  `--audio-driver Dummy` for silent runs.
- Everything is built in C# code; `Main.tscn` is only a root. Data with no Godot dependency goes in `Scripts/Core` with unit tests.

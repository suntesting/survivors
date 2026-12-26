# Handoff: where the project stands

*Keep this short. Update it with every milestone.*

## Current milestone: the game-show update (branch `feature/game-show`, started 2026-12-26)

Asked for by the user in "survivrs game directions update 1.txt". Done means all of this works in the real game, not only in tests:

1. Title screen with Start, Settings, Quit. Settings changes graphics and sound, and survives a restart.
2. Start leads to character select: Soldier (playable), Pyro, Huntress, Knight, Mercenary (shown, coming later).
3. Each class has its own permanent tree with stat boosts and unlockable abilities.
4. Enemies drop coins. Coins fill an XP bar. A full bar freezes the game for a pick of 1 from 3.
5. Skill points come only from surviving a full round.
6. Six stages, each with its own look and enemies; one more opens per 10 points invested in one class's tree.
7. It feels like a deadly TV game show.
8. At least 60 fps with 60 enemies on this PC, and no errors.

## Decisions, and why
- **5 skill points per win, in any mode** (so two wins open the next stage). First guess, `SkillTreeData.PointsPerWin`.
- **Points and trees are per class** (GDD section 5). The class with the most invested decides which stages are open.
- **Coins replace the 30-second timer.** `LevelProgress` is tuned for about 40 levels in a 20-minute round, as before.
- **Spawn rates stay 33% and 100% faster** for the 15 and 10 minute modes. The notes repeat the original 25% and 50%, but the GDD
  resolved that: those would leave part of the enemies unspawned when time runs out.
- **Old saves**: ranks move to the Soldier; unspent points don't, as they came about 100 times faster. A `.v1-backup` copy is kept.
- **All stages share one layout and three enemy roles** (common, fast, big) for now, with different looks, stats and moves.

## Reviews
- Round 1: 2 major, 4 minor. Round 2: 1 major (bullets passed over small slimes), 4 minor. Round 3: 2 minor. All fixed, except that leaps ignore
  the spike trap's slow, which is left as it is on purpose: a marked landing spot has to stay true.
- Full 20, 15 and 10 minute rounds work. Later stages give more levels than the target of 40 (up to 58), so all skill
  prizes can run out before the end. Left for the balance pass.
- A bot found stage 6 slightly easier than stage 5. Balance needs notes from real play.

## Not started
- Other playable classes, multiplayer, bosses, music, separate layouts per stage.

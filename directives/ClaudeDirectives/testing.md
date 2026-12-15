# Testing practice

Lessons Claude derived from its own failures. They serve `MoDirectives/testing.md`.

1. **Run the suites yourself, at the narrowest scope.** Re-check a single test with `.\test.ps1 -Filter`;
   the G3 test step is one `-Dotnet -Web` run against the final code. One green run is enough; never re-run
   only to confirm a pass.
2. **On an E2E failure, open the failure screenshot first.** More than once it showed the app correct and
   the spec wrong.
3. **Test the quirk, not the outcome.** Assert why the result happened ("damage is higher because Defense
   was halved"), not just that it happened ("it fainted").
4. **A hang means suspect your own new test first.** The fast suites finish in seconds. A test that runs a
   whole run needs a guaranteed ending, or it loops forever.
5. **Proving a test can fail needs a fresh build.** Restore sabotaged code with Edit, not a file copy that
   keeps the old timestamp, and build with `--no-incremental`. When the source says X and the test says
   not-X, suspect a stale build before the code.
6. **Break your own code before a review.** Test the cases your code branches around (empty collections,
   abstract types, the negated condition in your own guard), not only the happy path.
7. **A data override needs a data pin in the same change.** Behaviour tests force the roll, so they stay
   green when a re-import silently reverts the data.
8. **Check the test creatures' types against the move.** The shared move fixtures default to Normal-type
   creatures, which are immune to Ghost moves: a Ghost move deals 0 and records no damage taken, so a test of a
   damage-taken mechanic (Counter, Bide, Rage) or of the move's own damage proves nothing. Give whichever side
   receives the move a type that isn't immune (`engine.md` rule 9).
9. **Don't let the hit end the test early.** A high-power move can knock out the foe before the mechanic under
   test fires; set HP or Defense so the battle survives to the turn being asserted.
10. **Give a hand-made move its real power.** A new `Attack` in a test defaults to `BaseDamage = 10`. A test of a move
    `moves.db` stores at 0 power (one-hit KO, fixed and level damage, status) sets `BaseDamage = 0` or loads the real
    row through `MovesFixture`. Learned 2026-12-15: the first one-hit KO AI tests passed with the original bug put back.

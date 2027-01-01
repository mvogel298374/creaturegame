# Environment practice

Lessons Claude derived from working in this environment.

1. **Pick the shell before writing the command.** The PowerShell tool is pwsh 7 and the Bash tool is Git
   Bash; never mix their syntax. A multi-line commit message uses `@'…'@` (closing `'@` at column 0) in
   PowerShell and `git commit -F - <<'EOF'` in Bash. The repo scripts need pwsh 7, and `dotnet` means the SDK
   in `J:\dotnet`, not the system runtime. A failed commit is said plainly before retrying.
2. **Stop the dev stack with `.\stop-dev.ps1`.** Never kill processes by name: killing every `node` also
   kills the MCP servers. If another program holds a dev port, leave it alone and tell Mo which PID holds it.
3. **Check a scripted edit before building on it.** After any script that edits several files, read
   `git diff --stat` and one file's diff before the next step. Learned 2026-10-31: a line-range script stripped
   blank lines from ten test files and the batch had to be restored.
4. **Prepare a commit only from a working tree that holds nothing else.** Finish or commit the item in flight first:
   the pre-commit hook builds and tests the working tree, not the staged snapshot. Learned 2026-11-21: a line-ending
   commit was staged from `HEAD`'s `Creature.cs` beside the called-Mimic item's unstaged edits, the tree didn't
   compile, and the hook blocked the commit.
5. **One `docs-cleanup` stamp covers one commit.** The `post-commit` hook deletes the stamp, so a landing split into
   several commits needs a `docs-cleanup` run before each. Learned 2026-12-17: the CI smoke set landed as two
   commits on one stamp, and the second commit was blocked.
6. **Use a dev stack that is already running.** Before `.\dev.ps1`, check whether :5100 and :5173 answer. If they do,
   use that stack as it is: Mo may be mid-run, `dev.ps1` stops a running stack first, and runs don't survive a restart.
   If it has to be restarted or stopped, ask Mo first, unless this session started it. Learned 2027-01-01: a hover check
   restarted the stack during Mo's play session.

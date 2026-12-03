# Brief: ao-p1d-poc2-build-live

Goal: Close the gaps AO-P1b left open: hook filters on the real runtime, PowerShell builds, a turn saved end to end, and parallel builds of one solution.
Where: YFex.AgentKit `src/YBuild`, `experiments/p1b`; copies under C:/Temp; branch main
Load: skills yfex-csharp, yfex-doc-format
Read: briefs/shared.md (both parts); 03 §4, §6.4, §7, §8; your `build/ao-p1b.md`
Context:
- Your `if` probe ran on the npm Claude Code 2.1.84; the desktop app runs 2.1.334, and the current docs describe `if` on PreToolUse.
- 7% of build/test calls go through the PowerShell tool, filtered with `Select-String`.
- The user asked: can several sessions build the same solution, in the same checkout or in different worktrees/branches (03 §6.4)?
Do:
1. `if` on the desktop build: does it exist, does `Bash(dotnet build*)` match after `cd … &&`, and what is the saving per Bash call.
2. H2 for the PowerShell tool (`dotnet build|test … | Select-String …`), with tests.
3. One live pair with a failure the agents' usual filter cuts (a cascade like replay B09, or a library-code exception like T03), to show the re-run that H2 removes.
4. Parallel builds: two `ybuild` runs of one project at once (a) in one checkout, same artifacts path, (b) one checkout, separate artifacts paths, (c) two worktrees; record what breaks and propose whether `ybuild` should add a per-session artifacts path or warn (⚑AO41 stays until the user decides).
Decide: take-recommendation for ⚑AO65–AO69, recorded as `taken` in the new entry of `build/ao-p1b.md`; ask before changing ⚑AO41
Don't touch: per shared.md
Commit: none; push: no
Done when: the new log entry has the `if` answer for 2.1.334, PowerShell H2 tests, the live pair with turns per arm, and the parallel-build table
Verify: stream excerpts for the live pair; the parallel-build outputs
Report: first line = `if` on 2.1.334 yes/no, turns saved in the live pair, parallel-build verdict; then not verified, decisions taken

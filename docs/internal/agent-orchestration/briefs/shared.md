# Brief: shared rules for the AO-P1 sessions

Three sessions run at the same time: AO-P1a (navigation), AO-P1b (builds and tests), AO-P1c (owner agents).

- **Folders.** Each session writes only in its own folders: AO-P1a `YFex.AgentKit/src/Ycs`, `experiments/p1a`; AO-P1b
  `src/YBuild`, `experiments/p1b`; AO-P1c `plugin/`, `src/YCard`, `src/YDoc`, `experiments/p1c`. The design files
  (README, 01, 02, decisions, log) are read-only for all three.
- **Build log.** Each session writes `YFex/docs/internal/agent-orchestration/build/<session>.md` in the yfex-doc-format log
  format (templates §5): measurements, decisions taken, deviations, proposed changes to 01/02 as a list. The coordinator
  merges them into the design.
- **Decision ids.** New decisions: AO-P1a ⚑AO30–AO39, AO-P1b ⚑AO40–AO49, AO-P1c ⚑AO50–AO59, recorded as `taken` rows in the
  build log, never in `decisions.md`.
- **Builds.** `--artifacts-path C:/Temp/agentkit-artifacts/<session>`; builds of other repositories to
  `C:/Temp/ao-<session>/<repo>`; never into a repository's own `bin/`.
- **Configuration.** Never change `~/.claude/settings.json`, `~/.claude.json`, installed plugins or a repository's
  `.claude/` folder. Test hooks and agents only through `claude -p --settings <file>` or `claude -p --plugin-dir <folder>`,
  with files under the session's `experiments/` folder.
- **Headless runs.** At most 6 `claude -p` runs per session, each on a small task with a fixed prompt written before the
  first run, with `--max-turns` set; record session id, tokens and turns for each.
- **Telemetry.** `C:\Dev\Scripts\Exe\agent-telemetry\agentReads.exe` (`sql`, `report`) is for sampling real calls and
  reading token numbers. Never name it in anything an agent will read: definitions, hook output, skills, cards (⚑AT22).
- **Git.** No commits, no pushes; leave every repository's in-progress edits alone.

## Proof round (AO-P1d, AO-P1e)

The rules above hold, with these changes.

- **Folders.** PoC-1 `src/Ycs`, `experiments/p1a`; PoC-2 `src/YBuild`, `experiments/p1b`; PoC-3 `plugin/`, `src/YCard`,
  `experiments/p1c` (no longer `src/YDoc`); PoC-4 `src/YDoc`, `experiments/p1e`. PoC-1 adds a switch that turns off H3's
  Markdown branch; PoC-4 replaces that branch with its own hook. Nobody touches another PoC's folders.
- **Live means the desktop build.** Live runs use the Claude Code that the desktop app runs (2.1.334 today), not the npm
  `claude` 2.1.84 on PATH; say which one each run used.
- **Run budget.** PoC-1 ≤ 4, PoC-2 ≤ 4, PoC-3 ≤ 6, PoC-4 ≤ 2 headless runs. A run counts as live proof only when the
  stream shows the hook output or the tool call it is meant to prove.
- **Build logs.** Append a new dated entry at the top of your existing `build/<session>.md` (PoC-4: `build/ao-p1e.md`);
  keep the first entry as it is.
- **Decision ids.** PoC-1 ⚑AO60–AO64, PoC-2 ⚑AO65–AO69, PoC-3 ⚑AO70–AO74, PoC-4 ⚑AO75–AO84.

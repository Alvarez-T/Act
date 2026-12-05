# Agent orchestration — AO-P1b build log

## 2026-12-03 · AO-P1d · built

- Built: PoC-2 (builds live): `YBuild.Core/PowerShellRewriter.cs` (H2 for the PowerShell tool), `OutputLock.cs` (one build per output root at a
  time), `LogSlot` in `DotnetRun.cs` (a run never shares a log or TRX folder with an identical run); hook `yhook-h2` handles
  `tool_name` PowerShell; `experiments/p1b/live` (probe and live pair, `prompts.md` fixed before the first run, streams in
  `results/`), `experiments/p1b/parallel` (`par.py`, three result files)
- Decisions: taken ⚑AO65–AO69 (table P2.5); ⚑AO41 unchanged (no artifacts path is added; the user decides)
- Deviations: the live pair's prompt names the check command with the filter agents write most (`grep -E " error |Passed!|Failed!"`),
  so arm A meets the real filter instead of whatever the model picks; the brief asked to propose for parallel builds, and the lock
  was built and measured because the first parallel run showed ybuild itself crashing (P2.4)
- Gotchas: two identical ybuild runs in one folder crashed on the shared log file (`IOException`, exit 0xC0000409) before dotnet
  started; the lock hint told agents to run `dotnet build-server shutdown`, which stops the compiler server of every session (reworded);
  a C# heredoc through Bash turned `\\t` into a tab (the known trap; edits went through the Edit tool)
- Tests: YBuild.Tests 74/74 (35 new: 27 PowerShell rewrites, 3 log slot, 5 output lock); `ybuild`, `ytest`, `yhook-h2` publish Native
  AOT with no warnings; 3 live runs of the 4 allowed, all on the desktop Claude Code 2.1.334 (P1 probe, LA, LB)
- Not verified: whether `if` matches `timeout N dotnet build`, `dotnet` inside `$( )` or after `sudo`/`env` (the probe covered
  `cd … &&`, `;`, a `for` loop and an env prefix); the output lock between two real agent sessions (measured with two ybuild processes, P2.4);
  the turn saving beyond one pair (n = 1)
- Next: PoC-5 registers H2 with `if` and the PowerShell matcher in the `yhook` dispatcher; the user decides ⚑AO41 (P2.4)

### P2.1 `if` on the desktop build 2.1.334

Yes. The 2.1.334 command-hook schema has `if` ("Permission rule syntax to filter when this hook runs (e.g., "Bash(git *)")"), and
the live probe P1 (session `c6596c99-e386-4747-9581-6831bd7cbb6f`, stream `claude_code_version` 2.1.334, 8 turns, 16 + 17,648
cache-write + 334,914 cache-read input tokens, 1,635 output) logged:

| Command | `if: Bash(dotnet build*)` | `if: PowerShell(dotnet build*)` |
|---|---|---|
| `cd C:/Temp/ao-p1b/ws && dotnet build … \| tail -3` | fired | — |
| `echo first; dotnet build … \| grep -E "error\|Build succeeded"` | fired | — |
| `for p in …; do dotnet build $p … \| tail -2; done` | fired | — |
| `DOTNET_NOLOGO=1 dotnet build … \| tail -1` | fired | — |
| `git --version` | not started | — |
| PowerShell `cd C:\Temp\ao-p1b\ws; dotnet build … \| Select-String …` | — | fired |
| PowerShell `Get-Date -Format yyyy` | — | not started |

So `if` is checked per subcommand, after `cd … &&` too. Saving: a call that does not match starts no process at all, so it saves the
whole hook cost measured in §3 (45 ms median, 68 ms p90). With `if: "Bash(dotnet *)"`, 21,566 of 26,525 Bash calls in 31 days (81%)
no longer start the hook: about 16 minutes a month, 37 ms per average Bash call. The exe keeps its own check, because the npm 2.1.84
ignores `if` and `dotnet *` also matches `dotnet run` or `dotnet restore`.

### P2.2 H2 for the PowerShell tool

`PowerShellRewriter` rewrites each statement `[&] dotnet build|test ARGS [2>&1|*>&1] | <filters>` where every filter is one of
`Select-String`/`sls`, `Select-Object`/`select`, `Where-Object`/`?`, `ForEach-Object`/`%`, `Sort-Object`, `Get-Unique`, `Out-String`,
`Out-Host`, `Measure-Object`, `findstr`, and none writes anywhere (`Out-File`, `Set-Content`, `Add-Content`, `Tee-Object`, `>`).
Statements split at top-level `;`, `&&`, `||` and newlines (a trailing `|` or backtick continues); `{ }` bodies (`foreach`, `% { }`,
`if`) are visited as statements; quotes, here-strings and comments are skipped; assignments (`$out = dotnet build …`) and `( )`
captures stay as typed, because the agent's later filter reads dotnet's own format. A tool path with a space gets `& '…'`.

- Tests: 27 cases taken from real calls (14 rewrites, 13 left alone).
- Coverage on the 330 PowerShell build/test calls of 31 days: **298 rewritten (90.3%)**; left alone 28 assignments or variables
  before dotnet, 3 other commands before dotnet in the same statement, 1 redirection.
- Run in Windows PowerShell 5.1: `C:/Temp/ao-p1b/bin/ybuild YFex.Resilience/src/YFex.Resilience …` prints `ok 0 errors, 0 warnings`,
  `$LASTEXITCODE` 0. Live (P1, command 6): the hook rewrote the PowerShell build and the model's reply quotes `ok 0 errors, 0 warnings`.

### P2.3 Live pair with a failure the usual filter cuts

Fault: `EmitRules` in `YFex.Validation.Generator/Emitter.cs` loops `for (var mi = 0; mi <= m.Members.Length; mi++)`. The generator
throws on every type; the test project gets 256 errors about members the generator no longer emits. The cause is named only by
the warning CS8785, which `grep -E " error |Passed!|Failed!"` drops (checked first: 256 grep lines, 95K characters, no CS8785;
ytest 12K characters with CS8785 on line 2). Same prompt in both arms (`live/prompts.md`); A no hooks, B H2; desktop 2.1.334;
fresh copy each; checked afterwards by the harness.

| Arm | Session | Turns | Input tokens (new + cache write + cache read) | Output | Cost | Wall | Build/test calls | Their chars | Green |
|---|---|---|---|---|---|---|---|---|---|
| LA (no hook) | `7ad1deff-2376-43c5-961c-18f697a35b58` | 10 | 20 + 35,372 + 479,969 | 2,088 | $0.421 | 97 s | 3 | 13,831 | yes, 108 tests |
| LB (H2) | `bf1ffb95-25f8-4aca-a4a8-12f9cf7bf5f2` | 8 | 16 + 22,992 + 323,353 | 1,323 | $0.275 | 63 s | 2 | 10,118 | yes, 108 tests |

**Turns saved: 2 of 10 (−20%); input tokens −33%, cost −35%, wall −35%.** Stream excerpts:

- LA call 1 `dotnet test … | grep -E " error |Passed!|Failed!" | sort -u | head -30` returned 30 `error CS0311`/`CS0117` lines; the
  model: "The source generator appears to emit nothing." Call 3 is the re-run H2 removes:
  `dotnet build tests/YFex.Validation.Tests 2>&1 | grep -E "warning (CS8785|CS8784|AD|RS)|YFV"` → `CSC : warning CS8785: Generator
  'ValidationGenerator' failed to generate source. … 'IndexOutOfRangeException' …`. It then read `ValidationGenerator.cs` (10K
  characters) before finding the loop.
- LB call 1, the same command rewritten to `ytest`: `FAILED build: 256 errors, 1 warning; tests did not run` / `notable warning: CSC
  CS8785 Generator 'ValidationGenerator' failed to generate source. … 'IndexOutOfRangeException' …`; the model: "Generator throws
  IndexOutOfRangeException. Let me find the generator and recent changes." No re-run, no read of `ValidationGenerator.cs`.
- Both fixed the same line (`<` for `<=`). One pair is one sample; §1 is the measured rate (5.9% of build/test calls re-run).

### P2.4 Two builds of one project at the same time

In [06](../06-ao-p1-measurements.md) §14.

### P2.5 Decisions taken

| ⚑ | State | Topic | Decision | Alternatives | Where |
|---|---|---|---|---|---|
| ⚑AO65 | taken 2026-12-03 | H2 registration on 2.1.334 | one hook entry per tool with `"if": "Bash(dotnet *)"` and `"if": "PowerShell(dotnet *)"`; the exe keeps its own check (npm 2.1.84 ignores `if`; `dotnet *` also matches `run`/`restore`) | one entry per verb (`dotnet build*`, `dotnet test*`: a command with both starts two hooks that both return `updatedInput`); no `if` (45 ms on every Bash call) | P2.1 |
| ⚑AO66 | taken 2026-12-03 | H2 for PowerShell | per statement, `{ }` bodies included; only the filters listed in P2.2; assignments and `( )` captures stay as typed; `& '…'` for a tool path with a space | rewrite assignments too (the agent's later `$out \| Select-String ' error '` would then miss ybuild's format) | `PowerShellRewriter.cs` |
| ⚑AO67 | taken 2026-12-03 | Parallel builds of shared outputs | ybuild/ytest wait for another ybuild/ytest writing the same output root (artifacts path, else checkout), up to 5 minutes, then build anyway; the report names the wait | a per-session artifacts path (changes ⚑AO41, the user's call); warn only (7 of 12 pairs still fail) | `OutputLock.cs`, P2.4 |
| ⚑AO68 | taken 2026-12-03 | Log and TRX of identical runs | each run claims a free log slot (`<stem>`, `<stem>-2`…) before it waits; ytest's results folder is per slot | one log per command (crashed the second run; a waiting run overwrote the first one's log) | `DotnetRun.cs` |
| ⚑AO69 | taken 2026-12-03 | Lock hint | names another build of the same outputs first; `dotnet build-server shutdown` is offered with "stops the compiler server of every session" | the AO-P1b hint (shutdown first) | `BuildReport.Hints` |

### P2.6 Proposed changes to 02

1. 02 §4 intro and H2 row: replace "no `if` in 2.1.84" with "`if` works on 2.1.334 (per subcommand, after `cd … &&`, `;`, loops
   and env prefixes); register H2 with `Bash(dotnet *)` and `PowerShell(dotnet *)`; the exe still filters for older versions".
   Same for H3, H4, H5 and H7: their `if` patterns save 45 ms on each call they skip.
2. 02 §4 H2 row: matchers `Bash` and `PowerShell` (PowerShell coverage 90%, ⚑AO66).
3. 02 §3 `ybuild`/`ytest` rows: "waits for another build of the same outputs (⚑AO67); a log slot per run (⚑AO68)".
4. 02 §5 or 03 §6.4: the parallel-build verdict of P2.4 (worktrees and separate artifacts paths are safe; one checkout needs the lock).
5. 02 §4 "Not verified": add whether `if` matches `timeout N dotnet …` and `dotnet` inside `$( )`.

## 2026-12-03 · AO-P1b · built

- Built: YFex.AgentKit `src/YBuild` (`YBuild.Core`, `ybuild`, `ytest`, 39 unit tests); `experiments/p1b`: `H2Hook` (`yhook-h2`,
  hook H2 prototype), `telemetry/` (re-run measurement), `replay/` (22 injected failures), `latency/`, `headless/` (probe and A/B)
- Decisions: taken ⚑AO10, ⚑AO11, ⚑AO15, ⚑AO40–AO48 (table below)
- Deviations: H2 rewrites each statement of a compound command, not only a command that is a single
  `[cd X &&] dotnet build|test … | filters` (that shape is 13% of real calls; per statement covers 94%, §3); ybuild's output adds
  "errors by code" when capped and merges one error repeated in a file into one line; ytest prints no results-folder line
- Gotchas: the hook `if` field does not exist in the installed Claude Code 2.1.84 and is ignored silently (§3); Claude Code starts
  command hooks through `bash -c`, about 25 ms of the 45 ms; a C# syntax error hides the file's semantic errors, so one build shows
  1 error where 3 were injected; with a missing type on net8.0 the compiler reported only that error for net8.0, so ybuild marks the
  others "(net11.0 only)", which is what MSBuild said; compiler text quoted in a generator test's assertion was first counted as a
  build error (fixed, ⚑AO47); xUnit writes each `[FAIL]` as a TRX RunInfo with outcome Error; `XmlReader.ReadElementContentAsString`
  already advances, so a `while (Read())` loop skips the next element; `·` prints as `�` through the Windows console code page (output
  is ASCII now); a replay process killed mid-case left its fault in the copies (the harness restores all touched files first); when a rewritten build or test fails, Bash reports the real non-zero exit and Claude
  Code cancels the tool calls the agent started in parallel with it (AB2 B lost one turn to this; a `| head` pipeline exits 0 and did
  not), ⚑AO48
- Tests: YBuild.Tests 39/39; `ybuild`, `ytest`, `yhook-h2` publish Native AOT with no warnings (2.2 MB, 6.1 MB, 2.0 MB); replay 22/22
  cases with 0 of 297 must-show items lost
- Not verified: H2 under PowerShell-tool builds (7% of build/test calls, not rewritten); test platforms other than VSTest (no YFex test
  project uses Microsoft.Testing.Platform today); a lock (MSB3027/CS2012) or NU1301 failure end to end (hints unit-tested only);
  a turn saving: the two A/B pairs (§4) had no filter-forced re-run in either arm, so the 146 avoidable re-runs a month of §1 are
  measured, not yet shown end to end
- Next: AO-P2 moves `CommandRewriter` into the `yhook` dispatcher and ships `ybuild`/`ytest` in the plugin `bin/`

### Measurements

Sections 1–4 of this log are in [06](../06-ao-p1-measurements.md): §6–§9.

### Decisions taken

| ⚑ | State | Topic | Decision | Alternatives | Where |
|---|---|---|---|---|---|
| ⚑AO10 | taken 2026-12-03 | Hook runtime | one Native AOT dispatcher, as proposed; budget is the exe's own time (16 ms median, 26 ms p90 measured); every Bash call starts it, since Claude Code 2.1.84 has no `if`, so the exe filters first and exits silently | `if` filters (absent in the installed version, ignored silently); PowerShell or Python hooks (shell start alone is 25 ms) | §3 |
| ⚑AO11 | taken 2026-12-03 | Build and test translation | PreToolUse `updatedInput` to `ybuild`/`ytest` per statement of a compound command, trailing text filters dropped, full log path always printed | whole-command grammar (13% coverage); PostToolUse trimming (the agent's filter already ran); a rule asking for ybuild | §2, §3 |
| ⚑AO15 | taken 2026-12-03 | Done gate | as proposed: Stop/SubagentStop blocks once when `.cs` changed since the last green ybuild; ybuild is the place that knows "green", so AO-P2 adds a per-project last-result file under its log folder for H8 to read (not built in P1b) | gate re-runs the build itself (slow); no gate | 02 §4 |
| ⚑AO40 | taken 2026-12-03 | How ybuild/ytest read diagnostics | parse the classic console logger (`-tl:off`, `DOTNET_CLI_UI_LANGUAGE=en`), whole output saved as the log | binary log plus StructuredLogger (reflection, not AOT); `-flp` file loggers (forwarding through `dotnet test` unverified) | `YBuild.Core/Diagnostic.cs` |
| ⚑AO41 | taken 2026-12-03 | Traps of build-and-test | add `-nodeReuse:false` and `-tl:off`; never change `--artifacts-path` (the agent may run the output next); hints for locks (MSB3027/MSB3021/MSB3026/CS2012), NU1301, NU19xx and NU1510 as errors, generator failure | inject an artifacts path; retry after `build-server shutdown` automatically (doubles a failing build) | `BuildReport.Hints` |
| ⚑AO42 | taken 2026-12-03 | Test results | ytest adds `--logger trx;LogFilePrefix=ytest` and a results folder and reads TRX (all 155 YFex test projects are VSTest: xunit v2 or v3 with runner.visualstudio); without TRX it prints dotnet's last 25 lines | console parsing of `Failed X` blocks (format varies by runner); Microsoft.Testing.Platform support now (no repository uses it) | `Trx.cs`, `TestTool.cs` |
| ⚑AO43 | taken 2026-12-03 | Build report shape | header `FAILED n errors, m warnings`; notable warnings first (codes below the table); errors sorted by file and line; one error repeated in a file is one line listing every place; framework named only when an error is not on all; source line under each; cap 30 lines, then "errors by code" plus "N more errors: <file>"; warnings counted by code with a file listing them; paths relative with `/`; ASCII only; logs in `C:/Temp/ybuild` (`YBUILD_LOG_DIR` overrides) | logs in `%TEMP%`; a timestamp per run (reasons below the table) | `BuildReport.cs` |
| ⚑AO44 | taken 2026-12-03 | Test report shape | `FAILED f of n tests`; per failure the name, up to 8 message lines, the first frame outside the runtime and assertion libraries with its source line, up to 6 lines the test wrote; tests failing with the same message at the same frame are one entry ("same failure: …"); TRX path only when something was cut | full stack traces; a results-folder line on every run | `TestTool.cs` |
| ⚑AO45 | taken 2026-12-03 | H2 statement grammar | a statement is rewritten only when it is `[cd X &&] [timeout N] dotnet build\|test ARGS [2>&1]` followed by text filters (grep, egrep, fgrep, rg, tail, head, sort, uniq, sed, cut, awk, wc, tr, cat, less, more); `tee`, redirections, env-var prefixes and heredoc bodies stay as typed; a `&&` after a rewritten build now follows the build's real exit code, which is what agents mean | rewrite only whole commands (13%); also rewrite redirections to a file (the agent reads that file next) | `CommandRewriter.cs` |
| ⚑AO46 | taken 2026-12-03 | H2 permission | return `updatedInput` with no `permissionDecision`, so the rewritten command meets the user's own permission rules (verified in R1) | `allow` (would bypass the user's rules for any rewritten command); `ask` (a prompt on every build) | §3 |
| ⚑AO47 | taken 2026-12-03 | What counts as a diagnostic | a line counts only when its origin is a rooted path or a tool name (`CSC`, `MSBUILD`); compiler text quoted inside test assertions is not a build error | any line matching `: error CODE:` (replay T04 reported 2 phantom build errors) | `Diagnostic.cs` |
| ⚑AO48 | taken 2026-12-03 | Exit code under H2 | the rewritten command returns dotnet's real exit code, accepting that Claude Code then cancels the agent's parallel calls when a build fails (one extra turn in AB2 B) | exit 0 with `FAILED` in the text (what `\| head` gives today; hides failure from `&&` chains and from the done gate) | §4 |

⚑AO43 in full: the notable warnings are CS8785, CS8784, CS8032, CS8033, AD0001, MSB3026, MSB3277, MSB9008, NETSDK1004; `--warnings` lists the warnings; the rejected alternatives were logs in `%TEMP%` (twice the path length on every report); a timestamp per run (02 §2 item 4).

### Proposed changes to 01 and 02

1. 02 §1 finding 2: replace with the measured result: filters lose 235–266 of 297 must-show items in 22 replayed failures and force
   270 re-runs a month (5.9% of build/test calls, about half avoidable); ybuild/ytest lose 0, print 91% fewer characters than the raw output and about as many as agents' filters (2% fewer than their
   mean), and cut build/test result characters by 68–76% in two headless pairs with no change in turns.
2. 02 §3 `ybuild` row: add "notable warnings first; one error repeated in a file is one line with every place; `(net8.0 only)` when not
   on every framework; errors by code when capped".
3. 02 §3 `ytest` row: add "same message at the same frame grouped; up to 6 lines of the test's output; TRX path only when cut".
4. 02 §4 intro and H2 row: Claude Code 2.1.84 has no `if` on hooks (ignored silently); the dispatcher starts on every call of its
   matcher's tool and must decide in its first milliseconds; budget the exe (p90 ≤ 30 ms), not the shell start (about 25 ms on Git Bash).
   Same for H3, H4, H5 and H7.
5. 02 §4 H2 row: "per statement of a compound command (94% of real calls), heredoc bodies untouched; no `permissionDecision`".
6. 02 §4 "Not verified": strike "whether `if` matches after `cd … &&`" (no `if` in this version); add "`if` support in a later
   Claude Code release, and whether the plugin `hooks.json` accepts it".
7. 02 §4: a PowerShell matcher for H2 (358 build/test calls a month, 7%, filtered with `Select-String`) in AO-P2.
8. 02 §3 or §4: say that a failing rewritten build exits non-zero and Claude Code then cancels the agent's parallel tool calls
   (⚑AO48); a skill or agent line "run builds alone, not in parallel with other calls" would avoid the lost turn.
9. 02 §5 item 1: the replay harness is `YFex.AgentKit/experiments/p1b/replay`; reuse it for AO-P3 regression checks of ybuild/ytest.

# Agent orchestration — AO-P1a build log

## 2026-12-03 · AO-P1d PoC-1 · built

- Built: `src/Ycs` H10 (`ycs hook h10`, PreToolUse Grep, ⚑AO38/⚑AO60), H4 on Grep output (⚑AO61), `ycs hook h3 --no-md`
  / `YCS_H3_MD=0` (⚑AO62), index reads that share Delete and renames with retry (⚑AO63); `experiments/p1a`:
  `settings-poc1.json`, `hooks/poc1_cases.py` (18 cases), `concurrency/conc.py`, `headless/poc1-task.md`,
  `poc1-run.sh`, `poc1-analyze.py`, streams `headless/poc1-T{1,2}-{A,B}.jsonl`, `results/poc1/`
- Decisions: taken ⚑AO60–AO64 (table below)
- Live (desktop build 2.1.334, `-p --model sonnet --max-turns 20 --output-format stream-json --include-hook-events`;
  4 of 4 runs; prompts fixed in `headless/poc1-task.md` before the first run):

| Run | Session | Turns | Input (read + write + new) | Out | Cost | Tool calls | `ycs` calls by the model | Correct |
|---|---|---|---|---|---|---|---|---|
| T1-A | 10697fc8 | 3 | 118,777 + 18,336 + 6 = 137,119 | 881 | $0.094 | Grep (5,147 chars), ranged Read | — | yes |
| T1-B | b94ff9b7 | 4 | 167,030 + 19,026 + 8 = 186,064 (+36%) | 1,045 | $0.103 | Grep → H10 answer (7,108), Bash refused by permissions (compound `cd && sed; grep`), ranged Read | 0 | yes |
| T2-A | b1e77983 | 4 | 131,482 + 26,272 + 6 = 157,760 | 1,029 | $0.129 | Grep, ranged Read, Grep | — | yes |
| T2-B | 34590dad | 4 | 131,800 + 26,941 + 6 = 158,747 (+0.6%) | 1,052 | $0.131 | Grep, ranged Read, Grep (`glob **/{A,B,C}.cs`) | 0 | yes |

| Hook | Fired live | Output in the model's context | Evidence (stream) |
|---|---|---|---|
| H10 Grep → `ycs` | yes: T1-B 1, T2-B 2 | yes, T1-B: the Grep result is the `ycs refs` answer; the model answered from it without grepping again | `hook_response PreToolUse:Grep` with `permissionDecision: deny`; `tool_result` (is_error) `PreToolUse:Grep hook error: Answered by ycs refs 'ISchemaDialect\|Supports\|SchemaSqlGenerator' --max 60 instead of Grep …` then `src/YFex.Data.EntityFramework/Schema/EfTarget.cs  41: …`. T2-B: both Greps passed (no glob; a brace glob), as designed |
| H4 (Bash, Grep) | yes: T2-B `PostToolUse:Grep` 2 | no: nothing to remove in those results | `hook_started`/`hook_response PostToolUse:Grep`, empty output |
| H3 (Read) | yes: one per B run | no: both Reads were ranged (`offset`/`limit`), so H3 passes | `hook_response PreToolUse:Read`, empty output |
| H3b (Bash) | yes: T1-B, 3 of its 4 `if` handlers started on `cd X && sed -n 45,110p F; grep …` | no: a ranged `sed` passes | 3 × `hook_response PreToolUse:Bash`; the handlers share one hook name, so which three is not visible |
| H7 (Edit/Write) | no: the tasks are read-only (Edit, Write disallowed) | no | — |

- Findings: no model called `ycs` in 2 hooked runs, with the tool line and an H10 answer that names `ycs show` in front of
  it; `ycs` output reached the model only through H10. The deny is shown to the model as `… hook error:` with
  `is_error`, and the model still used it as the search result. H10's answer was larger than the arm-A Grep (7,108 vs
  5,147 chars: grouped `refs` of three names at `--max 60` against grep's first 80 lines), so T1-B paid more context,
  mostly from the extra turn the permission refusal cost (not a hook). On T2 neither model read the 979-line file whole
  (both went Grep → ranged Read), so H3's deny never had a case. Both arms give the same answers on both tasks.
- Grep tool output shape (`tool_response`, from 600+ recorded calls): content mode `{mode: "content", numFiles: 0,
  filenames: [], content: "path:line:text\n…", numLines, totalLines?, appliedLimit?, timedOut?}`; files_with_matches
  `{mode, filenames: [...], numFiles, totalFiles?, appliedLimit?, timedOut?}`; count `{mode, numFiles, filenames: [],
  content: "path:N\n…", numMatches}`. Paths are relative to the search root unless the call gave an absolute `path`;
  backslashes on Windows. Default `output_mode` is files_with_matches. Input keys seen: `pattern`, `path`, `glob`,
  `type`, `output_mode`, `-n`, `-i`, `-A`, `-B`, `-C`, `head_limit`, `multiline`.
- Offline (`results/poc1/hooks/poc1-cases.tsv`, 10 runs each, all 18 as expected):
  - H10 deny p50 188–306 ms, p95 201–328 ms (it runs `ycs refs` in-process).
  - H10 pass on text patterns p50 244–288 ms, because `ycs` runs first and finds nothing.
  - H10 pass on scope p50 21–27 ms.
  - H4 on Grep p50 19–31 ms.
  - H3 `--no-md` and `YCS_H3_MD=0`: a 52 KB `.md` passes, and a big `.cs` is still denied.
- Concurrency (`results/poc1/concurrency/conc.json`, a copy of YFex.UI's 1,399 `.cs` files under `C:/Temp`; 8 rounds;
  24 processes per round (8 `index`, 8 `def`, 8 `refs -l`), the last round 32 `index`):
  - Every process exits 0, and per round every `def` and every `refs` output is identical.
  - After each round there is 1 index file, 0 `.tmp` left and 0 malformed rows (40,760 rows, 1,399 `F` rows), and
    the next `ycs index` parses 0 files.
  - Wall times: cold 10.9 s (p50 8.6 s per process, 24 parsers on one CPU), warm 1.3–2.8 s (p50 0.55–1.9 s), 32
    writers cold-again 3.7 s.
  - Five rounds changed 20 files before running, and each new index had them.
- Tests: `ycs` republishes AOT with no warnings; 18 hook cases; the concurrency rounds above; 4 live runs
- Not verified:
  - H7 live: no edit task in this round.
  - H3's deny live: no model read a big file whole.
  - H4 removing lines live: no noise in the live results.
  - H10 on a Grep without a glob (it passes today).
  - Whether `updatedToolOutput` on a Grep result is applied by 2.1.334: H4-on-Grep never had lines to remove live, so
    the shape match is proven only offline.
- Next: ⚑AO64 (H10 as the delivery path, wider scope) and the H10 variant that replaces the Grep result instead of
  denying, both in PoC-5; an edit task for H7; `cd X && …` in the allowed Bash rules of any next A/B

| ⚑ | State | Topic | Decision | Alternatives | Where |
|---|---|---|---|---|---|
| ⚑AO60 | taken 2026-12-03 | H10 (Grep → `ycs`) | PreToolUse Grep: when the scope is C# (`type: cs`, a `*.cs`/`**/*.cs` glob, or a `.cs` path), the pattern is identifiers (`A\|B`, `\bA\b`, `A\(`, `Type.Member`, `class X` → `def`, `public static .*X` → `refs X`) and there are no context lines, deny once per session, pattern and scope with the `ycs` answer as the reason; pass when `ycs` finds nothing (text searches), on a repeat, and on any other scope; budget 400 ms (p50 188–306) | PostToolUse `updatedToolOutput` that swaps the Grep content for the `ycs` answer (no "hook error" framing, no extra round; untested, PoC-5); Bash-only H4 (never reached, pair 3) | `src/Ycs/Hooks.cs`, this entry |
| ⚑AO61 | taken 2026-12-03 | H4 on Grep | the same noise filter on the Grep `tool_response`: `content` lines (content, count) or `filenames` (files_with_matches), returned as `updatedToolOutput` of the same shape with counts fixed; the note goes in `content`, or in `additionalContext` for file lists; skipped when the search root is itself in a noise folder | a separate Grep-only hook id | `src/Ycs/Hooks.cs` |
| ⚑AO62 | taken 2026-12-03 | H3 Markdown switch | `ycs hook h3 --no-md` (or `YCS_H3_MD=0`) leaves `.md` reads alone so PoC-4's `ydoc` hook owns them; `.cs` behaviour unchanged | removing the Markdown branch (breaks AO-P1a settings) | `settings-poc1.json` |
| ⚑AO63 | taken 2026-12-03 | Index concurrency | write to `<index>.<pid>.tmp`, atomic replace with 3 retries, and on losing the race drop the copy (the winner is as fresh); readers open with `FileShare.ReadWrite \| Delete` and retry 5 × 20 ms; no lock file | a named mutex per repository (serializes cold builds: 8 × 3 s) | `src/Ycs/RepoIndex.cs`, this entry |
| ⚑AO64 | taken 2026-12-03 | How `ycs` reaches the model | through hooks, not through the model choosing it: 0 `ycs` calls in 3 hooked runs over two rounds (pair 3-B, T1-B, T2-B) despite the tool line; widen H10 to Grep calls with no glob when the pattern is one PascalCase identifier inside a C# repository, and prefer the replace variant (⚑AO60 alternative); a rule or card line is not counted on | a rule that says "use ycs" (rules reach under half of sessions; a listing was ignored twice) | this entry |

## 2026-12-03 · AO-P1a · built

- Built: YFex.AgentKit `src/Ycs` (`ycs`: `def`, `outline`, `show`, `refs`, `api`, `check`, `index`, `hook h3|h4|h7`;
  syntax-only, Native AOT win-x64, 7.2 MB, index cached per repository); `experiments/p1a`: `rosbench/` (in-process
  timing of all 30 RoselYn.MCP tools), `replay/` (`classify.py`, `replay.py`), `hooks/` (`bench.py`, payloads, sample
  outputs, `latency.tsv`), `settings.json` (H3, H3b, H4, H7), `headless/` (`task.md`, `run-pair.sh`), `results/`
- Decisions: taken ⚑AO9, ⚑AO12, ⚑AO20, ⚑AO30–AO39 (table below)
- Deviations: `def` prints `path:line: signature  // in Container` instead of `path:line kind Container.Signature`
  (⚑AO33); hooks run as `ycs hook <id>` instead of a separate dispatcher (⚑AO35, as AO-P1c did with `ycard hook`); H3 also
  covers Bash whole-file reads (H3b, ⚑AO31); `ycs` references the SDK's Roslyn 5.12 instead of a NuGet package (⚑AO30);
  the RoselYn run on YFex.UI skips `get_names` and `get_csharp_context` (they did not finish, see Gotchas)
- Gotchas: RoselYn.MCP pins Roslyn 4.11, which cannot parse C# 14 extension blocks: 145 compile errors on YFex.Data, so
  its diagnostics, dry-run and symbol answers are wrong wherever extension blocks are used; RoselYn `get_names` on YFex.UI
  ran 45 min and reached 13 GB without returning (stopped); Microsoft Store Python reads a stale, virtualized copy of
  `%LOCALAPPDATA%` (telemetry rows ended 2026-11-13), so exports go through the telemetry CLI's `sql --format json`;
  a workspace-wide `grep -rn ISectionHost --include=*.cs .` from `C:\Dev\YFex` takes 87 s and 359 of its 399 lines (90%)
  are under `.claude/worktrees`, `_Backup*` or `bin`/`obj`; the first three `claude -p` runs returned 401 (npm 2.1.84
  and desktop 2.1.334 alike, same as AO-P1c) until the login was refreshed at 14:54; the replay's recall check
  ignores comments and strings, so a text search that `refs` answers with nothing still scored "yes" (caught by hand, §3)
- Tests: `ycs` publishes AOT with no warnings and answers all five commands on YFex.Data and YFex.UI (samples in
  `results/`); 14 hook cases give the expected decision (`hooks/latency.tsv`); replay of 30 sequences and 20 big reads
  (§3): queries −26.0%, big reads −85.4%, 24 of 30 answers complete; 5 samples checked by hand (S02, S03, S08, S28, S30)
- Not verified: a headless pair in which `ycs` or a hook is actually used (pair 3 ran after the login fix, but arm B never
  called `ycs` and no hook fired, §5); whether `if: "Bash(cat *)"` matches after `cd … &&`; that Claude Code 2.1.334 applies
  `updatedToolOutput` for Bash (docs say yes; no live run); hooks inside a real session
- Next: a hook on the built-in Grep tool (⚑AO38) before any further A/B; AO-P2 moves `ycs hook` into `yhook` and ships `ycs` in the
  plugin `bin/`; ⚑AO18 edit of the rules

## 1. RoselYn.MCP per tool (⚑AO9)

Measured in-process (`rosbench`, RoselYn.Mcp built to `C:/Temp`, never into its `bin/`), one process per repository:
syntax tools first, then the MSBuild workspace load, a compilation of every project, then each tool. A cold semantic call
costs load + compile + its own time. YFex.Data: 26 projects, load 14.3 s, compile 10.8 s (145 errors, all from extension
blocks), 630 MB. YFex.UI: 53 projects, load 36.7–50.2 s, compile 91.3–112.1 s (2,312 errors), 2.3 GB; the second YFex.UI
run shared the machine with the replay, so its timings are upper bounds. Correctness spot checks: `find_callers
YDataItemsView.ScrollToSection` answers "No callers found" while the two real callers go through `ISectionHost`
(`ycs refs` lists both); `get_test_coverage_for SchemaSqlGenerator.Build` misses the golden tests that call
`Generator(engine).Build(...)`; `find_implementations ISchemaDialect` is right (5).

| Tool | Needs | Data ms (warm) | Data chars | UI ms (warm) | UI chars | Replaces (grep/sed habit) | Verdict |
|---|---|---|---|---|---|---|---|
| get_names | syntax | 3,136 cold | 27,398 | did not finish (45 min, 13 GB) | — | `grep -rn "class X\|interface Y"` sweeps | CLI: `ycs def`, `ycs api` |
| get_csharp_context | syntax | 735 cold | 4,240 | skipped | — | `cat` / `sed -n 1,400p` of a file | CLI: `ycs outline`, `ycs show` |
| find_references | compilation | 678 (15 again) | 1,314 | 1,908 (4 again) | 3,496 | `grep -rn Name` | CLI: `ycs refs` (syntax); exact mode → semantic later |
| get_attribute_usages | compilation | 50 | 31,427 | 319 | 79,275 | `grep -rn "\[Name"` | CLI: `ycs refs NameAttribute` |
| find_implementations | compilation | 380 (10 again) | 468 | 1,885 (1 again) | 1,281 | `grep -rn ": IFoo"` then reading base lists | semantic (deferred, ⚑AO32) |
| find_callers | compilation | 146 (10 again) | 2,376 | 103 (4 again) | 17 | `grep -rn "Name("` | semantic (deferred) |
| get_inheritance_tree | compilation | 41 | 693 | 4 | 925 | chains of `grep ": Base"` | semantic (deferred) |
| dry_run_compile | compilation | 738 | 109 | 4,273 | 134 | edit then `dotnet build` | semantic (deferred); `ybuild` today |
| get_diagnostics | compilation | 345 | 24,732 | 1,481 | 418,470 | `dotnet build \| grep error` | drop: `ybuild` (AO-P1b) |
| get_minimal_context_for | compilation | 2,317 | 4,936 | hung (Lapis path, 11.8 GB at 30 min) | — | several `sed` reads | drop: `def` + `outline` + `show` |
| get_blast_radius | compilation | 61 | 874 | 26 | 2,559 | `grep -rn Name \| wc -l` | drop: `ycs refs -l` |
| simulate_rename | compilation | 619 | 648 | 4,112 | 858 | `grep -rln Name` | drop: `ycs refs -l` |
| get_dead_code | compilation | 2,058 | 1,912 | 4,617 | 1,884 | — (rare) | drop: analyzers (IDE0051/IDE0052) |
| get_null_flow | compilation | 89 | 295 | 9 | 328 | — | drop: nullable warnings in the build |
| get_exception_paths | compilation | 92 | 324 | 13 | 109 | — | drop |
| get_async_correctness_report | compilation | 5,716 | 696 | 26,286 | 10,580 | — | drop: analyzers (CA2012, VSTHRD) |
| get_disposal_analysis | compilation | 2,187 | 4,389 | 7,142 | 10,816 | — | drop: CA2000 |
| get_cohesion_report | compilation | 32 | 2,576 | 47 | 4,472 | — | drop |
| get_extension_methods_for | compilation | 738 | 2,389 | 852 | 21,072 | `grep -rn "this Type"` | drop: Roslyn 4.11 misses extension blocks; `ycs def` lists `extension(T)` blocks |
| get_test_coverage_for | compilation | 18 | 169 | 9 | 198 | `grep -rn Name tests/` | drop: `ycs refs Name tests`; RoselYn missed `Generator(e).Build(...)` callers |
| get_calling_conventions_for | compilation | 58 | 752 | 16 | 109 | `grep -rn "Name("` | drop: `ycs refs` shows call lines |
| get_using_directives_needed | compilation | 42 | 109 | 105 | 109 | — | drop: CS0246 from `ybuild` |
| get_diff_from_known | compilation | 19 | 18,649 | 3 | 30,717 | re-reading a member | drop: the earlier read is already in context |
| get_entry_points | compilation | 2,608 | 9,810 | 2,262 | 24,002 | `grep -rn "IHostedService\|MapGet"` | drop: `ycs refs` |
| get_architecture_summary | compilation | 70 | 4,597 | 384 | 11,403 | reading slnx/csproj | drop: `ycard` (AO-P1c) |
| find_seams | compilation | 1,713 | 31,887 | 21,123 | 85,583 | — | drop |
| get_feature_slice | compilation | 5,636 | 8,341 | skipped (Lapis path) | — | `grep -rln word` | drop: `ycs def '*Word*'` |
| get_dependency_graph | project files | 8 | 8,287 | 8 | 19,810 | `grep ProjectReference *.csproj` | drop: `ycard` / atlas |
| get_di_lifecycle | syntax (workspace) | 63 | 3,105 | 578 | 2,650 | `grep -rn "AddSingleton"` | drop: `ycs refs AddSingleton` |
| get_recent_activity | git | 90 | 6,668 | skipped (Lapis path) | — | `git log --stat` | drop: git |

Split: **4 CLI** (in `ycs` now), **4 semantic** (deferred to a daemon behind `ycs`, ⚑AO32), **22 drop**. Demand for the
semantic four is small: of 18,483 grep calls in 30 days, 88 look for implementers or overrides (0.14M of 35.7M chars).

### Semantic tier sketch (not built, ⚑AO32)

- Shape: `ycs impl <Type>`, `ycs callers <Type.Member>`, `ycs refs --exact`, `ycs dryrun <file>` ask a per-repository
  daemon over a named pipe when one is running and fall back to the syntax answer (marked `syntax only`) when not; the
  daemon starts on first semantic call, stays warm for a session and exits after 20 idle minutes. Not an MCP server: no
  schema tokens, the same grep-like output, usable by subagents and people.
- Numbers it must beat: cold YFex.Data 25 s (load 14.3 + compile 10.8), 630 MB; YFex.UI 128–162 s (load 36.7–50.2 +
  compile 91.3–112.1), 2.3 GB; warm calls 1–700 ms (`find_references` 4–15 ms, `find_implementations` 1–10 ms). A cold start costs more than the median grep sequence it would replace, so it pays only for long
  sessions with repeated semantic questions.
- Preconditions: MSBuildWorkspace and Roslyn matching the installed SDK (C# 14/15), builds sent to `--artifacts-path`
  so generator DLLs in a repository's `bin/` are never locked (`build-and-test`).

## 2. `ycs` timings

Native AOT, `ycs.exe` 7.2 MB, index under `%LOCALAPPDATA%\YFex\ycs` (one TSV per repository; YFex.UI 5.2 MB).

| Scope | Files | Declarations | Cold (no index) | Warm `def` / `index` | `refs` | `outline` / `show` |
|---|---|---|---|---|---|---|
| YFex.Data | 250 | 4,118 | 0.31 s | 149–241 ms | 322 ms (`-l`) | — |
| YFex.UI | 1,401 | 39,373 | 3.1 s | 55–125 ms (one 180) | 280 ms (`-l`) | 113–125 ms |
| `C:\Dev\YFex` (56 repositories) | all | — | 7.7 s | 0.5–0.6 s | 0.6 s | — |

The warm cost is the staleness check (enumerate files, compare size and write time) plus loading the TSV; a changed file
is re-parsed alone. ⚑AO20's 150 ms budget holds per repository, not workspace-wide. All timings were taken while other
sessions built on the same machine; the YFex.Data warm range is wider than YFex.UI's for that reason or for its file
enumeration (not separated).

## 3. Replay (02 §5.1)

### What the Bash output is (30 days, 25,656 Bash calls, 64.7M chars; `replay/classify.py`)

Each call is classed by its grep/sed/cat segments; "mixed" holds calls with more than one navigation kind.

| Kind | Calls | Chars | `ycs` command |
|---|---|---|---|
| grep + sed/cat on `.cs` in one call (mixed) | 4,701 | 15.2M | several |
| whole-file read of `.cs` (`cat`, `head`, `sed -n 1,N≥150p`) | 1,056 | 7.1M | `outline`, H3b |
| member read (`sed -n a,bp` on `.cs`) | 1,637 | 6.3M | `show` |
| identifier grep on `.cs` | 3,327 | 5.2M | `refs` |
| grep for modifiers (`"public"`, `"override"`) | 590 | 1.0M | `outline`, `api` |
| file list (`grep -l`, `-c`) | 600 | 0.8M | `refs -l` |
| declaration grep (`class X\|interface Y`) | 368 | 0.6M | `def` |
| grep with context (`-A`, `-B`) | 205 | 0.3M | `show` |
| `find -name '*.cs'` | 92 | 0.3M | `outline <dir>` |
| C# navigation total | 12,576 | 36.8M (57%) | |
| reading `.md` and other files | 3,854 | 15.5M | `ydoc` (AO-P1c) |
| grep on `.md` / other files | 2,081 | 4.4M | `ydoc` |
| other (git, dotnet, python …) | 5,987 | 6.7M | `ybuild` / `ytest` (AO-P1b) |

### Sequences and big reads

`replay/replay.py` (seed 20261203; outputs in `results/replay/`). **Sequences:** 30 grep→`sed -n a,bp` pairs from 30
sessions, where the sed file appears in the grep's own output. "Before" re-runs today only the grep segment (with its own
pipes) and the sed reads; "after" is the `ycs` query the grep becomes (kind word kept for `def`, globs expanded, `| head
-N` → `--max N`, `public static .*X` → `refs X`) plus `ycs show` of the one member the sed range sits in (else the range).
Answer check: every code hit of the identifier outside noise folders, comments and strings (`grep -rnwH`) is in the `ycs`
output, and the shown lines cover ≥ 90% of the sed range's code lines. Chars: logged 172,408; re-run today 115,078.

| # | `ycs` query | grep → query | sed → show | Answer |
|---|---|---|---|---|
| S01 | `refs CH145 -l . --max 10` | 164 → 0 | 5,008 → 5,038 | no: `CH145` is in comments only; grep stays |
| S02 | `refs amount tests/YFex.Data.Tests/Bulk/BulkTe…` | 1,335 → 0 | 2,482 → 2,544 | no: `amount` is in SQL strings; grep stays |
| S03 | `def record Approve . --max 3` | 215 → 258 | 1,277 → 1,335 | yes |
| S04 | `refs BuildableAttribute -l src --max 10` | 124 → 53 | 3,308 → 3,368 | yes |
| S05 | `refs NameWithTypeParameters Parser.Vm.cs` | 70 → 92 | 836 → 2,470 | yes |
| S06 | `refs IsReadOnly Forms/AvaloniaEditorFactory.c…` | 1,578 → 1,251 | 903 → 930 | yes (capped like the grep's `head`) |
| S07 | `refs Actor YFex.Messaging/src/YFex.Messaging.…` | 2,365 → 417 | 3,418 → 3,501 | yes |
| S08 | `outline YFex/src/YFex/Time/TrustedInstant.cs …` | 1,005 → 1,256 | 1,236 → 1,279 | yes |
| S09 | `refs SynchronizationContext .. --max 5` | 566 → 522 | 2,069 → 2,108 | yes (capped like the grep's `head`) |
| S10 | `outline LogWriter.cs --api` | 130 → 3,839 | 1,916 → 1,640 | check: the snapped member covers 71% of the 1–50 range |
| S11 | `refs PageTransition src/Avalonia/YFex.Avaloni…` | 1,365 → 350 | 3,391 → 3,456 | yes |
| S12 | `refs OnPropertyChanged YDockHost.cs` | 135 → 169 | 1,851 → 4,476 | yes |
| S13 | `refs Invalidate C:/Dev/Avalonia/Avalonia/src/…` | 762 → 374 | 1,983 → 2,113 | yes |
| S14 | `refs MarkupExtension YFex.Localization/src YF…` | 118 → 139 | 3,817 → 3,885 | yes |
| S15 | `refs YFL0011 YFex.Localization/src --max 5` | 229 → 0 | 1,403 → 1,424 | no: `YFL0011` is in strings; grep stays |
| S16 | `refs TimeZone Configuration/JobSettingsChecks…` | 524 → 520 | 2,461 → 2,504 | yes |
| S17 | `outline Layout/Tokens.cs --api` | 1,845 → 1,595 | 6,376 → 6,422 | yes |
| S18 | `refs StyledProperty YTextInput.cs --max 40` | 1,924 → 1,934 | 3,125 → 3,144 | yes |
| S19 | `refs SizeLimit YFex.Persistence/src --max 3` | 443 → 119 | 1,839 → 1,730 | yes |
| S20 | `refs GalleryImages . --max 5` | 1,011 → 745 | 3,716 → 3,769 | yes (capped like the grep's `head`) |
| S21 | `refs Assistant YChatView.Memory.cs YChatView.…` | 263 → 0 | 2,156 → 2,175 | no: `Assistant` is in doc comments; grep stays |
| S22 | `refs RoutingStrategies.Bubble .` | 18,598 → 10,573 | 544 → 446 | partial: capped at 80 hits (recall 0.63); `--all` gives the rest |
| S23 | `outline Controls/Icons/YIcon.cs --api` | 721 → 1,805 | 3,069 → 3,098 | yes |
| S24 | `def class TableInstance Tables/ Hosting/ Defi…` | 277 → 442 | 5,661 → 5,698 | yes |
| S25 | `outline YFex/src/YFex/Localization/MessageCat…` | 48 → 146 | 2,022 → 2,082 | yes |
| S26 | `refs IFieldReader -l YFex.Actors/src YFex.Age…` | 186 → 153 | 1,684 → 1,750 | yes |
| S27 | `def class WhyModelTests .` | 46 → 109 | 2,834 → 2,856 | yes |
| S28 | `refs ScriptSchema Schema/ColumnDefault.cs Sch…` | 247 → 322 | 2,142 → 2,174 | yes |
| S29 | `outline src/Core/YFex.UI/Time/RelativeTime.cs…` | 410 → 73 | 2,525 → 2,569 | yes |
| S30 | `refs ConfigureAwait YFex.NavigatR/src/YFex.Na…` | 1,053 → 695 | 2,269 → 9,346 | yes |

- Answers: 24 yes, 1 partial (cap), 1 check, 4 no. The 4 "no" are text searches (ids and words in comments or string
  literals) that `refs` excludes by design: grep stays the tool for text (⚑AO39).
- Queries: grep 37,757 → `ycs` 27,951 chars (**−26.0%**; −21.9% on the 26 in scope), smaller in 18 of 30. The saving
  is the noise and path repetition grep prints; a plain one-file grep is about the same size either way.
- Reads: snapping a sed range to its whole member costs more than it saves: 77,321 → 89,330 (+15.5%), driven by S05,
  S12 and S30 (21 lines became a 146-line method). Showing the agent's own range (`ycs show F.cs:a-b`) is the same size
  as `sed`. With exact ranges the sequences save 8.5% (115,078 → 105,272); with snapping they cost 1.9%.
- **Big reads:** 20 whole reads (Read with no offset/limit, or Bash `cat` / `sed -n 1,N≥300p`) of `.cs` files over 400
  lines (445–1,551 lines). File today 758,990 chars → `ycs outline` 111,008 (**−85.4%**); outline plus two median
  members 118,369 (−84.4%). Per file the outline is 6–22% (`results/replay/reads.tsv`, `samples/R*.outline.txt`).
- Whole replay (sequences with exact ranges + big reads): 874,068 → 223,641 chars, −74.4%; the big reads carry it.
- Hand checks (samples in `results/replay/samples/`):
  - S02: the grep wants a column name inside SQL DDL strings; `refs` prints nothing and the recall check cannot see
    strings, so the automatic "yes" was wrong. Corrected to "no"; the same check found S01, S15 and S21.
  - S03: `def record Approve` gives the single declaration with its full signature and container; the shown lines
    equal the sed range. Before the kind filter it also listed the `Approve` members (fixed: ⚑AO39).
  - S08: `outline --api` of `TrustedInstant.cs` lists every public member with its line span, so the follow-up read is
    found without the grep.
  - S28: `grep "public static .*ScriptSchema" Schema/*.cs` became `refs ScriptSchema` over the expanded glob: both
    declarations (`// decl`) and the one call; the first translation (outline of 27 files, 40K chars) was wrong.
  - S30: `refs ConfigureAwait` lists the 5 code hits but also `ConfigureAwait(true)` (grep matched `(false)` only) and
    misses the generator's hit inside a string literal (generated code); the snapped show turned a 21-line sed into a
    146-line method. Answer present; size worse.

## 4. Hooks

Latency of `ycs hook <id>` on fixed payloads, 20 runs each, wall time from Python `subprocess` (process start floor about
27 ms on this machine; `hooks/latency.tsv`).

| Hook | Case | p50 ms | p95 ms | Output chars | Result | Budget |
|---|---|---|---|---|---|---|
| H3 | Read YDataItemsView.cs (979 lines, 44.7 KB) first time | 52 | 98 | 7,632 | deny + outline | 150 |
| H3 | Read SchemaSqlGenerator.cs (405 lines, 18.6 KB) | 37 | 47 | 3,844 | deny + outline | 150 |
| H3 | Read a 52 KB `.md` | 26 | 32 | 827 | deny + heading list | 150 |
| H3 | same file again in the session | 29 | 35 | 0 | allow | 150 |
| H3 | small `.cs`; Read with offset/limit | 28–29 | 41–45 | 0 | allow | 150 |
| H3b | `cd … && cat SchemaSqlGenerator.cs` | 37 | 49 | 3,872 | deny + outline | 150 |
| H3b | `sed -n 1,60p …` | 32 | 41 | 0 | allow | 150 |
| H4 | workspace grep, 399 lines | 28 | 35 | 6,460 (from 74,726) | 359 lines removed and counted | 50 |
| H4 | not a grep | 32 | 43 | 0 | nothing | 50 |
| H7 | edit leaves a syntax error | 39 | 53 | 190 | `additionalContext` with `file:line:col CS1026` | 150 |
| H7 | clean `.cs`, 979-line `.cs`, `.md` | 27–31 | 35–43 | 0 | nothing | 150 |

The outline H3 returns is 16–19% of the file (7.4 KB of 44.7 KB; 3.6 KB of 18.6 KB). Reach in 30 days: whole `Read` of
`.cs` 22 calls (0.3M chars), whole `.md` over 30 KB 5 calls; Bash whole-file reads of `.cs` 1,056 calls (7.1M chars),
which is why H3b exists.

## 5. Headless A/B

Prompt and arms fixed in `experiments/p1a/headless/task.md` before the first run.

| Run | CLI | Session | Turns | Tokens | Result |
|---|---|---|---|---|---|
| pair1-A | npm 2.1.84 | 08528385 | 1 | 0 | 401 OAuth token invalid |
| pair1-B | npm 2.1.84 | de2534ac | 1 | 0 | 401 OAuth token invalid |
| pair2-A | desktop 2.1.334 | d3f274cf | 1 | 0 | 401; arm B not started |
| pair3-A | desktop 2.1.334 | 76bc4237 | 3 | in 6, cache read 118,367, cache write 22,068, out 977 ($0.11) | correct; Grep tool (9.0K chars) + one ranged Read (4.1K) |
| pair3-B | desktop 2.1.334 | 24424688 | 4 | in 6, cache read 92,439, cache write 51,659, out 1,114 ($0.23) | correct and fuller (adds the Sqlite override); Grep tool (11.5K) + two ranged Reads (5.4K); **no `ycs` call, no hook fired** |

Finding: the tool line in the system prompt did not move the model off the built-in Grep tool; H3 does not fire on
ranged Reads and H4 only watches Bash, so arm B ran exactly like A and paid an extra cache write for the changed system
prompt. Tools reach the model through hooks in its path, not through a listing (same lesson as RoselYn's 4 calls in 30
days). The sixth run is left unused.

## Decisions taken

| ⚑ | State | Topic | Decision | Alternatives | Where |
|---|---|---|---|---|---|
| ⚑AO9 | taken 2026-12-03 | CLI or MCP | 4 RoselYn tools become `ycs` commands, 4 semantic ones wait for a daemon behind `ycs` (⚑AO32), 22 are dropped; RoselYn.MCP is retired as an agent tool | keep RoselYn as MCP (Roslyn 4.11 misparses current YFex; 25–50 s cold; 4 calls in 30 days) | §1 |
| ⚑AO12 | taken 2026-12-03 | Outline-first reading | H3 as designed (first whole read of a `.cs` over 400 lines or `.md` over 30 KB is denied with its outline; the second passes) plus H3b (⚑AO31); H4 removes and counts noise lines | allow with `additionalContext` (no saving) | §4 |
| ⚑AO20 | taken 2026-12-03 | `ycs` index store | flat TSV per repository under `%LOCALAPPDATA%\YFex\ycs`, keyed by path, size and write time; warm 100–125 ms on YFex.UI | YFex.Persistence (stores app-state snapshots, no gain for a derived cache); SQLite | §2 |
| ⚑AO30 | taken 2026-12-03 | Roslyn for `ycs` | the SDK's own `Microsoft.CodeAnalysis*.dll` (5.12, C# 15) by HintPath, linked into the AOT binary | NuGet 5.0.0 (C# 14: misparses `closed`/`union` files); a preview feed | `src/Ycs/Ycs.csproj` |
| ⚑AO31 | taken 2026-12-03 | H3b | H3 also denies Bash `cat F.cs`, `sed -n 1,Np F.cs`, `head -N F.cs` (alone or after `cd … &&`) on a `.cs` over 400 lines, once per session | Read only (misses 96% of whole-file `.cs` reads) | §4 |
| ⚑AO32 | taken 2026-12-03 | Semantic tier | deferred; when built, a daemon behind `ycs` with syntax fallback, not an MCP server | build now (88 semantic-looking greps in 30 days); trimmed RoselYn MCP | §1 |
| ⚑AO33 | taken 2026-12-03 | `def` line format | `path:line: signature  // in Container`; the signature carries the kind | `path:line kind Container.Signature` (02 §3; repeats the kind, unusual for grep readers) | §2 |
| ⚑AO34 | taken 2026-12-03 | Workspace scope | a folder that is not inside a Git repository searches each child repository (skipping `_*`, `.*`, `bin`, `obj`); inside a repository, path arguments filter like grep's | require a repository path (agents work from `C:\Dev\YFex`) | §2 |
| ⚑AO35 | taken 2026-12-03 | Hook host for the prototype | `ycs hook h3\|h4\|h7`; AO-P2 moves them into `yhook` (⚑AO10) | a second exe now | `src/Ycs/Hooks.cs` |
| ⚑AO36 | taken 2026-12-03 | H4 filter | no `if` on H4: it runs on every Bash PostToolUse and exits in about 30 ms unless the command is a grep/rg that does not name a noise folder itself | `if: Bash(grep *)` (unverified after `cd … &&`, would miss most greps) | `experiments/p1a/settings.json` |
| ⚑AO37 | taken 2026-12-03 | Caps | `def` 50 lines, `refs` 80 hits (file headers do not count; `--max N` = N hits, so `\| head -N` maps to it), `outline` 250, `api` 400, `show` uncapped but a type over 150 lines prints its outline; every cap ends with the command that prints the rest | uncapped (whole-surface dumps) | §2, §3 |
| ⚑AO38 | taken 2026-12-03 | Getting `ycs` used | before the next A/B, put `ycs` in the path of the built-in Grep tool: PreToolUse Grep on `*.cs` with a plain identifier pattern answers with `ycs refs`/`ycs def` output as the deny reason (first time per pattern), and H4's noise filter also runs on Grep output; a tool line in the prompt alone is not enough (§5) | rely on the H1 tool line (pair 3: not used); a rule (reaches under half of sessions) | §5 |
| ⚑AO39 | taken 2026-12-03 | Code vs text queries | `ycs` answers code only: `def` takes a leading kind word (`class X`, `record X\|interface Y`, `method X`, `type X`), `refs` keeps excluding comments and strings, and text searches (ids, SQL, words in docs: 4 of 30 replayed sequences) stay with grep; `show F.cs:a-b` is the read after a grep, and a hook or rule never snaps a range to its whole member | `refs --text` (re-implements grep); snapping ranges to members (+15.5% chars in the replay) | §3 |

## Proposed changes to 01 and 02

- 02 §1: add the C# navigation split of Bash output from `classify.py` (§3 of this log) and note that RoselYn.MCP pins
  Roslyn 4.11.
- 02 §3: `ycs` row formats as in ⚑AO33; add `ycs check` (H7's engine) and workspace scope (⚑AO34); the semantic row
  points at ⚑AO32.
- 02 §4: H3 filter adds Bash whole-file reads (⚑AO31); H4 without `if` (⚑AO36); H4 budget met at p50 28 ms, p95 35 ms.
- 02 §2.2: "MCP or a daemon" becomes "a daemon behind the CLI" (⚑AO32).
- 02 §5.1: replace the expected saving with the measured one (queries −26%, big reads −85%, whole replay −74%) and add
  that range reads are not snapped to members and text searches stay with grep (⚑AO39).
- 01 (rules for agents): "grep for text, `ycs` for code" as the one-line routing (⚑AO39); the `def` kind word.
- ⚑AO18: in `00-start-here` §3 and the infrastructure map, replace `get_names` with `ycs def` / `ycs api`,
  `get_feature_slice` with `ycs def '*Word*'`, `get_minimal_context_for` with `ycs outline` then `ycs show`, and
  `dry_run_compile` with `ybuild` (AO-P1b); the rule names the commands, not RoselYn.

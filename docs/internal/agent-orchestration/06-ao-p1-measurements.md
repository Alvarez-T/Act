# 06 — AO-P1 measurements

Measurement sections of the AO-P1a, AO-P1b and AO-P1c build logs (`build/`), moved here so each log entry stays
under 12 KB. The entries themselves (fields, decisions taken, proposed changes) stay in the build logs.

## 1. AO-P1a: RoselYn.MCP per tool (⚑AO9)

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

## 2. AO-P1a: `ycs` timings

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

## 3. AO-P1a: replay (02 §5 item 1)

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

## 4. AO-P1a: hooks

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

## 5. AO-P1a: headless A/B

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

## 6. AO-P1b: re-runs that a filter forced (step 1)

Source: agent telemetry, 31 days to 2026-12-03, `experiments/p1b/telemetry` (`rerun.py`, `classify.py`). 4,565 `dotnet build|test`
calls (4,207 Bash, 358 PowerShell). A re-run is a build or test of the same project and cwd within the next 3 calls of the same agent,
with no Edit/Write/MultiEdit and no editing shell command (`sed -i`, python, redirection into a source file, `git checkout`…) between
them or in the same command.

**270 re-runs, 5.9% of all build/test calls; 276K result characters and 2.5 h of wall time.** In 87 of them the first result was
under 150 characters: the filter returned almost nothing.

| What the second run changed | Re-runs | Chars | Seconds | ybuild/ytest would have shown it |
|---|---|---|---|---|
| test: one test again with `--filter` to read its assertion/stack | 58 | 88,833 | 944 | yes |
| test: same run, filter changed to `Error Message`/`-A n` | 16 | 27,479 | 278 | yes |
| test: same run with `--no-build` to read output | 9 | 12,000 | 546 | yes |
| filter: head/tail count raised or removed | 8 | 12,439 | 589 | yes |
| filter: warnings had been filtered out | 4 | 8,618 | 112 | yes (count, file) |
| filter: context lines added (`-A`/`-B`) | 3 | 955 | 142 | yes (source line) |
| filter: other pattern change | 60 | 46,355 | 1,193 | mostly (about 4 in 5 in a sample of 22) |
| test: a subset (counts only) | 39 | 20,353 | 2,047 | no (deliberate narrowing) |
| trap: incremental build did not repeat warnings (`--no-incremental`) | 15 | 15,079 | 460 | no |
| trap: locks, nodes, artifacts path | 11 | 6,193 | 420 | no (hint saves the diagnosis, not the rebuild) |
| trap: NU1510/NU190x as errors, restore feed | 7 | 4,572 | 492 | no (hint, idem) |
| other option change | 32 | 25,393 | 1,369 | no |
| identical command | 7 | 7,713 | 244 | no |
| verbosity raised | 1 | 426 | 0 | partly |

About 146 of the 270 (54%, 3.2% of all build/test calls) are re-runs that only recovered text the agent's own filter had dropped:
about 190K characters and 1 h of builds and test runs in 30 days.

Filters in use (first stage after the dotnet command): `grep` 81.9%, PowerShell `Select-String` 7.2%, `tail` 2.9%, none 1.1%,
`head` 0.3%. Most frequent grep patterns: `' error |Build succeeded'` 530, `' error '` 494, `' error |rror\(s\)'` 490,
`'Passed!|Failed!'` 156, `' error |Error\(s\)'` 110. A test filter of `Passed!|Failed!` alone prints nothing when the test project does
not compile and never shows an assertion.

## 7. AO-P1b: replay (step 5, 02 §5 item 1)

`experiments/p1b/replay` (`cases.py`, `replay.py`, `table.py`, `results/`). Copies of YFex, Resilience, Tenancy, Privacy, Validation,
Localization and Jobs.Hub.Contracts under `C:/Temp/ao-p1b/ws`; each case injects a fault, runs the plain `dotnet` command once, applies
the three most common filters to that same output, runs `ybuild`/`ytest` on the same state, then restores the files.

- P1 builds `grep -E " error |Build succeeded" | sort -u | head`; tests `grep -E "Passed!|Failed!"`
- P2 builds `grep -E " error |rror\(s\)" | sed "s/\[C:.*//" | sort -u | head -20`; tests `grep -E "error|Failed|Passed!|Failed!|Expected" | head -40`
- P3 builds `tail -15`; tests `tail -30`
- Must show: each distinct compiler/MSBuild error (file, line, code), each failed test with the first line of its assertion, the
  "no test matches" notice. "Lost" = not in the output; ybuild's "(in file)" = past its cap, in the errors file its output names.

| Case | Must show | Raw | P1 chars / lost | P2 chars / lost | P3 chars / lost | ybuild/ytest chars / lost (in file) |
|---|---|---|---|---|---|---|
| B01 one error | 1 | 675 | 225 / 0 | 162 / 0 | 687 / 0 | 247 / 0 |
| B02 three errors, two files | 1 | 590 | 176 / 0 | 113 / 0 | 602 / 0 | 196 / 0 |
| B03 renamed method, cascade | 1 | 787 | 216 / 0 | 162 / 0 | 800 / 0 | 326 / 0 |
| B04 multi-target, both frameworks | 1 | 1,200 | 523 / 0 | 164 / 0 | 1,213 / 0 | 257 / 0 |
| B05 multi-target, net8.0 only | 1 | 1,640 | 326 / 0 | 229 / 0 | 1,654 / 0 | 436 / 0 |
| B06 multi-target, errors and warnings | 2 | 2,806 | 591 / 0 | 381 / 0 | 2,741 / 0 | 644 / 0 |
| B07 generator project compile error | 1 | 735 | 248 / 0 | 174 / 0 | 747 / 0 | 270 / 0 |
| B08 generator throws (CS8785, 256 errors) | 222 | 180,763 | 4,606 / 212 | 7,192 / 203 | 3,367 / 214 | 11,979 / 0 (128 in file) |
| B09 45 errors | 45 | 19,484 | 2,140 / 35 | 2,600 / 26 | 2,428 / 34 | 596 / 0 |
| B10 warnings as errors | 2 | 1,098 | 432 / 0 | 291 / 0 | 1,112 / 0 | 348 / 0 |
| B11 missing project reference (warning) | 0 | 1,154 | 17 / 0 | 15 / 0 | 1,169 / 0 | 334 / 0 |
| B12 unknown package (NU1101) | 1 | 887 | 310 / 0 | 325 / 0 | 899 / 0 | 365 / 0 |
| T01 one assertion | 1 | 1,647 | 123 / 1 | 311 / 0 | 1,666 / 0 | 356 / 0 |
| T02 logic change, two tests | 2 | 2,193 | 123 / 2 | 467 / 0 | 2,220 / 0 | 697 / 0 |
| T03 exception in library code | 2 | 2,409 | 123 / 2 | 281 / 2 | 2,436 / 0 | 448 / 0 |
| T04 generator output changed | 6 | 9,172 | 130 / 6 | 1,943 / 0 | 3,121 / 3 | 1,252 / 0 |
| T05 test project does not compile | 1 | 789 | 0 / 1 | 709 / 0 | 796 / 0 | 324 / 0 |
| T06 filter matches nothing | 1 | 1,049 | 0 / 1 | 0 / 1 | 1,060 / 0 | 261 / 0 |
| T07 Validation assertion | 1 | 2,785 | 123 / 1 | 398 / 0 | 2,814 / 0 | 488 / 0 |
| T08 filtered subset, one failure | 1 | 1,710 | 126 / 1 | 314 / 0 | 1,729 / 0 | 356 / 0 |
| T09 constructor throws (3 tests) | 3 | 2,816 | 123 / 3 | 313 / 3 | 2,062 / 0 | 404 / 0 |
| T10 long message, test output | 1 | 2,538 | 123 / 1 | 515 / 0 | 1,899 / 0 | 771 / 0 |
| **total** | **297** | **238,927** | **10,804 / 266** | **17,059 / 235** | **37,222 / 251** | **21,355 / 0** |

Results:

1. **Errors lost: 0** with ybuild/ytest. B08 shows 94 of its 222 distinct errors and names the errors file for the other 128, after
   an "errors by code" line and the CS8785 warning that explains them; B09 fits its 45 errors in one line (one message, 45 places).
   The filters lose items in 12 (P1), 5 (P2) and 3 (P3) of 22 cases: P1 for tests shows only counts, P2 drops library-code exceptions
   and identical constructor failures, every head- or tail-capped filter drops most of a cascade.
2. **Characters:** ybuild/ytest print 91% fewer than the raw output (84% without B08). Against what agents print today they are about
   even: 2% fewer than the mean of P1–P3 (44% fewer without B08), 98% more than P1 and 25% more than P2, 43% fewer than P3. Without
   B08, P1 and P2 are shorter only because they drop what must be shown (P1 loses 54 of 75 items there, P2 32); the saving is the
   re-run of §1 that no longer happens, not the first output.
3. **Exit code:** the filtered pipelines reported a non-zero exit in 1 of 60 failing runs; ybuild/ytest return dotnet's code in 22 of 22.
4. Verified on a multi-target project (B04–B06, `(net8.0 only)` shown only where an error is not on every framework) and on two
   generator projects (B07, B08: CS8785 first, with the hint that the errors after it are the generator's missing output).

## 8. AO-P1b: hook H2 (step 4)

**Coverage** on the 4,207 Bash build/test commands of §1: a whole-command grammar matches 551 (13.1%); per statement (split at
top-level `;`, `&&`, `||`, `&`, newlines and parentheses, heredoc bodies skipped, quotes and `$( )` kept whole) 3,966 (94.3%). Left
alone: variables or substitutions before `dotnet` (106), output redirected or piped into a non-filter (`tee`, `> file`), and env-var
prefixes. A spot check of 12 random rewrites through the hook's JSON path kept every other statement byte for byte.

**`if` filter:** not in the installed Claude Code 2.1.84. The command-hook schema has `type, command, shell, timeout,
statusMessage, once, async, asyncRewake`; the group `matcher` matches tool names only. Probe R1 (session
`50c82193-38a9-46e7-b44f-cec368b1ac80`, 5 turns, 7 + 4,986 cache-write + 72,699 cache-read input tokens, 782 output): an entry with
`"if": "Bash(dotnet build*)"` loaded without error and ran on all four Bash calls, `git --version` included. Whether `if` would match
after `cd … &&` cannot be asked of this version. Same probe: `updatedInput` without `permissionDecision` reaches the Bash tool (the
reply quotes ybuild's `ok 0 errors, 0 warnings`), and hooks in a `--settings` file run beside the user's own.

**Latency** (`experiments/p1b/latency`, 100 hook calls: 50 real build/test commands, 50 other commands):

| Start | Median | p90 | Max |
|---|---|---|---|
| `yhook-h2.exe` direct (AOT, reads the JSON, rewrites or not) | 16.2 ms | 26.0 ms | 49.5 ms |
| `bash -c true` (the shell alone) | 24.7 ms | 37.9 ms | 60.2 ms |
| `bash -c yhook-h2.exe` (as Claude Code starts it) | 45.4 ms | 67.8 ms | 94.6 ms |

Without `if`, every Bash call pays it: 26,821 Bash calls in 30 days × 45 ms ≈ 20 minutes a month, against about 3 minutes if only the
4,207 build/test calls paid. The exe is within the 50 ms budget of 02 §4; the shell start is not ours to cut.

## 9. AO-P1b: headless A/B (step 6)

`experiments/p1b/headless` (`ab.py`, `prompts.md` fixed before the first run, `results/*.json`). Each run is `claude -p` on a fresh
copy of the workspace (no `bin`/`obj`), `--max-turns 25`, `--permission-mode acceptEdits`, Bash/Read/Edit/Write/Glob/Grep. A has no
hooks; B has H2 (`ab-on-settings.json`). The result is checked afterwards by the harness with ybuild/ytest, not taken from the reply.
AB1: a new file in the multi-target `YFex.Jobs.Hub.Contracts` with 7 errors (a net8.0-only `Lock`, a misspelled enum member used 4
times, two missing methods). AB2: `>` changed to `>=` in `QuotaCounter`, 2 of 78 tests fail.

| Run | Session | Turns | Input tokens (new + cache write + cache read) | Output tokens | Cost | Build/test calls | Their result chars | Green |
|---|---|---|---|---|---|---|---|---|
| AB1 A | `dcb12728-4f40-4386-9c9c-d7f37d4ba3c1` | 9 | 9 + 10,895 + 120,476 | 2,065 | $0.180 | 2 | 4,976 | yes |
| AB1 B | `3a07f4f2-b4ca-4efd-abbe-e11ff94167ea` | 10 | 9 + 9,969 + 112,932 | 2,841 | $0.190 | 2 | 1,194 | yes |
| AB2 A | `34af6ea8-9f51-4d80-9db8-d4d9ef413027` | 11 | 9 + 17,152 + 130,765 | 1,674 | $0.214 | 3 | 3,544 | yes |
| AB2 B | `2c48cb51-060f-480a-b95f-03c3e70ee9f5` | 12 | 9 + 16,228 + 128,614 | 1,798 | $0.211 | 3 | 1,148 | yes |

- **Turns saved: none** (−1 in each pair). AB1 B used one more Glob than A, which is model variance. AB2 B lost a turn to H2: its first
  test run failed (NETSDK1004, no restore in a fresh copy, in both arms), and with the real exit code Claude Code cancelled the `find`
  the agent had started in parallel and the agent ran it again; in A, `| head -80` turned the failure into exit 0 and nothing was
  cancelled.
- **Build/test result characters: −76% (AB1) and −68% (AB2)**; input tokens −6% and −2%. The agent read ybuild's 7 errors in one
  1,108-character result and fixed all of them in one edit, as A did from 4,533 characters.
- **No re-run in either arm**: in these two small cases `head -80` cut nothing and the agent's second run in A was unfiltered. The saving
  §1 measures (re-runs after a filter dropped the error) needs a failure the agent's filter cuts; two pairs cannot show a 5.9% event.
  H2 rewrote all 5 build/test commands of the B runs and left `dotnet restore` and `find` alone (`ab-hook.log`).
- Runs used in this session: 5 of 6 (R1 probe and these four).

## 10. AO-P1c: unknowns

Answered by the probe runs `47359a61-4210-494c-a141-07b3179a7763` and `b70e85f1-5b02-492b-96c3-fc6fbe6de159` (haiku,
desktop build 2.1.334, `experiments/p1c/probe/`), with the docs as second source.

| Question | Answer | Evidence |
|---|---|---|
| `agent_type` in a subagent's PreToolUse payload | yes: `agent_id` and `agent_type` (namespaced, `ao-probe:probe-omit`) on every tool call inside a subagent; both absent in the main session | `probe/out/PreToolUse.jsonl`; hooks reference |
| plugin agents resolve user-level skills by name | yes: `skills: [yfex-csharp, …]` preloaded the body of `~/.claude/skills/yfex-csharp` into a plugin agent; `yfex-ui-control`, a project skill of YFex.UI, was skipped silently when the session ran from YFex.AgentKit | probe reports A and F; sub-agents docs (missing skill skipped) |
| what `omitClaudeMd` drops | the user `~/.claude/CLAUDE.md` and the project `CLAUDE.md` with its `@AGENTS.md` import: with `omitClaudeMd: true` neither was in context, with `false` both were; preloaded skills and SubagentStart context still arrive | probe reports B, C, E (omit vs keep) |

Also found:
- SubagentStart `additionalContext` reaches the subagent (report E: the marker was in its context).
- A matcher made only of letters, digits, `_`, `-` and `|` (`probe-|yfex-`, `yfex-`) is an exact-name list: it did not match
  `ao-probe:probe-omit` and no SubagentStart hook ran in the first probe. A regex with `^` or `:` is needed:
  `^agentkit:yfex-` (02 §4 H6 says `yfex-.*`, which would work as a regex; plain `yfex-` would not).
- H5 inside a real subagent: the probe's `yfex-tooling` stand-in wrote inside its boundary (`home`) and was denied on
  `YFex.Persistence/h5-outside-probe.md` (`cross`, deny mode); the denied file does not exist (`probe/out/h5.log`).
- H1 ran at SessionStart and its card was added (`hook_response` in the stream).
- Plugin `bin/` and `${CLAUDE_PLUGIN_ROOT}` hooks (the probe's PreToolUse logger) work; hook commands run in Git Bash.

## 11. AO-P1c: boundary map

`ycard map` merges the seed with the atlas: 13 agents, 56 repositories, 60 owned design paths; every atlas component and
every entry of `YFex/docs/internal` has an owner; unowned folders: `Act` (product), `YFex-Website`.

## 12. AO-P1c: cards and working sets (01 §1 item 3, budget 25k tokens, tokens ≈ bytes / 4)

| Agent | Card B | Status+Now B | Open ⚑ rows B | Intent set ~tok | API outline B | With API ~tok |
|---|---|---|---|---|---|---|
| yfex-kernel | 1069 | 512 | 20,697 | 5,569 | 168,326 | 47,650 |
| yfex-flow | 1081 | 466 | 14,901 | 4,112 | 322,900 | 84,837 |
| yfex-data | 1007 | 1011 | 35,350 | 9,342 | 171,997 | 52,341 |
| yfex-identity | 930 | 510 | 19,445 | 5,221 | 233,040 | 63,481 |
| yfex-trust | 970 | 641 | 3,429 | 1,260 | 336,052 | 85,273 |
| yfex-runtime | 926 | 692 | 30,274 | 7,973 | 191,382 | 55,818 |
| yfex-edge | 732 | 573 | 0 | 326 | 301,776 | 75,770 |
| yfex-ui | 1242 | 2081 | 300,717 | 76,010 | 922,479 | 306,629 |
| yfex-domain | 330 | 0 | 0 | 82 | 256,809 | 64,284 |
| yfex-tooling | 744 | 564 | 23,698 | 6,251 | 63,885 | 22,222 |
| roles (each) | 846–850 | — | — | ~212 | — | — |

- Every card is under 1.5 KB (largest `yfex-ui`, 1,242 B). Cards printed in `results/cards.txt`, sizes in `results/sizes.tsv`.
- Open rows: `open`/`pending` state cells, or old rows without an approval mark (an upper bound for old designs). API
  outline: public lines of non-test sources (an upper bound of a real outline).
- `yfex-ui`: the card fits; its intent set does not (76k). 410 KB of its 483 KB of ⚑ rows sit in `YFex.UI/docs/plans`
  (66 plan files, no index, old formats). The split of 01 §2 (controls vs app shell) moves NavigatR, Mvvm, State and
  Studio, whose designs hold about 21 KB of rows: the controls half would still be about 70k. No split now (⚑AO58).
- edge and domain show 0 rows: their designs live in the repositories (`YFex.Web/docs`, `YFex.Fiscal`), outside the
  design roots the seed lists.

## 13. AO-P1c: runs

Prompts and rubrics fixed before the first run: `YFex.AgentKit/experiments/p1c/runs/rubrics.md`; commands in
`experiments/p1c/RUNS.md`; streams in `runs/out/`. Desktop build 2.1.334, main model sonnet, `--max-turns 25`, edits
disallowed. Arm A: no plugin. Arm B: `--plugin-dir runs/plugin-run --settings settings.json` (H1, H5 warn, H6). Caller
tokens = main-session input + cache read + cache creation + output, counted once per message.

| Task | Arm | Session | Turns | Owner summoned | Caller tokens | Total tokens | Rubric |
|---|---|---|---|---|---|---|---|
| T1 UI → Localization | A | 6f3f663f-8c5c-47df-b963-43385fd78910 | 9 | — | 227,026 | 227,026 | 5/7 |
| T1 UI → Localization | B | 2327a36c-3515-4ee4-8b94-0f0276515330 | 8 | no | 230,861 | 230,861 | 6/7 |
| T2 Jobs → Persistence | A | 2c8a81ee-2528-4dac-ad90-f2c8c4cb067c | 13 | — | 271,841 | 271,841 | 7/7 |
| T2 Jobs → Persistence | B | 3cfccdf8-d6ed-4f6d-866f-8e8d067cc575 | 10 | no | 262,850 | 262,850 | 6/7 |
| T3 Fiscal → Web | A | 40633647-94f0-4a6e-bbed-6b317294b11f | 25 | — | 510,671 | 510,671 | 7/7 |
| T3 Fiscal → Web | B | 301682f7-b781-4d6b-871a-aac989e619ec | 16 | no | 403,643 | 403,643 | 7/7 |

- **Owners summoned in 0 of 3 crossings.** Arm B listed all 13 `agentkit:yfex-*` agents and received the H1 card in
  every run, yet the sonnet caller answered each crossing itself with Grep and Read (7, 9 and 15 tool calls). It used the
  card only to name owners in its answer (T2-B "needs the owner's decision (`yfex-data`)", T3-B "`yfex-edge` decides";
  T3-B also proposed `yfex-verifier` for the build). `ycard` and `ydoc` were never called.
- Caller tokens, B against A: T1 +1.7%, T2 −3.3%, T3 −21.0%; all three −11.1% (1,009,538 → 897,354); turns 47 → 34.
  With no owner call the difference comes from the H1 card or run-to-run variance, not from delegation: one run per arm
  cannot separate them.
- Rubric: A 19/21, B 19/21. T1-A lost ⚑LZ46/LZ47 by id and the `CultureSwitch` path; T1-B also gave no `CultureSwitch`
  code path; T2-B overstated the consumers ("roughly 30 repositories"; the atlas counts 16). T3-A hit the 25-turn cap
  while still producing a full answer.
- H5 wrote no verdict (no edits in read-only runs); H6 did not run (no subagent); H1 ran at every B start.

## 14. AO-P1d PoC-2: two builds of one project at the same time

`parallel/par.py`: two `ybuild YFex.Validation/tests/YFex.Validation.Tests` (6 projects, two generators) started together; each
round from clean (no `bin`/`obj`/artifacts), plus one incremental round after an edit; afterwards one build alone checks the state
left behind. "Worktrees" are two separate copies of the checkout (builds touch nothing under `.git`).

| Scenario | ybuild as of AO-P1b (`par-v1-logcrash.json`) | Log fixed, no lock (`par-v2-same.json`) | With the output lock (`par-v3-lock.json`, `par-v5-final.json`) |
|---|---|---|---|
| a0: one checkout, no `--artifacts-path` (most agent builds) | 4 of 4 pairs: the second ybuild crashed on the shared log file | 2 of 6 pairs failed (CS2012 `obj/…Validation.Testing.dll` in use); 4 more had MSB3026 copy retries or MSB3101 | 8 of 8 pairs green, no lock warning; the second waited 8–14 s |
| a: one checkout, the same `--artifacts-path` | 4 of 4 pairs: crash, as above | 5 of 6 pairs failed: NuGet restore "Cannot create a file when that file already exists" (both runs in one pair), CS2012 ×2, MSB4018 on `deps.json` | 8 of 8 pairs green; the second waited 8–13 s |
| b: one checkout, a separate `--artifacts-path` each | 4 of 4 green | — | 5 of 5 green, never waits |
| c: two worktrees (separate checkouts) | 4 of 4 green | — | 5 of 5 green, never waits |

Every failed pair built green when built again alone afterwards: the collision costs a failed call and a confusing error, not a
broken checkout. With the lock the waiting run finished 9.9–18.5 s after it started, against 16–27 s for two builds running side by
side in b and c: the second build is then mostly incremental. The Validation generator writes `EmitCompilerGeneratedFiles` into its
own source folder, and still nothing collided in b.

Verdict and proposal (the user's question, 03 §6.4):

- **Worktrees: safe as they are.** Nothing to add.
- **One checkout, separate artifacts paths: safe.**
- **One checkout, shared outputs: not safe** without help (7 of 12 pairs failed). Built now (⚑AO67): `ybuild`/`ytest` take one lock per
  output root (the `--artifacts-path`, else the checkout) and wait for another ybuild/ytest writing the same outputs; the report says
  `note: waited 11 s for another build of the same outputs (build YFex.Validation.Tests, pid 46092, since 16:18:08)`. Outputs stay
  where the agent expects them, so ⚑AO41 is unchanged.
- **For the user (⚑AO41):** instead of waiting, ybuild could move a second session's build to its own
  `--artifacts-path C:/Temp/ybuild-art/<session>` when the lock is held. It would not wait, but its outputs land somewhere else (an
  agent that runs `bin/…` next runs the old build) and it rebuilds from nothing. Recommendation: keep the wait; add a per-session path
  only if waits of minutes on large solutions show up.
- Limits: the lock binds only ybuild/ytest; a raw `dotnet build` (the 10% of PowerShell calls H2 leaves alone, an IDE) still collides.
  It serializes different projects of one checkout too, since they share referenced projects' `bin/obj`. After 5 minutes
  (`YBUILD_LOCK_WAIT`) it builds anyway and says so.

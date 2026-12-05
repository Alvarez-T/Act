# Agent orchestration — AO-P1a build log

## 2026-12-03 · AO-P1d · built

- Built: PoC-1 (navigation live): `src/Ycs` H10 (`ycs hook h10`, PreToolUse Grep, ⚑AO38/⚑AO60), H4 on Grep output (⚑AO61), `ycs hook h3 --no-md`
  / `YCS_H3_MD=0` (⚑AO62), index reads that share Delete and renames with retry (⚑AO63); `experiments/p1a`:
  `settings-poc1.json`, `hooks/poc1_cases.py` (18 cases), `concurrency/conc.py`, `headless/poc1-task.md`,
  `poc1-run.sh`, `poc1-analyze.py`, streams `headless/poc1-T{1,2}-{A,B}.jsonl`, `results/poc1/`
- Decisions: taken ⚑AO60–AO64 (table below)
Live (desktop build 2.1.334, `-p --model sonnet --max-turns 20 --output-format stream-json --include-hook-events`;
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
| ⚑AO60 | taken 2026-12-03 | H10 (Grep → `ycs`) | PreToolUse Grep: when the scope is C# (`type: cs`, a `*.cs`/`**/*.cs` glob, or a `.cs` path), the pattern is identifiers (patterns below the table) and there are no context lines, deny once per session, pattern and scope with the `ycs` answer as the reason; pass when `ycs` finds nothing (text searches), on a repeat, and on any other scope; budget 400 ms (p50 188–306) | PostToolUse `updatedToolOutput` that swaps the Grep content for the `ycs` answer (see below the table); Bash-only H4 (never reached, pair 3) | `src/Ycs/Hooks.cs`, this entry |
| ⚑AO61 | taken 2026-12-03 | H4 on Grep | the same noise filter on the Grep `tool_response`: `content` lines (content, count) or `filenames` (files_with_matches), returned as `updatedToolOutput` of the same shape with counts fixed; the note goes in `content`, or in `additionalContext` for file lists; skipped when the search root is itself in a noise folder | a separate Grep-only hook id | `src/Ycs/Hooks.cs` |
| ⚑AO62 | taken 2026-12-03 | H3 Markdown switch | `ycs hook h3 --no-md` (or `YCS_H3_MD=0`) leaves `.md` reads alone so PoC-4's `ydoc` hook owns them; `.cs` behaviour unchanged | removing the Markdown branch (breaks AO-P1a settings) | `settings-poc1.json` |
| ⚑AO63 | taken 2026-12-03 | Index concurrency | write to `<index>.<pid>.tmp`, atomic replace with 3 retries, and on losing the race drop the copy (the winner is as fresh); readers open with `FileShare.ReadWrite \| Delete` and retry 5 × 20 ms; no lock file | a named mutex per repository (serializes cold builds: 8 × 3 s) | `src/Ycs/RepoIndex.cs`, this entry |
| ⚑AO64 | taken 2026-12-03 | How `ycs` reaches the model | through hooks, not through the model choosing it: 0 `ycs` calls in 3 hooked runs over two rounds (pair 3-B, T1-B, T2-B) despite the tool line; widen H10 to Grep calls with no glob when the pattern is one PascalCase identifier inside a C# repository, and prefer the replace variant (⚑AO60 alternative); a rule or card line is not counted on | a rule that says "use ycs" (rules reach under half of sessions; a listing was ignored twice) | this entry |

⚑AO60 in full: the identifier patterns are `A\|B`, `\bA\b`, `A\(`, `Type.Member`, `class X` → `def`, `public static .*X` → `refs X`; the replace variant has no "hook error" framing, no extra round; untested, PoC-5.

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

### Measurements

Sections 1–5 of this log are in [06](../06-ao-p1-measurements.md): §1–§5.

### Decisions taken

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

### Proposed changes to 01 and 02

- 02 §1: add the C# navigation split of Bash output from `classify.py` (§3 of this log) and note that RoselYn.MCP pins
  Roslyn 4.11.
- 02 §3: `ycs` row formats as in ⚑AO33; add `ycs check` (H7's engine) and workspace scope (⚑AO34); the semantic row
  points at ⚑AO32.
- 02 §4: H3 filter adds Bash whole-file reads (⚑AO31); H4 without `if` (⚑AO36); H4 budget met at p50 28 ms, p95 35 ms.
- 02 §2 item 2: "MCP or a daemon" becomes "a daemon behind the CLI" (⚑AO32).
- 02 §5 item 1: replace the expected saving with the measured one (queries −26%, big reads −85%, whole replay −74%) and add
  that range reads are not snapped to members and text searches stay with grep (⚑AO39).
- 01 (rules for agents): "grep for text, `ycs` for code" as the one-line routing (⚑AO39); the `def` kind word.
- ⚑AO18: in `00-start-here` §3 and the infrastructure map, replace `get_names` with `ycs def` / `ycs api`,
  `get_feature_slice` with `ycs def '*Word*'`, `get_minimal_context_for` with `ycs outline` then `ycs show`, and
  `dry_run_compile` with `ybuild` (AO-P1b); the rule names the commands, not RoselYn.

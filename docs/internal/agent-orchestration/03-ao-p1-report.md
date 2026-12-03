# 03 — AO-P1 report: what the prototypes and the proof round showed

Snapshot of 2026-12-03, after the proof round (PoC-1 to PoC-4). Sources: `build/ao-p1a.md`, `build/ao-p1b.md`,
`build/ao-p1c.md`, `build/ao-p1e.md`; each starts with its proof-round entry (full tables, session ids, decisions taken).
This file explains them for a reader; the numbers live in the build logs.

## 1. Summary

| Prototype | Question | Answer | Proven in a live Claude session? |
|---|---|---|---|
| AO-P1a navigation, PoC-1 | Can a C# tool replace grep/sed reading, and is RoselYn worth keeping? | Yes for reading: big-file reads shrink 85%, the whole replay 74%. RoselYn: 4 tools become `ycs` commands, 4 semantic ones are deferred, 22 dropped. `ycs` reaches the model only through H10, the hook on the Grep tool. | **Partly.** H10 fired 3 times and the model answered from its `ycs` answer. The model never called `ycs` itself (0 in 3 hooked runs). No token saving shown yet. |
| AO-P1b builds/tests, PoC-2 | Can builds and tests be condensed without hiding errors? | Yes: 0 of 297 errors lost, against 235–266 lost by the agents' own filters. On a failure the usual filter cuts, the hooked run took 2 fewer turns and cost 35% less. Two builds of one checkout now wait for each other instead of failing. | **Yes.** H2 rewrote every Bash and PowerShell build/test call; `if` works on the desktop build; one pair saved turns (n = 1). |
| AO-P1c owner agents, PoC-3 | Do owner agents get summoned and answer better? | A called owner answers as well or better (7, 7, 6 of 7) and cuts the caller's context by 27–73%; the question costs 1.9–3.2× more in total. An Opus caller with the H1 rule line summoned the right owner 3 of 3 times; a sonnet caller with descriptions only, 0 of 3. | **Yes**, for summoning with Opus and the rule line, and for the answer quality. Not yet attributed: the cues or the model. |
| AO-P1e Markdown, PoC-4 | Can design Markdown be checked like code, and read by section? | Yes: `ydoc lint` runs the indexer-spec lints over 43 designs in 565 ms (1,206 violations, 42 of 43 designs); section references resolve to line spans; the skill's templates pass a golden test. | **Partly.** The lint hook made the model repair its design in the same turn. The model reached sections by grep, never through `ydoc`. |

The lesson repeats in all four: **a tool reaches the model only when a hook puts it in the model's path**, and a cue works
only where the model decides. Listing a tool in a prompt, a rule or an MCP server is not enough: RoselYn had 4 calls in 30
days, `ycs` 0 direct calls in 3 hooked runs, `ydoc` 0. What changed behaviour was a hook's output: H2's build report, H10's
answer in place of a Grep, H12's lint lines after an edit, H1's instruction line at start.

## 2. Method

Every round followed 02 §5 with the same two kinds of evidence.

1. **Offline replay** (no model involved). Real tool calls from the last 30 days of agent sessions were taken from the
   local telemetry store, re-run today on the same input, then run through the new tool. Compared: characters returned,
   and whether the thing the agent was looking for is still in the output ("answer kept" / "errors lost").
2. **Headless A/B** (a real model). The same small task run with `claude -p`: arm A without the prototype, arm B with it
   (`--settings` or `--plugin-dir`). Prompts and scoring rubrics were written before the first run. Compared: tokens,
   turns, result, and whether the new tool or agent was actually used. A run proves a hook only when its stream shows the
   hook's output (`--include-hook-events`).

Constraints: nothing installed in the user configuration, nothing committed, a few headless runs per prototype, builds in
copies under `C:/Temp`. The first round ran on the npm Claude Code 2.1.84; the proof round ran every live test on the
desktop build 2.1.334, the version real sessions use. The first headless runs failed until the command-line login was
refreshed at 14:54. During the proof round three sessions ran at once, so process start ranged 75–1,095 ms and hook
latencies were measured against a `--help` call in the same round.

## 3. AO-P1a — code navigation

**What was built.**
- `ycs`, a Native AOT CLI (7.2 MB) that parses C# syntax only (no MSBuild, so no warm state and no file locks) and keeps
  an index per repository: `def` (declarations), `outline` (members with line spans, no bodies), `show` (one member),
  `refs` (code uses, without comments and strings), `api` (public surface), `check` (syntax errors of a file).
- Hooks H3 (first whole read of a big `.cs` is refused once, with the outline as the reason), H3b (the same for
  `cat`/`sed -n 1,N`/`head` in Bash), H4 (removes grep hits from worktrees, backups, `bin`, `obj`), H7 (syntax check after
  an edit).
- PoC-1 added H10 (an identifier search with the Grep tool on C# is answered by `ycs`), H4 on Grep results, a switch that
  leaves `.md` to `ydoc`, and safe concurrent index writes.

**How.**
- RoselYn: all 30 tools timed in-process on YFex.Data (26 projects) and YFex.UI (53 projects), outputs sized, a few
  answers checked by hand.
- `ycs`: 30 real grep → `sed` sequences and 20 real whole-file reads replayed.
- Hooks: 14 fixed payloads, then 18 more in PoC-1, 10–20 runs each for latency.
- Concurrency: 8 rounds of 24–32 `ycs` processes on one copy of YFex.UI.
- Live: one pair in the first round, two pairs in PoC-1 (sonnet, desktop build).

**Results.**

| Measure | Result |
|---|---|
| RoselYn cold start | YFex.Data 25 s (load 14.3 + compile 10.8), 630 MB; YFex.UI 128–162 s, 2.3 GB; `get_names` on YFex.UI did not finish in 45 min (13 GB) |
| RoselYn correctness | pins Roslyn 4.11, which cannot parse C# 14 extension blocks: 145 false compile errors on YFex.Data; `find_callers` missed callers through an interface |
| RoselYn verdict | 4 → `ycs` commands, 4 semantic (implementations, callers, inheritance, dry-run) deferred to a daemon behind `ycs`, 22 dropped (⚑AO9, ⚑AO32) |
| `ycs` speed | YFex.UI: 3.1 s cold, 55–125 ms warm; whole workspace 7.7 s cold, 0.5–0.6 s warm |
| Replay, grep queries | −26% characters; 24 of 30 answers complete; the 4 misses were text searches (ids in comments or SQL strings), which stay with grep (⚑AO39) |
| Replay, big reads | −85% (outline instead of the whole file) |
| Replay, total | 874K → 224K characters (−74%) |
| Hook latency | H3/H4/H7 26–52 ms median; H10 188–306 ms when it answers (it runs `ycs refs`), 21–27 ms when the scope is not C# |
| Concurrency (⚑AO63) | every process exits 0; every round's `def` and `refs` outputs identical; one index file, no `.tmp` left, 0 malformed rows of 40,760 |
| First live pair | both arms correct; arm B **never called `ycs`** and no hook fired: the model used the built-in Grep tool and ranged Reads, which no hook watched |
| PoC-1 live, 2 pairs | H10 fired 3 times; in T1-B the model answered from the `ycs refs` answer without grepping again. Still 0 `ycs` calls by the model. T1-B used 36% more input, mostly from an extra turn a permission refusal cost (not the hook); T2-B +0.6%. Both arms right on both tasks |

**Not proven.**
- A token saving from `ycs`: H10's grouped answer (7.1K characters) was larger than the Grep it replaced (5.1K).
- H3's deny and H4's removal live: no model read a big file whole or got noise in its results.
- H7 live: the tasks were read-only.
- Whether 2.1.334 applies `updatedToolOutput` to a Grep result: proven offline only.

PoC-1's decision for the next round (⚑AO64): count on hooks, not on the model choosing `ycs`. H10 should answer more Grep
calls (one PascalCase identifier inside a C# repository, no glob needed) and should replace the Grep result rather than
deny it, so the model does not see `hook error`.

## 4. AO-P1b — builds and tests

**What was built.**
- `ybuild` / `ytest` (Native AOT, 74 unit tests):
  - Errors are deduplicated across target frameworks, sorted by file, and shown with their source line.
  - Warnings are counted, never dropped; notable ones (CS8785, a generator that failed) come first.
  - Each failed test shows its assertion and the first frame in user code.
  - The full log path is always printed, and the real exit code is kept.
  - PoC-2: one build per output root at a time (⚑AO67), and a log slot per run (⚑AO68).
- Hook H2 rewrites `dotnet build|test …` to them, one statement of a compound command at a time; trailing grep/tail/head
  filters are dropped. PoC-2 added the same for the PowerShell tool (⚑AO66).

**How.**
- Telemetry: how often an agent re-runs a build because its own filter dropped the error.
- 22 injected failures across 7 repositories, including a multi-target project and two source-generator projects. Each
  failure was run once and shown four ways: through the agents' three most common filters, and through `ybuild`/`ytest`.
- Hook latency over 100 calls.
- Live, first round: fix 7 build errors; fix 2 failing tests.
- Live, PoC-2: a probe of `if` on the desktop build, and a pair on a generator bug whose only clue is a warning the usual
  filter drops.
- Parallel builds: two `ybuild` of one test project started together, from clean and incremental, in four layouts.

**Results.**

| Measure | Result |
|---|---|
| Re-runs forced by filters | 270 in 30 days (5.9% of build/test calls); about 146 only recovered text the filter dropped |
| Errors lost (22 failures, 297 items that must show) | agents' filters: 266, 235, 251; `ybuild`/`ytest`: **0** |
| Characters | 91% below raw `dotnet` output; about equal to today's filters (2% fewer than their mean), which are short because they drop what matters |
| Exit code | filters reported failure in 1 of 60 failing runs; `ybuild`/`ytest` in 22 of 22 |
| H2 coverage | 94% of real Bash build/test commands; 90% of PowerShell ones (298 of 330) |
| H2 latency | exe 16 ms median; 45 ms including the `bash -c` that Claude Code starts |
| `if` on 2.1.334 (⚑AO65) | checked per subcommand, also after `cd … &&`, `;`, a `for` loop and an env prefix; a call it skips starts no process. With `Bash(dotnet *)`, 81% of Bash calls no longer start H2 |
| First live pairs | the hook rewrote all 5 build/test calls; build/test text −76% and −68%; turns unchanged; both arms green |
| PoC-2 live pair (filter-cut failure) | without the hook 10 turns, $0.421, 97 s: the filter hid CS8785, so the model re-ran the build and read the generator. With H2 8 turns, $0.275, 63 s: CS8785 was line 2 of the report. **Turns −20%, input −33%, cost −35%**; both fixed the same line |
| Parallel builds (§6.4) | worktrees and separate artifacts paths: always green. One checkout, shared outputs: 7 of 12 pairs failed; with the lock 16 of 16 green, the second build waiting 8–14 s |

**Found.**
- The `if` field does not exist in the npm 2.1.84 and is silently ignored there, so the exe keeps its own check.
- When a rewritten build fails, its real non-zero exit makes Claude Code cancel the agent's parallel tool calls (one lost
  turn; ⚑AO48).
- Two identical `ybuild` runs in one folder crashed on the shared log file before dotnet started; fixed by log slots.

**Not proven.**
- The turn saving beyond one pair; §1's measured rate (5.9% of build/test calls re-run) is the population figure.
- `if` with `timeout N dotnet …`, `dotnet` inside `$( )`, or after `sudo`/`env`.
- The output lock between two real agent sessions (measured with two `ybuild` processes).

## 5. AO-P1c — owner agents

**What was built.**
- Plugin `agentkit` with 13 agents (`agentkit:yfex-*`).
- `ycard`: the boundary map from atlas plus a seed table, one card per owner of at most 1.5 KB, and hooks H1 (home card),
  H5 (boundary guard), H6 (card for an owner subagent), H9 (prompt router).
- `ydoc`: one ⚑ row, one phase row, or a design's Status and Now. Both tools are Native AOT.
- PoC-3 added the H1 rule line (⚑AO71), a read hint on the first read into another owner's designs (H11, ⚑AO72), silence
  outside the workspace (⚑AO73), and H9 skipping subagent reports (⚑AO74).

**How.**
- Two small probe runs answered the three open questions.
- Cards and working sets were sized.
- Three real crossings, scored on rubrics fixed beforehand, one run per arm:
  - T1, a YFex.UI task needing Localization's intent;
  - T2, a Jobs task needing a Persistence change;
  - T3, a Fiscal task needing a Web client.
- Arms: A no plugin; B plugin (sonnet caller); C (PoC-3) the sonnet caller told to ask the owner; B' (PoC-3) an Opus caller
  with the H1 rule line, H9 and the read hint, not told to delegate.

**Results.**

| Measure | Result |
|---|---|
| Open questions | a subagent's tool calls carry `agent_type`; plugin agents can preload user-level skills, but not another repository's project skills; `omitClaudeMd` drops both the user and the project `CLAUDE.md` |
| Plugin mechanics | 13 agents load; always-on cost about 1.4k tokens per session; H1 card arrives at start; H5 in deny mode blocked a subagent's write outside its boundary and allowed one inside; the H6 card reached all six owners called in PoC-3 |
| Map | 56 repositories, 60 design paths, all owned except `Act` and `YFex-Website` |
| Working sets | cards ≤ 1.3 KB; intent set (card, Status/Now, open ⚑ rows) under 10k tokens for 9 of 10 owners; `yfex-ui` 76k because of 410 KB of old-format decisions in `YFex.UI/docs/plans` (⚑AO58) |
| Owners summoned | arm B (sonnet, descriptions and card): **0 of 3**, each answer was reachable by grep in 8–25 turns. Arm B' (Opus, rule line, H9): **3 of 3**, in T1 as the first action |
| Owner answers (arm C) | owner 7, 7, 6 of 7 against arm A 5, 7, 7 and arm B 6, 6, 7 |
| Caller context (arm C vs A) | −27%, −47%, −73%: the caller made one Agent call and answered from the reply |
| Total cost (arm C vs A) | tokens 2.4×, 4.2×, 1.4×; cost $0.56 vs $0.28, $0.68 vs $0.21, $0.59 vs $0.32 (1.9–3.2×), with opus/high owners |
| Outside the workspace | 13 Verion cases: H1, H5, H9 and the read hint print nothing and log nothing (offline) |

**Found.**
- In `-p` on 2.1.334, owners mostly run in the background: the reply comes back as a `<task-notification>` prompt, which
  fired H9 on the owner's own report; H9 now skips those (⚑AO74).
- The read hint never fired: all three B' callers called the owner before reading another boundary's designs.

**Not proven.**
- Whether the Opus model alone would delegate (no Opus run without cues), so B''s 3 of 3 is not attributed to the cues.
- Whether sonnet owners keep the score at lower cost (⚑AO5 unchanged until measured).
- H5 warn mode, and the noise of one run per arm.

## 6. Answers to the user's questions of 2026-12-03

### 6.1 Do the hooks work only for YFex? What about Verion?

They split in two.

| Part | Workspace-specific? | Outside YFex (Verion) |
|---|---|---|
| `ycs`, `ybuild`, `ytest`; hooks H2, H3, H3b, H7, H10 | no: plain C#, any solution | work as they are |
| H4 noise filter | mostly no: `bin`, `obj`, `.claude/worktrees` are general; `_Backup`, `_ignore` are YFex habits | works; the folder list should become a setting |
| `ycard` (map, cards), H1, H5, H6, H9, H11, the 13 owner agents | yes: map built from the YFex atlas | checked in PoC-3 (⚑AO73): H1, H5, H9 and H11 print and log nothing outside the workspace; H6 still cards an `agentkit:yfex-*` owner wherever it is called. The 13 descriptions are still listed in every Verion session (about 1.4k tokens, wrong owners) |
| `ydoc`, `ydoc lint`, H3md, H12 | the format, not the place: a design is any folder whose README has a format Status line (⚑AO82) | work on Verion designs written in yfex-doc-format; find nothing otherwise |

Proposal for AO-P2 (PoC-5): two plugins.
- A generic **dotnet kit**, enabled everywhere: `ycs`, `ybuild`, `ytest`, H2–H4, H7, H8, H10.
- A **workspace kit** per workspace: owners, map, cards, H1, H5, H6, H9, H11. Each workspace gets its own map file at its
  root; Verion would get its own owners only if wanted. `ydoc` and its hooks can go in either; they follow the format.

Still open: whether Claude Code can enable a plugin for a whole folder tree. Each YFex repository is its own project
root, so per-project enabling means 56 settings files.

### 6.2 Review RoselYn and lapisGen later

Recorded in README `## Now` as a todo. What a later review has to settle:
- RoselYn.MCP pins Roslyn 4.11, which misparses current YFex code (C# 14), so it is wrong today, not only slow.
- Its 4 useful syntax tools now exist in `ycs`; the 4 semantic ones wait for ⚑AO32.
- `lapisGen` overlaps `ycs outline` (same idea: signatures without bodies).
- PoC-1 adds a constraint for any keeper: the model did not call `ycs` either, so whatever survives must be delivered by a
  hook (⚑AO64), not by being available.

The review decides retire / fold into `ycs` / keep as a human tool. The questions of §6.4 apply to `ycs` as well.

### 6.3 H3 and Markdown: do the tools and the skill agree?

They did not; PoC-4 (AO-P1e) built what was missing. The lint is explained in [04](04-markdown-lint.md).

| Gap found | Built | Result |
|---|---|---|
| H3's Markdown outline had heading lines, no spans, no ids | `ydoc hook h3md` (⚑AO76): `a-b: 02 §3 Tools (5.1K)` plus the `ydoc` command; H3 keeps `.cs` only (⚑AO62) | 17 offline cases as expected; 10–19 ms over process start |
| `ydoc` could not resolve a section reference | `ydoc <design> <ref>`: `02 §3`, `README#now`, `log <date> <subject>`, a bare `§n` of an old README | 9 lookup tests |
| No "unit tests" for Markdown | `ydoc lint`: every indexer-spec lint as `path:line: L-XX-n message`, exit code for CI; golden test on the skill's templates (⚑AO84) | 43 designs in 565 ms: 1,206 violations in 42 of 43; 39 old designs fail by construction; this design had 40 |
| Nothing checked a design after an edit | H12, `ydoc hook lint` (⚑AO75): the edited file plus the rules across its design, at most 10 lines | live L2: the hook reported L-ST-2, L-ST-3, L-NOW-3 and the model added the new row to Now in the same turn |
| The skill did not mention the tools | a "Tools" section and format changes B1–B7 drafted (`experiments/p1e/skill-tools-section.md`); the skill is not changed | waits on the user |

What stays non-deterministic: whether the model reads by section. In live L1 it went straight to `README §3.8` and ⚑LZ45
with one Grep on the heading text and a ranged Read; it never called `ydoc`, and h3md had nothing to do. Old designs
number their headings (`### 3.8`), so grep works there; `ydoc` earns its place on references grep cannot find
(`§n.m` with no heading, ⚑ rows in a 60 KB table).

### 6.4 RoselYn (and the semantic tier): CLI or not, many instances, the same solution in parallel

- **As a plain CLI, no.** A semantic answer needs an MSBuild workspace load plus a compilation: 25 s on YFex.Data and
  2–3 minutes on YFex.UI per call, against 50–300 ms for the grep it replaces. That is why ⚑AO32 puts a warm **daemon
  behind the `ycs` CLI**: same commands and output; the first semantic call starts the daemon; it exits after 20 idle
  minutes; when none is running, `ycs` answers from syntax and says so.
- **Generator DLL locks.** The lock comes from loading analyzer and generator DLLs from a repository's `bin/`. A
  per-call CLI holds the lock only while it runs; a daemon holds it as long as it lives. So the daemon must load those
  DLLs from copies (shadow copy, or from memory), never from `bin/`. `ycs` today loads no project DLLs, so it locks nothing.
- **Many instances.** `ycs` is safe to run in any number of sessions: measured in PoC-1 with 24–32 processes at once
  (⚑AO63, §3). A daemon would be one per checkout path. Two sessions in the same checkout share it; worktrees and other
  branches are other paths, so each gets its own. At 0.6–2.3 GB each, it needs a cap on how many run at once.
- **Building the same solution from several sessions** (measured in PoC-2, §4):

| Layout | Without help | With `ybuild`'s lock (⚑AO67) |
|---|---|---|
| Two worktrees (separate checkouts) | always green | never waits |
| One checkout, a separate `--artifacts-path` each | always green | never waits |
| One checkout, shared outputs (most agent builds) | 7 of 12 pairs failed (CS2012 file in use, NuGet restore races, MSB4018) | 16 of 16 green; the second waits 8–14 s and is then mostly incremental |

  Every failed pair built green when run again alone, so a collision costs a failed call and a confusing error, not a
  broken checkout. The lock binds only `ybuild`/`ytest`: a raw `dotnet build` or an IDE still collides. After 5 minutes it
  builds anyway and says so. The shared compiler server (`VBCSCompiler`) is fine to share; `-nodeReuse:false` avoids the
  MSBuild node hangs.

  For the user (⚑AO41): instead of waiting, `ybuild` could move a second session's build to its own artifacts path. It
  would not wait, but its outputs land elsewhere (an agent that then runs `bin/…` runs the old build) and it rebuilds from
  nothing. Recommendation: keep the wait; add a per-session path only if waits of minutes show up on large solutions.

### 6.5 Is H5 deterministic?

The **verdict** is deterministic:
1. The home boundary is the calling owner's `agent_type`, else the owner of `cwd`.
2. The file's owner is the longest matching path in the map.
3. Same input, same answer, no model involved (⚑AO55).

Three things are not:
1. **What the model does after a warning.** In warn mode the text is advice and the model may ignore it.
2. **What it does after a deny.** The edit cannot happen, but the model chooses the next step: delegate, give up, or try
   another route.
3. **Coverage.** H5 watches Edit, Write and MultiEdit. An edit made through Bash (`sed -i`, a Python script, `>` into a
   file: about 3,000 Python calls a month are mostly edit scripts) passes unseen. Making it enforcement-grade needs a
   Bash arm, and command parsing for writes is best-effort by nature.

So: deterministic rule, probabilistic reaction, incomplete coverage until a Bash arm exists. Measure the false-positive
rate in warn mode (⚑AO13) before switching to deny.

## 7. What is proven and what is not

| Component | Built | Offline tests | Live in a Claude session | Shown to help |
|---|---|---|---|---|
| `ycs` | yes | replay −74%; 24–32 processes at once | used only through H10; 0 direct calls in 3 hooked runs | not yet: no token saving measured |
| H10 Grep → `ycs` | yes | 18 cases | fired 3 times; the answer was used | the model answered from it; context +36% / +0.6% |
| H3 / H3b / H4 / H7 | yes | 32 payloads | H3, H3b, H4 ran with nothing to do; H7 no edit task | no |
| `ybuild` / `ytest` | yes | 22 failures, 0 lost; 74 unit tests | yes | yes: on a filter-cut failure −20% turns, −35% cost (n = 1) |
| H2 (Bash and PowerShell) | yes | 94% / 90% coverage, latency | yes, both tools | yes |
| `if` hook field | — | — | works on 2.1.334, per subcommand | yes: 81% of Bash calls start no H2 process |
| Output lock, log slots | yes | 16 of 16 pairs green | not between two agent sessions | yes, offline |
| 13 agents (plugin) | yes | validate, load | summoned 0/3 (sonnet, no rule line), 3/3 (Opus, rule line) | answers as good or better; caller −27–73%; total cost 1.9–3.2× |
| `ycard` cards, H1 rule line | yes | sizes | yes | 3 of 3 summons, not yet attributed to the line |
| H5 guard | yes | 17 cases, 13 Verion cases | deny yes; warn no | not measured |
| H6 card to owner | yes | yes | in all six owner transcripts | not measured alone |
| H9 router | yes | yes | yes (routed owner reports; fixed by ⚑AO74, offline only) | not attributed |
| H11 read hint | yes | offline cases | never fired | no (off in AO-P2) |
| `ydoc` rows and sections | yes | 55 unit tests | never called by a model | no |
| `ydoc lint` | yes | 43 designs, golden test | a CLI; not run by a model | found 1,206 violations |
| H3md | yes | 17 cases | ran with nothing to do | no |
| H12 lint after edit | yes | yes | yes | yes: the model fixed Now in the same turn |
| H8 done gate, `yhook` dispatcher, plugin `hooks.json` | no | — | — | — |
| Semantic daemon | sketch | — | — | — |

## 8. Proof rounds

| PoC | Who | Proves | State |
|---|---|---|---|
| PoC-1 navigation live | AO-P1a session | ⚑AO38 Grep-tool hook; H3/H3b/H4/H7 firing in live runs; `ycs` actually used; concurrent index writes | done: H10 works, `ycs` reaches the model only through it; H3/H4/H7 had no case |
| PoC-2 builds live | AO-P1b session | `if` on 2.1.334; H2 for PowerShell; one pair where a filter would cut the error (turns saved); two builds of one project in one checkout | done: all four answered |
| PoC-3 delegation | AO-P1c session | arm C: the caller is told to ask the owner; arm B': H9, an instruction line and a read hint, Opus caller | done: premise holds at 2–3× cost; Opus with the line summons 3/3 |
| PoC-4 Markdown determinism | new session | `ydoc lint`; section references; doc-format-aware H3 for `.md`; lint hook after a design edit; a "Tools" section for the skill | done: built and tested; the skill change waits on the user (B1–B7) |
| PoC-5 integration | AO-P2 session | one `yhook` dispatcher with `if` filters; the dotnet and workspace plugins split (§6.1) and tested in Verion; H8 done gate; total hook cost per Bash call | next |

Gaps the proof round left, for AO-P2 or a small measurement after it:
- One Opus arm B run with the cues off, to attribute B''s summons; one arm C run with sonnet owners, to cut the 2–3× cost.
- H10's replace variant (`updatedToolOutput` instead of deny) and its wider scope (⚑AO64); `updatedToolOutput` on a Grep
  result live.
- Tasks that make H3 deny, H3md outline, H4 remove and H7 report, so each is seen once live.
- The output lock between two real sessions; `if` with `timeout`, `$( )` and `env`.
- The user's decisions: ⚑AO1, ⚑AO2, ⚑AO8, ⚑AO41, and the skill changes B1–B7 of [04](04-markdown-lint.md).

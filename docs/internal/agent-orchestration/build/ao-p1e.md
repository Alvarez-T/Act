# Agent orchestration — AO-P1e build log

## 2026-12-03 · docs · decided

- Built: YFex.AgentKit `src/YDoc`: B1 (`### n.m` under `## n.` defines `NN §n.m`; L-PT-2 checks H3 numbers against their
  H2), B5 (a Status line may list several prefixes; L-ST-2/3 run per prefix; `ycard`'s Status regex too), B6 (`# Shared:`
  files are skipped by the brief lints); `experiments/p1e/skill-draft/yfex-doc-format`: a full copy of the skill with
  part A and B1–B7 applied (SKILL.md, templates, indexer spec with a new §12 for the tool, the example's push entries and
  wording without `§`, migration step 6 via `ydoc lint`); `experiments/p1e/prefixes/`: `make-registry.py` and the
  generated `prefixes-draft.md` (100 prefixes, templates §9 table plus a Review table)
- Decisions: user decided B1–B7 of `YFex.AgentKit/experiments/p1e/skill-tools-section.md` as recommended
- Deviations: B7's `prefixes.md` was not written into `YFex/docs/internal` (a design area, outside the brief); 42 prefixes
  appear in tables of more than one design, most of them mirror rows of the owner's decisions, some real reuse (N in
  notifications and networking, C in studio and cryptography, I and K between installations and cryptography, …): the
  draft's Review table lists each with counts for the user's choice. On the user's OK the draft was copied into `~/.claude/skills/yfex-doc-format`
  (the previous copy is kept in `experiments/p1e/skill-installed-2026-12-02`)
- Tests: `dotnet test ydoc.slnx` 59/59 (also with `YDOC_SKILL_DIR` on the draft); `ydoc lint --templates` on the draft:
  templates clean, example clean; the same on the installed copy
- Not verified: the revised skill in a live session; L-ID-1 against a real `prefixes.md`
- Next: the user's choices in the Review
  table, then `prefixes.md`; the coordinator retitles `briefs/shared.md` to `# Shared: …`; posts' Status line still
  fails L-ST-1 on its other text ("open all", "next PS-P3 (§9.4)")

## 2026-12-03 · AO-P1e · built

- Built: YFex.AgentKit `src/YDoc`: `YDoc.Core` gains `MdDoc` (headings with line spans, tables, fences), `DocFormat` (every
  pattern of the indexer spec, once), `Design`, `Linter` (§2–§10 lints at file, design and workspace scope), `Sections`
  (templates §10 references → line spans), `Outline`, `Golden`; `ydoc` gains `lint`, `<design> <ref>`, `hook h3md`,
  `hook lint`; new `YDoc.Tests` (55 tests) and `ydoc.slnx`. `experiments/p1e`: `skill-tools-section.md` (draft of the
  skill's Tools section and the format changes, ⚑DF1), `settings.json` (both hooks), `hooks-test/` (17 offline payloads,
  a fixture design, `run.sh`), `live/` (fixed prompts, run script, streams), `results-*.txt`
- Decisions: taken ⚑AO75–AO84 (table below); followed the brief's split: lint reads designs, never fixes them
- Deviations: the brief's section lookup also takes a bare `§n` (README of an old design), a whole part (`02`) and the
  design from the current folder (`ydoc 02 §3` inside it); a date with several log entries prints a menu of spans, not
  their bodies. Three lint ids the spec implies but does not name (⚑AO77). The PostToolUse lint also reports the rules
  that compare files of the same design (Status, Now, Phases against log), not only the edited file (⚑AO75)
- Gotchas: the Bash tool turned `\\n` inside a heredoc into a newline and broke C# string literals (fixed with a script
  written by the Write tool, as CLAUDE.md says); `StringBuilder.AppendLine` wrote `\r\n` into hook JSON on Windows (now
  `\n`); the machine was loaded by three parallel sessions: process start for an AOT exe ranged 75–1,095 ms, so hook costs
  are measured against a `ydoc --help` call in the same round
- Tests: `dotnet test ydoc.slnx` 55/55 (golden 3, lookups 9, lint rules 43); AOT publish win-x64 with no warnings; `ycard`
  (shares `YDoc.Core`) still builds; 17/17 offline hook cases as expected, each silent on a second call in the same
  session; 2 live runs (desktop build 2.1.334), table below
- Not verified: the h3md outline in a live session (L1 went Grep → ranged Read, so the hook ran and rightly printed
  nothing); the draft Tools section in a live session (the skill was not changed); the live lint hook latency against its
  150 ms budget (221–625 ms in L2, 129 ms median in an offline replay through `bash -c` against a 100 ms floor); H3 with
  PoC-1's switch off together with h3md; single-file designs (34 loose `.md` under the two roots) are neither linted nor
  section-addressable; L-ID-1 (no `prefixes.md`); the memory lints on a real memory folder (none exists); Linux
- Next: the user decides the format changes B1–B7 of `experiments/p1e/skill-tools-section.md`; PoC-5 puts `ydoc hook h3md`
  and `ydoc hook lint` into the `yhook` dispatcher and copies `ydoc.exe` to `plugin/bin`

### Violations today (`ydoc lint --summary`, 43 design folders)

1,206 violations in 42 of 43 designs; full table per design and rule in `YFex.AgentKit/experiments/p1e/results-lint-summary.txt`.
The 39 old designs fail L-ST-1 and the README heading rules by construction (L-RD-1 271, L-RD-2 218, L-ST-1 39).

| Rule | Count | What it found |
|---|---|---|
| L-PT-4 | 288 | references to sections that do not exist; 113 are `§n.m`, 80 of them inside a section with no `### n.m` heading |
| L-PT-2 | 154 | unnumbered or non-increasing H2 in part files (old designs) |
| L-LG-5 | 108 | H2 in log files that are not entries: every AO build log, all 10 posts build logs, chat |
| L-PT-3, L-SZ-1, L-SZ-4 | 36, 29, 21 | parts over 40 KB or sections over 12 KB; READMEs over 20 KB |
| L-TB-1 | 19 | fixed tables with another header |
| L-PT-1 | 10 | part H1 not `# NN — Title` |
| L-BR-1 | 4 | `briefs/shared.md` is not a brief (format change B6) |
| L-LG-3 | 3 | axaml-designer AX-P2–P4 `pushed` with no log entry saying so |
| L-DC-2, L-ST-5, L-NOW-2, L-NOW-3 | 2, 2, 1, 1 | two build-log rows over 600 characters; AO README waits on ⚑AO8 (`taken`) and does not list 17 open rows |

Designs in the format: agent-orchestration 40 (L-LG-5 21, L-PT-4 11, L-BR-1 4, L-DC-2 2, L-NOW-2 1, L-NOW-3 1),
axaml-designer 3 (L-LG-3), axaml-vsix 0, inference 2 (L-PT-4: `03 §5.3` with no part 03, `README §5` in the log).
`YFex.UI/docs/plans/posts` writes the format but two prefixes on its Status line, so it fails L-ST-1 (B5). Whole-workspace
lint: 565 ms (AOT). Lint output for one new and two old designs: `results-lint-agent-orchestration.txt`,
`results-lint-cryptography.txt`, `results-lint-chat.txt`.

Golden (`ydoc lint --templates`): the filled templates of `templates.md` §1, §3–§9 pass at file scope. The example
`example-actors` breaks 4: L-PT-4 on "`the old README §1`" (`README.md:31`, `log.md:5`) and L-LG-3 for AC-P0 and AC-P1a
(`pushed` in Phases, newest entry `built`). The test lists these four and fails on any other (format changes B3, B4).

### Hooks

| Case (offline, `hooks-test/run.sh`) | Output | Median over `ydoc --help` (p90) |
|---|---|---|
| h3md: Read of `03-ao-p1-report.md` (threshold lowered to 10 KB for the test) | outline `6-16: 03 §1 Summary (1.3K)` … `  171-192: 03 §6.3 …`, then `ydoc agent-orchestration 03 §1` | 10 ms (61) |
| h3md: old README `localization` (78 KB) | `README §3.8 …: 208-242` lines; Status line; `ydoc localization README §1` | 19 ms (184) |
| h3md: non-design `avalonia-components-plan.md` (465 KB) | headings with spans, cut at 7.4K characters | 16 ms (78) |
| h3md: `decisions.md`, build log, `cat`, `cd … && sed -n 1,2000p` | ⚑ range with row lines and open rows; `log <date> <subject>` spans; Bash forms answered the same way | — |
| h3md: offset/limit, small file, `.cs` | nothing | 2 ms (51) |
| lint: new-format fixture, row ⚑GD7 added with ✅ and `01 §9` | L-ST-2, L-ST-3, L-NOW-3, L-DC-5, L-PT-4 | 10 ms (85) |
| lint: old design `cryptography/01`, edited line 60 | its three L-PT-4 only, not the file's other violations | 12 ms (95) |
| lint: clean edit, non-design `.md`, `.cs` | nothing | 11 ms (62) |

Floor (`ydoc --help`, same rounds): median 83 ms, p90 125 ms. Live spans from the stream's hook events: PreToolUse
62–96 ms, PostToolUse lint 221–625 ms (L2; the 625 ms call is the one with output, run beside a parallel Edit's hook).

### Live runs (Claude Code desktop 2.1.334, sonnet, `experiments/p1e/live/prompts.md`)

| Run | Session | Turns | Tokens (in + cache write + cache read, out) | Cost | What the stream shows |
|---|---|---|---|---|---|
| L1 navigation: [README §3.8](../../localization/README.md) and ⚑LZ45 of localization | b8da1f1a-c882-4b11-9250-57428d469e52 | 3 | 8 + 17,931 + 112,491, 989 | $0.09 | straight to the section without a whole read: one Grep `LZ45\|^#+ .*3\.8` → lines 208, 292; one Read offset 208 limit 40; answer with path:line. No `ydoc` call; h3md ran on the ranged Read and printed nothing |
| L2 edit: add ⚑GD7 to a fixture design | 6cf36ab4-774f-467a-a31b-29b1adcf1170 | 11 | 12 + 20,386 + 208,021, 1,434 | $0.12 | after the decisions.md edit the lint hook added L-ST-2, L-ST-3, L-NOW-3; the model had sent the Status edit in parallel, then added ⚑GD7 to Now and named the three rules in its answer; `ydoc lint` clean at design scope after the run |

L1 went straight to the cited section and row, but by grep on the heading text, not through `ydoc` or the outline: the
old README writes `### 3.8 …`, so the reference is greppable. The h3md outline would only have fired on a whole read.

### Decisions taken

| ⚑ | State | Topic | Decision | Alternatives | Where |
|---|---|---|---|---|---|
| ⚑AO75 | taken 2026-12-03 | Lint after an edit | design in the format: the edited file plus the rules across its files (L-ST-2–4, L-NOW-2/3, L-LG-3, L-BR-5); old design: file rules on the lines the edit wrote; each violation once per session, at most 10 lines | the edited file only (misses the Status line the edit made stale); the whole old file (20–90 lines on every edit) | `src/YDoc/ydoc/Hooks.cs` |
| ⚑AO76 | taken 2026-12-03 | Markdown outline hook | `ydoc hook h3md` replaces H3's Markdown branch with H3's trigger (whole Read, or Bash `cat`/`sed -n 1,N`/`head -N` of a `.md`, over 30 KB, first time per session); lines `a-b: <id> <title> (size)` plus the `ydoc` command | keep H3's `line: # heading` list (no spans, no ids); a lower threshold for design files (not measured) | 03 §6.3 |
| ⚑AO77 | taken 2026-12-03 | Lints the spec implies | ids L-SC-4 (state outside the vocabulary), L-LG-5 (non-entry H2 in a log), L-DC-7 (key not ⚑id); backtick spans are not prose for L-DC-5 and L-PT-4 | report them under existing ids; count a quoted `✅` as a state | `experiments/p1e/skill-tools-section.md` A4 |
| ⚑AO78 | taken 2026-12-03 | Item tables | a table is an item table when its header starts `Item \| State` | any header starting `Item` (45 mapping tables reported as wrong headers) | indexer spec §5 |
| ⚑AO79 | taken 2026-12-03 | Requests to old designs | L-RQ-1 passes when any table row of any design starts with the owner's id; L-RQ-2 only against decision tables | exact decision tables only (15 false hits in inference alone) | indexer spec §5 |
| ⚑AO80 | taken 2026-12-03 | Phase against log | L-LG-3 reads the newest entry of `log.md`, `log-archive.md` and `build/*.md` | `log.md` only (every phase a child session built fails until the coordinator merges) | indexer spec §6 |
| ⚑AO81 | taken 2026-12-03 | Field block of a log entry | L-LG-2 checks lines from the heading to the first table, heading or paragraph; tables and `###` after the fields pass | every line of the entry (build logs' taken rows and measurements all fail) | format change B2 |
| ⚑AO82 | taken 2026-12-03 | What is a design | a folder under the two roots, or any folder whose README line 3 is a Status line of the format (other repositories, fixtures) | the two roots only (no use outside YFex, 03 §6.1) | `YDoc.Core/Design.cs` |
| ⚑AO83 | taken 2026-12-03 | Prefix registry lint | L-ID-1 runs only when `YFex/docs/internal/prefixes.md` exists; the lint prints a note while it does not | derive prefixes from Status lines (old designs' ids all fail) | format change B7 |
| ⚑AO84 | taken 2026-12-03 | Golden test | filled templates at file scope without L-PT-4; `example-actors` at design scope with its 4 known violations listed; the skill is read from `YDOC_SKILL_DIR` or `~/.claude/skills` | design scope for the templates (they are separate skeletons and disagree by design) | `YDoc.Tests/GoldenAndLookupTests.cs` |

### Proposed changes to 01–03

1. 02 §3 `ydoc` row: "the row, the phase line, a design's Status and Now, one section by reference (`02 §3`,
   `README#now`, `log <date> <subject>`), and `ydoc lint`: the indexer-spec lints as `path:line: L-XX-n message`".
2. 02 §4 H3: the Markdown branch moves to `ydoc hook h3md` (⚑AO76); new row H10: PostToolUse `Edit|Write|MultiEdit` on a
   design `.md`, `ydoc hook lint`, `additionalContext` with at most 10 violations, budget < 150 ms (⚑AO75).
3. 03 §7: `ydoc` lint and lookups built and tested offline; h3md live: ran, no output needed; lint hook live: yes (L2).
4. 03 §6.3 items 1–4 answered by this phase; the format questions it raised are B1–B7 of the skill draft.

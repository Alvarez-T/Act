# Agent orchestration — Log

## 2026-12-07 · AO-P1o · built

- Built: YFex.AgentKit src/YDoc: Questions (replaces Inbox): questions.md keeps the user's questions and observations, written once a talk is concluded (Kind, Asked, Question, Answer, Turned on, Outcome, Tags, Revised); ydoc qa add, revise, list; ydoc ask --write, question and inbox retired with a message; L-QA-1–6 (L-QA-3 the retired format and answers.md, L-QA-5 a row changed after the answer, L-QA-6 kinds and tags); tag registry YFex/docs/internal/question-tags.md; ydoc queue names pattern candidates (a tag with 3+ entries and no R- rule in their outcomes); ydoc index question fields asked, answer, turnedOn, outcome, rules, tags, revised; skill yfex-doc-format: SKILL.md The user's questions, templates §11, indexer spec §8.1 and §12; ydoc.exe republished. Docs: the 20 agent questions that were not copies of ⚑ rows became ⚑AO137–AO144, ⚑K29–K30, ⚑O42–O43, ⚑UI251–UI252, ⚑CH161, ⚑FI19, ⚑MD50, ⚑WH22; every questions.md in the old format deleted (the rest copied ⚑ rows); GR42 and GR29 wait on the user in their item rows
- Decisions: user changed ⚑AO131; ⚑AO134 and ⚑AO136 superseded by it
- Deviations: privacy P-Q1 dropped instead of becoming a row: it asked to confirm ⚑P3, ⚑P4, ⚑P7, ⚑P24, which are already taken; gallery-review GR-Q1 and GR-Q2 stayed in the GR42 and GR29 item rows, because GR is an item prefix with no decisions
- Tests: YDoc.Tests 112/112 (QuestionsTests 22 replace InboxTests; golden check lints the new templates §11)
- Not verified: ydoc qa in a real talk with the user

## 2026-12-07 · docs · decided

- Decisions: changed ⚑AO131 (questions.md per design (workspace: YFex/docs/internal) keeps the user's own qu…)

## 2026-12-04 · docs · built

- Built: lint 0 for the design: ⚑AO85–AO94 recorded as unused ids (`rejected`, as ⚑AO21–AO29); the measurement sections
  of `build/ao-p1a.md`, `ao-p1b.md`, `ao-p1c.md` and PoC-2's P2.4 moved to 06 so each log entry stays under 12 KB, and
  the Where cells that cited them re-pointed to 06; build-log entry headings in the fixed form (PoC-1, PoC-2, PoC-3 as
  `AO-P1d · built`); the build logs' other H2 became `###`; ⚑AO43 and ⚑AO60 copies in the build logs shortened to 600
  characters with the rest under their tables; subsection refs that never existed as headings written as items
  (`01 §1 item 3`, `02 §5 item 1`); `briefs/shared.md` is a `# Shared:` file; `briefs/ao-p1f-evaluation.md` fields unbulleted
- Tests: `ydoc lint agent-orchestration` clean

## 2026-12-04 · docs · decided

- Decisions: user decided ⚑AO136

## 2026-12-04 · AO-P1n · built

- Built: YFex.AgentKit src/YDoc: Inbox (questions.md and answers.md per design and in YFex/docs/internal for the workspace, prefix YF; ask --write, question, inbox with done and reply; a decision answered by any command moves its open entry), L-QA-1–5, JsonIndex (ydoc index: designs, phases, decisions, requests, questions, log entries as JSON Lines), open <date> on new rows, queue counts the inbox; skill yfex-doc-format: SKILL.md Questions for the user, templates §3 and §11, indexer spec §5, §8.1, §12; YF registered in prefixes.md; ydoc.exe republished
- Decisions: user decided ⚑AO131–AO133; taken ⚑AO134, ⚑AO135
- Tests: YDoc.Tests 108/108 (18 new in InboxTests; the golden check now lints templates §11); on a copy of every design: three filters questions and one workspace question written, answered in the files with ok, words, a follow-up and an option number; ydoc inbox applied the ok (FL-P2 now blocked by ⚑T17), handed over the rest, reply and done closed them; index 545 records; lint L-QA clean; AOT publish without warnings
- Not verified: no question written in the real designs yet; the app side (reading index or YDoc.Core) not built
- Next: AO-P1j, AO-P1i

## 2026-12-04 · docs · decided

- Decisions: user decided ⚑AO131–AO133

## 2026-12-04 · AO-P1m · built

- Built: YFex.AgentKit src/YDoc: Review (ask, --detail, queue with impact ranking, answer), Authoring (add, request, new), PhaseLog (entry with Commits and Branch from git, then the row), Atlas (components whose first docs entry is a design in the format), lint L-RS-1; skill yfex-doc-format: SKILL.md Asking the user and Writing rows, entries and designs, templates §3, §5, §9, indexer spec §12; ydoc.exe republished to plugin/bin
- Decisions: taken ⚑AO122–AO128; user decided ⚑AO129 (hooks as helpers, with AO-P2), rejected ⚑AO130 (brief generation); ⚑AO131–AO133 (questions inbox, asked date, app reading designs) open
- Gotchas: the atlas Time and Backup next fields held curated roadmap text that the derived value replaces at their next write; the infrastructure map has 13 L-RS-1 lines, reported only
- Tests: YDoc.Tests 90/90 (11 new in ReviewTests); on a copy of every design: answer with ok, change, reject and defer in one call, add, request time ← filters, new, all lint clean on written lines; atlas write changes only the 6 derived fields; AOT publish without warnings
- Not verified: ydoc log against real git repositories (tests stub git); atlas not yet written in the workspace
- Next: the user answers ⚑AO131–AO133; AO-P1j, AO-P1i

## 2026-12-04 · docs · decided

- Decisions: user decided ⚑AO129; rejected ⚑AO130

## 2026-12-04 · docs · built

- Built: `ydoc migrate needs` on the seven other designs in the format (axaml-designer, axaml-vsix,
  databases-and-backups, filters, inference, time, unions): Needs column filled from "after X", blocked states and Now;
  time T-P5's Builds keeps only "after offline Phases 1–4" (no ids in the format)
- Decisions: user decided the migration (2026-12-04, "Yes, migrate them")
- Gotchas: AX-P10 and FL-P2, FL-P4–FL-P9 now `blocked` (by ⚑AX9 and filters' open requests); DB-P3–DB-P5 lint as L-ND-1
  until tenancy and the ecosystem-fit review (⚑EG4) have rows in the format
- Tests: `ydoc sync --check` nothing to change; `ydoc lint --new` L-ND, L-NOW, L-TB, L-ST: only those 3 L-ND-1
- Next: AO-P1j, AO-P1i

## 2026-12-04 · AO-P1l · built

- Built: YFex.AgentKit `src/YDoc`: `MdFile`/`DocSet` (line edits that keep CRLF and BOM), `DocGraph` (rows of every design,
  needs, when met), `Sync` (Needs links, blocked/planned, Status open/next, Now lines), `Actions` (ok, change, reject, defer,
  phase), `Migrate` (Needs column from "after X", blocked states and Now), lints L-ND-1–5 and L-NOW-5; skill
  `yfex-doc-format`: SKILL.md, templates §1, §3, §5, §10, indexer spec §3, §5, §5.1, §11, §12, migration, the example's
  Phases; `docs/agent/rules/ecosystem-fit.md` §4 names the Needs column; `ydoc.exe` republished to `plugin/bin`
- Decisions: taken ⚑AO115–AO121 (user asked for fewer round trips on "OK" and linked dependencies across plans)
- Gotchas: a request's owner decision blocks the phases its `Needed by` names, so a design whose open requests name
  phases shows them `blocked` after migration (filters: FL-P2, FL-P4–FL-P9); TN-P1, TN-P3 and ⚑EG4 have no row in the
  format, so DB-P3–DB-P5 keep their state and lint as L-ND-1
- Tests: YDoc.Tests 79/79 (20 new in WriteTests); on a copy of all designs: `migrate needs` on 8 designs, then `sync --check`
  nothing to change, `ok ⚑FL26` moved FL-P2 to `blocked by ⚑T17 (time)`, `lint --new --rule L-ND` only the 3 above
- Not verified: `migrate needs` not run on the real designs other than this one (user's call); no commit
- Next: the user decides whether to migrate the other seven designs in the format

## 2026-12-03 · docs · decided

- Built: README (design approved, open 0, next AO-P1j; AO-P1k dropped; AO-P2 scope), 01 §3–§5 (no verifier, rule line
  off), 02 §4 (H10, H11 dropped); `ydoc.exe` copied to `YFex.AgentKit/plugin/bin` and that folder added to the user PATH,
  so the installed `yfex-doc-format` skill's `ydoc` commands work in new sessions
- Decisions: user decided ⚑AO1, ⚑AO2, ⚑AO3, ⚑AO16, ⚑AO19, ⚑AO102; changed ⚑AO4 (architect and a sonnet scout, no
  verifier), ⚑AO17 (about 12 runs per measurement), ⚑AO18 (remove the RoslynMcp names now), ⚑AO103 (drop H10), ⚑AO104
  (owners explicit, rule line off, no instruction block); the build lock stays instead of a per-session artifacts path
- Gotchas: the skill's lines on the lint and outline hooks stay untrue until AO-P2 installs the hooks; sessions started
  before the PATH change do not see `ydoc` until the app restarts
- Next: AO-P1j, AO-P1i

## 2026-12-03 · AO-P1g · built

- Built: instruction block, arms A, I, IK on tasks E, X, N in `YFex.AgentKit/experiments/p1g`; runs, projection and
  verdict in `build/ao-p1g.md`. The block steers (tools taken in 3 of 3 tasks) but costs more: +20.5% for I, +15.0% for
  IK over the three tasks, +1 rubric point from the owner call alone; projected +$2.15 (I) and +$0.14 (IK) per average
  session. Only the owner line pays, the same trade as ⚑AO104
- Decisions: taken ⚑AO105–AO114, registered in decisions.md; which lines ship stays with the user, beside ⚑AO104
- Deviations: 12 launches; two never loaded the block and run as no-block controls (⚑AO109) (`build/ao-p1g.md`)
- Not verified: interactive sessions and the workspace root; IK, X and N cells are n = 1; lines not tested one by one
- Next: the user decides which lines ship; AO-P1h, AO-P1j

## 2026-12-03 · AO-P1g · building

- Built: started in a sibling session in `YFex.AgentKit/experiments/p1g`; its log is `build/ao-p1g.md`
- Decisions: ⚑AO105–AO114 reserved for it
- Next: its verdict per rule decides how AO-P1h delivers session hygiene

## 2026-12-03 · docs · built

- Built: phases re-planned from AO-P1f and the user's conclusions: CLAUDE.md instructions steer better than hooks (the H1
  rule line raised owner summons from 1/3 to 3/3, 05 §3); the hooks rarely fire because Opus searches, reads and edits
  through Bash (05 §1); the levers are session length and context per call (05 §2), not single tool outputs; owners are
  worth it on demand, to keep big exploration out of the main context. New phases AO-P1g (instruction-led kit), AO-P1h
  (session hygiene), AO-P1i (owners on demand), AO-P1j (cheap fixes), AO-P1k (H10 and `ycs`), AO-P1r (research track);
  AO-P2 integrates only what they keep
- Decisions: none decided; ⚑AO102–AO104 and dropping any component stay with the user; ⚑AO105–AO114 reserved for AO-P1g
- Next: AO-P1g and AO-P1r in sibling sessions; AO-P1h, AO-P1j

## 2026-12-03 · AO-P1f · built

- Built: evaluation part 05 and `YFex.AgentKit/experiments/p1f` (scripts, projection, 7 headless runs); method, runs and
  recomputed numbers in `build/ao-p1f.md`
- Decisions: taken ⚑AO95–AO101; open ⚑AO102–AO104; all ten in decisions.md
- Deviations: seven runs of eight; the long task took 11–12 API calls, so the size × remaining-turns effect comes from the
  cost model (`build/ao-p1f.md`)
- Not verified: 05 §5
- Next: the user decides ⚑AO102–AO104 and whether to drop any component (05 §1)

## 2026-12-03 · docs · built

- Built: decisions.md merged with the taken rows of `build/ao-p1*.md` (⚑AO5–AO15, AO20, AO30–AO84; Where cells prefixed
  with their build log); 01 updated (working set without the API, ⚑AO51 owners, no `ui` split, preload limits, measured
  delegation premise, summoning cues, description cost); 02 rewritten from the proof round (measured findings, `ycs`
  check and caps, build lock and log slots, `ydoc lint`, `if` on 2.1.334, hooks renumbered H10 Grep → `ycs`, H11 read
  hint, H12 design lint, H3md); 03 updated with PoC-1–4 results, a new proof matrix and the gaps left
- Decisions: none new; open rows are ⚑AO1–AO4 and ⚑AO16–AO19
- Gotchas: three sessions used the id "H10" (Grep → `ycs`, the read hint, the lint hook); the design now uses H10, H11,
  H12, while the binaries still call the read hint `ycard hook h10` until AO-P2 renames it in `yhook`; ⚑AO43 and ⚑AO60
  were over 600 characters (L-DC-2), shortened in decisions.md, full text kept in their build logs; ⚑AO21–AO29 and ⚑AO49
  were never issued and get `rejected` rows (L-DC-4); `ydoc lint` leaves 40 violations, all in `build/` and `briefs/`
  (non-entry H2s, old § references, `briefs/shared.md`), which format changes B2 and B6 address
- Next: AO-P2

## 2026-12-03 · AO-P1d · built

- Built: the proof round in four sessions, each logged at the top of its build log: PoC-1 `build/ao-p1a.md` (H10 Grep →
  `ycs`, H4 on Grep, concurrent index), PoC-2 `build/ao-p1b.md` (`if` on 2.1.334, H2 for PowerShell, a filter-cut pair,
  build lock), PoC-3 `build/ao-p1c.md` (owner asked vs not, Opus caller, H1 rule line, read hint), PoC-4 under AO-P1e
  `build/ao-p1e.md`; results in 03
- Decisions: taken ⚑AO60–AO74 (in the build logs, merged into decisions.md)
- Not verified: see 03 §8
- Next: AO-P2

## 2026-12-03 · docs · built

- Built: 03 report (AO-P1a–c results, proof matrix, answers to the user's questions on Verion, RoselYn/lapisGen, Markdown
  and the doc-format skill, semantic tier and parallel builds, H5 determinism); phases AO-P1d, AO-P1e added; briefs for the
  proof round
- Decisions: new ranges for the proof round: PoC-1 ⚑AO60–AO64, PoC-2 ⚑AO65–AO69, PoC-3 ⚑AO70–AO74, PoC-4 ⚑AO75–AO84,
  PoC-5 ⚑AO85–AO94
- Gotchas: the build logs' taken rows (⚑AO5–AO15, AO20, AO30–AO59) are not yet in decisions.md, so its open count is stale
  by design until the merge
- Next: AO-P1d, AO-P1e

## 2026-12-03 · AO-P0 · built

- Built: design README, 01, 02, decisions, three AO-P1 briefs; repository `YFex.AgentKit` created empty with its `AGENTS.md`
- Decisions: taken ⚑AO8 (the prototypes need one place now; a local folder, easy to move)
- Gotchas: no session has RoslynMcp configured, yet the rules still name its tools; project `.claude/agents` are found only
  up to the repository root, so workspace-wide owners must be user-level or a plugin; a subagent's `isolation: worktree`
  copies the caller's repository, not the owner's
- Not verified: `agent_type` in a subagent's PreToolUse payload; `if` matching after `cd … &&`; plugin agents resolving
  user-level skills; whether `omitClaudeMd` also drops `~/.claude/CLAUDE.md`
- Next: AO-P1a, AO-P1b, AO-P1c in parallel sessions

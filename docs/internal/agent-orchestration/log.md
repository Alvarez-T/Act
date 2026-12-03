# Agent orchestration — Log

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

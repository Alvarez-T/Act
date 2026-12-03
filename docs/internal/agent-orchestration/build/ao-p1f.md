# Agent orchestration — AO-P1f build log

## 2026-12-03 · AO-P1f · built

- Built: part `05-evaluation.md` (verdict per component, projection per average session, runs, numbers of 03 that do not
  reproduce); YFex.AgentKit `experiments/p1f`: `streams.py` (independent stream read-out), `export.py` (telemetry export
  to `C:/Temp/ao-p1f/telemetry`, kept out of the repository), `project.py` → `projection.txt`, `summary.py` →
  `summary.txt`, `builds_scan.py` → `builds-scan.txt`, `checks.py` → `checks.txt`, `h4_root.py` → `h4-root.txt`,
  `edits.py` → `edits.txt`, `streams.jsonl` (21 AO-P1 streams); `runs/`: `plan.md` (fixed before the first run), two
  settings files, two run scripts, `analyze.py` → `results.txt`, `streams.jsonl`, `t3-bo-tokens.txt`, streams in `out/`
- Decisions: taken ⚑AO95–AO101; open for the user ⚑AO102–AO104 (table below; `decisions.md` not touched, as the brief
  says)
- Deviations: seven runs of the eight allowed (the spare was not needed); the long task took 11–12 API calls, not 20+, so
  the size × remaining-turns effect comes from the cost model, not a run; build/test counts from telemetry are a lower
  bound (parameters stored cut at 400 characters), so the build rates also come from a transcript scan
- Gotchas: the crossing rubrics are inside the workspace (T2-Bo found `experiments/p1c/runs/rubrics.md` by grep); stream
  `num_turns` is not API round trips; telemetry `params` cut at 400 characters breaks JSON parsing (paths taken by
  regex); the harness check of two concurrent long runs wrote empty files (re-run by hand); Bash heredocs mangle regex
  backslashes (scripts written with the Write tool)
- Tests: `dotnet test` after each long run: A 117/117 twice, B 116/116 twice; 7 runs exit 0; `ydoc lint` of the design:
  nothing in `05-evaluation.md` or this file
- Not verified: H3's outline taken or not; H2's cancel rate in real sessions; sonnet owners; owners in sessions started
  at the workspace root; any hook in an interactive session (05 §5)
- Next: the user decides ⚑AO102–AO104 and whether to drop any component (05 §1); AO-P2 logs "outline taken" per H3 deny
  and moves the rubrics out of `C:/Dev/YFex`

### Method

1. Recompute: `streams.py` reads each AO-P1 stream on its own terms: API calls = distinct assistant message ids, tokens
   summed once per id, main agent and subagents apart, cost and `num_turns` from the last result event.
2. Telemetry: `export.py` pulls turns (33,591), calls (38,490), sessions (209), accesses (124,228) and agents (302) of
   workspace 1 for 2026-11-03..2026-12-03. One `turn` row is one API call (0 consecutive duplicates).
3. Projection (⚑AO96): per trigger event, the change in result size priced at the turn it lands, carried to the session's
   end (or the next compaction); a round priced at that turn's context. `summary.py` sums the rows of `projection.txt`.
4. Transcripts: `builds_scan.py` reads 409 transcripts for build/test calls, their failure, their parallel calls and
   lock or restore errors; `checks.py` for durations and overlapping builds.
5. Runs: `plan.md` fixed tasks, arms, rubrics and the decision rule before the first run (⚑AO95).

### Recomputed numbers of 03 (`streams.jsonl`)

| Stream | Model | API calls main / sub | `num_turns` | Main input tokens | Cost | 03 |
|---|---|---|---|---|---|---|
| PoC-1 T1-A, T1-B | sonnet | 3, 4 | 3, 4 | 137,119, 186,064 (+35.7%) | $0.094, $0.103 | reproduces |
| PoC-1 T2-A, T2-B | sonnet | 3, 3 | 4, 4 | 157,760, 158,747 (+0.6%) | $0.129, $0.131 | reproduces; "4 turns" are 3 calls |
| PoC-2 LA, LB | **opus** | 9, 7 | 10, 8 | 515,361, 346,361 (−32.8%) | $0.421, $0.275 (−34.6%) | numbers reproduce; model and turns do not |
| AO-P1c A (T1–T3) | sonnet | 17 | 47 | — | $0.807 | turns reproduce as `num_turns` only |
| AO-P1c B (T1–T3) | sonnet | 16 | 34 | — | $0.704 | −28% turns is −6% API calls |
| AO-P1c B' (T1–T3) | opus | 16 / 23 | 9 | — | $2.704 | reproduces |
| AO-P1c C (T1–T3) | sonnet | 9 / 33 | 3 | — | $1.826 | reproduces; the owners' share $0.411, $0.554, $0.476 |
| AO-P1e L1, L2 | sonnet | 3, 5 | 3, 11 | 130,430, 228,419 | $0.093, $0.117 | reproduces |

H10's live answer 7,108 against Grep 5,147 characters reproduces, but the arms ran different patterns (05 §4).

### Runs (desktop 2.1.334, Opus caller, `runs/out`)

| Run | Session | API calls (main / sub) | `num_turns` | Main tokens (in + cache write + cache read), out | Cost | Score | What happened |
|---|---|---|---|---|---|---|---|
| T1-Bo | 28f1012a-7521-4e5c-96e6-63dbda005dff | 6 / 0 | 10 | 12 + 66,888 + 294,710, 2,925 | $0.653 | 6/7 | no owner |
| T2-Bo | d2ebc2ac-23eb-4df9-b424-360351652a0b | 5 / 0 | 7 | 10 + 28,607 + 229,302 | $0.331 | 7/7 | no owner; found the rubric file by grep, did not open it |
| T3-Bo | 4da02850-ebbc-4bb8-bfd4-b80b85c58fd4 | 4 / 10 | 7 | caller 198,722 in all; owner 674,251 | $1.011 | 7/7 | `yfex-edge` at the sixth tool call |
| L-A1 | ae8320be-630d-4eae-bab3-798040cbf793 | 12 / 0 | 13 | 24 + 41,003 + 669,187, 6,697 | $0.596 | 7/7 | 117 tests green |
| L-A2 | c6098469-ff03-4858-86df-e31f7fad9d66 | 12 / 0 | 12 | 26 + 39,849 + 681,551 | $0.600 | 7/7 | 117 green |
| L-B1 | 24666bc6-d51d-4f6c-9ebd-0675d2206887 | 11 / 0 | 11 | 24 + 44,302 + 640,570, 7,139 | $0.625 | 7/7 | 116 green; H2 3 rewrites |
| L-B2 | ddd4568e-f806-41ad-b704-f7eb538c5c0a | 11 / 0 | 12 | 24 + 35,491 + 587,459 | $0.529 | 7/7 | 116 green; H2 3 rewrites |

Arm Bo: plugin, descriptive H1 card, no rule line, no H9. Arms L-A / L-B: plain against the dotnet kit (H2, H3, H3b, H4,
H7, H10, `ycs`) on a copy of YFex.Validation in `C:/Temp/ao-p1f`; the task adds a `[Url]` rule end to end. In the
kit runs no hook but H2 printed anything, and the model called `ycs` 0 times.

### Decisions

| ⚑ | State | Topic | Decision | Alternatives | Where |
|---|---|---|---|---|---|
| ⚑AO95 | taken 2026-12-03 | Runs of AO-P1f | 3 crossings with cues off (arm Bo, Opus) to separate the model's own summons from the rule line; 2 pairs of a long edit task plain against the dotnet kit; 1 spare, unused | more crossings with cues on (already 3/3); sonnet long runs (sessions are 98% Opus) | `experiments/p1f/runs/plan.md` |
| ⚑AO96 | taken 2026-12-03 | Projection | Opus 5.5 prices fitted to the streams (write $8/M, read $0.20/M); a result carried to the session's end or the next compaction; a round priced at that turn's context; tokens = characters ÷ 4 | `num_turns` × mean cost; the 5-minute cache price; no compaction cut | 05 §2 |
| ⚑AO97 | taken 2026-12-03 | What a turn is | an API call (distinct message id); `num_turns` is reported beside it, never instead | `num_turns` as in 03 | 05 §4 |
| ⚑AO98 | taken 2026-12-03 | Home of a session | the owner of the files the session edits most; a crossing is another owner whose design files the main agent read | the session's working folder (150 of 209 start at the workspace root) | `project.py` |
| ⚑AO99 | taken 2026-12-03 | H4 bounds | sure case = recursive greps rooted at the workspace at 90% noise; upper bound = every search with a hit in a noise folder, deliberate worktree searches left out | the upper bound alone (counts searches meant for a worktree) | `h4-root.txt`, `projection.txt` |
| ⚑AO100 | taken 2026-12-03 | H2 cancel cost | 11.2% of build/test calls both fail and run beside other calls (transcripts); each such call costs one round; an upper bound | AO-P1b's guess of 30%; ignore (⚑AO48 accepted it) | `builds-scan.txt` |
| ⚑AO101 | taken 2026-12-03 | Cues-off read-out | the plan's rule: 3/3 = the model summons on its own; 0–1/3 = the rule line does; 2/3 undecided. Read per task, as 1/3 came from T3 alone | one count over all tasks only | 05 §3 |
| ⚑AO102 | open | H2 exit status | when H2 drops a trailing filter, the rewritten command keeps the pipeline's exit status (0 when the filter would have returned 0), so a failing build no longer cancels parallel calls; the report line still says FAILED. Changes ⚑AO48 | keep the build's real exit code (⚑AO48: up to +1.58 rounds a session) | 05 §1 |
| ⚑AO103 | open | H10 and `ycs` | move H10 to Bash `grep`/`rg` with a C# identifier pattern, the form sessions use (49 a session against 0.05 on the Grep tool), and measure it; or drop H10 and keep `ycs` as a CLI | keep H10 on the Grep tool (≈0 effect) | 05 §1 |
| ⚑AO104 | open | Owner defaults | owners stay an explicit tool; the user picks whether the H1 rule line is on (+$0.70 over three tasks, +1 rubric point) and whether owners run on sonnet (⚑AO5, unmeasured) | rule line on and Opus owners (+$0.27 a session); owners off by default | 05 §1 |

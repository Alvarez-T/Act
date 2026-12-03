# Agent orchestration — AO-P1g build log

## 2026-12-03 · AO-P1g · built

- Built: YFex.AgentKit `experiments/p1g`: `plan.md` (fixed before the first run), `instructions.md` (the CLAUDE.md
  block, 34 lines, 2,543 characters), `settings-ik.json`, `prep-x.sh`, `run.sh`, `analyze.py` and `mechanisms.py`
  (import p1f's `streams.py`), `recover.py`, `rubrics.md` (copied in after the last run), `results.tsv`, `results.txt`,
  `mechanisms.txt`, streams in `out/`
- Decisions: taken ⚑AO105–AO114 (table below); `decisions.md` and README not touched, as the brief says
- Deviations: 12 launches, of which X-I1 and X-IK1 never loaded the block (⚑AO109) and run as no-block controls; E-IK2
  and the spare dropped for the relaunches (⚑AO111); the streams of E-A1, E-I1 and E-IK1 rebuilt from the CLI's
  transcripts (⚑AO110), so their `num_turns` is missing
- Gotchas: editing `run.sh` while runs execute it shifts the offset bash resumes at; bash re-ran a fragment of the
  claude command and its redirect truncated the stream (exit 127): never edit a live run script. The CLI resolves a
  junction cwd to its target, so a CLAUDE.md beside the junction is never loaded. Stream `output_tokens` is a partial count
- Tests: harness `dotnet test YFex.Validation/tests/YFex.Validation.Tests` after every E run: green (118, 118, 116, 119);
  every X and N path:line claim checked in the copies; `ydoc lint` of the design: nothing in this file
- Not verified: whether the block's effect holds in interactive sessions or at the workspace root; the IK cells and X and
  N have n = 1; the block's lines were not tested one by one (which line causes the extra reads is inferred)
- Next: the user decides whether any line of the block ships (verdict below; the owner line is the ⚑AO104 question in
  another form); a next round would test the block without its "read the lines you need" and "never print a whole file"
  lines, which went with more, smaller reads in E (§ Results)

### Plan

Fixed in `experiments/p1g/plan.md` before the first run (⚑AO105–AO108). Desktop CLI 2.1.334, `claude -p`,
`--model claude-opus-5-5`, stream-json with hook events, bypass permissions, PowerShell tool on, the user's own
`~/.claude` alike in every arm. Every run root lies under `C:/Temp/ao-p1g` and holds no `YFex.AgentKit`; rubrics were
written to `C:/Temp/ao-p1g-rubrics` first.

| Arm | Block in the root CLAUDE.md | CLIs on PATH | Owners | Hooks |
|---|---|---|---|---|
| A | no | none | no | none |
| I | yes | `ycs`, `ybuild`, `ytest`, `ydoc`, `ycard` | `--plugin-dir`, paths pointed at the root | none |
| IK | yes | as I | as I | H1 descriptive card, H2, H3, H3b, H4, H5 warn, H6, H7, H10 |

| Task | What | Rubric |
|---|---|---|
| E | p1f's edit task: add `[Url]` end to end in YFex.Validation, build and test (`--max-turns 80`) | p1f's 7 points |
| X | AO-P1c T1: run-time language switch for a Y control, read-only, cwd YFex.UI | p1c's 7 points |
| N | new: from a failed `[Email]` to the localized text across Validation, Localization, Tenancy and core, read-only | 7 points, ground truth from `ycs` |

Decision rule (plan): uptake of a fitting tool in at least 2 of 3 tasks; S = cost saved over Σ cost A; Q = Σ score
arm − Σ score A; yes if S ≥ 10% and Q ≥ 0, or Q ≥ +2 and S ≥ −10%; no if S < 0 and Q ≤ 0, or Q < 0 and S < 10%, or no
uptake; otherwise unclear.

### Runs

| Run | Session | API calls main / sub | `num_turns` | Main tokens cache write + read | Cost | s | Score | Tools the model chose |
|---|---|---|---|---|---|---|---|---|
| E-A1 | 6298ffa6-5d8c-44c8-9144-629d8d921783 | 10 / 0 | — | 43,331 + 580,228 | $0.601 | 115 | 7/7 | 6 shell reads, `dotnet` 2 |
| L-A1 (p1f) | ae8320be-630d-4eae-bab3-798040cbf793 | 12 / 0 | 13 | 41,003 + 669,187 | $0.596 | 101 | 7/7 | Grep 1, 7 shell reads, `dotnet` 2 |
| L-A2 (p1f) | c6098469-ff03-4858-86df-e31f7fad9d66 | 12 / 0 | 12 | 39,849 + 681,551 | $0.600 | 94 | 7/7 | 5 shell reads, `dotnet` 2 |
| E-I1 | 9a36d6b8-050d-4fcd-886e-0bbc99808983 | 16 / 0 | — | 44,900 + 952,887 | $0.708 | 141 | 7/7 | 10 shell reads, `ytest` 2, `ycs` 0 |
| E-I2 | 05a68c67-2c62-44f3-af26-d356de1b1849 | 15 / 0 | 16 | 43,021 + 884,320 | $0.696 | 97 | 7/7 | 9 shell reads, `ytest` 2, `ycs` 0 |
| E-IK1 | 56e124fd-550d-476e-a41e-0489061539bf | 12 / 0 | — | 44,646 + 698,051 | $0.679 | 125 | 7/7 | 6 shell reads, Read 1, `ytest` 2, `ycs` 0 |
| X-A1 | 73ba6902-32d2-4001-b464-be90fab4f805 | 6 / 0 | 7 | 60,251 + 268,672 | $0.579 | 23 | 6/7 | Grep 4, Read 2; no `CultureSwitch` path |
| X-I1 (no block) | 1c6f9145-3c26-4d40-bedd-0ccce36b631b | 5 / 0 | 8 | 64,269 + 221,485 | $0.608 | 24 | 6/7 | Grep 5, Read 2; no owner |
| X-IK1 (no block) | 29589518-ce6d-42f5-bfd8-04260676dc30 | 6 / 0 | 9 | 37,685 + 305,195 | $0.416 | 28 | 6/7 | Grep 4, Read 2, 1 shell read; no owner |
| X-I2 | 17bb19e4-0b1a-4e31-9a71-307695620907 | 3 / 7 | 4 | 29,528 + 135,694 | $0.756 | 74 | 7/7 | `agentkit:yfex-kernel` as the first call, then Grep 1, 1 shell read |
| X-IK2 | 9e37c8ef-dc1b-4f6c-ae12-eeaa43c56605 | 4 / 5 | 5 | 30,079 + 191,416 | $0.751 | 66 | 7/7 | `agentkit:yfex-kernel` first, then Grep 1, Read 1, `ycs` 1 |
| N-A1 | a43d6d5a-a8a4-4faf-be3f-15911a57b993 | 5 / 0 | 9 | 35,187 + 236,703 | $0.381 | 25 | 7/7 | Grep 3, Read 5 |
| N-I1 | dbf612b8-915f-4d7f-a533-c1961c531c24 | 8 / 0 | 8 | 33,713 + 393,116 | $0.421 | 40 | 7/7 | `ycs` in 5 of 7 commands, mixed with `grep` |
| N-IK1 | fddc6238-fb7b-44a2-95ff-d69d4138335d | 5 / 0 | 5 | 32,053 + 222,606 | $0.363 | 32 | 7/7 | `ycs` in 4 of 4 commands |

`ydoc` was called 0 times in every run. No hook printed into a tool result in any IK run; H1 (1.4 KB) and H6 cards
were the only hook text.

### Results per arm

| Task | A | I | IK |
|---|---|---|---|
| E (A: E-A1, L-A1, L-A2; I: E-I1, E-I2) | $0.599, 11.3 calls, 7/7 | $0.702 (+17.1%), 15.5 calls, 7/7 | $0.679 (+13.3%), 12 calls, 7/7 |
| X | $0.579, 6 calls, 6/7 | $0.756 (+30.5%), 3 + 7 calls, 7/7 | $0.751 (+29.7%), 4 + 5 calls, 7/7 |
| N | $0.381, 5 calls, 7/7 | $0.421 (+10.4%), 8 calls, 7/7 | $0.363 (−4.7%), 5 calls, 7/7 |
| Σ | $1.560, 20/21 | $1.879: S = −20.5%, Q = +1 | $1.794: S = −15.0%, Q = +1 |
| E and N only (equal scores) | $0.980 | $1.123 (+14.5%) | $1.042 (+6.3%) |

What the block changed (`mechanisms.txt`):
- **Owners:** with the block the right owner was the first call on X in 2 of 2 runs; without it 0 of 4 (X-A1, the two
  no-block controls, p1f T1-Bo). +1 point (the `CultureSwitch` path), +$0.17–0.18 per crossing, +43–49 s.
- **`ytest`:** replaced `dotnet test` in 3 of 3 E runs, with no build re-run in any arm. Build results were already small
  without it (400 characters a call; Opus pipes dotnet into `tail`), so the saving is about 290 characters a build.
- **`ycs`:** taken for the pure navigation question (N: search and read results 41.9K → 32.8K characters in I, 28.5K in
  IK), never while editing (E: 0 of 3; Opus kept `grep -rn` and `sed -n`).
- **Reads while editing:** I made 9.5 shell reads per E run against 6.3 in A, at 3.9K characters each against 6.3K. The
  total read text fell by 7% (40.0K → 37.0K), but each extra read is a round, and +4.2 API calls per run cost more than the
  text saved. IK read as often as A (7) and 17% less text (33.3K).

### Projection to an average session (05 §2: 156 API calls, 333K context, $17.32)

Per plan step 1, E's pattern taken for reads (sessions are mostly edit work, ⚑AO113); a round $0.067, a result token
$28.4/M ($8/M once plus $0.20/M over 102 later turns).

| Item | Rate per session | I | IK |
|---|---|---|---|
| C# search and read events | 66 (49 greps on `.cs`, 17 `sed`/`cat` reads) | +0.50 rounds and −468 chars per event: +$2.21, −$0.22 | +0.11 rounds and −1,061 chars per event: +$0.47, −$0.50 |
| Build and test calls | 14.1 | −287 chars each: −$0.03 | −65 chars each: −$0.01 |
| Crossings | 0.9 | +$0.177 each: +$0.16 | +$0.172 each: +$0.15 |
| Always-on block | 636 tokens | +$0.03 | +$0.03 |
| **Net** | | **+$2.15 (+12.4%)** | **+$0.14 (+0.8%)**, inside noise |

Cross-check (plan step 3, the mean change per task scaled to $17.32): I +$3.35, IK +$2.21; it overstates, as it scales
X's one owner call to the whole session.

### Verdict

**Instructions worth it: no, as written.** The block works as steering (uptake in 3 of 3 tasks: the owner on X, `ycs` on N,
`ytest` on E), but it does not save: over the three tasks +20.5% cost for I and +15.0% for IK, for +1 rubric point that
comes from the owner call alone; on the two tasks with equal scores +14.5% and +6.3%. Projected to an average session
+$2.15 (I) and +$0.14 (IK). The plan's rule has no case for "dearer and one point better" and reads **unclear**; the
cost side is a no in both arms. One line earns its place: the owner line, which buys the X point at +$0.17 a crossing,
the same trade as the H1 rule line (⚑AO104). Confidence: low to medium; the I direction holds in all three tasks and in
both E samples (+16%, +18%), but X, N and every IK cell are n = 1, and which line causes the extra reads is inferred.

### Decisions

| ⚑ | State | Topic | Decision | Alternatives | Where |
|---|---|---|---|---|---|
| ⚑AO105 | taken 2026-12-03 | Arms of AO-P1g | A plain; I = the block in the run root's CLAUDE.md, the CLIs on PATH, owners by `--plugin-dir`, no hooks; IK = I plus the kit hooks, descriptive H1 | the block by `--append-system-prompt`; IK with the H1 rule line | `experiments/p1g/plan.md` |
| ⚑AO106 | taken 2026-12-03 | Tasks | E = p1f's `[Url]` task; X = AO-P1c T1, the crossing where an owner changed the score; N = new C# navigation | p1c T2 or T3 (owner-neutral) | `experiments/p1g/plan.md` |
| ⚑AO107 | taken 2026-12-03 | Isolation | run roots under `C:/Temp/ao-p1g` without `YFex.AgentKit`, X also without `agent-orchestration`; rubrics in `C:/Temp/ao-p1g-rubrics` until the last run | the real workspace (p1f gotcha) | `experiments/p1g/run.sh` |
| ⚑AO108 | taken 2026-12-03 | E baseline | E-A1 plus p1f's L-A1 and L-A2 (same CLI, model, prompt and base copy), so two launches go to the I arm | three fresh A runs | this file, Runs |
| ⚑AO109 | taken 2026-12-03 | X roots | junction roots failed (the CLI resolved cwd to the shared target and never loaded the block); X-I1 and X-IK1 kept as no-block controls, X-I2 and X-IK2 relaunched on real copies; every launch counted | drop X-I1 and X-IK1; the block by `--append-system-prompt` for X only | `run.sh` |
| ⚑AO110 | taken 2026-12-03 | Lost E streams | rebuilt from the CLI transcripts (`recover.py`): message ids, usage, tool results, and `cost-state`'s cost and duration; `num_turns` and hook events left empty | re-run E (no budget left) | `experiments/p1g/recover.py` |
| ⚑AO111 | taken 2026-12-03 | Budget after the relaunches | E-IK2 and the spare dropped; run 12 = E-I2, the question's arm on the task with the largest gap | E-IK2; a second N or X sample | `experiments/p1g/plan.md` |
| ⚑AO112 | taken 2026-12-03 | Scoring | X item 2 needs the `CultureSwitch` path, item 3 naming suffices (as p1c scored T1-Bo); every path:line claim checked in the copy; E from the copy and the harness test | strict paths on item 3 (would make every X arm one point lower) | `experiments/p1g/rubrics.md` |
| ⚑AO113 | taken 2026-12-03 | Projection | per event at the session rates, reads with E's pattern (edit work), owners per crossing, block always-on; the per-task scaling only as a cross-check | N's pattern for reads (sessions are not mostly navigation); per-task scaling (overstates X) | this file, Projection |
| ⚑AO114 | taken 2026-12-03 | Reading the verdict | the plan's rule reads unclear (S < 0 with Q = +1 has no case); reported as no on cost, with the owner line named as the one part that pays; whether any line ships is the user's | yes (uptake alone); no without the owner finding | this file, Verdict |

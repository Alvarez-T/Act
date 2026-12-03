# 05 — AO-P1f evaluation: do the tools earn their place?

Independent check of every AO-P1 tool, hook and the owner agents, against 30 days of real sessions and seven new headless
runs. Method, recomputed numbers, runs and taken rows: `build/ao-p1f.md`. Scripts and outputs:
`YFex.AgentKit/experiments/p1f` (re-run: §2). Money is Opus 5.5 at API prices; it stands for tokens weighted the way the
cache bills them, not for what the user pays.

## 1. Verdict per component

Three questions per row: **sense** (a real, frequent problem in the telemetry?), **context** (does the model end with
more correct cross-boundary knowledge?), **net** (tokens and rounds per average session, always-on cost included, §2).
Evidence: *live* = seen in a stream, *offline* = replay or payloads, *inferred* = from rates and the cost model only.

| Component | Sense | Context | Net per average session | Evidence | Verdict |
|---|---|---|---|---|---|
| `ycs` + H10 | the problem is real (49 Bash greps on `.cs` per session), but H10 watches the Grep tool: 0.05 triggers per session; `ycs` called by a model 0 times in 5 hooked runs | none: answers stay inside a repository | ±0.0 tokens, 0 rounds as built; a Bash-grep arm (not built) −$0.24 at the replay's −26% | trigger rate measured; saving offline only, and live H10 answered with 38% more text | change: move H10 to Bash `grep`/`rg` on C#, or drop it (⚑AO103) |
| H3 / H3b | 0.85 first whole reads of a `.cs` over 400 lines per session, 27.6K chars each | none | −$0.18 if the outline is taken, +$0.06 if the file is read anyway; +0.85 rounds | inferred; never fired live (0 in 4 Opus edit runs: ranged `sed -n`) | keep; log "outline taken" per deny in AO-P2 before counting on it |
| H3md | 0.09 whole reads of a `.md` over 30 KB per session | slight: section ids | −$0.03 to +$0.004 | inferred; never fired live | keep only inside the dispatcher with an `if`; low value |
| H4 | 2.25 workspace-root greps per session (90% noise there) | none | −822 tokens (−$0.03) sure case; ≤ −2,840 tokens (−$0.10) upper bound; no `if`: 5.7 s of hook starts per session | offline; never removed a line live | change: register with `if` on `grep`/`rg`/`find` only |
| H7 | 19.4 `.cs` writes per session, 38% of them by Bash scripts H7 cannot see | none | ≈0 tokens when clean; saves a build round only on a syntax error (rate unknown) | inferred; 0 live cases (Opus edited by Python in 4 of 4 runs) | keep (cheap), expect little |
| `ybuild`/`ytest` + H2 | yes: 146 avoidable re-runs a month, 55% of build calls fail, filters lose 235–266 of 297 errors | none | −0.45 rounds, −$0.04 to −$0.07 from re-runs; **+1.58 rounds, +$0.13 from cancelled parallel calls (⚑AO48)**; +1 round per green test run in 2 of 2 runs | live (6 rewrites in 2 runs, PoC-2 pair); cancel rate from transcripts, an upper bound | change: keep the pipeline's exit status when H2 drops a filter (⚑AO102); show new or changed test classes on green |
| Build lock | 0.9% of real build calls end in a lock or restore race (0.13 per session) | none | −0.13 rounds, −$0.01; no always-on cost | rate from transcripts; lock offline 16/16 | keep |
| 13 owners + H1 card | 0.9 crossings per session (design reads into another owner), in 78 of 209 sessions; but 150 of 209 sessions start at the workspace root | yes on 1 of 3 tasks (T1 7/7 against 5–6/7); equal on T2, T3; an Opus caller alone scored 6, 7, 7 | caller −$0.23 and −2.6 rounds; owner calls +$0.43; always-on +$0.07: **net +$0.27 (+1.6%)**, plus 45–173 s per owner wait | live n = 3 per arm; projection inferred | change: keep as an explicit tool; the default depends on ⚑AO104 (rule line, owner model) |
| H1 rule line | Opus summons 3/3 with it, 1/3 without (T3 only) | as owners | +$0.70 over three tasks for +1 rubric point | live n = 3 + 3 | user's call (⚑AO104) |
| H5 | 2.2 edits per session outside the home owner (7%); 38% of `.cs` edits bypass it through Bash | warns of the owner | small text per warning; false-positive rate unknown | offline; deny live once | keep warn-only; no deny |
| H6 | needed by owners | the owner's card | ≤ 1.3 KB per owner call | live (all owner calls) | keep with owners |
| H9 | not measured in telemetry | one line naming the owner | one line per matching prompt | live (routing), not attributed | keep with owners |
| H11 | fired 0 times | — | process start per read | live 0 | drop (already off) |
| `ycard` | the engine of H1, H5, H6, H9 | cards ≤ 1.5 KB | none of its own | live | keep with owners |
| `ydoc` rows and sections | the model never called it (0 in 3 runs) | — | 0 | offline | keep as a human CLI and as the engine of H3md and H12 |
| `ydoc lint` + H12 | 4.5 design `.md` edits per session (27% by Bash, unseen) | keeps designs indexable | ≤ 10 lines per edit with violations; 1–2 s per session | live once (Now fixed in the same turn) | keep |

Summary per average session (156 API calls, 333k-token context, $17.32 at API prices):
- dotnet kit as built (H2 with ⚑AO48, H3, H3md, H4, H7, H10, lock): between −$0.27 and +$0.11 (−1.5% to +0.6%); with
  ⚑AO102 between −$0.39 and −$0.02 (`summary.txt`). Two measured Opus pairs on a real edit task: −3.5% cost, −1 API
  call, both arms 7/7.
- workspace kit (owners and cues): +$0.27 (+1.6%), −2.6 caller rounds, better on one task in three.
- Neither kit moves a session by more than about 3%. The largest lever in the telemetry, Bash grep and `sed -n` on C#
  (49 calls per session, and 02 §1's 3,535 reads over 209 sessions, about 17), reaches no hook today.

## 2. Projection to an average session

Inputs (`experiments/p1f`; re-run: `python -I export.py <telemetry CLI> C:/Temp/ao-p1f/telemetry`, then
`python -I project.py C:/Temp/ao-p1f/telemetry ../p1c/boundaries.json > projection.txt`, then
`python -I summary.py projection.txt h4-root.txt`):
- 209 sessions with main-agent turns in YFex, 2026-11-03 to 2026-12-03; 32,697 main API calls; 98% Opus 5.5.
- Session length in API calls: mean 156, median 153, p25 82, p75 215, p90 282. Compactions 0.11 per session, so a result
  stays in context to the end: mean 102 later turns.
- Context per turn: mean 333k tokens. One round costs 333k × $0.20/M = $0.067.

Cost model (01 §7, with the write price added): a result of X tokens costs X × $8/M once (1h cache write) plus
X × $0.20/M on every later turn; one extra round costs the context at that turn × $0.20/M. These prices reproduce the
streams' own costs (LA $0.4208). Two consequences the `-p` runs could not show:
- **A round is worth about 2.4K tokens of result** carried to the end of an average session. A hook that adds a round
  (H3 deny, H10 deny, a cancelled parallel call, a log check after a terse report) must save more than that per event.
- **Short runs understate both sides.** In a 4–12-call run a 1K-token result costs $0.008–0.010; in an average session
  $0.028. A round costs $0.01–0.04 in the runs and $0.067 in a real session.

Rates per session, from the telemetry unless noted: Bash and PowerShell 127 calls, Read 9.2, Grep 0.86, Edit/Write 24,
Agent 0.2; Bash greps 72, on `.cs` 49; dotnet build/test 14.1 (a lower bound: parameters are stored cut at 400 chars;
AO-P1b counted 21.8); `.cs` writes 19.4 (Write 40%, Bash 38%, Edit 21%). From the transcripts (`builds-scan.txt`, 7,208
build/test calls): 54.6% fail, 18.7% are issued beside other calls, 11.2% both, 0.9% hit a file-lock or restore race.

The owner projection takes the home boundary as the owner of the files a session edits most (183 of 209 sessions have
one), counts a crossing per other owner whose designs the main agent read, and prices the reads it would no longer make
(mean 16.4K chars, median 8.9K) against an owner call at the mean of the three Opus owners of arm C ($0.48).

## 3. AO-P1f runs

Seven of the eight allowed, desktop build 2.1.334, Opus caller, prompts and rubrics fixed first
(`experiments/p1f/runs/plan.md`); full table in `build/ao-p1f.md`.

- **Cues off (arm Bo: plugin, descriptive H1 card, no rule line, no H9).** T1 and T2 answered without an owner (6/7,
  7/7; $0.65, $0.33); T3 called `yfex-edge` after five own-repository reads (7/7, $1.01). B' with the rule line: 3/3,
  7/7 each, $2.70 in all against $1.99. Under the rule fixed in the plan, 1 of 3 is undecided; per task, T1 and T2 summons
  come from the rule line (and H9 in T2), T3 from the model.
- **Dotnet kit on a real edit task (two pairs).** Add a `[Url]` rule end to end in YFex.Validation. Every run 7/7 and
  green. A: 12 and 12 API calls, $0.596 and $0.600. B: 11 and 11, $0.625 and $0.529. Only H2 fired (3 rewrites per run).
  H3, H3b, H4, H7 and H10 had no case: Opus used no Grep tool, read with ranged `sed -n`, and wrote its edits with one
  Python script. Both B runs spent a round reading the ybuild log after "ok 116 tests passed", to see their new tests.
- The long task ran 11–12 API calls, not the 20+ the brief asked for: Opus batches. The size × remaining-turns effect is
  therefore taken from the cost model (§2), not measured.

## 4. Numbers of 03 that do not reproduce

Every token, cost and character count of 03 §3–§5 recomputes from the streams (`experiments/p1f/streams.jsonl`). What
does not hold as written:
1. **Turns.** 03 reports the result event's `num_turns`, which is not the number of API round trips. AO-P1c arm B
   against A, "turns 47 → 34" (−28%), is 17 → 16 API calls (−6%). PoC-2's "10 → 8 turns" is 9 → 7 API calls (−22%).
2. **The build pair ran on Opus**, not sonnet; −35% cost is an Opus number on a failure picked to show the filter's loss.
3. **H10's 7,108 against 5,147 characters** compares two different searches (`Supports\b|class SchemaSqlGenerator`
   against `Supports\(|SchemaSqlGenerator`), not one query answered two ways.
4. **02 §1's 376 sessions**: the store holds 209 sessions with main-agent turns in YFex in that window
   (`projection.txt` line 1), and the session export holds 209 rows; 02 does not say how it counted 376. Every
   per-session rate here divides by 209.
5. **The crossing rubrics are in the workspace.** T2-Bo found `experiments/p1c/runs/rubrics.md` by grep and said so;
   AO-P1c's and PoC-3's runs could have read it too. No run is known to have used it.

## 5. What is still unproven

- Whether Opus takes H3's outline instead of re-reading (decides H3 between −$0.18 and +$0.06 per session).
- How many cancelled parallel calls H2's real exit code causes in practice (11.2% of build calls is the upper bound).
- Owner answers with sonnet owners (⚑AO5); every owner number here is Opus owners at 1.9–3.2× a direct answer.
- Owners in sessions that start at the workspace root (72% of sessions): what H1, H5 and the rule line do there.
- Any hook in an interactive session; every run here is `-p`.
- n: three crossings per arm and two pairs on one edit task; differences under 10% are inside run-to-run noise.

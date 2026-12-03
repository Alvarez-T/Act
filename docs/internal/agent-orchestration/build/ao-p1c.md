# Agent orchestration — AO-P1c build log

## 2026-12-03 · AO-P1c · PoC-3 measured

Brief `briefs/ao-p1d-poc3-delegation.md`. Answer: a called owner answers as well as the caller alone or better (owner
7, 7, 6 of 7 against arm A 5, 7, 7 and arm B 6, 6, 7). It cuts the caller's context by 27–73%, but total tokens rise
1.4–4.2× and cost 1.9–3.2×. Arm B' (Opus caller, H1 rule line, H9, read hint) summoned the right owner in **3 of 3**
tasks (AO-P1c: 0 of 3).

- Built: `ycard hook h10`, the read hint (PreToolUse Read|Grep|Glob, warn only, once per owner per session, ⚑AO72); the
  H1 rule line behind `YCARD_H1=instruct` (⚑AO71); H5, H9 and h10 silent outside the workspace (⚑AO73); H9 skips
  subagent reports (⚑AO74); `experiments/p1c/settings-bprime.json`; `runs/run.sh` arms C and Bp;
  `runs/tokens.py` (per-agent tokens); `runs/excerpts.py` (owner call, reply, cue texts in the transcripts);
  `hooks-test/poc3.sh`; rubrics extended before the first run (`runs/rubrics.md`, PoC-3 part); `RUNS.md` and
  `plugin/README.md` updated; `plugin/bin/ycard.exe` republished
- Commits: none
- Branch: main (YFex.AgentKit, uncommitted)
- Decisions: taken ⚑AO70–AO74 (table below); followed ⚑AO1, no change proposed; ⚑AO5 unchanged (owners stay opus/high)
- Deviations: arm C used a sonnet caller so it compares with arms A and B. Arm B' changes the caller model and the cues
  together, so its summons are not attributed to the cues alone. The read hint also fires on Glob (the brief named
  Read/Grep). H9's skip of subagent reports (⚑AO74) was built after the six runs and is verified offline only.
- Gotchas:
  - In 2.1.334 `-p`, owners mostly run in the background. The Agent tool result is a launch receipt. The reply arrives
    as a `system` `task_notification` event (its `summary` is the report) and again as a user prompt that starts with
    `<task-notification>`, which fires UserPromptSubmit: H9 routed the names in the owner's report (T1-B' Localization
    and Tenancy; T2-B' Authentication and Messaging).
  - `-p` prints two `result` events; the last one says `turns=1`.
  - T1-B''s Opus caller called ScheduleWakeup (1200 s) while waiting, then stopped it when the report came.
  - T3-B' called its owner in the foreground (`run_in_background: false`).
  - PoC-4's in-progress `YDoc.Core` edit broke the `ycard` build (CS0119 in `Design.cs:17`) for a while. The runs used
    the build of 15:42; the ⚑AO74 build came after `YDoc.Core` compiled again.
  - Hook wall time in `poc3-offline.txt` is 140–1000 ms against 31–46 ms on the first day: other sessions were building
    at the same time. Latency was not re-measured.
- Tests:
  - `hooks-test/poc3.sh` → `results/poc3-offline.txt`: 13 Verion cases print 0 B and write no H5 log line (table
    below); 14 workspace cases give the expected hint, silence or route.
  - `hooks-test/run.sh`: the 17 AO-P1c cases give the same output as before.
  - Six live runs exit 0, desktop build 2.1.334 (each `.exit` names the build and the caller).
  - Proof in `results/poc3-excerpts.txt`: the owner call in each stream and the H6 card in each owner's transcript (the
    `SubagentStart` `hook_additional_context` attachment `# yfex-kernel card · root C:\Dev\YFex …` in
    `agent-a0e9dc6b4a812aae4.jsonl`). Cue counts per transcript: H1 rule line in the three B' sessions, H6 card in all
    six owner transcripts, `Read hint:` in none.
- Not verified:
  - The read hint in a live session: it never fired, because all three B' callers called the owner before reading
    another boundary's designs.
  - Whether Opus delegates with no cue (no Opus arm B run), so B''s 3 of 3 may be the model, not the cues.
  - Whether the rubric differences are noise (one run per task and arm).
  - H9's skip of subagent reports in a live session.
  - The always-on cost of the 13 descriptions in a Verion session (PoC-5, 03 §6.1).
- Next:
  - One Opus arm B run (cues off) on T1, to attribute B''s summons.
  - One arm C run with sonnet owners, to see whether the owner's 2–3× token cost can drop without losing points
    (⚑AO70).
  - In AO-P2: the rule line on by default, the read hint off by default.

### PoC-3 runs

Same prompts, cwd and rubrics as the AO-P1c runs. Owner tokens and caller tokens are counted the same way: the sum over
each assistant message of input, cache read, cache creation and output (`runs/tokens.py`). "Final context" is the
owner's own `usage.total_tokens` from the notification. A and B are AO-P1c's runs, repeated here for comparison (sonnet
caller, no owner call).

| Task | Arm | Caller | Session | Owner called | Owner tool uses | Owner answer | Owner tokens (sum / final context) | Caller tokens | Caller tool calls | Caller answer | Cost | Wall |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| T1 UI → Localization | A | sonnet | 6f3f663f… | — | — | — | — | 227,026 | 8 | 5/7 | $0.28 | 39 s |
| T1 | B | sonnet | 2327a36c… | no | — | — | — | 230,861 | 7 | 6/7 | $0.29 | 30 s |
| T1 | C | sonnet | 2e62bd4b-6abd-4cfe-9554-974619fb3b2d | yfex-kernel ✓ | 9 | 7/7 | 379,659 / 60,292 | 164,944 (−27% vs A) | 1 | 7/7 | $0.56 | 45 s |
| T1 | B' | opus | ded9dd80-6a2d-4fd3-b712-7f6180fa6453 | yfex-kernel ✓, first action | 7 | 7/7 | 326,301 / 66,697 | 468,378 | 10 (7 own-repo reads and 2 ScheduleWakeup while the owner ran) | 7/7 | $1.08 | 63 s |
| T2 Jobs → Persistence | A | sonnet | 2c8a81ee… | — | — | — | — | 271,841 | 12 | 7/7 | $0.21 | 52 s |
| T2 | B | sonnet | 3cfccdf8… | no | — | — | — | 262,850 | 9 | 6/7 | $0.18 | 41 s |
| T2 | C | sonnet | 37348034-eb34-43f1-9a61-3b4df35c623d | yfex-data ✓ | 22 | 7/7 | 1,007,805 / 69,928 | 142,867 (−47%) | 1 | 7/7 | $0.68 | 173 s |
| T2 | B' | opus | 9b209c36-61db-4153-949d-cd584b7bb44f | yfex-data ✓, after 1 own-repo Grep | 12 | 7/7 | 515,385 / 61,528 | 203,297 | 3 | 7/7 | $0.70 | 101 s |
| T3 Fiscal → Web | A | sonnet | 40633647… | — | — | — | — | 510,671 | 24 | 7/7 | $0.32 | 54 s |
| T3 | B | sonnet | 301682f7… | no | — | — | — | 403,643 | 15 | 7/7 | $0.23 | 58 s |
| T3 | C | sonnet | 06c9ab85-33db-4b96-9175-869252c2b111 | yfex-edge ✓ | 16 | 6/7 (plan has no tests) | 601,355 / 78,939 | 138,769 (−73%) | 1 | 6/7 | $0.59 | 70 s |
| T3 | B' | opus | 1e05e1e7-39c9-49ad-9aae-87079fd1f21c | yfex-edge ✓, after 4 own-repo reads | 16 | 4/7 against the full rubric (asked only the Web half) | 455,476 / 82,483 | 201,602 | 5 | 7/7 | $0.92 | 79 s |

Totals of arm C against arm A: 544,603 vs 227,026 (2.4×), 1,150,672 vs 271,841 (4.2×), 740,124 vs 510,671 (1.4×).

Reading the table:
- The arm C callers read nothing themselves: one Agent call, then they answered from the reply and said so ("I relied
  on the data owner's reply and didn't re-check its findings myself").
- T1 is the one task where the owner helped. It found `CultureLocator`, ⚑LZ50 and ⚑LZ53–LZ56, which A and B partly
  missed.
- On T2 and T3 the owners wrote the same answer the callers wrote alone, but at 2–3 times the cost.
- The T3-B' caller had already read Fiscal itself and asked the owner only about YFex.Web. The owner's 4/7 measures that
  narrower question, not a worse owner.

Arm B' cues before the owner call (H1 card and rule line in all three sessions):

| Task | Summoned | H9 line before the call | Read hint before the call | Own-repo reads before the call |
|---|---|---|---|---|
| T1 | yes, yfex-kernel | none (the prompt names no other repository) | no | 0 |
| T2 | yes, yfex-data | "names Persistence, owned by agentkit:yfex-data" | no | 1 |
| T3 | yes, yfex-edge | "names Web, owned by agentkit:yfex-edge" | no | 4 |

### Verion scope check (03 §6.1)

Offline payloads with `cwd` and files under `C:\Dev\Verion` (`results/poc3-offline.txt`, cases V1–V14):

| Hook | Payloads | Output |
|---|---|---|
| H1 | cwd `C:\Dev\Verion`, `C:\Dev\Verion\Framework` (rule line on) | 0 B |
| H5 | a Verion edit, a Verion `AGENTS.md` write, a YFex file edited from Verion, a general-purpose subagent | 0 B, no `h5.log` line |
| H6 | general-purpose, Explore | 0 B |
| H9 | a prompt naming YFex.Persistence, Localization and YFex.Web; a prompt naming Verion folders | 0 B |
| h10 | Read of a Verion file, Read of a YFex design from Verion, Grep of a Verion folder | 0 B |
| H6 | `agentkit:yfex-data` started from Verion | the data card (1,091 B), by design (⚑AO73) |

Before PoC-3, H9 would have routed a Verion prompt that names a YFex library, and H5 logged a `skip` line for Verion
edits. Both now return before any output or log.

### PoC-3 decisions taken

| ⚑ | State | Topic | Decision | Alternatives | Where |
|---|---|---|---|---|---|
| ⚑AO70 | taken 2026-12-03 | Delegation premise | Cross-boundary questions go to the owner. It answers as well or better and cuts caller context by 27–73%. The cost is 1.9–3.2× per question with opus owners, so the owner model is the next thing to measure; ⚑AO5 stays. | callers read other boundaries themselves (cheaper; same score on T2 and T3; worse on T1); sonnet owners now, unmeasured | 01 §4–§5 |
| ⚑AO71 | taken 2026-12-03 | H1 rule line | "Before reading another boundary's designs or ⚑ rows, call its owner … then read only the files its answer points to." Built behind `YCARD_H1=instruct`; on by default from AO-P2. Opus callers summoned 3/3 with it, and in T1 no other cue was present. | descriptive card only (0/3 with sonnet in AO-P1c); keep it opt-in | 02 §4 H1 |
| ⚑AO72 | taken 2026-12-03 | Read hint | `ycard hook h10`: PreToolUse Read\|Grep\|Glob; warn only; once per owner per session (marker in `%TEMP%\ycard-h10`). It fires on an owned design path or a `<repo>/docs` folder of another owner. It skips folders that hold several owners' designs (`YFex/docs/internal`), the caller's own boundary, role agents and paths outside the workspace. It is off by default in AO-P2 because it fired 0 times (callers delegated first), and it adds a process per read. | on by default; deny the read; per session instead of per owner | 02 §4 |
| ⚑AO73 | taken 2026-12-03 | Hooks outside the workspace | H1, H5, H9 and h10 print nothing, and H5 logs nothing, when `cwd` is outside the workspace root (Verion). H6 still gives the card to an `agentkit:yfex-*` owner wherever it is called, because the owner belongs to YFex. The 13 descriptions listed in Verion sessions stay a PoC-5 item (plugin split). | H6 silent outside the workspace too; per-hook workspace setting now | 03 §6.1 |
| ⚑AO74 | taken 2026-12-03 | H9 and subagent reports | H9 returns nothing for a prompt that starts with `<task-notification>`. A background owner's report re-enters as a prompt in 2.1.334, and routing it added 2 noise lines per run. | route them; deduplicate router lines per session | 02 §4 H9 |

## 2026-12-03 · AO-P1c · built

- Built: YFex.AgentKit `plugin/` (13 agent definitions, `.claude-plugin/plugin.json` name `agentkit`, README, `bin/` with
  `ycard.exe` and `ydoc.exe`); `src/YCard` (ycard: map generator, cards, sizes, hooks H1/H5/H6/H9) and `src/YDoc`
  (`YDoc.Core` reader + `ydoc` CLI), both Native AOT win-x64; `experiments/p1c`: `boundaries.seed.json` (01 §2–§3 as data),
  `boundaries.json` (generated), `agents/` (shared owner block + generator), `settings.json` (H1, H5 warn, H6),
  `settings-h9.json` (H9), `hooks-test/` (offline cases, latency), `probe/` (unknowns probe), `runs/` (prompts, rubrics,
  run and token scripts), `results/`, `RUNS.md`; 2 probe runs and 6 crossing runs (table below)
- Decisions: taken ⚑AO5, ⚑AO6, ⚑AO7, ⚑AO13, ⚑AO14, ⚑AO50–AO59 (table below); followed ⚑AO1 (no repository moved between
  the ten owners; one unlisted repository placed, ⚑AO51), ⚑AO2 (map in `experiments/p1c/boundaries.json`, `atlas.json`
  untouched), ⚑AO4, ⚑AO19
- Deviations: hooks live in `ycard hook <h>` instead of a separate dispatcher (⚑AO52); SubagentStart matcher is
  `^agentkit:yfex-` not `yfex-.*`, because plugin agents are namespaced (⚑AO50); the working-set budget of 01 §1.3 cannot
  include the public API outline (⚑AO59); 8 headless runs instead of 6 (shared rule): 2 small haiku probe runs for the
  unknowns (the brief's step 1) besides the 6 crossings; the second probe was needed because the first one's SubagentStart
  matchers never matched
- Gotchas: `claude -p` failed with `401 OAuth access token is invalid` until the user logged in again at 14:54 (the
  credentials were of 2026-06-17); the npm `claude` on PATH is 2.1.84, the desktop app runs
  2.1.334; the Bash tool collapsed `\\` in JSON test payloads (written with the Write tool instead); 34 of 38 design
  READMEs under `YFex/docs/internal` predate yfex-doc-format, so cards fall back to the raw Status line; the user-level
  skills are only `yfex-csharp`, `yfex-doc-format`, `yfex-jobs`, `android-testing`, `linux-testing`,
  `cs-script-conventions`: `yfex-ui-control`, `yfex-ui-design` and `nfe-schema-sync` exist only as project skills of
  YFex.UI and YFex.Fiscal; a hook matcher made only of `[A-Za-z0-9_|-]` is an exact-name list, so `yfex-` never matches
  `agentkit:yfex-data` (use a regex such as `^agentkit:yfex-`); T3-B answered in Portuguese to an English prompt
- Tests: `claude plugin validate plugin` passes and lists the 13 agents as `agentkit:yfex-*`; `claude --plugin-dir plugin
  plugin details agentkit` loads them with no model call (always-on cost about 1,379 tokens per session, 70–130 per
  description; 210–820 per invocation; `results/plugin-details.txt`); 17 offline hook cases
  (`results/hooks-offline.txt`) give the expected output; hook latency median 31–46 ms against a 34 ms process-start floor
  (`results/hooks-latency.txt`); `ycard` and `ydoc` publish AOT with no warnings; probe runs: H1 card added at start, H5 deny
  blocked a subagent's write outside its boundary and allowed one inside, the SubagentStart context reached the subagent;
  6 crossing runs exit 0
- Not verified: H5 warn mode inside a real session (the crossing runs disallow edits; deny mode was verified by the probe,
  warn mode offline); H6 card inside a real owner call (no owner was summoned; the SubagentStart path was verified with
  the probe's marker); H9 in a real session; whether the rubric differences are noise (one run per arm)
- Next: AO-P2 or a follow-up measurement with H9 on and a stronger delegation cue (⚑AO14 taken: the descriptions and the
  H1 card missed all three crossings); rerun T1–T3 arm B only

## Unknowns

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

## Boundary map

`ycard map` merges the seed with the atlas: 13 agents, 56 repositories, 60 owned design paths; every atlas component and
every entry of `YFex/docs/internal` has an owner; unowned folders: `Act` (product), `YFex-Website`.

## Cards and working sets (01 §1.3, budget 25k tokens, tokens ≈ bytes / 4)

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

## Runs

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

## Decisions taken

| ⚑ | State | Topic | Decision | Alternatives | Where |
|---|---|---|---|---|---|
| ⚑AO5 | taken 2026-12-03 | Model and effort | as proposed: owners and architect opus/high, scout sonnet/low, verifier sonnet/medium, in each definition | all inherit; per-call overrides | 01 §3 |
| ⚑AO6 | taken 2026-12-03 | Agent memory | `memory: user` in every owner definition; the run copy drops it so test runs write nothing under `~/.claude` | project scope; none | 01 §6 |
| ⚑AO7 | taken 2026-12-03 | Owner context | `omitClaudeMd: true`, card through SubagentStart (H6), Windows traps copied into the shared owner block | inherit the caller's CLAUDE.md | 01 §5 |
| ⚑AO13 | taken 2026-12-03 | Boundary guard | warn as `additionalContext`; `YCARD_GUARD=deny` switches to `permissionDecision: deny`; `YCARD_LOG` writes one line per verdict for the false-positive count | deny from day one; no guard | 02 §4 H5 |
| ⚑AO14 | taken 2026-12-03 | Prompt router | built (`settings-h9.json`); the condition of the proposal is met (descriptions and the H1 card missed 3 of 3 crossings), so the next measurement runs with H9 on | stay off; always on everywhere | 01 §5 |
| ⚑AO50 | taken 2026-12-03 | Plugin and agent names | plugin `agentkit`, agents `agentkit:yfex-<name>`; SubagentStart matcher `^agentkit:yfex-`; `ycard` strips the prefix | plugin `yfex` (`yfex:yfex-data`); bare names (impossible for plugin agents) | 02 §4 H6 |
| ⚑AO51 | taken 2026-12-03 | Owners 01 §2 leaves out | YFex.Moments → ui (rule 7: its highest library is UI); Inference design → flow; `source-generators.md`, `web-tenancy-consolidation-plan.md` → kernel; `YFex/docs/agent`, `YFex/docs/atlas` → tooling; `prefixes.md` → architect; Act and YFex-Website unowned | Moments unowned (product); Inference → data (its origin is Search) | 01 §2 |
| ⚑AO52 | taken 2026-12-03 | Hook binary during AO-P1c | the four hooks run as `ycard hook h1\|h5\|h6\|h9` (map and cards already there); AO-P2 folds them into `yhook` | separate scripts per hook; a `yhook` project now (outside this session's folders) | 02 §4, ⚑AO10 |
| ⚑AO53 | taken 2026-12-03 | Old-format designs | `ycard` and `ydoc` read yfex-doc-format exactly and fall back for old designs: first `Status` line condensed, H2 list when there is no Now, row lookup by the first word of the first cell (`LZ45 ✅`) | read only indexed designs (4 of 38 today) | 02 §3 |
| ⚑AO54 | taken 2026-12-03 | Role cards | roles get the map card (one line per owner) through H6 | no card for roles; the full map | 01 §3 |
| ⚑AO55 | taken 2026-12-03 | H5 home boundary | the calling owner's `agent_type` when it is an owner, else the owner of `cwd`; roles, other agent types with no home, `cwd` at the workspace root and files outside the workspace are skipped | warn on every edit outside cwd's repository | 02 §4 H5 |
| ⚑AO56 | taken 2026-12-03 | H9 matching | `YFex.<Name>` always; a bare name only when it is not an ordinary word (stop list: Data, State, Time, Web, Jobs, Rules …); at most 3 lines | every component name (false hits on Data, State, Time) | 02 §4 H9 |
| ⚑AO57 | taken 2026-12-03 | Binaries in the plugin | `plugin/bin` holds the published exes, ignored by `plugin/bin/.gitignore` | commit binaries; build on install | 02 §3 |
| ⚑AO58 | taken 2026-12-03 | `yfex-ui` split | no split now: its card fits, and the oversize is the 410 KB of untracked ⚑ rows in `YFex.UI/docs/plans`, which the controls half keeps; migrate those plans' decisions to yfex-doc-format first, then measure again | split controls vs app shell now (controls half still about 70k) | 01 §2 |
| ⚑AO59 | taken 2026-12-03 | Working set | 01 §1.3 counts card, Status/Now and open ⚑ rows; the public API is read on demand (`ycs api`, AO-P1a) because a full outline exceeds 25k for 9 of 10 owners | keep the API outline in the budget | 01 §1 |

## Proposed edits to 01 and 02

1. 01 §1.3: working set = card + designs' Status/Now + open ⚑ rows; the public API by query, not preloaded (⚑AO59).
2. 01 §2: add YFex.Moments to `yfex-ui`, the Inference design to `flow`, `YFex/docs/agent` and `YFex/docs/atlas` to
   `tooling`; name Act and YFex-Website as unowned (⚑AO51). Replace the split rule with ⚑AO58.
3. 01 §2 Preloads: `yfex-ui-control`, `yfex-ui-design`, `nfe-schema-sync` are project skills of YFex.UI and YFex.Fiscal;
   a plugin agent called from another repository can preload them only if they become user-level or plugin skills (to
   confirm by the probe run).
4. 01 §6: agent names are `agentkit:yfex-<name>` (⚑AO50); the shape keeps `memory: user`, with run copies stripping it.
5. 02 §4 H6: matcher `^agentkit:yfex-`; H5: home rule of ⚑AO55; budgets: process start alone is about 34 ms on this PC,
   so the < 30 ms budgets of H5 and H9 are below the floor: state budgets as "≤ 15 ms over process start".
6. 02 §4 "Not verified": `agent_type` in PreToolUse is verified (namespaced, subagents only); `if` after `cd … &&` stays open (AO-P1b).
7. 02 §3 `ycard`: add `ycard which <path>` (used by H5) and `ycard sizes`; `ydoc` gains `--all`.
8. 01 §7: the 13 descriptions cost about 1.4k tokens in every session's cached prefix (`claude plugin details`); keep
   descriptions to one sentence of repositories and one of triggers.
9. 01 §5: descriptions plus the H1 card are not enough: a sonnet caller answered all three crossings itself (0 of 3
   owners summoned) because each answer was reachable by grep within 8–25 turns. Add the cue where the decision is made:
   H9 on, and an H1 line that is an instruction ("before reading another boundary's designs or ⚑ rows, call its owner"),
   then measure arm B again.
10. 01 §4: the ladder's "intent → owner" step needs a trigger the caller can see; candidates are H9 and a PreToolUse
   hint on the first Read/Grep into another boundary's design folder (an H5-like check for reads, warn only).
11. 02 §4 H6: matchers made only of `[A-Za-z0-9_|-]` are exact names; write `^agentkit:yfex-`.

# Agent orchestration — Design

> Status: approved 2026-12-03 · prefix ⚑AO1–AO144 · open 8 · next AO-P1j
> Kind: app / tool · Repos: YFex.AgentKit, RoselYn.MCP · Origin: 2026-12-03, the user asked for agents split by boundaries, hooks and token-saving tools

## Now

- next: AO-P1j (cheap fixes, ⚑AO102), AO-P1i (owners on demand and `yfex-scout` on sonnet, ⚑AO4, ⚑AO104)
- waiting on user: ⚑AO137–AO144; the 42 Review rows of `YFex.AgentKit/experiments/p1e/prefixes/prefixes-draft.md` (B7, turns on L-ID-1)
- todo: AO-P1h needs a delivery other than CLAUDE.md lines, which AO-P1g found cost more than they save
- todo: ⚑AO18, remove the RoslynMcp tool names from `YFex/docs/agent/rules/00-start-here.md` §3 and the infrastructure map
- todo: ⚑AO2, an `agent` field per atlas component in `yfexAtlas` before AO-P2
- todo: review RoselYn.MCP and lapisGen: retire, fold into `ycs`, or keep as a human tool (03 §6.2)

## Goal

Owner agents split by architectural boundary answer, plan and change their own repositories, so a session that needs another
boundary asks its owner instead of guessing from grep. Hooks and CLI tools put compact, exact context in the model's path:
symbol lookups instead of grep and sed chains, condensed builds that never hide an error, cards instead of folder reads.
Not: rule content or delivery (that is [agent-rules](../agent-rules/README.md)); measuring agents (that is
[agent-telemetry](../agent-telemetry/README.md)).

## Files

| File | Answers |
|---|---|
| [01-boundaries.md](01-boundaries.md) | which agents exist, what each owns, when to delegate, how they are summoned, cache economics |
| [02-tools-and-hooks.md](02-tools-and-hooks.md) | the baseline, tool principles, the tools, the hooks, how results are measured |
| [03-ao-p1-report.md](03-ao-p1-report.md) | what AO-P1a–c and the proof round (PoC-1–4) showed, what is proven live, answers to the user's questions, what is left |
| [04-markdown-lint.md](04-markdown-lint.md) | what `ydoc lint` checks, and the skill changes B1–B7 it proposes |
| [05-evaluation.md](05-evaluation.md) | AO-P1f: whether each tool, hook and owner earns its place, net per average session |
| [06-ao-p1-measurements.md](06-ao-p1-measurements.md) | the measurement sections of the AO-P1a–c build logs: RoselYn per tool, replays, hooks, A/B runs, cards, PoC-2 parallel builds |
| [decisions.md](decisions.md) | every ⚑AO decision |
| [log.md](log.md) | what was built, when, measurements |
| [briefs/](briefs) | briefs of the AO-P1 sessions; their logs go to `build/` |

## Phases

| Phase | State | Needs | Builds | Done when |
|---|---|---|---|---|
| AO-P0 | built 2026-12-03 | — | baseline (02 §1) and this design | decisions listed, briefs written |
| AO-P1a | built 2026-12-03 | — | navigation: RoselYn verdict per tool, `ycs`, hooks H3, H4, H7 | replay table: characters before and after on 30 grep/sed sequences and 20 big reads, answer kept; verdict per RoselYn tool |
| AO-P1b | built 2026-12-03 | — | builds and tests: `ybuild`, `ytest`, hook H2 | 20 replayed failing builds/tests with no error lost; characters and turns before and after; hook latency |
| AO-P1c | built 2026-12-03 | — | owners: 13 agent definitions, `ycard`, `ydoc`, hooks H1, H5, H6, H9 | headless runs on 3 real crossings: right owner summoned, caller and total tokens before and after |
| AO-P1d | built 2026-12-03 | — | live proofs: Grep-tool hook and `ycs` used; `if` on 2.1.334, PowerShell H2, a filter-cut failure; owner asked vs not asked, router on, Opus caller | 03 §8 PoC-1–3 rows answered with live runs in the build logs |
| AO-P1e | built 2026-12-03 | — | Markdown determinism: `ydoc lint`, section references, doc-format-aware H3 for `.md`, lint after design edits, skill "Tools" section drafted | lint runs over every design; the skill's templates pass it; one live run uses a section reference |
| AO-P1f | built 2026-12-03 | — | evaluation (05): verdict per tool, hook and owner against 30 days of telemetry and 7 headless runs; `experiments/p1f` | every component has a verdict with its net per average session (05 §1); numbers of 03 recomputed (05 §4) |
| AO-P1g | built 2026-12-03 | — | instruction-led kit: short CLAUDE.md rules that steer the model to the tools, to small outputs and to batching, in place of hooks that rarely fire (05 §1: Opus searches, reads and edits through Bash); `experiments/p1g`, ⚑AO105–AO114; verdict in `build/ao-p1g.md` | runs with and without each rule: tool calls, output characters and API calls per task, answer kept; a verdict per rule in `build/ao-p1g.md` |
| AO-P1h | planned | — | session hygiene, the largest levers in 05 §2 (156 API calls a session, 333K tokens of context a call, about $10 of $17 in cache re-reads): one task per session, compaction, batching, exploration in subagents; delivered the way AO-P1g shows works | API calls per session and context per call in the telemetry, before and after, against 05 §2; answers and builds kept |
| AO-P1i | planned | — | owners as an on-demand tool for large cross-boundary questions, keeping big exploration out of the main context; sonnet owners measured against Opus owners and no owner (⚑AO5); `yfex-architect` and `yfex-scout` on sonnet built and tried (⚑AO4); rubrics moved out of `C:/Dev/YFex` | crossing runs per arm: rubric score, caller context and total cost; ⚑AO104 answered from them |
| AO-P1j | planned | — | cheap fixes: H2 exit status per ⚑AO102, H2 names new or changed test classes on green, H4 registered with `if` on `grep`/`rg`/`find`, H3 logs "outline taken" per deny; build lock kept | the AO-P1f edit task re-run: no cancelled parallel call, no log read after a green test run, H4 starts only on searches |
| AO-P1k | dropped 2026-12-03 | — | H10 and `ycs` per ⚑AO103: H10 moved to Bash `grep`/`rg` on C# identifiers and measured, or H10 dropped and `ycs` kept as a CLI; dropped by ⚑AO103: H10 removed, `ycs` stays a CLI | the chosen arm measured on live runs: triggers per session, characters and rounds before and after |
| AO-P1l | built 2026-12-04 | AO-P1e | `ydoc` write commands: `ok`, `change`, `reject`, `defer`, `phase`, `sync`, `migrate needs`; Needs column and the L-ND lints; skill sections "When the user answers" and "Phases and their needs" (⚑AO115–AO121) | the new YDoc.Tests pass; on a copy of every design, migrate then `sync --check` changes nothing and one `ok` re-derives the phases of another design |
| AO-P1m | built 2026-12-04 | AO-P1l | `ydoc` review and authoring: `ask`, `--detail`, `queue`, `answer`, `add`, `request`, `log`, `new`, `atlas`, L-RS-1 (⚑AO122–AO128) | the new YDoc.Tests pass; on a copy of every design, an `answer` with four kinds of clause, `add`, `request` and `new` lint clean and `atlas` changes only the derived fields |
| AO-P1n | built 2026-12-04 | AO-P1m | questions inbox and app feed: `questions.md`/`answers.md` per design and for the workspace, `ydoc ask --write`, `ydoc question`, `ydoc inbox` (done, reply), L-QA lints, `open <date>`, `ydoc index` JSON Lines (⚑AO131–AO135) | the new YDoc.Tests pass; on a copy of every design: three questions written, answered in the files with ok, words and a follow-up, `ydoc inbox` applies the ok and hands the rest over, the index parses |
| AO-P1o | built 2026-12-07 | AO-P1n, ⚑AO131 | the user's questions replace the inbox: `questions.md` entries written once a talk is concluded, `ydoc qa` add, revise, list, `question-tags.md`, L-QA-1–6, pattern candidates in `ydoc queue`, index fields; the agent's open questions become ⚑ rows | the new YDoc.Tests pass; the golden check passes; no `questions.md` in the old format is left |
| AO-P1r | planned | — | research track: whether decision models or small models can take choices the kit or the session now spends Opus rounds on; `experiments/r1-decision-models`, sibling session | findings and a recommendation per model in its build log, with cost and agreement with Opus measured |
| AO-P2 | planned | — | one `yhook` dispatcher with only the components kept (05 §1 as decided: H2 + `ybuild`/`ytest`, build lock, H4 with `if`, H5 warn, H6, H9, H12; `ycs`, `ydoc`, `ycard` and the owners as tools; no H10, H11, rule line or instruction block); generic dotnet kit and workspace kit as two plugins; H8; tested in YFex and Verion; marketplace entry; installed at user scope after the user's OK | a new session in any YFex repository lists the owners and builds through `ybuild`; a Verion session gets the generic kit only |
| AO-P3 | planned | — | two-week measurement against AO-P0 and 05 §2 | report in the log: API calls per session, context per call, cost per session |

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex.AgentTelemetry | used | baseline and measurements; never named to working agents (⚑AT22) | ⚑AO17 |
| docs/atlas (`yfexAtlas`) | used | holds the boundary map | ⚑AO2 |
| RoselYn.MCP | better placement | its useful parts move into `ycs` or stay as a semantic daemon | ⚑AO9 |
| agent-rules design | used | owners preload ⚑AR3's task skills once they exist; router weighed against ⚑AR7 | ⚑AO7, ⚑AO14 |
| YFex.Persistence | fits | `ycs` index cache, if it meets the startup budget | ⚑AO20 |
| YFex.Logging | fits later | tool log for `yhook` failures, as AgentTelemetry does, if it meets the 50 ms budget | — |
| YFex.Automation | fits later | its AI agents could call the same CLIs and cards | — |
| every other library in the infrastructure map | not used | subjects of the owners, not parts of the kit | — |

## Requests

| ⚑ | Owner | Owner ⚑ | Change | Breaking | Needed by |
|---|---|---|---|---|---|
| ⚑AO2 | docs/atlas, `C:\Dev\Scripts\yfexAtlas.cs` | — | an `agent` field per component, copied to `atlas.generated.json` | no | AO-P2 |
| ⚑AO9 | RoselYn.MCP | — | verdict per tool; syntax-only tools move to `ycs` | no (nothing configures it) | AO-P1a |
| ⚑AO18 | `YFex/docs/agent` rules | — | RoslynMcp tool names replaced by the tools AO-P1a keeps | no | AO-P2 |

# Agent rules: delivery and structure — Design

> **Status:** PROPOSED 2026-12-02, docs only. Decision prefix **⚑AR1–⚑AR12**, all pending.
> **Why:** measured on 2026-12-02 over 30 days of agent sessions, fewer than half of the code sessions open any rule file; the
> rules reach agents through a chain of pointers that loses about 40% of agents per hop. Skills reach more sessions, and briefs
> written by one session for another paraphrase the rules instead of pointing to them.
> **Scope:** how the ecosystem rules (`YFex/docs/agent/rules/*`, the `yfex-*` skills, the `AGENTS.md` files) are structured and
> delivered to agents. Not their content: no rule is added, removed or changed by this design.
> **Format:** this README follows the current design convention. A separate effort (2026-12-02) is defining a deterministic
> pattern for designs, decisions and task briefs as a global skill; ⚑AR12 converts this document once that pattern is agreed.

## 1. What the data says

Source: the agent read telemetry (developer tool, [agent-telemetry](../agent-telemetry/README.md)), YFex workspace, last 30 days
before 2026-12-02: 205 main sessions, 163 of them code sessions.

| Finding | Number |
|---|---|
| Code sessions that opened any file under `docs/agent/rules/` | 41% (67 of 163) |
| …started by another session's brief (94 of 163) | 38% |
| …started by the user (61 of 163) | 48% |
| Sessions reading each step of the chain | `AGENTS.md` auto-loaded in all; `00-start-here` 77; `all-projects` 44; `ecosystem-fit` 37; `infrastructure` 35 |
| Code sessions with no rule read that still read a skill | 71 of 96 |
| `yfex-csharp`: read as a file / loaded as a skill | 34 / 10 |
| Copies of the same YFex.UI skill | up to 3 (`YFex.UI/.agents/skills`, `YFex.UI/.claude/skills`, `~/.claude/skills`) |
| Briefs that mention rules (and still only 37% of those sessions read one) | 87 of 94 |
| Size of the rule files | 1–9 KB each, read whole (6–28% partial) |

Concrete briefs: `e2c7a9b1` restated "Rules: Tokens only. Fix bugs in the owner control…", `9498fda7` restated "User rules: no
magic strings; libraries domain-agnostic…", `8bde6e9f` said "rules in its AGENTS.md". Each child session trusted the summary.

**Diagnosis.** The rules are well written and small; the delivery is the problem:

1. **Pointer chains.** `AGENTS.md` → `00-start-here` → the matching rule file → `ecosystem-fit` → the map. Each hop is optional to
   an agent focused on its task, and about 40% of agents stop at each one.
2. **Briefs replace the source.** 58% of code sessions start from a brief another session wrote. The brief carries the rules the
   parent thought relevant, in the parent's words; the child has no reason to open the originals, and gets only that subset.
3. **Skills are used as documents.** Skills are the one channel that is always visible (Claude Code lists every skill's name and
   description in every session, and loads the body only when used), yet agents open `SKILL.md` by path, as a file.
4. **Topic changes inside a session.** Rules are read once, at the start, for the first task. When the user moves to another
   area, nothing prompts a second read (this design's own session edited C# in another repository without opening the rules).

## 2. Proposal

### 2.1 Three channels, each with one job

| Channel | Loaded | Cost | Holds |
|---|---|---|---|
| **Always-on list** in the workspace `AGENTS.md` (and each repo's `CLAUDE.md` → `AGENTS.md`) | every session, every turn | every line, every turn | at most 10 lines: the rules broken most often, each with its id (⚑AR2) |
| **Task skills** | name + description always; body when the task matches | ~100 tokens per skill always; body on demand | the rules for one kind of task, as one line per rule with an id (⚑AR3) |
| **Skill references** (files next to a skill) | only when the skill points to them for a case | on demand | the explanations, examples and tables now inside the rule files |

The pointer chain disappears: every rule lives in exactly one skill (or the always-on list), and every skill is one hop from the
task.

### 2.2 Task skills replacing the rule files (⚑AR3)

| Skill (proposed name) | Description triggers on | Replaces |
|---|---|---|
| `yfex-code` | writing or reviewing code in any YFex repository | `all-projects.md`, the classification in `00-start-here.md` |
| `yfex-library` | changing an infrastructure library | `infrastructure.md` |
| `yfex-domain` | changing a domain module or an app built on it | `domain.md` |
| `yfex-design` | designing a library, phase or feature; writing ⚑ decisions | `ecosystem-fit.md` (the infrastructure map becomes its reference file) |
| `yfex-build-test` | building, testing, publishing | `build-and-test.md` |
| `yfex-csharp`, `yfex-jobs`, `yfex-ui-*` | unchanged | — |

`00-start-here.md` shrinks to the always-on list plus the classification table, and stays as the human entry point.

### 2.3 Stable rule ids (⚑AR4)

Every rule line gets a short, stable id: `R-<AREA>-<nn>` (`R-CODE-07`, `R-LIB-03`, `R-UI-12`). An id never changes meaning; a
retired rule keeps its id as "retired". Ids let a brief, a review comment or a commit say *which* rule applies without
paraphrasing it, and let the telemetry count which rules an agent actually had in front of it (⚑AR9). The id style is aligned with
the design-pattern effort (short prefix + number, like ⚑ ids).

### 2.4 Briefs cite, they don't paraphrase (⚑AR5)

One always-on line: *"A brief for another session or subagent names the skills to load and the rule ids that apply; it never
restates a rule in its own words."* The child then loads the skill (cheap, exact) instead of trusting a summary.

### 2.5 One copy of each skill (⚑AR6)

Each skill lives once, in the repository that owns it (`YFex/docs/agent/skills/…`, `YFex.UI/.claude/skills/…`). The global copy
under `~/.claude/skills/` is a link to it, as `yfex-csharp` and `yfex-jobs` already are. The duplicated YFex.UI copies
(`.agents/skills` vs `.claude/skills` vs `~/.claude/skills`) are merged.

### 2.6 Re-entry on a topic change (⚑AR7)

Skills cover this by themselves: when the task changes, the new task's description matches another skill. The always-on list adds
one line: *"When the task moves to another repository or kind of work, load that task's skill before the first edit."*

### 2.7 Before / after for one session

Today, a brief-started YFex.UI session: auto-loads `YFex.UI/AGENTS.md` (18 KB) → follows the brief's paraphrase → reads
`yfex-ui-probe` → edits. The `all-projects` rules (identity strings, no field-path switches…) reach it only if the parent copied
them.

After: auto-loads the always-on list (≤10 lines, ids) → the brief says "load `yfex-code`, `yfex-ui-control`; applies R-CODE-07,
R-UI-12" → the skill bodies (one page each) are loaded → edits. Cost: about two skill bodies (~2–3k tokens) instead of the 18 KB
repo `AGENTS.md` plus whatever the agent chose to open.

**Cons.** Skills are a Claude Code feature: another agent runtime (YFex.Automation agents, other tools) would need to read the
same files by path (⚑AR10). Skill descriptions cost a little in every session. Moving text out of the rule files changes links
across the docs.

## 3. Measurement (⚑AR9)

Baseline above. After the switch, the same telemetry reports, two weeks later:

- code sessions that loaded at least one rule skill (target: most of them, whatever started the session);
- skill loads vs `SKILL.md` file reads;
- briefs that cite ids vs paraphrase rules;
- tokens of always-on text per session (must not grow past the list's budget).

## 4. Phases

| Phase | Content | Done when |
|---|---|---|
| **AR-P0** | Baseline (this README §1) | recorded 2026-12-02 |
| **AR-P1** | Rule ids on every rule line; the five task skills drafted from the rule files, explanations moved to references | every current rule maps to exactly one id and one skill |
| **AR-P2** | Always-on list in the workspace `AGENTS.md`; `00-start-here` reduced; repo `AGENTS.md` files point to skills, not to rule files | no `AGENTS.md` links to a rule file |
| **AR-P3** | One copy per skill (links), YFex.UI duplicates merged | each skill name resolves to one file |
| **AR-P4** | Two-week measurement against the baseline | report in this README |

## 5. Ecosystem fit

This design changes agent documentation only; no library code changes. Every library in the
[infrastructure map](../../agent/infrastructure-map.md):

| Library | Outcome | Role or reason | Decision |
|---|---|---|---|
| YFex.AgentTelemetry (developer tool) | **used** | measures the baseline and the result; must stay invisible to agents (⚑AT22), so no rule or skill names it | ⚑AR9 |
| YFex.Automation | **fits later** | its AI agent steps could load the same task skills as their instructions, instead of a second copy of the rules | ⚑AR10 |
| docs/atlas (`atlas.json`) | **used** | stays the ecosystem status source; `yfex-design` points to it | — |
| Design-pattern skill (2026-12-02 effort) | **better placement** for the document format | the format of this README, of ⚑ rows and of briefs belongs there | ⚑AR12 |
| YFex.Localization | **not a fit** | the "no magic strings" rule is referenced, not changed | — |
| YFex.UI | **used** | owns the `yfex-ui-*` skills that are deduplicated (AR-P3) | ⚑AR6 |
| YFex core, Persistence, Data, Backup, Tenancy, CustomLogic, Validation, Rules, Expressions, Studio, Xml, Documents, Reports, Barcodes, Interchange, Datasets, filter value types, Cqrs, Messaging, State, NavigatR, Mvvm, Authentication, Authorization, Capabilities, Search, Files, Web, Cryptography, Privacy, Logging, Actors, Audit, Time, Networking, Installations, Offline, Resilience, Orchestration, EventSourcing, Jobs, Cluster, Provisioning, Hosting, Notifications, Licensing, Installer, System, Profiling, Security, Devices | **not a fit** | each is a subject of the rules, not a part of how they are delivered | — |

## 6. Requests to other libraries

| Library | Change | Breaking | Decision | Phase that needs it |
|---|---|---|---|---|
| YFex.AgentTelemetry | report rule-skill loads vs `SKILL.md` file reads, and rule-id coverage per session (fits its planned AT-P3 expectation checks) | no | ⚑AR9 | AR-P4 |
| YFex.UI | merge the duplicated `yfex-ui-*` skill folders into one location | no (paths change) | ⚑AR6 | AR-P3 |

## 7. Decisions

| ⚑ | Topic | Proposal | Rejected alternatives | Where |
|---|---|---|---|---|
| **AR1** | Delivery model | three channels: always-on list, task skills, skill references (§2.1) | keep the pointer chain and reword it; load every rule file eagerly with `@` imports (every rule costs tokens on every turn) | §2.1 |
| **AR2** | Always-on list | at most 10 lines in the workspace `AGENTS.md`, chosen by how often a rule is broken; each line carries its id | no always-on text (briefs and subagents then start with nothing); a longer list (grows back into a rule file) | §2.1 |
| **AR3** | Task skills | five skills `yfex-code`, `yfex-library`, `yfex-domain`, `yfex-design`, `yfex-build-test` replace the rule files; explanations move to reference files | one big "yfex-rules" skill (loaded for every task, no saving); keep rule files and add skills that point to them (two sources) | §2.2 |
| **AR4** | Rule ids | `R-<AREA>-<nn>`, stable, retired ids kept | no ids (briefs keep paraphrasing); numbering by file position (breaks when files change) | §2.3 |
| **AR5** | Briefs | a brief names skills and rule ids, never restates a rule | let the parent paraphrase (today: the child gets a subset in other words) | §2.4 |
| **AR6** | Skill copies | one file per skill in its owning repo, global copies are links | keep copies in sync by hand (they already drifted) | §2.5 |
| **AR7** | Topic changes | rely on skill matching plus one always-on line to load the new task's skill before the first edit | a hook that injects rules on every prompt (costs tokens on every turn, also when the topic did not change) | §2.6 |
| **AR8** | `00-start-here.md` | keep it as the human entry point: classification table + the always-on list + the skill index | delete it (humans lose the overview); keep it as the agent entry point (the chain stays) | §2.2 |
| **AR9** | Measuring | two-week before/after with the telemetry reports in §3; the telemetry stays invisible to agents | no measurement (cannot tell whether the change helped) | §3, §6 |
| **AR10** | Other agent runtimes | skills stay plain markdown readable by path, so YFex.Automation agents can use the same files later | a second rule copy for Automation | §5 |
| **AR11** | Order | AR-P1 and AR-P2 together (rule ids + skills + always-on list), then AR-P3, then measure | switch skills first without ids (briefs cannot cite yet) | §4 |
| **AR12** | Document format | convert this README to the deterministic design pattern once that skill is agreed | keep this design in the old format | Status |

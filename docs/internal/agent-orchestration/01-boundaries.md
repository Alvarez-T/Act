# 01 — Agent boundaries

## 1. Principles

Agents are split the way a solution is split into projects: by what they decide, not one per repository.

1. **A boundary is a set of repositories whose designs are decided together**: shared ⚑ prefixes, design folders, threat
   model or runtime. Code size does not set it.
2. **Ownership is not access.** Every agent reads every repository. Only the owner edits it, designs for it, or answers what
   it intends ("is X planned", "which ⚑ governs Y", "is this the right way to use it").
3. **The owner's working set fits in about 25k tokens**: its card, its designs' Status lines and `## Now`, its open ⚑ rows.
   Its public API is read on demand (`ycs api`), because a full outline exceeds 25k for 9 of 10 owners (⚑AO59). It starts
   from a card (02 §3 `ycard`), not by reading folders.
4. **Hubs get a gatekeeper.** Core (31 consumers in the atlas), Tenancy (19), Cryptography (17) and Persistence (16) change
   only through their owner, which brings the consumer list (`00-start-here` §3).
5. **Domain never shares an owner with infrastructure** (`00-start-here` §2).
6. **A dependency cycle is a defect** for `yfex-architect` to track (Atlas F29), never a reason to merge two boundaries. The
   atlas reports one today: Cqrs ↔ Rules ↔ Messaging ↔ Authorization ↔ Installations.
7. **Apps, samples and tools belong to the owner of the highest library they use** (`00-start-here` §2).

## 2. Boundary agents

Ten owners (⚑AO1). The map lives as one `agent` field per atlas component (⚑AO2). Planned libraries are owned now, so their
open ⚑ rows have an owner before a repository exists (⚑AO19).

| Agent | Owns | Also designs (no repo yet) | Preloads | Why together |
|---|---|---|---|---|
| `yfex-kernel` | YFex core (`src/YFex`, Xml, UI.Abstractions, Diagnostics), Localization, Tenancy, Actors, Resilience, CustomLogic | filter value types | yfex-csharp | types every library names; highest fan-in; guards the dependency direction |
| `yfex-flow` | Validation, Expressions, Rules, Cqrs, Messaging, Orchestration, EventSourcing, Capabilities | Inference | yfex-csharp | the command and decision pipeline, and the cycle above |
| `yfex-data` | Persistence, Data (+DataMining), Backup, Search | Datasets, Interchange, Reports | yfex-csharp | storage, SQL, schemas, reads |
| `yfex-identity` | Authentication, Authorization, Privacy, Audit | — | yfex-csharp | who acts, what they may do, the durable record of it |
| `yfex-trust` | Cryptography, Installations, Licensing, Offline, Time, Security | — | yfex-csharp, android-testing, linux-testing | keys, machines, sites, trusted time: one threat model |
| `yfex-runtime` | Jobs, Logging, Profiling, System | Hosting, Cluster, Provisioning, Installer | yfex-csharp, yfex-jobs | what runs in the background, how it is observed and deployed |
| `yfex-edge` | Networking, Web, Notifications, Devices | Files, Barcodes | yfex-csharp, android-testing, linux-testing | talking to the outside: networks, HTTP APIs, people, hardware |
| `yfex-ui` | UI, NavigatR, Mvvm, State, Studio, Axamly, Moments | Documents | yfex-csharp, yfex-ui-control, yfex-ui-design | presentation, from state to pixels |
| `yfex-domain` | Domain, Fiscal, Payment, Farma, Finance, Marketplace | — | yfex-csharp, nfe-schema-sync | business modules |
| `yfex-tooling` | AgentTelemetry, LoggY, Brain, Automation, RoselYn.MCP, YFex.AgentKit, `C:\Dev\Scripts`, `YFex/docs/agent`, `YFex/docs/atlas` | — | yfex-csharp, cs-script-conventions | developer tools and the agent kit itself |

Moves from the atlas groups, each for decision cohesion: Expressions, EventSourcing and Capabilities join the pipeline
(`flow`); Time and Offline join `trust` (Offline's strongest edges go to Authorization 5 and Installations 4); Audit joins
`identity`; Networking, Devices, Web and Notifications form `edge`; Jobs leaves `flow` for `runtime`; State joins `ui` (Mvvm and
UI are its consumers); the developer tools leave `ui` for `tooling`.

Gaps the table above left, closed by ⚑AO51: YFex.Moments goes to `ui` (rule 7: its highest library is UI); the Inference
design to `flow`; `source-generators.md` and `web-tenancy-consolidation-plan.md` to `kernel`; the agent rules and the atlas
to `tooling`; `prefixes.md` to `yfex-architect`. Act and YFex-Website stay unowned.

Size (atlas lines of C#): kernel 33k, flow 84k, data 37k, identity 43k, trust 90k, runtime 46k, edge 61k, ui 197k, domain 24k,
tooling 18k. `ui` is not split (⚑AO58): its card fits, and its oversize is the 410 KB of untracked ⚑ rows in
`YFex.UI/docs/plans`, which the controls half would keep anyway. Migrate those plans' decisions to yfex-doc-format first,
then measure again.

Preloads: a plugin agent preloads user-level and plugin skills by name. `yfex-ui-control`, `yfex-ui-design` and
`nfe-schema-sync` are project skills of YFex.UI and YFex.Fiscal, so an owner called from another repository skips them
silently; they load only when the session runs in their repository, or once they move to user or plugin level.

## 3. Role agents

Cross-cutting, like aspects in a solution: they own no repository (⚑AO4).

| Agent | Job | Tools | Model / effort (⚑AO5) | Replaces |
|---|---|---|---|---|
| `yfex-architect` | placement and ecosystem fit: does it already exist, where does it go, which ⚑ rows and Requests to write. Returns proposals; writes nothing | read-only, `ycs`, `ycard`, `ydoc` | opus / high | every designing session reading `ecosystem-fit` (13.8 KB), the map (15.9 KB) and the atlas in full |
| `yfex-scout` | cross-repo lookup: where X is declared, used, implemented; returns `path:line` and signatures, at most 40 lines | read-only, `ycs`, Grep, Glob | sonnet / low | grep and sed chains in the caller's context |

## 4. Delegation ladder

Which mechanism for which need (⚑AO3). Lower rows cost more and need more reason.

| The caller needs | Do | Why |
|---|---|---|
| A fact: an API shape, where a type lives | read it yourself (`ycs`), or `yfex-scout` for a sweep | cheapest; owners are for intent |
| Intent: status, plans, the ⚑ that governs, "is this the right use" | the owner as a read-only subagent; answer ≤ 30 lines with ids | the owner's card and designs are its working set, not yours |
| A small change the current work needs: no public API change, ≤ 3 files | the owner as a subagent with edit tools; it returns a diff summary, the caller builds | the owner applies its repository's rules |
| A public API change or a new feature | a ⚑ row in the caller's `Requests` and an owner **session** with a brief (yfex-doc-format §6) | needs the user's decisions and its own log; outlives the turn |
| Placement, "does it already exist" | `yfex-architect` | ecosystem fit as a service |
| Gates | `ybuild` / `ytest` in the caller; no verifier agent (⚑AO4) | the condensed report is already small |

Measured premise (⚑AO70, 03 §5): on three real crossings the owner answered as well or better than a caller reading for
itself (better on T1), and cut the caller's context by 27–73%. The question costs 1.9–3.2× in total with opus owners, so
the owner's model is the next thing to measure; ⚑AO5 stays until then.

A subagent's `isolation: worktree` makes a worktree of the caller's repository, not the owner's, so owner subagents work in
the owner's checkout (main, per `00-start-here` §3). Parallel sessions keep using the workspace worktrees of `build-and-test`.

## 5. How owners are summoned

1. **Description.** Each description names its repositories and the questions it answers and ends with "Use proactively
   when …". Alone it is not enough: a sonnet caller with descriptions and the descriptive card summoned 0 owners in 3
   crossings, because grep reached each answer in 8–25 turns.
2. **Rule line at start** (02 §4 H1, ⚑AO71). The home card ends with an instruction: "before reading another boundary's
   designs or ⚑ rows, call its owner". With it, opus callers summoned the owner 3 of 3 times, against 1 of 3 without it
   (05 §3), at +$0.70 over three tasks for +1 rubric point. Off: owners are an explicit tool (⚑AO104).
3. **Prompt router** (02 §4 H9, ⚑AO14). When the prompt names another boundary's repository, one line naming the owner.
   Built and to be measured on; it skips subagent reports that re-enter as prompts (⚑AO74).
4. **Boundary guard** (02 §4 H5). An edit outside the home boundary returns the owner's name and a brief skeleton; warn
   first, deny after measurement (⚑AO13). Its deny blocked a subagent's write live.
5. **Card on start** (02 §4 H6). The owner starts with its card and its repositories' `AGENTS.md` paths, not the caller's
   `CLAUDE.md` (⚑AO7). Role agents get the map card, one line per owner (⚑AO54).

The read hint (02 §4 H11), a warning on the first read into another owner's designs, is built but off: it fired 0 times,
because callers with the rule line delegated first (⚑AO72).

Agent teams stay out for now: experimental, interactive sessions only, one team per session (⚑AO16).

## 6. Definition shape

```markdown
---
name: yfex-data
description: Owner of YFex.Persistence, YFex.Data, YFex.Backup, YFex.Search and the Datasets, Interchange and Reports
  designs. Use proactively when a task must know what these libraries intend, change one of them, or decide how a caller
  stores, queries, backs up or searches data.
model: opus
effort: high
skills: [yfex-csharp, yfex-doc-format]
memory: user
omitClaudeMd: true
---
<shared block, identical in every owner: role, ladder §4, answer shape, the Windows traps of ~/.claude/CLAUDE.md>
<boundary block: ≤ 15 lines that are true for this boundary only>
```

- In the plugin the agents are named `agentkit:yfex-<name>` (⚑AO50); hook matchers use the regex `^agentkit:yfex-`, and
  `ycard` strips the prefix.
- The body is stable, so repeated calls reuse the prompt cache; the card arrives after it through SubagentStart.
- `memory: user` keeps one memory per agent across repositories (`project` scope would split it per caller repository); it
  holds traps only and cites design ids, never states (⚑AO6).
- Plugin agents ignore `hooks`, `mcpServers`, `permissionMode` and `initialPrompt`; hooks live in the plugin's `hooks.json`.
- When ⚑AR3's task skills exist, owners preload them instead of the rule files: a brief then cannot drop a rule, because the
  definition loads it (agent-rules §1, finding 2).

## 7. Context and cache economics

- The cached prefix is system prompt and tool definitions, then `CLAUDE.md` and memory, then the conversation. Adding or
  removing tool definitions, switching model or effort, and compaction invalidate it; plugin agents, skills and hooks and
  edits to `CLAUDE.md` do not.
- A tool result stays in the conversation and is read again, at the cache-read price, on every later turn until compaction.
  Its real cost is about size × remaining turns: a 5 KB grep result on turn 10 of a 100-turn session is paid about 90 times.
  That is why output size matters more than per-call cost suggests, and why noisy work (builds, sweeps) belongs in subagents.
- Subagents start cold: system prompt, preloaded skills and card. Keep owner definitions stable so repeated calls hit the
  cache within its lifetime; prefer one owner call with the whole question over several small ones.
- Effort is set in the definition, never per call: switching it mid-session invalidates the cache.
- The 13 descriptions cost about 1.4k tokens in every session's cached prefix (70–130 each), and 210–820 tokens per
  invocation. Keep each description to one sentence of repositories and one of triggers. Outside YFex (Verion) they are
  pure cost, so AO-P2 ships them in the workspace kit only (03 §6.1).

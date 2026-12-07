# Agent read telemetry — Design

> Status: approved 2026-11-12 · prefix ⚑AT1–AT54 · open 0 · next AT-P3
> Kind: developer tool · Repos: YFex.AgentTelemetry · Origin: 2026-11-12, the user asked which skills, rules and docs agents read in `C:\Dev\YFex`, when and why

## Now

- next: AT-P3 — expectation checks (Rules, Rules.Dynamic), reports A5–A7, A12, A14–A17, `--where` (Expressions)

## Goal

Which skills, rules and docs do AI coding agents read in `C:\Dev\YFex`, when, for which question and for what purpose, how do
docs reads compare with code reads, in which workspace, which tools and MCP servers they use with which parameters, and what
that costs in tokens. A developer tool (`agentReads`, repo YFex.AgentTelemetry) ingests the Claude Code transcripts through
silent async hooks into a local SQLite store and answers with named reports, at no token cost to the agent and without
changing its answers.
Not: a library or a shipped telemetry signal (YFex.System / Profiling); nothing leaves the PC; agents are never told (⚑AT22).

## Files

| File | Answers |
|---|---|
| [08-question-and-how-it-runs.md](08-question-and-how-it-runs.md) | the question, the answer in one picture, why hooks and not a skill or tool, phase order, traps; read first, then 05 and 07 |
| [01-sources-and-token-cost.md](01-sources-and-token-cost.md) | how agents read today (numbers), options A hooks / B transcripts / C self-report, token cost and comparison; what else the transcripts carry (tool calls, MCP names, `usage`) |
| [02-events-classification-and-purpose.md](02-events-classification-and-purpose.md) | logical model (session, turn, tool call, access), workspace, repository and category rules, shell parsing, purpose levels, you vs the agent, what cannot be known |
| [03-privacy-storage-and-retention.md](03-privacy-storage-and-retention.md) | field classification, scrubbing, retention, nothing leaves the PC |
| [04-analysis-queries.md](04-analysis-queries.md) | SQL for the main reports |
| [05-tool-cli-and-libraries.md](05-tool-cli-and-libraries.md) | project, release path, config files, CLI, how Cqrs, Validation, Rules, Expressions, Data, Logging and Privacy are used; expectation checks; §5 tool, MCP and token metering |
| [06-sqlite-store.md](06-sqlite-store.md) | physical schema for analysis: fact + dimensions, indexes, roll-ups, FTS, concurrent hooks, schema versions |
| [07-analysis-catalogue.md](07-analysis-catalogue.md) | filters, measures and the 24 analyses (A18–A24 are tools, MCP, tokens, cost, failures, commands, estimates) |
| [09-decision-details.md](09-decision-details.md) | the full text of the decision rows too long for `decisions.md` |
| [decisions.md](decisions.md) | every ⚑AT decision |
| [log.md](log.md) | what was built, when, commits, tests |

## Phases

| Phase | State | Needs | Builds | Done when |
|---|---|---|---|---|
| AT-P1 | built 2026-11-12 | — | repo `YFex.AgentTelemetry`; store (Data schema module), transcript and shell parsers, classifier, initiators, scrubbing, `ingest --all`, `docs refresh`, reports A1–A4, A8–A11, A13, `sql`, `status`; publish to `YFEX_AGENT_TELEMETRY_HOME` | the 94 transcripts load; the 2026-11-12 review's rule-read counts ([§1](../../agent/ecosystem-fit-review-2026-11-12.md)) are reproduced by a report |
| AT-P2 | built 2026-11-12 | AT-P1 | async `Stop` / `SubagentStop` / `SessionEnd` hooks; lock-file writers; tool log + `status` errors; `forget`, `rebuild` | a new session appears in the store a turn later; the session's context shows no hook text; two sessions ending together both ingest |
| AT-P4 | built 2026-11-13 | AT-P2 | **workspaces** (⚑AT32–AT36): `workspaces.json`, `workspace` dimension on `session` and `file`, longest-root match, sessions outside every root kept as `(outside)`, `--workspace` filter, inventory and coverage per workspace, schema v3 + `rebuild` backfill, `agentReads workspace list/add/remove/rename` | two roots configured; a session in each appears with its own workspace; `report coverage --workspace YFex` matches today's numbers; no session is silently dropped |
| AT-P5 | built 2026-11-13 | AT-P4 | **tool, MCP and token metering** (⚑AT37–AT47), schema v4: **5a** `tool_call` fact + `tool` dimension (surface, MCP server, kind), the `tool_use_by_session` view and `rollup_tool_day` roll-up (⚑AT37), parameters in full (⚑AT39), failures and denials apart (⚑AT40), `access.tool_call_id`; **5b** `turn` table from the transcripts' `usage` records (input, output, cache write / read, thinking, service tier, model, effort), `token_source` reported vs estimated, proportional attribution of a turn's real tokens to its tool calls and reads, optional `prices.json` cost, roll-ups; reports A18–A24 | `report tools --last 30d` lists every tool and MCP server with calls, failures and tokens; `report tokens --by session` totals match the transcripts' own usage for five sessions; `report estimates` shows the estimate error against reported tokens |
| AT-P3 | planned | AT-P5 | expectation checks (Rules, Rules.Dynamic) and the remaining reports A5–A7, A12, A14–A17; `--where` (Expressions) | `check` reproduces by hand-checked verdicts on five sessions |

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex core (`YFex.Privacy` types) | used | names only: `DataSensitivity` levels label each stored field ([03 §1](03-privacy-storage-and-retention.md)) | ⚑AT15 |
| YFex core (`Money`) | fits | AT-P5: the optional cost estimate is money: core's money value type and currency, not a bare `decimal`, if the cost columns are kept | ⚑AT45 |
| YFex.Privacy | used; lacks two features | `TextScrubber.Default` scrubs prompts, titles and command lines; no built-in detector for a user-profile path, and none for a secret-looking **parameter value** (tool parameters and MCP arguments are new free text in AT-P5) | ⚑AT15, ⚑AT16, ⚑AT48 |
| **YFex.Cqrs** | used | CLI commands and reports as `ICommand` / `IQuery<T>` messages; a later UI or capability surface reuses them | ⚑AT24 |
| **YFex.Validation** | used | `[Validatable]` filters and config files (categories, expectations; AT-P4/AT-P5 add `workspaces.json`, `tools.json`, `prices.json`: unique workspace names, existing roots, known tool names, non-negative prices) | ⚑AT25, ⚑AT32, ⚑AT39, ⚑AT45 |
| **YFex.Rules** (+ `.Dynamic`, `.Data`) | used | expectation checks per session as verdicts; expectations editable without rebuild, stored in `reads.db` | ⚑AT26 |
| **YFex.Expressions** | used; lacks a feature | `--where` filters compiled against the row schema; no translation to SQL, so evaluation is in memory after the SQL prefilter | ⚑AT27, ⚑AT31 |
| **YFex.Data** + `YFex.Data.Sqlite` | used; may lack a feature | versioned schema modules, row mapping, `IBulkWriter`; FTS5 virtual tables and views may need plain SQL steps. AT-P4 = schema v3 (`workspace`), AT-P5 = schema v4 (`tool`, `tool_call`, `tool_param`, `turn`). No data migration for either: the columns are added empty and `rebuild` re-ingests (⚑AT36) | ⚑AT28, ⚑AT36 |
| YFex.Logging | used; lacks a feature | the tool's own log, not the store: hooks are silent, so failures go to a rolling log shown by `status`; its rolling file cannot be shared by several processes | ⚑AT29, ⚑AT17 |
| YFex.Actors | used | names only: `ActorKind.Agent` / `User` vocabulary | ⚑AT13 |
| Atlas (`docs/atlas`, `yfexAtlas`) | better placement | later: a "never read" view could live there; no UI for now (⚑AT18 deferred the view) | ⚑AT18 |
| YFex.LoggY | not used | not a fit: tail viewer for operation logs | ⚑AT17 |
| YFex.Capabilities | fits later | report queries as capabilities so an AI session can ask the store | ⚑AT30 |
| YFex.Persistence | not used | not a fit: app-state key-value store; the store is SQL through Data | — |
| YFex.Backup | not used | not a fit: the data folder is covered by the profile backup | — |
| YFex.Jobs | not used | not a fit: no periodic pass: hooks trigger ingest; manual `--all` sweep | ⚑AT19 |
| YFex.Hosting (design) | not used | not a fit: no background service | ⚑AT19 |
| YFex.Resilience | not used | not a fit: local I/O; SQLite busy timeout + writer lock file | — |
| YFex.Orchestration | not used | not a fit: single-step ingest | — |
| YFex.System / YFex.Profiling | not used | not a fit: consent-gated telemetry shipped to a server; here nothing leaves the PC | ⚑AT20 |
| YFex.Time | not used | not a fit: timestamps come from the transcripts | — |
| YFex.Cryptography | not used | not a fit: no encryption at rest | ⚑AT12 |
| YFex.Audit | not used | not a fit: no tamper-evidence needed | — |
| YFex.Messaging / NavigatR / State / Mvvm / UI | not used | not a fit: single process CLI, no UI | — |
| YFex.Authentication / Authorization | not used | not a fit: one local user; profile ACL | — |
| YFex.Search | not used | not a fit: prompt search is SQLite FTS5; FTS5 over commands and parameters (AT-P5) is the same SQLite index as prompts | — |
| YFex.Tenancy / CustomLogic | not used | not a fit: no tenants or scopes | — |
| YFex.Files / Web / Notifications | not used | not a fit: no remote stores, HTTP clients or messages to people | — |
| YFex.Networking / Installations / Offline / Devices | not used | not a fit: no network, identity or device concerns | — |
| YFex.Cluster / Provisioning (designs) | not used | not a fit: single PC | — |
| YFex.EventSourcing | not used | not a fit: rows are derived facts | — |
| YFex.Licensing / Installer | not used | not a fit: not a product; a token budget here is analysis after the fact, not an enforced quota (Licensing / Jobs quota) | ⚑AT47 |
| **YFex.Automation** | better placement | later: it owns AI agent steps, and its own agents call tools and spend tokens. Once AT-P5 exists, this tool-and-token model is the one an Automation run would report into (or read back for a budget), instead of each growing its own | ⚑AT49 |
| YFex.Security | not used | not a fit: not a security monitor | — |
| Outside: `Microsoft.Data.Sqlite` | used | through YFex.Data.Sqlite; already used by 16 YFex projects | ⚑AT5 |

## Requests

| ⚑ | Owner | Owner ⚑ | Change | Breaking | Needed by |
|---|---|---|---|---|---|
| ⚑AT16 | YFex.Privacy | — | built-in `TextScrubber` detector for local user-profile paths (`C:\Users\<name>`, `/home/<name>`), opt-in; also useful for Logging and support bundles (stop-gap: a custom `ITextDetector` in the tool) | no | AT-P1 |
| ⚑AT48 | YFex.Privacy | — | a detector for **secret-looking values by parameter name** (`token`, `password`, `secret`, `apiKey`, `authorization`, `connectionString`), so a key/value payload can be scrubbed by name as well as by value shape; also useful for Logging scopes and support bundles (stop-gap: the tool's own name list; now the only guard, since ⚑AT39 stores parameters in full) | no (additive) | AT-P5 |
| ⚑AT31 | YFex.Expressions (or YFex.Data) | — | translate a compiled expression over a flat row schema into a SQL `WHERE` with parameters, for a dialect (stop-gap: in-memory evaluation after the SQL prefilter; fine below ≈ 1 M rows) | no (additive) | AT-P3 |
| ⚑AT28 | YFex.Data | — | schema modules that can declare SQLite FTS5 virtual tables and views, or a documented plain-SQL step inside a module (stop-gap: plain SQL step) | no | AT-P1 |
| ⚑AT18 | Atlas (`yfexAtlas.cs`) | — | read `reads.db` when present and add an "Agent reads" view (deferred; later) | no | — |
| ⚑AT51 | YFex.Cqrs | — | publish AOT-clean: `CompiledMessagingRegistry` uses `MakeGenericMethod` (IL3050/IL2060, line 224) and `GetConstructors` on an unannotated type (IL2070, line 280); needed by a Native AOT release of `agentReads` (stop-gap: framework-dependent single file) | no | — |
| ⚑AT52 | YFex.Cqrs | — | `[NotNullWhen(true)]` on `CacheableQueryResult<T>.TryGetValue` / `QueueableResult<T>.TryGetValue`; nothing blocked (callers add `is null` checks) | no | — |
| ⚑AT53 | YFex.Logging | — | `RollingFileSink` usable by several processes at once (open with `FileShare.ReadWrite` and append per batch, or a `{pid}` path token); today a second process cannot open the file and its records are dropped with only a `SelfLog` line. Also useful for CLIs, hooks and any multi-process host writing one log; nothing blocked (stop-gap: `SharedFileSink` in the CLI opens the file per batch and retries) | no | — |
| ⚑AT54 | YFex.Data | — | a public way to keep a `YFexConnection` open across units of work (`KeepOpen` is internal; each `StartScopedTransaction` closes the connection, so per-connection pragmas are lost); nothing blocked (pragmas moved to the connection string; WAL is stored in the file) | no | — |

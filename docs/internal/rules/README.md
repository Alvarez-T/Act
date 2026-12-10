# YFex.Rules — Design

> Status: building 2026-09-30 · prefix ⚑RX1–RX43 · open 1 · next user
> Kind: infrastructure library · Repos: YFex, YFex.Rules, YFex.Cqrs, YFex.Messaging, YFex.Audit, YFex.State, YFex.Validation · Origin: 2026-12-09, split from the validation design (asked 2026-09-29 as one validation and rules foundation)

## Now

- waiting on user: ⚑RX43
- blocked: D-P6a by ⚑D45 (validation)
- blocked: RX-P8 by ⚑RX43
- todo: open rows about Rules live in the validation design: ⚑D39, ⚑D44, ⚑D45

## Goal

Business rule enforcement: YFex.Rules evaluates an immutable Situation, gathered before evaluation, purely and
synchronously into a Decision of directives (deny, warn, limit, grant, adjust, require approval), with typed decision tables
and parameters edited at run time in tiers under guardrails, runtime-authored rules (`YFex.Rules.Dynamic`), persisted
adjustments, fingerprints for client/server agreement, and explanations a UI, a thin client or an AI can show ("why?").
Shared foundation (layers, principles, pipeline stages, sale example, phase plan, ⚑D rows): [validation](../validation/README.md).
Not: shape validation (YFex.Validation); permissions (YFex.Authorization); the "why" view itself (YFex.UI why-component plan).

## Files

| File | Answers |
|---|---|
| [01-rules-engine.md](01-rules-engine.md) | Situation, rules, rule sets, stages, groups, directives, Decision, tiers, versions, fingerprint |
| [02-decision-tables-and-dynamic-rules.md](02-decision-tables-and-dynamic-rules.md) | typed decision tables, sources, runtime editing, parameters, `YFex.Rules.Dynamic` |
| [03-trace-and-explanation.md](03-trace-and-explanation.md) | fingerprint vs trace, persisted adjustments, trace levels, condition splitting, explanations |
| [04-explanations-for-ui.md](04-explanations-for-ui.md) | what Rules adds so a UI can explain a field: sources, lines, checklists, per-field query, what if, `ToWhy` |
| [05-explanations-phases-and-examples.md](05-explanations-phases-and-examples.md) | RX phases and tests, findings about the UI plan, before / after code, long ⚑RX texts |
| [06-explanations-usage.md](06-explanations-usage.md) | RX usage: rule sets, view models, server, handlers, thin clients, stored decisions, approvals |
| [decisions.md](decisions.md) | every ⚑RX decision (⚑D rows: [validation](../validation/decisions.md)) |
| [log.md](log.md) | what was built, when, commits, tests ([log-archive.md](log-archive.md): older entries) |

## Phases

| Phase | State | Needs | Builds | Done when |
|---|---|---|---|---|
| D-P4a | pushed 2026-12-09 | [D-P3](../validation/README.md) | engine, generator, Cqrs rules stages, `YFex.Rules.Admin` | [validation 13 §5](../validation/13-phases-and-acceptance.md) acceptance (4a) |
| D-P4b | pushed 2026-12-09 | D-P4a | runtime rule editing, SQL store, audit, what-if simulation, device cache | [validation 13 §5](../validation/13-phases-and-acceptance.md) acceptance (4b) |
| D-P6a | blocked 2026-12-09 by ⚑D45 | D-P4b, [⚑D45](../validation/decisions.md) | Fiscal migration to Rules and Validation | [validation 13 §7](../validation/13-phases-and-acceptance.md) acceptance (fiscal tests unchanged in behaviour) |
| D-P6b | pushed 2026-12-09 | D-P4b | `YFex.Rules.Dynamic` (JSON rules, arithmetic, functions) | [validation 13 §7](../validation/13-phases-and-acceptance.md) acceptance (dynamic rule explained like a code rule) |
| RX-P0 | pushed 2026-12-09 | D-P4b | limit and violation sources, typed rule handles | 05 §1.1 |
| RX-P1 | pushed 2026-12-09 | RX-P0 | explanation lines: groups, paths, tiers, relations, guardrails, `RuleText` | 05 §1.2 |
| RX-P2 | pushed 2026-12-09 | RX-P1 | condition checklists | 05 §1.3 |
| RX-P3 | pushed 2026-12-09 | RX-P2 | per-field explanations, static `affects`, lazy Full trace | 05 §1.4 |
| RX-P4 | pushed 2026-12-09 | RX-P3 | reason model, generated `IWhySource`, `WhyJson` | 05 §1.5 |
| RX-P5 | pushed 2026-12-09 | RX-P4 | what if | 05 §1.6 |
| RX-P6 | pushed 2026-12-09 | RX-P4 | rule as applied, audit refs, replay | 05 §1.7 |
| RX-P7 | pushed 2026-12-09 | RX-P4 | reasons on server rejections, thin-client explain and what-if | 05 §1.8 |
| RX-P8 | blocked 2026-12-09 by ⚑RX43 | D-P4b, [⚑D43](../validation/decisions.md), ⚑RX43, [FL-P1](../filters/README.md) | amount units kept through the running totals and every result; inputs in another unit refused (01 §6.1) | a `Money` rule set given USD inputs returns USD totals, line totals, outputs and adjustments; mixed USD / BRL inputs refused per ⚑RX43; golden BRL fingerprints unchanged; AOT smoke clean |

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex core | used | `RawValue`, `IRawValue`, `IAmount`, `Limits<T>`, `OptionSet` and the reason model `Reasons` | ⚑RX17 |
| YFex.Validation | used | violations, constraints, `IValidationSource`; its generator emits the per-field why source | ⚑RX25, ⚑RX42 |
| YFex.State | used | `[Observable]` decisions; same-value hook refreshes "why" | ⚑RX23, ⚑RX35 |
| YFex.Cqrs | used | rules stages, `IRuledCommandHandler`, rejection reasons, explain / what-if handlers, `ToAuditDecision` | ⚑RX30, ⚑RX32, ⚑RX38 |
| YFex.Messaging | used | `YFex.Rules.Admin` queries and commands, call culture, why reports over RPC | ⚑RX20, ⚑RX40 |
| YFex.Localization | used | titles and descriptions from language files; `RuleText` declared keys | ⚑RX7, ⚑RX24 |
| YFex.Expressions | used | operand programs and `ExprText` for dynamic rules | ⚑RX12 |
| YFex.Data | used | `SqlRuleStore` in `YFex.Rules.Data` | — |
| YFex.Persistence | used | device rule-data cache | ⚑RX22 |
| YFex.Authorization | used | edit tiers and approval permissions; denials produce their own reasons | ⚑RX29 |
| YFex.Licensing | fits | unavailable-module reasons through the Authorization availability hook | ⚑RX29 |
| YFex.Audit | used | applied rule refs inside the decision section | ⚑RX21, ⚑RX39 |
| YFex.Privacy | used | `[Sensitive]` actual values masked outside the UI | ⚑RX26 |
| YFex.Offline | used | signed rule data on devices; offline approvals | ⚑RX22 |
| YFex.Capabilities | used | JSON Schema of rule sets and rule specs; AI "why" | ⚑RX27 |
| YFex.Automation | fits | AI "why" answers from the same `WhyReport` JSON | ⚑RX27 |
| YFex.Brain | fits later | AI tool parameters from the same schemas | ⚑RX27 |
| YFex.Tenancy | not used | tier labels come from situation values and the app's catalog, never a Tenancy call inside Rules | ⚑RX28 |
| YFex.UI | used | renders `WhyReport`, `YRuleBreakdown`, table editor | ⚑RX17 |
| YFex.Studio | fits | Composer authors dynamic rules | — |
| YFex.Revisions | better placement | revision store and enactment of `YFex.Rules.Admin` move there when extracted | — |
| YFex.AgentTelemetry | fits | expectation checks evaluated with Rules and Rules.Dynamic | — |
| YFex.Fiscal | fits later | fiscal rules (`IRegraNFe`) on Rules | — |
| YFex.Filters | fits | rule guards and grants intersect with user filters | — |
| YFex.Time | not used | effective and business dates come from the situation | — |
| YFex.Logging | not used | explanations are user data, not logs | — |
| YFex.Actors, YFex.Authentication, YFex.Avalonia, YFex.Axamly, YFex.Backup, YFex.Barcodes, YFex.Changes, YFex.Cluster, YFex.Cryptography, YFex.CustomLogic, YFex.Datasets, YFex.Devices, YFex.Diagnostics, YFex.Documents, YFex.EventSourcing, YFex.Farma, YFex.Files, YFex.Finance, YFex.Geography, YFex.Hierarchies, YFex.Hosting, YFex.Installations, YFex.Installer, YFex.Interchange, YFex.Jobs, YFex.LoggY, YFex.Mvvm, YFex.NavigatR, YFex.Networking, YFex.Notifications, YFex.Orchestration, YFex.Payment, YFex.Profiling, YFex.Provisioning, YFex.Reports, YFex.Resilience, YFex.Search, YFex.Security, YFex.Spatial, YFex.System, YFex.Web, YFex.Xml | not used | no rule data flows through them; they evaluate rules like any app | — |

## Requests

None.

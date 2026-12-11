# YFex.Validation — Design

> Status: building 2026-09-29 · prefix ⚑D1–D45 · open 4 · next D-P5
> Kind: infrastructure library · Repos: YFex, YFex.Validation, YFex.State, YFex.Cqrs, YFex.Messaging, YFex.UI · Origin: 2026-09-29, the user asked for one validation and rules foundation for UI and server

## Now

- next: D-P5 — Avalonia: constraint targets, `{y:Field}`, `YRuleBreakdown`, `YDecisionTableEditor`, approval flow
- waiting on user: ⚑D39–D41, ⚑D44
- blocked: D-P8 by FL-P4 (filters)
- todo: atlas F50 — move the Validation generator's per-keystroke `Task.Delay` debounce onto `TimeProvider`

## Goal

Shape validation for the ecosystem: YFex.Validation is generated, pure and synchronous, runs the same checks on client and
server, and reaches controls through one channel (`IValidationSource`) together with the limits rules produce. It replaced
four unrelated validation result types and the unused seed in YFex.State, AOT-ready, reflection-free and
allocation-conscious (15 §1, 15 §2). This design also keeps the shared foundation of both libraries: layers and principles,
the Cqrs pipeline stages, the sale example, the phase plan 13 and ⚑D1–D45, Rules-only rows included.
Not: business rule enforcement, decision tables and explanations (the [rules design](../rules/README.md)); domain
invariants of an aggregate (the domain model or handler); debounce and timing (YFex.State, ⚑D16).

## Files

| File | Answers |
|---|---|
| [01-current-state-and-migration.md](01-current-state-and-migration.md) | what existed before, D-P0 bugs, old → new map, Fiscal/Xml/Cqrs migration |
| [02-validation-core.md](02-validation-core.md) | `YFex.Validation` runtime types: violations, paths, writer, results, rule contracts, constraints, attributes, built-ins |
| [03-validation-generator.md](03-validation-generator.md) | what the Validation generator reads and emits, fluent parsing, diagnostics, coordination with the State generator |
| [07-state-integration.md](07-state-integration.md) | YFex.State bag, rules on view models, `[ValidatesAs]`, timing, `ApplyServer`, decisions in view models |
| [08-ui-avalonia.md](08-ui-avalonia.md) | D-P5: constraint projection, `YValidation`, error presenter, `YRuleBreakdown`, table editor, approval flow |
| [09-cqrs-messaging.md](09-cqrs-messaging.md) | pipeline stages 1–4, fluent configuration, wire format, rules stage, approvals, queries, offline fingerprints |
| [10-messages-localization.md](10-messages-localization.md) | message catalog layers and field display names |
| [11-performance-aot-and-pitfalls.md](11-performance-aot-and-pitfalls.md) | AOT and performance checklist, pitfalls and trade-offs, reference libraries |
| [12-workflow-example-sale.md](12-workflow-example-sale.md) | end-to-end POS sale from contracts to tests (Validation and Rules) |
| [13-phases-and-acceptance.md](13-phases-and-acceptance.md) | what each D phase builds, loads and must prove (Rules phases included) |
| [15-overview.md](15-overview.md) | why this exists, layers and principles, projects, what lives in YFex core, hard constraints, glossary, long ⚑D texts |
| [decisions.md](decisions.md) | every ⚑D decision (Validation and Rules) |
| [log.md](log.md) | what was built, when, commits, tests ([log-archive.md](log-archive.md): older entries) |

## Phases

| Phase | State | Needs | Builds | Done when |
|---|---|---|---|---|
| D-P0 | pushed 2026-12-09 | — | fix the YFex.State validation bugs | 13 §1 acceptance |
| D-P1 | pushed 2026-12-09 | D-P0 | YFex.Validation core, generator, testing, AOT smoke | 13 §2 acceptance |
| D-P2 | pushed 2026-12-09 | D-P1 | YFex.State validation moved onto YFex.Validation | 13 §3 acceptance |
| D-P3 | pushed 2026-12-09 | D-P2 | YFex.Cqrs and YFex.Messaging pipeline, typed errors over RPC | 13 §4 acceptance |
| D-P5 | planned | [D-P4b](../rules/README.md) | Avalonia: constraint targets, `{y:Field}`, `YRuleBreakdown`, `YDecisionTableEditor`, approval flow (the `YValidation` part was built by forms ⚑FM33) | 13 §6 acceptance |
| D-P6c | pushed 2026-12-09 | [D-P4b](../rules/README.md) | AI schema export of validatable types, situations, rule sets, rule specs | JSON Schema tests green |
| D-P7 | planned | [FL-P1](../filters/README.md), ⚑D42 | filter-typed members validated by type, `filter.*` codes and built-in messages, verbs `MaxSpan`, `MaxCount`, `MinTextLength` and `Required` on filter members; built by filters FL-P4 step 6 ([filters 07 §4](../filters/07-phases-and-acceptance.md)) | generator and run-time tests per code and verb |
| D-P8 | blocked 2026-12-09 by FL-P4 | D-P7, [FL-P4](../filters/README.md) | `JsonSchemaWriter` asks each filter type for its schema (⚑D42); built by filters FL-P5b | schemas of filter members validated against samples |

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex core | used | base types (`RawValue`, `FieldPath`, `Limits<T>`, `OptionSet`, catalog contracts) | ⚑D20 |
| YFex.Rules | used | builds on violations and constraints; rule limits reach controls through `IValidationSource` ([rules design](../rules/README.md)) | ⚑D1 |
| YFex.State | used | validation bag, generator hooks, debounce | ⚑D2, ⚑D16, ⚑D22 |
| YFex.Mvvm | used | INDEI on `MvvmStateObject` | ⚑D2 |
| YFex.Cqrs | used | fluent `.Validation`, pipeline stages, opt-in handlers | ⚑D14, ⚑D24, ⚑D28 |
| YFex.Messaging | used | validating invoker, typed errors over RPC, call context | ⚑D25, ⚑D26, ⚑D29, ⚑D30 |
| YFex.Localization | used | module catalogs and built-in messages | ⚑D13 |
| YFex.Capabilities | used | JSON Schema of validatable types for AI tools | — |
| YFex.Brain | fits later | AI tool parameters from the same schemas | — |
| YFex.Filters | lacks filter-member validation | filter value types validated by type, cost-guard verbs, schemas | ⚑D42 |
| YFex.UI | lacks a public package | renders constraints and violations; may reference only a `.Public` package | ⚑D40, ⚑D41 |
| YFex.Avalonia | fits | D-P5 controls | ⚑D19 |
| YFex.Fiscal | fits later | `ResultadoValidacao` facade | ⚑D4, ⚑D45 |
| YFex.Xml | fits later | `XsdValidation.ToViolation` | ⚑D4 |
| YFex.Privacy | fits | `[Sensitive]` values masked in messages outside the UI | — |
| YFex.Time | not used | timing lives in YFex.State | ⚑D16 |
| YFex.Actors, YFex.AgentTelemetry, YFex.Audit, YFex.Authentication, YFex.Authorization, YFex.Automation, YFex.Axamly, YFex.Backup, YFex.Barcodes, YFex.Changes, YFex.Cluster, YFex.Cryptography, YFex.CustomLogic, YFex.Data, YFex.Datasets, YFex.Devices, YFex.Diagnostics, YFex.Documents, YFex.EventSourcing, YFex.Expressions, YFex.Farma, YFex.Files, YFex.Finance, YFex.Geography, YFex.Hierarchies, YFex.Hosting, YFex.Installations, YFex.Installer, YFex.Interchange, YFex.Jobs, YFex.Licensing, YFex.LoggY, YFex.Logging, YFex.NavigatR, YFex.Networking, YFex.Notifications, YFex.Offline, YFex.Orchestration, YFex.Payment, YFex.Persistence, YFex.Profiling, YFex.Provisioning, YFex.Reports, YFex.Resilience, YFex.Revisions, YFex.Search, YFex.Security, YFex.Spatial, YFex.Studio, YFex.System, YFex.Tenancy, YFex.Web | not used | no validation data flows through them; they consume Validation like any app (Rules' uses of several are in the rules design) | — |

## Requests

None.

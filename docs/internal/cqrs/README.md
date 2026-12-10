# CQRS — commands, queries and the dispatch pipeline — Design

> Status: building 2026-06-03 · prefix ⚑CQS1–CQS3 · open 2 · next user
> Kind: infrastructure · Repos: YFex.Cqrs · Origin: 2026-06-03, the internals reference written with the library

## Now

- incoming: ⚑CQS1 ← ⚑CF9
- incoming: ⚑CQS2 ← ⚑DT33

## Goal

`YFex.Cqrs` holds the command and query contracts, the fluent per-message configuration, and the dispatch pipeline that
runs every message through validation, authorization, rules and resilience stages, with compensation, tenancy and
FluentValidation adapters and a source generator and analyzer. Configuration is compiled once at startup into frozen,
type-erased policy records, so dispatch does no reflection, and the generator writes call helpers, registration and RPC
contracts so the AOT path needs no `Expression.Compile()`. Domain projects use it for every cross-module call.
Not: the event bus, offline outbox and RPC transport, which are `YFex.Messaging`; sagas, which are `YFex.Orchestration`; the
policies themselves, which are `YFex.Resilience`.

## Files

| File | Answers |
|---|---|
| [01-internals.md](01-internals.md) | registry build (collect, expand groups, compile); policy records; resilience wiring; registration metadata; generator pipelines A–C; analyzers; `EquatableArray<T>` |
| [02-requests.md](02-requests.md) | what other designs asked Cqrs to add, in full |
| [decisions.md](decisions.md) | every ⚑CQS decision |
| [log.md](log.md) | how the design came about, what was built, when |

## Phases

None.

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex core | used | contracts and value types the messages and results use | — |
| YFex.Validation | used | shape rules through `ValidationSlot<T>`, context rules compiled into one `MessageValidator<T>` (01 §1.3) | — |
| YFex.Rules | used | the rules stage of the pipeline | — |
| YFex.Authorization | used | `YFex.Authorization.Public`; authorizers fused into one predicate (01 §1.3) | — |
| YFex.Resilience | used | builder verbs folded into one `ResilienceSpec` per command (01 §3) | — |
| YFex.Localization | used | referenced with its generator | — |
| YFex.Audit | used | referenced through `YFex.Audit.Public` | — |
| YFex.Tenancy | used | `YFex.Cqrs.Tenancy` adapter | — |
| YFex.Persistence | used | `YFex.Cqrs.Compensation` | — |
| YFex.Messaging | used | `LocalDispatcher` derives from `CqrsDispatcher`; generator pipeline C writes its Fusion RPC contracts (01 §5.3) | — |
| YFex.Orchestration | used | saga steps reuse `ReverseSpec` and `ReverseExecutor` (01 §3) | — |
| YFex.Capabilities, YFex.CustomLogic, YFex.EventSourcing, YFex.Jobs, YFex.Offline, YFex.AgentTelemetry | used | build on the contracts and the dispatcher | — |
| YFex.Unions (core generator) | fits | `Result`, `Result<T>`, `QueueableResult`, `CacheableQueryResult`, `Error`, `MessageOutcome` are hand-written unions | [⚑UN7](../unions/decisions.md) |
| YFex.Changes (core) | fits | `IChangesQuery<T>` and `Follow` | ⚑CQS1 |
| YFex.Datasets | fits | runs queries as the caller from a handler serving a remote call | ⚑CQS2 |
| YFex.Filters | fits | filter parameters, access filters, cache keys, filtered sources | ⚑CQS3 |
| YFex.Actors, YFex.Authentication, YFex.Backup, YFex.Cryptography, YFex.Data, YFex.Devices, YFex.Expressions, YFex.Installations, YFex.Licensing, YFex.Logging, YFex.Networking, YFex.Notifications, YFex.Privacy, YFex.Profiling, YFex.Search, YFex.Security, YFex.State, YFex.System, YFex.Time, YFex.Xml | not used | no reference either way today | — |
| YFex.Mvvm, YFex.NavigatR, YFex.UI, YFex.Web, YFex.Automation, YFex.Axamly, YFex.Brain, YFex.Studio | not used | no reference either way today | — |
| Documents, Reports, Barcodes, Interchange, Files, Cluster, Provisioning, Hosting, Installer, Geography, Hierarchies, Revisions (designs) | not used | may dispatch commands and queries when built | — |

## Requests

None.

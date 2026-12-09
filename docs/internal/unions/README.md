# Unions — generated non-boxing unions for the whole ecosystem — Design

> Status: building 2026-12-04 · prefix ⚑UN1–UN21 · open 1 · next user
> Kind: infrastructure · Repos: YFex · Origin: 2026-12-04, the filters design needed unions whose default is a real case, and the user chose a generator for the whole ecosystem

## Now

- waiting on user: ⚑UN21
- incoming: ⚑UN1 ← ⚑FL70
- incoming: ⚑UN19 ← ⚑FL104

## Goal

One line declares a union and a generator writes it: `public readonly partial struct Verdict : IUnionCases<Allowed,
Denied>;`. The generated union stores each case without boxing, has the `default` its author chose (no case, or a real
default case with `IUnionCasesWithDefault<D, …>`), and gets equality, `ToString` and JSON. An analyzer makes a switch
handle "no case", which C# does not ask for. It replaces about 30 hand-written `[Union]` structs and is the base that
libraries extend, filters first (`IFilterUnion<A, B>`).
Not: a replacement for C# `union` declarations, which stay for results with record cases (01 §7); a JSON engine (that is
System.Text.Json's own union support, 01 §5).

## Files

| File | Answers |
|---|---|
| [01-generated-unions.md](01-generated-unions.md) | why; what you write; what is generated; the two `default` policies and the analyzer; JSON; library members; which unions move; what other generators see |
| [decisions.md](decisions.md) | every ⚑UN decision |
| [log.md](log.md) | how the design came about, what was built, when |

## Phases

| Phase | State | Needs | Builds | Done when |
|---|---|---|---|---|
| UN-P1 | built 2026-12-04 | — | core markers `IUnionCases<…>`, `IUnionCasesWithDefault<D, …>`, `DefaultCaseClassifier<D>`; `YFex.Unions.Generator` (shape, equality, `ToString`, JSON attribute) and YFU0001–YFU0005; core references it | generator snapshot and diagnostic tests; a generated union and a hand-written twin behave the same (switch, `is`, CS8509, equality, JSON round trip); 0 B per construction and match; JSON by reflection and through `GeneratedUnions` in a source-generated context, Native AOT with 0 warnings |
| UN-P2 | built 2026-12-04 | — | core `UnionJsonClassifierAttribute`, YFU0007 (⚑UN14, ⚑UN15); core's `Rate` moved (⚑UN17). Filters' `DateFilter`, `InstantFilter`, `IFilterUnion` come in filters FL-P1/FL-P2, other unions when touched (⚑UN7) | each moved type keeps its tests green; no hand-written `[Union]` left in core |
| UN-P3 | built 2026-12-08 | ⚑UN19 | core `UnionCaseJsonAttribute`, `UnionJsonBare`, `UnionJsonNamesAttribute`, `UnionJsonNameAttribute`; the classifier written from case shapes and the `[UnionJsonNames]` writer; YFU0008, YFU0009 (01 §6.1) | snapshot and diagnostic tests; filter unions read every case by reflection and through `GeneratedUnions` |

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex core | used | markers, `DefaultCaseClassifier<D>`, the generator project; `Rate` moves | ⚑UN2 |
| filters (core types, `YFex.Filters`) | used | `IFilterUnion<A, B>` on `IUnionCasesWithDefault<NoFilter, …>`; `YFex.Filters.Generator` adds filter members | ⚑UN6 |
| YFex.Cqrs | fits | `Result`, `Result<T>`, `QueueableResult`, `CacheableQueryResult`, `Error`, `MessageOutcome` are hand-written unions | ⚑UN7 |
| YFex.Rules | fits | `Verdict`, `Adjustments`, `Directive`, `RuleData`, `Trace` | ⚑UN7 |
| YFex.Authorization | fits | `AuthorizationVerdict` (fail-closed: `IUnionCases`), `Requirement` | ⚑UN7 |
| YFex.Authentication | fits | `HotResults` (4 unions); its C# `union` results stay | ⚑UN7 |
| YFex.Capabilities | fits | `ActionGate`, the Cqrs invoker's union | ⚑UN7 |
| YFex.Cryptography | fits | `OpenResult`; its C# `union` checks stay | ⚑UN7 |
| YFex.Persistence | fits | `CacheValue<T>`, `CacheResult<T>` | ⚑UN7 |
| YFex.State | fits | `FieldState` (`IUnionCasesWithDefault<Pristine, …>`) | ⚑UN7 |
| YFex.Validation | fits | the union in `Validator.cs` | ⚑UN7 |
| YFex.Domain | fits | `CpfCnpj`, `PartyName` | ⚑UN7 |
| YFex.Installations, YFex.Licensing, YFex.Notifications, YFex.Profiling, YFex.Security, YFex.System | not used | C# `union` result declarations only; they stay | — |
| YFex.Data, YFex.Backup, YFex.Tenancy, YFex.CustomLogic, YFex.Expressions, YFex.Localization, YFex.Xml | not used | no unions today; may declare one when needed | — |
| YFex.Messaging, YFex.NavigatR, YFex.Mvvm, YFex.UI, YFex.Search, YFex.Web, YFex.Privacy, YFex.Logging, YFex.Actors, YFex.Audit, YFex.Time, YFex.Networking, YFex.Offline, YFex.Resilience, YFex.Orchestration, YFex.EventSourcing, YFex.Jobs, YFex.Automation, YFex.Devices | not used | no unions today; may declare one when needed | — |
| YFex.Studio, Documents, Reports, Barcodes, Interchange, Datasets, Files, Cluster, Provisioning, Hosting, Installer (designs) | not used | may declare unions when built | — |

## Requests

None.

# YFex.Tenancy + YFex.CustomLogic — Design

> Status: building 2026-09-23 · prefix ⚑CU1–CU5, ⚑CI1–CI6 · open 2 · next CI-P0
> Kind: infrastructure library · Repos: YFex.Tenancy, YFex.CustomLogic · Origin: 2026-09-23, per-scope custom behaviour and UI without copying components

## Now

- next: CI-P0 — scope providers for every host
- waiting on user: ⚑CU2, ⚑CU4
- blocked: CU-P3b by ⚑CU2
- todo: ecosystem fit rows for the libraries the design does not name; inbound links to the old file names in other designs

## Goal

Let a user, tenant or organization (any scope level the app defines) get custom behaviour or a custom UI for a feature that
fits neither the default handler nor a Strategy, without copying the component and without core code naming a tenant.
YFex.Tenancy owns identity: ordered scope rungs, the ambient `IScopeContext`, `ScopeOverride` and key partitioning.
YFex.CustomLogic owns the override engine: `[CustomLogic<TScope>]`, the generator, the frozen registry and the CQRS hook.
NavigatR, Avalonia, Capabilities and the storage bridges read the same scope; every other library is sorted into
behavioral override, data isolation or scope provider (02 §0), all optional.
Not: discovering the tenant of a request ([web-tenancy-consolidation](../web-tenancy-consolidation/README.md)); registering
tenants, lifecycle and regions ([tenancy](../tenancy/README.md), which extends the YFex.Tenancy built here); bulk per-user variants (data).

## Files

| File | Answers |
|---|---|
| [01-design.md](01-design.md) | principles, layering, scope model, override seam, attribute, registry, generator, analyzers, NavigatR overlay, Avalonia grains, resolution rules, built layout |
| [02-integration.md](02-integration.md) | the three kinds of integration, verdict per library, Capabilities scope dimension, Web (withdrawn), EventSourcing, Kind-B backlog |
| [03-implicit-tenancy-and-data.md](03-implicit-tenancy-and-data.md) | ambient-by-default tenancy (`ScopeOverride`, partitioner, one config point), YFex.Data modes and RLS bridge, optionality audit |
| [04-ecosystem-review.md](04-ecosystem-review.md) | Cqrs, EventSourcing and Jobs re-evaluated; sweep of every library; findings by severity |
| [decisions.md](decisions.md) | every ⚑CU and ⚑CI decision |
| [log.md](log.md) | what was built, when, tests, the 2026-09-28 fix log |

## Phases

| Phase | State | Needs | Builds | Done when |
|---|---|---|---|---|
| CU-P0 | pushed 2026-12-04 | — | `YFex.Tenancy`: `ScopeKey`, `ScopeValue`, `ScopeIdentity`, `IScopeContext`, `AsyncLocalScopeContext`, `ScopeValueInterner`, `AddYFexTenancy` | builds AoT-clean |
| CU-P1 | pushed 2026-12-04 | CU-P0 | `YFex.CustomLogic` seam, `[CustomLogic]`, frozen registry, generator with YFCUST001–004, CQRS hook and `YFex.CustomLogic.Cqrs` bridge | `YFex.CustomLogic.Tests` green: precedence, fallback, no match, fallthrough, unknown value |
| CU-P2 | pushed 2026-12-04 | CU-P1 | NavigatR scoped route overlay (`RegisterFor`, scope-aware `ResolveViewModel`), optional `IScopeContext` in `Navigator` | `YFex.NavigatR.Tenancy.Tests` green |
| CU-P3a | pushed 2026-12-04 | CU-P1 | `MutableScopeContext`, `CustomLogicRegistry.Apply` composition, `ViewLocator.RegisterFor` page swap | composition tests green; `YFex.Avalonia` builds |
| CU-P3b | blocked 2026-12-04 by ⚑CU2 | CU-P3a, ⚑CU2 | `SlotHost` control and base-page `OnApplyTemplate` hook calling `registry.Apply`, theme merge helper (01 §5), headless view-swap test | headless UI test passes |
| CI-P0 | planned | [WT-P2](../web-tenancy-consolidation/README.md) | scope providers: Web `HttpScopeContext`, Authorization `ClaimsPrincipal → ScopeIdentity` helper (02 §6) | every host yields a real `IScopeContext` |
| CI-P1 | pushed 2026-12-04 | CU-P1 | Capabilities scope dimension: scoped descriptors, base and overlay, `DescribeFor`/`SearchFor`/`AuthzFor` (02 §2) | Capabilities tests green |
| CI-P2a | pushed 2026-12-04 | CU-P0 | `ScopeOverride`, `EffectiveIdentity()`, `IScopePartitioner`, fluent `AddYFexTenancy(t => …)` (03 §8) | `YFex.Tenancy.Tests` green |
| CI-P2b | pushed 2026-12-04 | CI-P2a | `YFex.Persistence.Tenancy` decorators, `IsolatePersistence()` | `YFex.Persistence.Tenancy.Tests` green |
| CI-P2c | building 2026-09-28 | CI-P2a | `YFex.Cqrs.Tenancy` (04 §11), then Messaging.Rpc: no global key for a null scope, `_pendingCount` per scope | Cqrs.Tenancy tests green; both Rpc follow-ups fixed |
| CI-P2d | building 2026-09-28 | CI-P2a | EventSourcing isolation test, Marten tenant sessions (04 §11), saga store, consent | two tenants' `order-1042` stay apart; Marten run-tested on Postgres |
| CI-P2e | pushed 2026-12-04 | CI-P2a | Jobs on `YFex.Tenancy` directly (04 §11, ⚑CI6) | Jobs tests green |
| CI-P3 | planned | CU-P1 | `IQueryCustomLogic` symmetric to commands; scope-aware `ISearchProvider` selection | a query override test passes |
| CI-P4 | planned | CU-P1 | scope-aware saga definition selection, per-tenant resilience, scoped event subscribers | each has a test |
| CI-P5a | pushed 2026-12-04 | CI-P2a | YFex.Data connection routing per tenant, generator-declared levels, DI (03 §9) | `YFex.Data.Tenancy.Tests` green against per-tenant SQLite files |
| CI-P5b | dropped 2026-09-28 | — | shared-DB tenant column helpers (superseded by RLS `Application` mode) | — |
| CI-P5c | pushed 2026-12-04 | CI-P2a | RLS adapter `TenancyRowSecurityContext`, `t.IsolateData(…)` (03 §9) | `YFex.Data.Tenancy.Tests` green on real SQLite |

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex.Cqrs | used | command override hook in `LocalDispatcher`; query cache scoped through `YFex.Cqrs.Tenancy` | ⚑CI3 |
| YFex.Messaging | used | Rpc hosts the command hook; event audience by scope; outbox and sync partitions | ⚑CI3 |
| YFex.NavigatR | used | scoped route overlay | ⚑CU3 |
| YFex.UI | used | `YFex.Avalonia` view locator swap and composition | ⚑CU2 |
| YFex.Capabilities | used | scope dimension of the manifest | ⚑CI1 |
| YFex.Web | used | scope provider `HttpScopeContext` over the resolved tenant | ⚑CI4 |
| YFex.Persistence | used | `YFex.Persistence.Tenancy` partitions stores and caches | ⚑CI3 |
| YFex.Data | used | `YFex.Data.Tenancy`: RLS adapter and tenant connection routing | ⚑CI3 |
| YFex.EventSourcing | used | in-house store isolated by Persistence; Marten tenant sessions | ⚑CI2 |
| YFex.Jobs | used | job scope is `ScopeIdentity` (`[ScopedTo<TScope>]`) | ⚑CI6 |
| YFex.Orchestration | used | saga timeouts keep the scheduling flow's scope | ⚑CI3 |
| YFex.Resilience | used | `PerScope()` breaker and limiter state | — |
| YFex.Authorization | used | `IScopedPermissionProvider`, scope source from the principal | ⚑CI5 |
| YFex.Search | fits later | scope-aware provider selection (CI-P3) | — |
| YFex.Actors | used | `TenancyPath` grammar shared with `ScopeIdentity` | — |

## Requests

None.

# 04 — Re-evaluation and ecosystem sweep (2026-09-28)

## 11. Cqrs, EventSourcing, Jobs — re-evaluation incl. source generation (2026-09-28)

Re-checked against the code after CI-P2a/CI-P2b/CI-P5a–CI-P5c landed. **Headline: none of the three needs a
source-generator change to be tenant-correct.** Since CI-P2b, anything stored through `IKeyValueStore` / `ICache`
is already partitioned once `IsolatePersistence()` is on. The gaps that remain are at **runtime seams**, and
§8.1 already puts the implicit behaviour there.

| Library | Already isolated by CI-P2b? | Real gap | Generator change? |
|---|---|---|---|
| **YFex.Cqrs** (query cache) | ✅ yes, wholesale, if `IsolatePersistence(o => o.IsolateCache = true)`: `LocalDispatcher`/`FusionMessageBus` write through the decorated `ICache` (tags partitioned too) | `ICacheScopeContext` has **no implementation anywhere**, so `ScopedByUser()`/`ScopedByTenant(..)`/`ScopedBySession()` quietly produce **global** keys (`QueryCacheKey.ResolveScope` → null) | **No.** Cache scope is runtime fluent config (`QueryConfigurationBuilder`); `CQRSGenerator` only reads `ICacheable` |
| **YFex.Cqrs** (compensation journal) | ✅ `StorageBackedCommandJournal` is on `IKeyValueStore` | none | No |
| **YFex.Messaging.Rpc** (outbox, failure log) | ✅ `StorageBackedOutbox` / `StorageBackedSyncFailureLog` are on `IKeyValueStore` | the replayer drains only the **current** partition (A's queued commands wait until A is current again; that is the intended semantics, since they must replay under A's auth). `StorageBackedOutbox._pendingCount` is cached with no scope awareness, so the count is stale after a scope switch | No |
| **YFex.EventSourcing** (in-house) | ✅ `KeyValueEventStore` (`es:`/`es-head:`/`es-snap:`), `KeyValueEventInbox`, `GlobalPositionSequence` are all on `IKeyValueStore`; `DefaultEventBus` delivers synchronously, so projections fold under the publisher's scope | none for correctness. `GlobalPositionSequence` becomes per partition (acceptable: positions order within a tenant) | **No.** `[AggregateCommandHandler]` → ordinary `ICommandHandler` (CustomLogic hook free); `[Projection]` subscriptions inherit scope |
| **YFex.EventSourcing.Marten** (server) | ❌ `MartenAggregateSession(IDocumentSession)`, session from Marten's default factory, **no tenant id** | open the Marten session for the effective tenant (Marten conjoined / per-database tenancy) | No |
| **YFex.Jobs** | ❌ not applicable: jobs run on the scheduler's background loop with **no ambient scope** | Jobs has its **own flat tenant** (`[Job(TenantId=…)]`, `[MultiJobs(TenantId=…)]` → `JobDescriptor.TenantId` → `ScheduleRow`/`ClaimedJob`/`JobContext.TenantId`), but the dispatcher never enters it, so a tenant job's storage/Data/Cqrs calls run **unscoped** (shared partition, or throws under `FailClosed`) | **No** for the basic bridge. Optional later: per-tenant fan-out (§11.3) |

**`IStreamPartitioner` (⚑CI2) is superseded for the in-house store.** Prefixing `StreamId` would double-partition
what the scoped `IKeyValueStore` already partitions. ⚑CI2 ("optional, off by default") still holds: the switch is
`IsolatePersistence()`. The only ES bridge left is Marten.

### 11.1 Cqrs — `YFex.Cqrs.Tenancy` (CI-P2c, part 1)

`YFex.Cqrs/src/YFex.Cqrs.Tenancy` (`TenancyCacheScopeContext`, `QueryCacheScopeOptions`, `t.IsolateQueryCache(..)`) and
`YFex.Cqrs/tests/YFex.Cqrs.Tenancy.Tests` 11/11, both in `yfex.slnx` `/Cqrs/`. YFex.Cqrs gained only a lambda-free
`ScopedByTenant()`, which reads `ICacheScopeContext.TenantId` (the `CacheScope.Tenant` branch of `QueryCacheKey` was
unreachable before). Compensation 17 and SourceGenerator 6 still green.

The tenancy-backed `ICacheScopeContext` from §8.4. Cqrs keeps its seam and gains no tenancy reference.

```csharp
services.AddYFexTenancy(t => t
    .IsolateQueryCache(q => q.Tenant(MyScope.Tenant).User(MyScope.User)));
```

- `TenantId` = the scope chain **up to** the tenant level, as an opaque partition segment (not globally unique
  tenant values stay unique). `null` when the identity has no rung at or below that level.
- `User` = the inner `ICacheScopeContext`'s principal if the host registered one (web), else a synthesized
  principal named by the chain up to the user level (unauthenticated when absent).
- `SessionId` = the inner context's, else null.
- Decorates an existing `ICacheScopeContext` (keeps User/Session from it), otherwise registers one.
- Use it with **or without** persistence cache isolation. With it, the bridge adds per-query granularity when the
  cache window is coarser (e.g. `CachePartition = UpTo(Tenant)` but a query is `ScopedByUser()`). Without it,
  it is the lighter option: only queries that ask for a scope get one.

**Follow-up in Messaging.Rpc (not tenancy-specific):** a query configured `ScopedByUser/Tenant/Session`
whose scope resolves to null is cached under the **global** key. It should not be cached, or it should use a
distinct `anon` segment. Also reset `_pendingCount` in `StorageBackedOutbox` when the scope changes, or stop caching it.

### 11.2 EventSourcing — `YFex.EventSourcing.Marten` tenant sessions (CI-P2d)

- In-house/client: nothing to build. Add one ES test proving `IsolatePersistence()` keeps two tenants'
  `order-1042` apart (append, read, and project).
- Server: register a tenancy-aware Marten `ISessionFactory` (or open `store.LightweightSession(tenantId)` in the
  `IAggregateSession` factory) that takes the tenant from `EffectiveIdentity()` at the configured level. It fails
  closed when the store is multi-tenanted and no tenant is in scope. It lives in an opt-in
  `YFex.EventSourcing.Marten.Tenancy` (or an optional method on the Marten package that takes a `YFex.Tenancy`
  reference). With Wolverine, map the envelope's `TenantId` into `ScopeOverride` so handlers and the session agree.
  Can't be built offline: the Marten project is excluded from `eventsourcing.slnx`.

### 11.3 Jobs — uses YFex.Tenancy directly (CI-P2e, ⚑CI6)

**Decision (⚑CI6):** no seam and no bridge. Jobs uses the tenancy library itself and drops its own
tenant concept to avoid duplication. Breaking changes are accepted.

- **Model.** `JobDescriptor` / `ScheduleRow` / `ClaimedJob` / `JobView` / `JobContext` / `JobExecutionRequest` /
  `JobObsContext` carry `ScopeIdentity Scope`. `TenantId` is gone from Product A.
  `JobSelector.Scope` (`ScopeIdentity?`) matches **at or beneath** (`ScopeIdentity.IsWithin`).
- **Authoring.** `[ScopedTo<TScope>(level, value)]`, a new **shared YFex.Tenancy attribute**, repeatable, on the
  method or class. The method's rungs win per level and the class fills the rest. It replaces
  `[Job(TenantId=…)]` / `[MultiJobs(TenantId=…)]`.
- **Generator.** Matches `YFex.Tenancy.ScopedToAttribute`1` by metadata name and emits
  `Scope = ScopeIdentity.Of(new ScopeValue(rank, "value"), …)`. New **YJOB006** covers a duplicate level on one
  symbol, a null value, or a non-byte level. The generator no longer references `YFex.Jobs.Abstractions` (it only
  ever used metadata-name strings), which freed Abstractions from netstandard2.0.
- **Runtime.** `JobDispatcher` wraps **only the job body** in `ScopeOverride.Enter(claimed.Scope)`. Store and audit
  calls stay unpartitioned, because they are the scheduler's own state. A global job runs explicitly unscoped, so no
  ambient tenant leaks in, unless `SchedulerOptions.UnscopedJobsInheritAmbientScope = true` (a device app's
  signed-in user).
- **Persistence.** EF stores the `Scope` column as `ScopeIdentity.ToString()` (`0=acme/1=store7`, max 512,
  indexed). The selector is `Scope == x || Scope.StartsWith(x + "/")`. **Schema change:** column
  `TenantId(128)` → `Scope(512)`.
- **Hub.** The frozen wire field `ProcessIdentity.TenantId` stays a string and now carries the canonical scope text.
  `EnrollmentOptions.TenantId` and the Worker's host identity are process-level Hub config and were left alone.
- **TFM (breaking).** YFex.Tenancy depends on the YFex core (net11.0), so Jobs Product A moved to **net11.0**:
  Abstractions (was netstandard2.0), core, EF, Hub.Client, Cli, tests and sample (were net8.0 / net8.0;net11.0).
  `Hub.Contracts` stays net8.0;net11.0.
- **Tenancy additions** (reusable, not Jobs-specific): `ScopeIdentity` got value equality, a canonical
  `ToString()`/`Parse`/`TryParse`, and `IsWithin`. `ScopeKeyPartitioner` now shares that formatter (`ScopeFormat`).
  The generic `ScopedToAttribute<TScope>` is new. Tenancy.Tests 21 (+9).
- **Tests.** Jobs.Tests 28 (+5: generator merge, scope entered and restored across an await, global job doesn't see
  the ambient scope, the opt-in inherit, the selector). Worker.Tests 20. Regressions green: Persistence.Tenancy 9,
  Cqrs.Tenancy 11, CustomLogic 8, NavigatR.Tenancy 6, Data.Tenancy 13, Capabilities 28+5, Web 77.
- **Still open:** per-tenant fan-out (schedule identity is one row per `JobKey`; the EF index `JobKey` is unique);
  ad-hoc enqueue capturing the caller's scope; the dispatcher's `EmptyProvider` service provider; a generator test
  for YJOB006.

### 11.4 Where source generation *would* add value (all optional, none blocking)

Per §8.1 (generators emit against seams, detect by metadata name, carry policy + diagnostics):

- **Jobs:** ✅ `[ScopedTo<TScope>]` → descriptor `Scope` (+YJOB006). Later: a `PerTenant` flag, once schedule identity
  is `(key, scope)`.
- **Cqrs analyzer:** a warning when `ScopedByUser()`/`ScopedByTenant()` is configured in an assembly where no
  `ICacheScopeContext` implementation is visible. This is advisory only: DI is runtime, so it can't be proven.
- **EventSourcing:** none.

### 11.5 Phasing update

- **CI-P2c** = §11.1 Cqrs bridge + the two Messaging.Rpc follow-ups.
- **CI-P2d** = §11.2 (ES test + Marten tenant sessions), saga store, consent.
- **CI-P2e** = §11.3 (Jobs on YFex.Tenancy directly). Fan-out/ad-hoc enqueue later.

## 12. Ecosystem sweep — every library under `C:\Dev\YFex` (2026-09-28)

A scan of every non-test project for owned storage, Persistence-backed storage, background loops (which lose the
ambient scope), existing tenant notions and generators, followed by reading the flagged code.

**The one rule that explains most findings.** Since CI-P2b, anything written through `IKeyValueStore` / `ISyncLocalStore`
/ `ICache` is partitioned by the scope **of the flow that writes it**. That is right for request/UI flows. It breaks for
work that is **written in one flow and drained by a background loop**: the loop has no scope, so it reads the
shared partition and never sees tenant entries. The fix pattern is always the same: **capture
`EffectiveIdentity().ToString()` with the item, keep the queue itself in shared keys, and `ScopeOverride.Enter(Parse(..))`
when processing it.** Jobs now does this natively.

### 12.1 YFex.Persistence — OK, with one gap

Covered by `IsolatePersistence()`: `IKeyValueStore`, `ISyncLocalStore` and `ICache` (`IsolateCache` defaults to true),
and everything built on them. That includes snapshots (`PersistenceService` / generated `CaptureSnapshot`), the
`KeyValueStoreDistributedCache` adapter, `FusionCacheAdapter`, and `EncryptedKeyValueStore` (either decorator order
works). The Persistence generator emits no storage code, so there is nothing to change there.

- ⚠ **`IDurableQueue<T>` is not decorated** (`SqliteDurableQueue`, one table per queue). A FIFO drained in the
  background can't be partitioned by the reader's scope. It needs the capture/restore pattern (the item carries its
  scope, or one queue per scope). Current users: Profiling telemetry (device-level, acceptable) and nothing
  tenant-sensitive yet.
- Ordering gotcha: `IsolatePersistence()` decorates the **last** registration. A library that `TryAdd`s its own store
  later (e.g. Profiling registers `FileSystemLocalStore` as `ISyncLocalStore`) must be registered **before**
  `IsolatePersistence()`, or it bypasses isolation.
- Optional: per-tenant encryption keys (`IKeyProvider` keyed by scope) for crypto isolation on shared devices.

### 12.2 Findings by severity

| # | Library | Finding | Severity | Fix |
|---|---|---|---|---|
| 1 | **Messaging.Rpc** `EventChannelHost<TEvent>` | `GetEventsAsync(EventFilter filter, …)` **ignores the filter**: every subscriber gets every event. `EventFilter(TenantId, UserId)` is also **client-supplied** (untrusted), and a Fusion `[ComputeMethod]` result is cached by its arguments, so a server-side filter that isn't an argument would be shared across callers. | **High** (cross-tenant push leak on multi-tenant servers) | Stamp each event with the publisher's `EffectiveIdentity()` at `Append`. Filter by the **server-side** caller scope (`IsWithin`), and make that scope part of the compute-method key (or bypass caching). Drop the tenant from the client `EventFilter`. |
| 2 | **Orchestration** saga timeouts | `KeyValueDelayScheduler` (`sched:`/`sched-idx:`) and `KeyValueSagaStore` (`saga:`) are on `IKeyValueStore`. `SchedulerHostedService` drains **unscoped**, so under `IsolatePersistence()` **a tenant's timeouts never fire**. The index key `sched-idx:{correlation}:{name}` would also collide across tenants in shared keys. | **High** (silent functional failure once isolation is on) | `ScheduleEntry.Scope` (canonical text) captured at `ScheduleAsync`. Scheduler keys go in `SharedKeyPrefixes`, and the index key includes the scope. `ClaimDueAsync` delivers inside `ScopeOverride.Enter(Parse(entry.Scope))` so the saga lookup hits the tenant partition. Orchestration takes a `YFex.Tenancy` core reference (allowed by §10). Saga steps and process managers need nothing: they run in the publisher's or dispatcher's flow. |
| 3 | **YFex.Web.Refit** (`EndpointAuthHandler`, `HeadersHandler`, `FormFieldsHandler`, `OAuthTokenSource`) | These read `ICurrentTenantProvider.Current` (the web-resolved `ITenantInfo`), **not** the scope. A Job running as `acme`, a `ScopeOverride` block, or any non-request flow calls downstream APIs with no tenant (or the request's), so it uses the wrong credentials, headers and token cache. A second tenant source again. | **High** for server-side jobs calling tenant APIs | Make the registered `ICurrentTenantProvider` scope-aware: when an override is active, resolve `ITenantInfo` for the tenant rung through `ITenantStore` (cached; the provider is synchronous). One source of truth: `EffectiveIdentity()`. |
| 4 | **YFex.Authorization** | `IPermissionProvider.PermissionsFor(ClaimsPrincipal)` has no scope, so it can't express "admin in tenant A, viewer in B" except through ad-hoc claims. Token caches (`InMemoryTokenStore`, Web's `FusionCacheTokenStore` on `IFusionCache` directly) are keyed by authority, scope and subject only. | Medium (design decision) | Decide whether permissions are per scope. If so, add a scope-aware provider overload fed by `EffectiveIdentity()`. Token keys are safe only while subjects are tenant-unique; otherwise include the scope. (There are also two `ITokenStore`s, in Authorization and in Web: duplication, not tenancy.) |
| 5 | **Messaging.Rpc** cache/outbox | §11.1 follow-ups: a scoped query with a null scope gets the global key; `_pendingCount` is stale after a scope switch. | Low | as in §11.1 |
| 6 | **YFex.Resilience** | Circuit breakers, rate limiters and bulkheads are process-wide with no partition key: one tenant's failing dependency trips the breaker for everyone (noisy neighbour). | Low/Med (servers) | Optional partition key from the scope for limiter/breaker instances. |
| 7 | **EventSourcing.Marten** | §11.2: sessions opened without a tenant. | Med (server) | §11.2 |

### 12.3 Already correct or not applicable

- ✅ **Cqrs** (§11.1 bridge), **EventSourcing in-house** (§11), **Profiling consent** (`FileConsentStore` over
  `ISyncLocalStore`, so per scope; mind the registration order in 12.1), **Search** (`CachingSearchOrchestrator` uses
  the DI `ICache`, and `KeyValueFrecencyStore` uses `IKeyValueStore`, both partitioned), **State.History.Persistence**
  (`UndoSnapshotProvider` → snapshots → `IKeyValueStore`), **Capabilities / CustomLogic / NavigatR / Avalonia /
  Data / Web** (already integrated).
- ➖ **No tenancy relevance:** YFex core, Messaging (in-process bus, synchronous, so scope flows), State, Mvvm/UI,
  Xml, System, Security, Devices (machine-level; if it ever uses Persistence, put its keys in `SharedKeyPrefixes`),
  Fiscal/TaxEngine (static reference data), Farma/Finance/Marketplace/Domain (contracts), Brain (`SourceRef.Tenant` is
  the **source system's** tenant in an ingestion model, not ours), DataMining/Csv/Excel (ERP migration tooling),
  LoggY (a log-viewer app), and the tooling repos (Axamly, RoselYn.MCP, Act.Avalonia).

### 12.4 Reuse opportunities for `[ScopedTo<TScope>]` (generators)

The shared attribute now exists in YFex.Tenancy, so the deferred generator items can use it instead of inventing
their own:
- **Capabilities generator:** `[ScopedTo]` on a VM or profile → emit a `ScopedCapabilitySource`. This replaces the
  deferred `[CapabilityFor]` idea from §6/CI-P1.
- **NavigatR generator / Avalonia ViewLocator:** `[ScopedTo]` on a VM or View → emit `RegisterFor<…>(level, value)`.
- **CustomLogic:** `[CustomLogic<TScope>(level, value)]` overlaps. It could become `[CustomLogic] [ScopedTo<…>]`, but
  it is also the discovery marker (with `Additive`), so it is left as is unless you want the consolidation.

### 12.5 Fix log

The fixes of the high and medium findings in §12.2: [log](log.md) 2026-09-28 CI-P2d.

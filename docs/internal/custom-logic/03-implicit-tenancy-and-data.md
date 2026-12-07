# 03 — Implicit tenancy, YFex.Data and optionality

## 8. Implicit tenancy — ambient by default, explicit when needed (2026-09-28)

**Requirement.** Developers must not thread a tenant id through every call. Configure tenancy in
**one place**; every integrated library picks it up automatically. Explicit calls (passing a tenant)
must still be possible. Every integration stays **optional** (§10).

### 8.1 Verdict — supported, and the core already has the right spine

`IScopeContext` *is* the ambient "current tenant" and every Kind-A/B/C consumer already reads it
optionally. What was missing: (1) an **explicit override** primitive, (2) one **key-partitioning
policy** shared by all Kind-B consumers, (3) a **single configuration entry point**, (4) collapsing a
**third tenant source** (Cqrs `ICacheScopeContext.TenantId`, wired separately today — §8.4).

**Where the "automatic" lives — boundary decorators, not generated call sites.** A source generator
runs at *compile time*; "which service holds the tenant" is a *runtime/DI* fact. So generators never
locate the tenancy service themselves. The implicit behavior is placed at each library's **storage
boundary** — a store decorator, a cache-key builder, a connection-open hook — reading
`IScopeContext` at call time. A boundary decorator also catches hand-written code; generated-only
scoping would leak on the first hand-written call. Generators add value in three narrower ways:

1. **Emit against a well-known seam, resolved from DI** (what `YFex.CustomLogic.Generator` already
   does) — never a concrete tenancy type.
2. **Compile-time presence detection** — `compilation.GetTypeByMetadataName("YFex.Tenancy.IScopeContext")`;
   emit scope-aware code only when the tenancy assembly is referenced → zero cost / zero dependency
   when absent. Attributes are matched **by metadata name**, so the consuming library needs no ref.
3. **Declarative per-type policy + diagnostics** — e.g. `[TenantScoped]` / `[TenantShared]` on a
   table/entity/persisted type (read by the Data / Persistence / Cqrs generators); diagnostics such as
   "`[TenantScoped]` used but no tenancy bridge referenced".

### 8.2 Shape (CI-P2a, `YFex.Tenancy`)

```csharp
// ONE place — the app's composition root:
services.AddYFexTenancy(t => t
    .Isolation(o => o.UpTo(MyScope.Tenant))               // partition policy (also From/Between/FailClosed)
    .IsolatePersistence()                                // from YFex.Persistence.Tenancy   (CI-P2b)
    .IsolateQueryCache()                                 // from a Cqrs bridge              (CI-P2c)
    .IsolateData(...));                                  // from YFex.Data.Tenancy          (CI-P5a–CI-P5c)
// + the host's provider: AddYFexWebTenant<T>() / MutableScopeContext / AsyncLocal (default)

// Implicit — nothing to pass:
await store.SetAsync("draft", bytes);                    // → "~s/0=acme/draft"

// Explicit — pass a tenant for a block (nestable; restores on dispose; flows across await):
using (ScopeOverride.Enter(ScopeValue.Of(MyScope.Tenant, "globex")))
    await store.SetAsync("draft", bytes);                // → "~s/0=globex/draft"
using (ScopeOverride.EnterUnscoped())                    // explicit "global/device" operation
    await store.SetAsync("device-id", bytes);            // → "device-id"
```

- **`ScopeOverride`** — static, `AsyncLocal`-backed stack. `Enter(...)` is synchronous (so the value
  flows *into* the awaited work, never lost back to the caller). Works **even with no
  `IScopeContext` registered** — explicit calls need no provider.
- **`IScopeContext.EffectiveIdentity()`** (extension; tolerates a null context) — override → provider
  → `None`. Every Kind-B bridge reads this, so a third-party `IScopeContext` that forgets the override
  is still correct. Shipped providers honor the override in `Current`/`Resolve` too, so Kind-A
  (CustomLogic/Capabilities/NavigatR) also sees explicit overrides.
- **`IScopePartitioner`** — `PrefixFor(in ScopeIdentity)` / `CurrentPrefix()`. Default
  `ScopeKeyPartitioner`: prefix `~s/{rank}={value}/…` **least-specific-first**, so a tenant prefix is a
  string-prefix of all its users' prefixes (enables "wipe tenant X" by prefix). `/` and `%` in values
  are escaped. `ScopePartitionOptions`: `MinRank`/`MaxRank` window (e.g. partition the cache by
  tenant but user-state by tenant+user), `WhenUnscoped = Shared | Throw` (fail-closed opt-in).
- **Security note.** `ScopeOverride` is in-process trusted code (same trust as calling the store
  directly). Untrusted input (HTTP headers) still goes through the gated/audited impersonation path
  (web plan §4.5); never map a request value straight into `ScopeOverride`.
- **Off by default (⚑CI3).** No `Isolate*()` call → no decorator → keys byte-for-byte unchanged.

### 8.3 Per-library "automatic" mechanism

| Library | Implicit mechanism | Explicit | Generator role |
|---|---|---|---|
| Persistence | `IKeyValueStore`/`ISyncLocalStore`/`ICache` scoping decorators (CI-P2b) | `ScopeOverride`; `SharedKeyPrefixes` for device-global keys; `CachePartition` gives the cache its own window (e.g. drafts per operator, catalog per store) | none needed (decorator catches all) |
| Cqrs cache | tenancy-backed `ICacheScopeContext`; `ScopedByTenant()` w/o a lambda reads it | `ScopeOverride` | Cqrs generator may default tenant scoping when isolation is on (later) |
| Messaging.Rpc | outbox/sync-cursor keys via `IScopePartitioner` | `ScopeOverride` | none |
| EventSourcing | `IStreamPartitioner` over `IScopePartitioner` (⚑CI2) | `ScopeOverride` | none |
| CustomLogic / Capabilities / NavigatR | already read `IScopeContext` (override-aware after CI-P2a) | `ScopeOverride` | CustomLogic gen already seam-based |
| YFex.Data | connection router + connection-open session hook (§9) | `ScopeOverride`; `factory.Create(identity)` | optional `[TenantScoped]` table metadata |

### 8.4 One source of truth — retire the third tenant source

`YFex.Cqrs.ICacheScopeContext { User, TenantId, SessionId }` is resolved by
`Messaging.Rpc.QueryCacheKey` via `GetService` and today is wired independently of `IScopeContext`.
Keep the seam (Cqrs correctly takes no tenancy ref) and supply a **bridge implementation** whose
`TenantId` = the configured tenant rung of `EffectiveIdentity()`. After that every tenant read in the
stack derives from one resolution.

## 9. YFex.Data — optional tenancy (CI-P5a–CI-P5c)

`YFex.Data` is a raw-SQL builder + Dapper over `YFexConnection`; no entity model, no generator. Every
DB call goes through `YFexConnectionFactory.Create()` → `YFexConnection.OpenAsync()`, so those two
are the natural implicit hooks. **All optional**: a database that does not use tenancy never registers
anything and `YFex.Data` takes no tenancy reference — the bridge is a new `YFex.Data.Tenancy` package.

Three isolation modes (per database — an app can mix: a shared catalog DB + per-tenant DBs):

| Mode | Implicit mechanism | Notes |
|---|---|---|
| **Database-per-tenant** | tenancy-aware connection factory: resolves the connection string for `EffectiveIdentity()` via an app-supplied `ITenantConnectionResolver` | Strongest isolation; pooling is per-connection-string. |
| **Schema-per-tenant** | same router + dialect-specific default schema on open (`search_path`, `ALTER SESSION SET CURRENT_SCHEMA`, …) | Needs a per-dialect hook in `IQueryDialect`. |
| **Shared DB, tenant column** | (a) **RLS** — push the tenant into the DB session on open (`set_config('app.tenant_id',…)`, `sp_set_session_context`, Oracle VPD context); the DB enforces it. (b) app-level helpers — `SqlQueryBuilder.WhereTenant()` / insert column fill for engines without RLS (SQLite). | (a) is the robust one: raw SQL can't bypass it. (b) only covers builder-composed SQL. |

**Seams needed in `YFex.Data` core (tenancy-free, all default no-op):** an `IConnectionInitializer`
invoked after `OpenAsync` (also what RLS needs), and an optional connection-string selector on the
factory. `YFex.Data.Tenancy` implements both over `IScopeContext`. Explicit: `ScopeOverride` or a
`factory.Create(in ScopeIdentity)` overload. Pooling caveat: session context must be set on **every**
open (pooled connections carry the previous tenant's session state) and cleared/reset on return.

**RLS status (checked 2026-09-28, later the same day).** The RLS session is idle and its work is in
the `YFex.Data` tree **uncommitted**: `src/YFex.Data/Security/`, `src/YFex.Data.Generator/` (the
`[RowLevelSecurity]` / `[RowSecurityKey]` generator), `docs/ROW-LEVEL-SECURITY.md`, and
`tests/YFex.Data.Tests` (**64/64 green**, including SQLite integration). Modes: `Application` (lexical
SQL rewrite, all engines), `Database` (native Postgres / SQL Server / Oracle VPD policies + session
push before each command, tracked per physical open), or both. **It has no Tenancy integration**, and
correctly takes no Tenancy reference. Its seam is `IRowSecurityContext { TryGetValue(string key, out
object?), IsBypassed }`, fed by `RowSecurityContext` (its own AsyncLocal `Set`/`Bypass`) or a
`DelegateRowSecurityContext`.

**Consequence for this plan.** RLS already pushes session values before each command, which handles
pooled connections. So **CI-P5c needs no new connection-open seam**: it is just an adapter. The
`IConnectionInitializer` idea above stays only for schema-per-tenant (CI-P5a).

**CI-P5c design, `YFex.Data.Tenancy` bridge:**
- `TenancyRowSecurityContext : IRowSecurityContext` maps RLS context keys to scope levels
  (`Map("TenantId", MyScope.Tenant)`, optional `Map<int>(…)` with a converter). It reads
  `EffectiveIdentity()`, so `ScopeOverride` and web impersonation apply automatically.
- It checks `RowSecurityContext.Ambient` **first**, so explicit `RowSecurityContext.Set(...)` and
  `Bypass()` keep working (also for non-tenant keys like `Region`).
- "Not in scope" is left to RLS's own `MissingValue` (`Throw` / `DenyAll`), so there is one policy
  for missing values, not two.
- `t.IsolateData(...)` registers the adapter; apps pass it into `new RowSecurity(options, context: …)`.

**Issues found in the RLS work (fixed 2026-09-28 at the user's request, in `YFex.Data`):**
1. ✅ **Parameter type in application mode.** `RowSecurity.Secure` binds the context value exactly as
   given; the key's `DbType` is used only for native DDL. Tenancy values are strings, so an `int`
   `TENANT_ID` gets a text parameter. That is likely an error on PostgreSQL (`integer = text`) and an
   implicit conversion elsewhere. Fix inside RLS: convert bound values using the key's `DbType`
   (the generated `Stamp`/`Matches` already convert via `RowSecurityValues.Convert<T>`). Otherwise the
   bridge must convert per key.
2. ✅ (doc + XML comment now point at `YFex.Data.Tenancy`) The doc and XML comment pointed at "YFex.Tenancy's `ICurrentTenantProvider`". That type lives in
   `YFex.Tenancy.Resolution` and only knows the web-resolved tenant; the generic source is
   `IScopeContext` via the bridge above.

## 10. Optionality audit (2026-09-28)

**Rule:** every integration is **runtime-optional** (absent tenancy ⇒ today's behavior, zero
overhead). At the **package** level a consumer may reference only the tiny `YFex.Tenancy` core
(YFex + DI.Abstractions, AoT); anything that brings behavior (decorators, DB hooks) ships in a
`YFex.<Lib>.Tenancy` bridge so the library itself has no tenancy dependency.

| Library | Package dep | Runtime | Verdict |
|---|---|---|---|
| YFex.Cqrs | none (own `ICommandCustomLogic` / `ICacheScopeContext` seams) | optional | ✅ gold standard |
| YFex.Messaging.Rpc | none | optional (`GetService`) | ✅ |
| YFex.NavigatR | `YFex.Tenancy` | optional (`GetService<IScopeContext>`) | ✅ acceptable (core only) |
| YFex.Capabilities | `YFex.Tenancy` | optional (nullable ctor arg, `GetService`) | ✅ acceptable |
| YFex.Avalonia | `YFex.Tenancy` | optional (`ScopeContext` nullable) | ✅ acceptable |
| YFex.CustomLogic | `YFex.Tenancy` | required *by design* (it is the per-scope feature) | ✅ — opting into CustomLogic = opting into scopes |
| YFex.Web | `YFex.Tenancy.Resolution` from core `YFex.Web` | optional (only `AddYFexWebTenant` wires it) | ⚠ package-level: every YFex.Web user pulls Resolution because `ICurrentTenantProvider` moved there. Acceptable (small, AoT); revisit only if YFex.Web ships without tenancy |
| YFex.Persistence | none — bridge `YFex.Persistence.Tenancy` (CI-P2b) | off until `IsolatePersistence()` | ✅ by construction |
| YFex.Data | none — bridge `YFex.Data.Tenancy` (CI-P5a–CI-P5c) | off per database | ✅ by construction |
| YFex.EventSourcing / Orchestration / Profiling | none yet — bridges in CI-P2d | off by default (⚑CI2/⚑CI3) | ✅ planned |
| YFex.Jobs | `YFex.Tenancy` (core; job scope **is** `ScopeIdentity`, by decision §11.3) | a job without `[ScopedTo]` behaves as before (runs unscoped) | ✅ done |

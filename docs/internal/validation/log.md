# YFex.Validation — Log

## 2026-12-09 · docs · decided

- Decisions: user decided ⚑D42, ⚑D43

## 2026-12-09 · docs · built

- Built: YFex.Rules split out to the [rules design](../rules/README.md): part files 04, 05, 06, 14, 16, 17 moved there as
  01–06; ⚑RX rows, RX-P0–RX-P7, D-P4a, D-P4b, D-P6a, D-P6b and their log entries moved with them; ⚑D1–D45 stay here as the
  shared record (Rules-only rows included); the RX prefix is registered to the rules design

## 2026-12-09 · docs · built

- Built: design migrated to the doc format: README (Status, Now, Goal, Files, Phases, Ecosystem fit, Requests), decisions.md (⚑D1–D45, ⚑RX1–RX42; the ⚑RX table and these log entries recovered from git 60f8a34^, where the earlier split dropped them), log.md + log-archive.md; incoming requests and open items became ⚑D40–D45; part files cite ⚑D rows instead of P1–P9
- Decisions: taken ⚑D44 (open row for the offline-approval security review named in ⚑D34), ⚑D45 (the user's deferral of D-P6a, 2026-09-30, as a row)
- Next: the open ⚑D rows (README#now)

## 2026-12-09 · D-P6c · pushed

- Commits: YFex.Validation 8d2ae25, YFex.Rules 4f40493
- Not verified: the push date (not recorded); every commit above was found on origin/main on 2026-12-09; the D phases were built in the YFex core repository before the 2026-11-05 split and reached the split repositories with their initial imports

## 2026-12-09 · D-P3 · pushed

- Commits: YFex.Cqrs c2f625a, YFex.Messaging ff0c759, YFex.Validation 8d2ae25
- Not verified: the push date (not recorded); every commit above was found on origin/main on 2026-12-09; the D phases were built in the YFex core repository before the 2026-11-05 split and reached the split repositories with their initial imports

## 2026-12-09 · D-P2 · pushed

- Commits: YFex.State dc88a0e, YFex.Validation 8d2ae25
- Not verified: the push date (not recorded); every commit above was found on origin/main on 2026-12-09; the D phases were built in the YFex core repository before the 2026-11-05 split and reached the split repositories with their initial imports

## 2026-12-09 · D-P1 · pushed

- Commits: YFex.Validation 8d2ae25
- Not verified: the push date (not recorded); every commit above was found on origin/main on 2026-12-09; the D phases were built in the YFex core repository before the 2026-11-05 split and reached the split repositories with their initial imports

## 2026-12-09 · D-P0 · pushed

- Commits: YFex.State dc88a0e
- Not verified: the push date (not recorded); every commit above was found on origin/main on 2026-12-09; the D phases were built in the YFex core repository before the 2026-11-05 split and reached the split repositories with their initial imports

## 2026-09-30 · D-P6c · built

- Built: AI schema export (validatable types, situations, rule sets, rule specs; YFex.Capabilities `ParametersSchema`), in the same session as D-P6b: see its entry of this date in the [rules log](../rules/log-archive.md)

## 2026-09-30 · ⚑D35 · built

- Built: domain-agnostic refactor (⚑D35–D38): `IRawValue`, `IAmount`, tiers, explicit names
- Decisions: user decided ⚑D35, ⚑D36, ⚑D37, ⚑D38

### Detail

Why: YFex.Rules/Validation are reused by apps with unrelated domains; the 4a engine hard-coded `Money` (adjustments, caps,
totals, allocation, `RuleContext.Base`), a Tenant/Store hierarchy (`ScopeKey`, `RuleLayer`, `EditScope`, `ScopeKind`) and a
closed list of unit types (`ValueKind.Money…`, FQN tables in both generators). Done **before** 4b's SQL store so the stored
tier-path format is generic from day one.

Rename map (old → new):

| Old | New |
|---|---|
| `ValueKind.Money/Percentual/Quantity/Mass/Length/Custom` | storage `ValueKind.Decimal` + `RawType` (`Money.RawType`…); app types implement `IRawValue<T>` |
| `RawValue.From(Money)` / `TryGet(out Money)` | generic `RawValue.From<T>` / `TryGet<T>` / `As<T>()` (any IRawValue or primitive) |
| `GetParts(…, out aux)` / `FromParts(…, aux)` | `+ out uint type` / `+ uint type` |
| `SituationField<TS,T>(Id, Name, ValueKind)`, `SituationFieldInfo(…, ValueKind, …, ScopeKind scope)`, `TableColumn(…, ValueKind)` | `RawType` instead of `ValueKind`; `int tier` |
| `[AsOf]`, `ISituation.AsOf`, `RuleContext.AsOf`, `NotEffective(AsOf)` | `[RuleEffectiveDate]`, `EffectiveDate` |
| `[Scope(ScopeKind.Tenant/Store)]`, `ISituation.Scope`, `ScopeKey`, `ScopeKeys` | `[RuleTier]`, `TierPath`, `RuleTierPath`, `RuleTierPaths` |
| `RuleLayer` (Code/Tenant/Store/Composer) | tier depth `int` (0 = code) |
| `EditScope` flags (tables, parameters, catalog) | `EditableAt` tier names (`string[]`) |
| `d.Adjust(target, Rate.Percent/Fixed(x), maxAmount)` | `d.Decrease/Increase(target, percent | amount [, max])`, `d.Adjust(AdjustDirective)` |
| `AdjustTarget.Subtotal` | `AdjustTarget.Total` |
| `Resolve.Stack(Percentual? cap, Money? capAmount)` | `Stack(cap)` / `Stack<TAmount>(capAmount, cap)` |
| `BestFor.Customer/Business` | `Prefer.Largest/Smallest` |
| `DirectiveKind.AdjustPercent/AdjustFixed` | `DecreasePercent/DecreaseAmount` (+ `IncreasePercent=9/IncreaseAmount=10`) |
| `RunningTotals` (Money) | `RunningTotals<TAmount>` (`Initial/Current/Final/LineBase(i)`) |
| `DecisionTotals.Gross/Final/AdjustmentsTotal`, `LineTotal(Gross, LineAdjustments, Allocated, Net)` | `Initial/Final/Change`, `LineTotal(Initial, LineChange, AllocatedChange, Final)` (typed RawValues, signed changes) |
| `AppliedAdjustment(…, Money base, Rate rate, Money amount)` | `(…, AdjustDirection, Percentual? percent, RawValue base, RawValue amount)` |
| `LineBaseFn/SituationBaseFn` → `Money` | → `decimal` (generator wraps with `Amounts.ToDecimal`); builder `.Amount<T>()` |
| `CompileNoteKind.NotEditableAtLayer` | `NotEditableAtTier` |
| `IRuleScopeGuard`, admin message field `Scope` | `IRuleTierGuard`, `TierPath` |

Formats: `SituationWriter.FormatVersion` 2 (type id per value; v1 still read), RPC result format **v3** (RawValue type id;
approvals' tier byte = v2 layer byte; v1/v2 still read via `RawValueLegacy`), violation JSON arrays get a 6th element (type id;
5-element arrays = legacy), stored tier path `"code" | "tier:<v1>|<v2>…"` (value = `kind.low.high.aux.type.b64text`).

New generator diagnostics: YFR0007 (> 4 `[RuleTier]`), YFR0022 (Base/LineBase not an amount), YFR0023 (Base vs LineBase
amount types differ), YFR0107 (`EditableAt` names no `[RuleTier]` field). YFR0002 message lists "IRawValue types".

Implementation notes:
- `RawValue` gained `TypeId/IsTyped/Type/Aux/WithType/Untyped/Fits/TryRead(RawType, out …)`; two different declared types
  never compare; a typed amount compares with a plain number by amount (as the old unit kinds did).
- `RawValueConvert.From/TryGet<T>` fall back to the type's converter; unregistered value types are registered by probing
  `default(T)` through the non-generic `IRawValue.RawTypeOf()` default interface method (one box per type, trim/AOT-clean —
  `RuntimeHelpers.RunClassConstructor` was tried first and raised IL2059 in the native AOT smoke).
- Integer amount types round to whole units whatever the rule set's `Rounding` says (`Amounts.EffectiveRounding`).
- `Increase/Decrease` sizes must be ≥ 0 (direction is explicit); a decrease never takes a target below zero; a percent or amount
  in a rule set without amount throws `InvalidOperationException` naming the rule; an amount of another type (Mass in a Money
  rule set) throws too.
- `Allocate` uses a stackalloc scratch (≤ 128 lines) — the allocation budget test (< 2.5 KB) stays green although decisions now
  hold 32-byte RawValues.
- `YFex.Rules.Admin.Tests` never compiled before (4b WIP: `ManualNetworkStatus` from another test project, target-typed `new`
  inside `params`) — minimal local fixes so the publish pipeline is covered (10 tests).
- Not changed: `OverrideTokenKind { Server, Device }` (offline approvals, D34) — optional rename to Online/Offline left to the user.

Tests (all green): YFex.Tests 65 (+8 `RawTypeTests`: app types Temperature/Sku, formatting, parts, hashing, collisions),
Validation 58, Validation.Generator 50, Rules 45 (+5 `DomainNeutralTests`: freight in `Mass` with Carrier/Hub tiers,
HR leave in `int` days, listing eligibility with strings/Sku and no amount), Rules.Generator 21 (+4), Rules.Admin 10,
Messaging 149 (+2 skipped), Messaging.Rpc 41, State 358, Cqrs.SourceGenerator 6 (+1 skipped); Validation.Smoke native AOT
publish without IL warnings; Messaging.Rpc.AotSample builds.

## 2026-09-30 · ⚑D29 · built

- Built: implicit RPC call context (⚑D29) and Fusion proxies emitted by the CQRS generator (⚑D30)

### Detail

Decisions D29 (implicit RPC call context) and D30 (CQRS generator emits the Fusion proxies) — README. Baseline = Phase 3
final counts. Nothing committed (same working tree as Phase 3).

**D30 — generated Fusion proxies — DONE.**
- `YFex.Cqrs.SourceGenerator/RpcProxyCodeBuilder.cs` (Pipeline C, YFEX_RPC) emits `{Ns}.ActualLabProxies.I{Aggregate}RpcContractProxy`,
  `I{Aggregate}RpcClientProxy` (interface proxies, `InterfaceProxy` base) and `{Aggregate}RpcContractImplProxy` (class proxy, mirrors
  the `IHandlerInvoker` constructor) with ActualLab.Generators 13.0.12's exact template (field layout, shared `__cachedIntercept`
  per return type, `ArgumentListG{n}`/`S{n}` with casts beyond 4 items, `KeepCode` module initializer, copied usings). The models
  carry the result type in ActualLab's two display formats (`ProxyReturnType` = `ToGlobalName`, `KeepReturnType` = `ToFullName`).
- New client view `I{Aggregate}RpcClient : I{Aggregate}RpcContract` + `rpc.Add{Aggregate}RpcRemoteClient()` =
  `rpc.AddClient<I…RpcClient>(nameof(I…RpcContract))` (Fusion's same-hub pattern, `FusionRpcCallTypeDowngradeTest`).
  `fusion.Add{Aggregate}RpcClient()` (compute client of the contract) is unchanged for client-only processes.
- **Pre-existing bug found:** the generated `[CommandHandler]` on command methods made `AddServer` fail at runtime ("Wrong command
  handler method arguments": CommandR requires ActualLab `ICommand<T>` arguments; the Phase 3 hand-written test contract had
  silently dropped the attribute). Command methods are now regular RPC methods; invalidation stays `Invalidation.Begin()` after
  success. Consequence: no CommandR pipeline/operation log for generated commands (multi-host invalidation is an open item).
- **Golden test** `Messaging.Rpc.Tests/ProxyGoldenTests`: runs `CQRSGenerator`, then the REAL `ActualLab.Generators.ProxyGenerator`
  (loaded from the package folder: `ExcludeAssets="all" GeneratePathProperty="true"` + assembly metadata) on a source copy of the
  generated contract + impl, and compares the three proxies (namespaced + global-namespace aggregates; nullable/array/shared
  return types, void commands). Also compiles the generated code. The test project gained `Microsoft.CodeAnalysis.CSharp 4.11.0`
  (same pin as the generator tests) and references the generator assembly (`ReferenceOutputAssembly="true"`).
- Workaround removed: `ShopRpc.cs` deleted; `RpcFixture` uses the generated `AddShopAggregateRpcServer`,
  `AddShopAggregateRpcRemoteClient`, `IShopAggregateRpcClient` and `ShopAggregateRpcClientRegistration.RegisterRoutes`.

**D29 — implicit call context — DONE.** Code in `YFex.Messaging.Rpc/CallContext/` (YFex.Cqrs untouched; the ASP.NET-specific
capture lives in YFex.Messaging.Rpc, which already carries Fusion.Server + the ASP.NET framework reference — no new package).
- `CallContext` (AsyncLocal: `Auth` = `IAuthContext`, `Scope` + `HasScope`, `Culture`, `CorrelationId`, `Subject`; `Enter()` also
  enters a `ScopeOverride` of the tenant when `WithTenant()`); `CallIdentity` (principal, token, scope, expiry from token/`exp`,
  cached resolved auth + permissions version).
- Sources (`ICallIdentitySource`, first AUTHENTICATED wins; a presented-but-rejected token → anonymous, no fallback; expired → skipped):
  `FromConnection()` (default; `CallContextConnections.Wrap` decorates the `RpcPeerOptions` DI singleton's `ServerConnectionFactory`,
  captures `HttpContext.User`, bearer from `Authorization` or `access_token` query, and with `WithTenant()` the host's
  `IScopeContext` for the upgrade request, stored in the connection's `PropertyBag`), `OrFromHeader(name)` (+ `yfex-scope` header;
  app `ICallTokenValidator` validates token AND requested tenant; cached per token+scope), `OrFromSession(resolve)`
  (`SessionBoundRpcConnection`), `OrFrom(custom)`.
- `CallContextMiddleware : IRpcMiddleware` (priority 990 — after argument validation/session replacer, before Fusion's compute and
  command handlers): resolves the context, enters it, coerces arg0 (replacing it), and when the shape is valid runs stage 2 with
  the registry's compiled authorizer — rejection = the method's typed result via `RpcErrorResults<T>` (filled by
  `RpcResultFormatters.EnsureRegistered/Register<T>`, i.e. the generated per-aggregate registration; unknown T → `ErrorResultException`).
  Marks the authorized instance (`CallContext.AuthorizedMessage`) so `ValidatingHandlerInvoker` skips its own stage 2.
  **Why a middleware:** queries are Fusion compute methods cached by arguments — authorizing inside them would serve one caller's
  cached value to another (proved by `Stage2_runs_outside_the_compute_cache`, which fails when the middleware's stage 2 is removed).
- **Compute-cache variant (added while implementing; not in the approved text — review):** once tenant/user reach handlers, a
  compute query cached by arguments only would leak across tenants. Generated query methods now take
  `string? variant = null` (routes pass null); the middleware overwrites it from the query's `CacheScope`: Global/Tenant → tenant,
  User/Custom → tenant + user, Session → tenant + connection. Never shared across tenants even for `Global`.
  (`Compute_cache_is_keyed_per_tenant_and_user` fails when the overwrite is removed.)
- Stage 2 everywhere via `CallAuthorization` / `CallPrincipalSource` (`CallContext.Current ?? IPrincipalAccessor.Current ?? anonymous`,
  accessor resolved lazily): `LocalDispatcher` (replaces `ClaimsPrincipal.Current ?? new()`), `ValidatingHandlerInvoker`,
  `WolverineLocalDispatcher` (now 1 → 2 → 5, returns `Error`), `FusionMessageBus` (client, UX only, online paths).
  `AddYFexCqrsAuthorization`'s principal factory = `CallAuthorization.ContextFor` → reuses the already-resolved auth context.
  `CallContextPrincipalAccessor.Decorate` wraps the registered `IPrincipalAccessor` (keeps its lifetime) so other consumers
  (Capabilities, custom handlers) see the RPC caller.
- Permissions: `IPermissionsVersions` (default in-memory `PermissionsVersions`, `Bump`/`BumpAll`), checked per call (one dictionary
  read) → `IAuthContextFactory.Create` only on change (inside the caller's tenant for scoped providers). `CallContextSignals`:
  `PermissionsChanged(subject)` / `AllPermissionsChanged()` (bump + invalidate the client computed), `RevokeAsync(subject)` (bump +
  `CallContextConnections.DisconnectAsync` → the client reconnects and the new upgrade is authenticated again).
- `ICallPermissions` compute service (`GetMyPermissionsAsync(string? caller = null)` → `CallPermissions` MemoryPackable snapshot);
  the middleware forces `caller` = tenant|subject (anti-spoofing, per-caller cache key). Server registered by
  `UseYFexMessagingRpcServer`, client (`fusion.AddClient<ICallPermissions>()`) by `AddYFexMessagingRpcClient`. Its proxies are
  ActualLab output checked in verbatim (`CallContext/ActualLabProxies/*.cs`); `ProxyGoldenTests.Library_proxies_…` regenerates and compares.
- Client header option: `YFexMessagingRpcClientOptions.CallContext(ctx => ctx.SendToken((sp, ct) => …).SendTenant())`;
  `FusionMessageBus` wraps each proxy call in `RpcOutboundCallSetup { Headers }`. **Limitation:** Fusion compute-client calls
  (`fusion.AddClient<T>()`) create their own setup — no custom headers; they rely on the connection identity.
- Wolverine: `UseYFexMessagingRpcServerWithWolverine(configure)` now forwards its options (call context) to the base registration.
- Tests (`Messaging.Rpc.Tests/CallContextTests.cs`, `CallContextSupport.cs`; the fixture connects through the real
  `ServerConnectionFactory` with a fake upgrade `HttpContext`): connection identity + tenant reach a handler that reads only
  `IPrincipalAccessor` + YFex.Tenancy; header ignored when the connection is authenticated; permissions resolved once per version;
  anonymous → `ErrorType.Unauthorized` over the wire and the context rule does not run; shape before authorize; per-call tokens;
  invalid token → anonymous; tenant header granted only by the validator; compute cache per tenant/user; `FusionMessageBus` sends
  token + tenant headers; permission change → server reload + client computed invalidated; revocation closes the connection and the
  reconnect is anonymous; client-side stage 2 never sends a denied command. Mutation-checked (middleware stage 2, variant overwrite).
- Final counts: YFex.Tests 55, Validation 58, Validation.Generator 50, State 358, Messaging 141 (+2 skipped), **Messaging.Rpc 40**
  (15 + 9 golden + 16 call context), Cqrs.SourceGenerator 6 (+1 skipped), Cqrs.Compensation 17, Cqrs.Tenancy 11,
  Cqrs.FluentValidation 3. Builds clean: Messaging.Rpc.Wolverine, `Messaging.Rpc.AotSample` (warnings as errors, `-p:NuGetAudit=false`),
  EventSourcing, Jobs.Hub.Abstractions, Orchestration.Rpc.

Open items from D29/D30 (not blocking Phase 4):
- Denied compute calls have no computed → Fusion sends an invalidation after one tick; a client that LIVE-binds a denied query
  re-asks every tick. Fine for one-shot `FusionMessageBus` calls; don't live-bind denied queries (or gate them client-side).
- Generated commands bypass CommandR → no operation log / multi-host invalidation; revisit if the server is a farm.
- `PermissionsVersions`/`CallContextConnections` are per process: a farm must fan `PermissionsChanged`/`RevokeAsync` out to every node.
- Connection-bound identities expire with their token (`exp`) → calls become anonymous; the client must reconnect with a fresh token
  (or use the header option). No automatic re-auth push yet.
- `EventChannelHost<TEvent>` (library compute service, generic) has no ActualLab proxy either (pre-existing; not addressed).
- `AddYFexAuthorizationAspNetCore` called AFTER `UseYFexMessagingRpcServer` replaces the decorated accessor (dispatchers still read
  `CallContext` first; only other `IPrincipalAccessor` consumers lose the RPC caller) — register authorization first.

## 2026-09-29 · D-P3 · built

- Built: YFex.Cqrs and YFex.Messaging validation pipeline, typed errors over RPC, fluent `.Validation`
- Decisions: user decided ⚑D23–D28
- Tests: YFex.Tests 55, Validation 58, Validation.Generator 50, State 358, Messaging 141 (+2 skipped), Messaging.Rpc 15, Cqrs.SourceGenerator 6 (+1 skipped), Cqrs.Compensation 17, Cqrs.Tenancy 11, Cqrs.FluentValidation 3

### Detail

**Step 4 — errors over the RPC wire (G2, G7, D26) — DONE, with major pre-existing findings.**
- **Wire format verified empirically:** `RpcSerializationFormatResolver.Default.DefaultFormatKey` = **`mempack6` (MemoryPack)**.
- **Pre-existing, severe:** `Result`/`Result<T>`/`QueueableResult(<T>)`/`Error` had NO MemoryPack formatter
  (`… is not registered in this provider`) → every Fusion RPC call returning a result failed to send its response.
  Fixed: `YFex.Messaging.Rpc/Serialization/RpcResultFormatters.cs` — versioned formatters for `Error` (+ full `ViolationList`:
  path template + indices, code, severity, args, origin, detail), `ValidationResult`, `Result`, `Result<T>`, `QueueableResult`,
  `QueueableResult<T>`; module initializer registers the non-generic ones (+ open generics when dynamic code is supported);
  `RpcResultFormatters.Register<T>()` for AOT, emitted by the CQRS generator per result type
  (`{Aggregate}RpcFormatters` module initializer). YFex core gained `RawValue.GetParts/FromParts` (lossless parts for any
  serializer — D20).
- **Pre-existing: the generated RPC code (Pipeline C) had never compiled** (no project defined `YFEX_RPC`): record names were
  not qualified (`CreateCustomer` instead of `global::Ns.Agg.Commands.CreateCustomer`) and `[CommandHandler]` had no using.
  Fixed in `RpcContractCodeBuilder` (qualified names, `global::ActualLab.CommandR.Configuration.CommandHandler`).
- **Pre-existing, NOT fixed (architecture): Fusion 13 builds RPC proxies at compile time (ActualLab.Generators), and a generator
  cannot see another generator's output → the CQRS-generated `I{Aggregate}RpcContract` never gets a proxy** ("doesn't have a
  proxy type generated"). Apps must declare the contract interface in source. The test project does that (`IShopRpc`, forwarding
  to the generated `ShopAggregateRpcContractImpl`, so the generated server path is what runs). Needs a design decision (e.g. the
  CQRS generator stops emitting the interface and the app declares it, or emits a `.cs` contract via a tool/analyzer fix).
- `FusionMessageBusBuilder`: new overloads taking proxies that return `Result<T>` / `QueueableResult<T>` / `QueueableResult`
  (entries store the typed delegate; dispatch recovers it with a type test). Generated `RegisterRoutes` now uses them — the server
  `Error` reaches the caller instead of `InvalidOperationException("Command failed.")` (G2). `FusionMessageBus` also runs stage 1
  before calling the server / enqueueing offline (G6 for this dispatcher).
- `SyncFailure.Violations` (additive, `[JsonConverter(ViolationListJsonConverter)]`, lossless compact JSON) filled on escalated
  replay rejections (G7).
- ProblemDetails (09 §5): no ASP.NET host in this repo (YFex.Web is a separate repo) → deferred to the host integration.
- New test project **`YFex.Messaging/tests/YFex.Messaging.Rpc.Tests`** (imports `YFex.Messaging.Rpc.targets` like a NuGet consumer →
  `YFEX_RPC`; test-only `ActualLab.Generators 13.0.12`, approved by the user): two DI containers/hubs bridged in memory
  (`RpcFixture.InMemoryBridgeClient`), so every call is really serialized. `WireFormatTests` (4) + `RpcRoundTripTests` (7).
  ActualLab peer teardown takes ~4 s → the fixture is an `IClassFixture`. Messaging.Tests +1 (failure-log violations) → 136.

**Step 5 — queries (09 §7) — DONE.** `IValidatable<T>` gained a default `static virtual T Coerce(in T value) => value`; the
generator overrides it for records/structs with `Range(coerce: true)` members (`value with { Take = Rules.Take.Coerce(value.Take) }`).
`CoercionSlot<T>` (filled by `ValidationSlots.Register<T>`), `ObjectValidation.Coerce(object)`, `MessagePipeline.Coerce<T>`.
LocalDispatcher / FusionMessageBus coerce + run stage 1 BEFORE the offline cache path and the cache key (an invalid query never
touches the cache, online or offline); the server decorator coerces (old clients) and WolverineLocalDispatcher coerces.
A non-compiled fluent `Range(coerce: true)` fails fast at registry build (clamping must rebuild `T`; no reflection).
Tests: `Messaging.Tests/Cqrs/QueryCoercionTests.cs` (+4) → 140.

**Step 6 — offline (G6) — DONE** as part of steps 3/4 (LocalDispatcher and FusionMessageBus offline command paths run stage 1
before the offline handler and the enqueue; tests `PipelineStageTests.Offline_invalid_command_is_never_enqueued`,
`RpcRoundTripTests.FusionMessageBus_offline_never_enqueues_an_invalid_command`).

**Step 7 — `YFex.Cqrs.FluentValidation` — DONE.** New `YFex.Cqrs/src/YFex.Cqrs.FluentValidation` (+ `.Tests`, both in `yfex.slnx`
`/Cqrs/`); `YFex.Cqrs` no longer references FluentValidation (test asserts it). Failures → violations: path = PropertyName,
code = ErrorCode (or `"fluent"`), detail = message, severity mapped. **Call-site deviation:** `.UseFluentValidator(new V())`
instead of `.UseFluentValidator<V>()` — the `<V>()` shape needs explicit type arguments on a C# 14 generic extension-block member,
which the .NET 11 preview compiler (11.0.100-preview.4) does not resolve (the static form compiles; the instance form reports
CS1061). Revisit when the compiler supports it.

**Step 8 — handlers (⚑D24) — DONE.** `IValidatedCommandHandler<TCmd,TResult>` / `IValidatedCommandHandler<TCmd>` in
`HandlerInterfaces.cs`. The typed invokes of `LocalHandlerInvokerRegistryBuilder.AddCommand` prefer a registered validated handler
(`Validator.AssumeValid` — the pipeline already ran) and fall back to `ICommandHandler`; the generated registrations (per message
type) needed no change. Wolverine discovers handlers by its own conventions → validated handlers are not wired there (documented
gap). `IRuledCommandHandler` is Phase 4. Test: `PipelineStageTests.Validated_handler_receives_Valid_T_and_wins_over_the_classic_one`.

**Step 9 — VM `ApplyServer` Cqrs overloads (07 §7) — DONE.** Emitted only when the compilation has `YFex.Cqrs.QueueableResult\`1`
(`VmModel.HasCqrs`): `ApplyServer<TContract,TResult>(in QueueableResult<TResult>)`, `ApplyServer<TContract>(in QueueableResult)`,
`ApplyServer<TQuery,TResult>(in CacheableQueryResult<TResult>)` → Queued / Invalid (violations mapped to VM fields) / Failed
(one form-level violation `server.<type>` with the message as detail) / Ok (server violations cleared).

**Bug fixed — YFV diagnostics ignored `#pragma warning disable` (pre-existing, all diagnostics).** `LocationInfo.ToLocation()`
built external-file locations (`Location.Create(path, …)`). Reporting now happens in nodes combined with the compilation
(`SourceTrees` maps paths back to the real `SyntaxTree`, in-source locations); emission nodes stay cached. Proven by a real build:
the `#pragma warning disable YFV0003` region in `Validation.Tests/FluentRuntimeTests.cs` no longer warns.
Tests: `Validation.Generator.Tests/PragmaSuppressionTests.cs` (+2) → 50.

**Phase 3 acceptance — MET.**
- 09 §11 (non-rules parts): stage order with spies, structured violations over LocalDispatcher AND over real Fusion RPC, invalid
  query not cached, coerce before cache key, invalid command never enqueued (both dispatchers), replay rejection keeps violations
  in `ISyncFailureLog`, YFex.Cqrs has no FluentValidation reference, adapter tests green.
- End-to-end (`Messaging.Rpc.Tests/AcceptanceTests.cs`): `CreateCustomer` configured ONLY with fluent `.Validation(...)` → a VM with
  `[ValidatesAs<CreateCustomer>]` borrows its rules (G8) → the server rejects over RPC (shape AND context rule) →
  `ApplyServer<CreateCustomer, int>(result)` returns `Invalid` and the violation is on the mapped field (`Document` → `CpfCnpj`).
- Stage 1 of a valid command allocates 0 bytes (`PipelineStageTests.Stage1_of_a_valid_command_allocates_nothing`).
- AOT: `YFex.Validation.Smoke` native AOT publish clean and green; `YFex.Messaging.Rpc.AotSample` (IsAotCompatible, warnings as
  errors) builds clean (`-p:NuGetAudit=false` needed only because the private feed `nuget.tratorimetro.com` is unreachable here).
- Final counts: YFex.Tests 55, Validation 58, Validation.Generator 50, State 358, Messaging 141 (+2 skipped), Messaging.Rpc 15,
  Cqrs.SourceGenerator 6 (+1 skipped), Cqrs.Compensation 17, Cqrs.Tenancy 11, Cqrs.FluentValidation 3.

## 2026-09-29 · D-P3 · building

- Built: steps 1–3 of D-P3: error and result types, fluent `.Validation` with generator parsing, typed stages

### Detail

Decisions D23–D28 (README). Baseline: State 358, Validation 45, Validation.Generator 39, Messaging 120 (+2 skipped),
Cqrs.SourceGenerator 6 (+1 skipped), Cqrs.Compensation 17, Cqrs.Tenancy 11.

**Step 1 — Error & result types (G4, G5) — DONE.**
- `YFex.Cqrs` → `Validation/YFex.Validation` project reference. `YFex.Cqrs.ValidationResult`/`ValidationError` deleted (D28);
  all builder/registry/dispatcher/test usages moved to `YFex.Validation.ValidationResult`.
- `Error` is now plain fields (`Type`, `Message`, `Violations`, `HasViolations`), safe on `default`; `Error.Validation(in
  ValidationResult)` → `ValidationProblem` whose `Message` is the first **error** as `"Path: detail-or-code"`.
  `ErrorDetail`/`Details` dropped (no consumer anywhere under `C:\Dev\YFex`).
- New helpers: `QueueableResult(<T>).Invalid(in ValidationResult)` + `.Unauthorized(string)`,
  `CacheableQueryResult<T>.ValidationProblem(in ValidationResult)`, `Result*.ValidationProblem(in ValidationResult)`.
- `LocalDispatcher`: validation failure → `Error.Validation` (was `ErrorType.Fail` + joined string, `FormatErrors` removed);
  unauthorized commands → `ErrorType.Unauthorized` (was `Fail`).
- `ICommandValidator`/`IQueryValidator` → `[Obsolete]`, return the new `ValidationResult`. **Deviation found:**
  `Validate<TRule>() where TRule : IContextRule<T>` cannot coexist with the old `Validate<TValidator>() where TValidator :
  ICommandValidator<T>` (constraints don't distinguish overloads → CS0111). Nothing implements the old interfaces, so step 3
  renames the obsolete registration (see step 3 entry).
- `UseFluentValidator` maps failures through a temporary internal `FluentValidationMapping` (path = PropertyName, code =
  ErrorCode or `"fluent"`, detail = message) until task 7 moves it out.
- Downstream builds checked green: Messaging.Rpc.Wolverine, Cqrs.Compensation(.Tests), Cqrs.Tenancy(.Tests),
  CustomLogic.Cqrs, Orchestration.Rpc, Capabilities.Cqrs, EventSourcing.
- Tests: `Messaging.Tests/Cqrs/StructuredErrorTests.cs` (+5) → Messaging 125 (+2 skipped).

**Step 2 — fluent `.Validation(...)` + generator parsing (G8, D27) — DONE.**
- Runtime (`YFex.Validation/Fluent.cs`): `ValidationBuilder<T>` (`Field`, `Each<TItem> where TItem : IValidatable<TItem>`,
  `Invariant`, static `Apply(rules)`), `FieldRuleBuilder<T,TMember>` (Required, NotEmpty, Length, Range(coerce), Pattern,
  Email, With<TRule>, With<TRule,TArg>, When, Severity, Code, Profile), `FluentRuleKey` (canonical key format shared with
  the generator + `PathOf(lambda text)` + non-boxing `Raw<T>`). `RuntimeRule<T>` renamed **`InvariantFn<T>`** (09 name);
  `RuntimeRules<T>.Register(key, fn)` is keyed/idempotent (registry rebuilds never duplicate). New
  `CompiledFluentRules<T>` (D27 list). `ValidationSlot<T>.Validate` falls back to `RuntimeRules<T>` when no generated
  validator exists (non-partial / other-assembly messages would otherwise never be validated).
- Cqrs: `.Validation(Action<ValidationBuilder<TMsg>>)` on the three builders → `ValidationBuilder<TMsg>.Apply` immediately
  at `Configure` time (keyed registration makes repeated registry builds safe).
- Generator: `Parser.Fluent.cs` — second syntax pipeline (`IsFluentCandidate`/`TransformFluent`, tracking name
  `YFexValidation.Fluent`) recognises ANY `Validation(Action<ValidationBuilder<T>>)` call (not tied to YFex.Cqrs). Constant
  rules become the same `RuleModel`s as attributes (rule builders refactored onto `RuleInput`/`ArgValue` so attributes and
  fluent calls share `BuildRule`/`BuildRange`/`BuildValidateWith`). `FluentMerge` (after `Collect`, combined with the
  compilation) rebuilds every emittable target with the union of attribute + all configs' rules (YFV0011 on conflicts),
  lists only keys whose rule actually landed, and rebuilds VMs whose `[ValidatesAs]` contract is fluent-only (G8, via
  `[ThreadStatic] t_fluentTargets` consulted by `IsValidatableType`). Module initializer emits
  `CompiledFluentRules<T>.Set(...)`. YFV0003 (not partial) / YFV0004 (non-constant, runtime-only) reported.
- **Semantics chosen (document in 09 §2):** `Severity`/`Code` modify the rule just before; `When`/`Profile` apply to every
  rule declared before them in the chain (FluentValidation convention). `When` is compiled only for `c => c.BoolMember`
  (attribute semantics); other lambdas → runtime. Keys include the `When` lambda text (`[CallerArgumentExpression]` ==
  syntax `ToString()`).
- **Deviations:** `Each` returns `ValidationBuilder<T>` (no `EachRuleBuilder`; element rules come from the element type).
  `With<TRule>` cannot run at runtime (static abstract) → registry build throws `NotSupportedException` when it was not
  compiled (non-partial message, or a generic rule type — `typeof(TRule).FullName` can't match the generator key).
  Runtime `Range(coerce: true)` registers nothing yet (clamping = step 5). Fluent `Invariant` reads are not inferred for
  the UI. A get-only property with only fluent rules is still discovered (DiscoverMembers takes the fluent names).
- **Bug found & fixed while testing:** the generator's semantic model is pre-generation, so
  `Each<TItem> where TItem : IValidatable<TItem>` over a generator-made validatable element doesn't bind and
  `GetSymbolInfo().Symbol` is null — the whole `.Validation` call was silently dropped. The parser now falls back to a
  single `CandidateSymbols` entry.
- **Pre-existing bug noticed (not fixed, spun off as a separate task):** YFV diagnostics use external-file locations
  (`Location.Create(path, …)`), so `#pragma warning disable YFVxxxx` does not suppress them.
- Tests: `Validation.Generator.Tests/FluentGeneratorTests.cs` (+9) → 48; `Validation.Tests/FluentRuntimeTests.cs` (+13:
  proves generator keys == runtime keys on real generated code, no rule runs twice, slot fallback, runtime Each, With
  fail-fast) → 58. State 358, Messaging 125 (+2 skipped) unchanged.

**Step 3 — typed stages (G1, G3, G4, D25) — DONE** (+ step 6's shape-before-enqueue, same code).
- `YFex.Cqrs/Runtime/MessagePipeline.cs`: `ContextRuleFactory<T>` (`Shared`, `FromServices<TRule>` = DI or
  `ActivatorUtilities` with `[DynamicallyAccessedMembers]`), `MessageValidator<T>` (stage 5, sequential, stops after the first
  rule reporting an error), `MessagePipeline.CheckShape<T>(in T, out ValidationResult)` (zero-alloc when valid, proven by a test)
  / `CheckShape(object, …)` / `CheckContextAsync`. Policies: `Validate: Func<object,…>` **removed** → `MessageValidator? Validation`
  (stage 5 only; stage 1 needs no policy). `ValidatorDescriptor`/`ValidatorKind` deleted; builders store `ContextRuleFactory`.
- Builder API: `Validate(Func<T,CT,ValueTask<ValidationResult>>)`, `Validate(Func<T,ViolationCollector,CT,ValueTask>)`,
  `Validate<TRule>() where TRule : class, IContextRule<T>`; obsolete validators via **`[Obsolete] UseValidator<TValidator>()`**
  (renamed — constraints can't disambiguate the old `Validate<TValidator>()`, logged in step 1). Adapters in `ContextRuleAdapters.cs`.
- `YFex.Validation`: `ObjectValidation` (type-keyed stage 1 for `object` boundaries), filled by `ValidationSlots.Register<T>` and
  by `ValidationBuilder<T>.Register` (runtime-only messages).
- `LocalDispatcher`: 1 shape → 2 authorize → 5 context → CustomLogic → handler for queries and both command shapes; offline command
  paths run stage 1 before the offline handler/enqueue (G6). Unwraps a `ValidatingHandlerInvoker` (no double validation).
- Server (D25): `YFex.Messaging.Rpc/ValidatingHandlerInvoker` (stages 1 + 5) + `Decorate(IServiceCollection)` called by
  `UseYFexMessagingRpcServer` and again by `UseYFexMessagingRpcServerWithWolverine` (its `RemoveAll` dropped it). Because
  `IHandlerInvoker.InvokeAsync<T>` returns the raw value, a rejection is thrown as the new **`YFex.Cqrs.ErrorResultException`**
  (`TypedError`); Wolverine's `ResultConversionException` now derives from it. The generated `{Aggregate}RpcContractImpl` catches
  the BASE type for commands **and queries** (queries had no catch; commands caught the Wolverine type → generated servers no
  longer need a Wolverine reference). `WolverineLocalDispatcher` runs stages 1 + 5 itself (optional registry/services ctor args).
- **Not done — needs a decision:** stage 2 (authorization) is NOT run server-side; nothing in the server stack authorized RPC
  calls before this phase either, and there is no RPC principal source. Context rules therefore run for unauthorized RPC callers.
- **Pre-existing Cqrs generator bug fixed:** a record without the `Command`/`Query` suffix (`CreateCustomer`) produced a static
  helper with the type's own name (CS0102). Such helpers are now named `{Name}Async`.
- Tests: `Messaging.Tests/Fixtures/ShopAggregate.cs` (fluent-only messages, spy log, context rule, `ShopFixture`) +
  `Cqrs/PipelineStageTests.cs` (+10) → Messaging 135 (+2 skipped). Messaging.Tests now references the Validation generator.

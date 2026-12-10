# YFex.Validation — Log archive

## 2026-09-29 · docs · planned

- Built: D-P3 handoff, continued: suggested order, acceptance, gotchas (the first part is the D-P3 planned entry of this date)

### Detail

### 3. Suggested order (each step builds + tests green before the next)

1. **Error & result types (G4, G5)** — `Cqrs/YFex.Cqrs/Error.cs`: replace `List<ErrorDetail>` with fields
   (`ErrorType Type`, `string Message`, `ViolationList Violations`); null-safe on `default`; `Error.Validation(in
   ValidationResult)` (Message = first violation code/detail for old callers); keep `ErrorDetail`/`Details` only if
   something outside needs them (grep first — likely drop). YFex.Cqrs → reference `Validation/YFex.Validation`
   (Layer 2 → 0.5, allowed). Delete `YFex.Cqrs.ValidationResult/ValidationError` (Q-D); `ICommandValidator`/`IQueryValidator`
   return the new `ValidationResult` and become `[Obsolete]` (adapted as context rules in step 3). Add
   `QueueableResult(<T>).Invalid(in ValidationResult)` / `CacheableQueryResult<T>.ValidationProblem(in ValidationResult)`
   overloads. Name clash alert: inside `namespace YFex.Cqrs…` nothing clashes once the old type is deleted.
2. **Fluent `.Validation(...)` API + generator parsing (03 §4, G8, Q-C)** — runtime `ValidationBuilder<T>` /
   `FieldRuleBuilder<T,TMember>` / `EachRuleBuilder` / `InvariantFn<T>` in **YFex.Validation** (Cqrs builders just expose
   `.Validation(Action<ValidationBuilder<TMsg>>)` and forward). Generator: a second pipeline over
   `IAggregateConfiguration<T>` classes finding `.Validation(lambda)` whose receiver chain has
   `.Command<TCmd…>()`/`.Query<TQ,…>()`; produce rule models per message type and MERGE them with the attribute
   `TypeModel` (Collect + group by FQN; keep models equatable; add a tracking name + caching test). Only messages in the
   SAME compilation can receive emitted members; others → runtime-only + YFV0003-like info. Diagnostics YFV0003/0004/0011
   (descriptors already exist in `Diagnostics.cs`). Then `IsValidatableType` must also accept fluent-configured types —
   feed it from the merged model set (the VM parser currently evaluates it per symbol: expose a "fluent-validatable
   FQN set" to the VM pipeline via `Combine`).
3. **Typed stages in the dispatchers (09 §1, §4; G1, G3, Q-A)** — stage 1 = `ValidationSlot<TCmd>.Validate(in cmd, ref w)`
   (generic dispatch methods already have `TCommand`); stage 2 authorize (return `ErrorType.Unauthorized`); stage 5 context
   rules = `ContextRuleFactory<T>[]` built at registration (inline `Validate(Func…)`, `Validate<TRule>() where TRule :
   IContextRule<T>`, obsolete `ICommandValidator` adapters) stored as `object` on the policy, reinterpreted with
   `Unsafe.As` in the generic dispatcher; remove `CommandPolicy.Validate`/`QueryPolicy.Validate`. Apply in
   `LocalDispatcher`, the server entry chosen in Q-A, and `WolverineLocalDispatcher`. Order spy tests (09 §11).
4. **Wire (G2, G7, Q-B)** — structured `Error` through Fusion RPC: serializer formatters for `Violation`, `ViolationList`,
   `FieldPath`, `IndexPath`, `RuleArgs`, `RawValue` (+`Payload16`), `RuleCode` (AOT-safe; if MemoryPack: custom
   `MemoryPackFormatter<T>` registered in a module initializer, since these types live in YFex/YFex.Validation which
   must not reference MemoryPack); change `RegisterRoutes`/`FusionMessageBus` to return the typed result instead of
   throwing; `SyncFailure` gains `ViolationList Violations` (+ JSON converter in `RpcInternalJsonContext`). ProbDetails
   (`errors` + `violations`, 09 §5) only if an ASP.NET host exists in the repo — otherwise document and defer.
5. **Queries (09 §7)** — `Range(..., coerce: true)` clamps BEFORE `QueryCacheKey.For(...)`; invalid queries never touch
   `_cache`; tests.
6. **Offline (G6, 09 §8 first bullet)** — run stage 1 before `_outbox.EnqueueAsync` in both dispatchers; invalid →
   `Error.Validation`, never enqueued.
7. **`YFex.Cqrs.FluentValidation`** — new project `Cqrs/YFex.Cqrs.FluentValidation` (+ tests), extension
   `UseFluentValidator<TValidator>()` on the builders (same call site), FluentValidation failure → `Violation` (`Code` =
   error code or `"fluent"`, `Detail` = message, path = `FieldPath.Of(PropertyName)`); remove the package from YFex.Cqrs;
   add to `yfex.slnx` under `/Cqrs/`.
8. **Handlers (⚑D24)** — `IValidatedCommandHandler<TCmd,TResult>` in `HandlerInterfaces.cs`; `OutboxCommandGenerator`
   registration learns it; `Valid<T>` created by the pipeline (`Validator.AssumeValid` exists for exactly this).
9. **View-model `ApplyServer` Cqrs overloads (07 §7)** — in `Emitter.Vm.cs`, when the compilation has
   `YFex.Cqrs.QueueableResult\`1` (`compilation.GetTypeByMetadataName`, pass a bool into `VmModel` — keep it equatable):
   `ApplyServer<TContract, TResult>(in QueueableResult<TResult>)`, `ApplyServer<TContract>(in QueueableResult)`,
   `ApplyServer<TQuery, TResult>(in CacheableQueryResult<TResult>)` → `Queued`, `Invalid` (via the existing
   `ApplyServer<TContract>(in ValidationResult)`), other errors → `Validation.Replace("", Server, 0, …)` form-level +
   `Failed`, success → clear Server violations + `Ok`. YFex.State itself must not reference YFex.Cqrs.
10. **Docs** — update 09 (as-built deviations), 13 (Phase 3 log + Phase 4 handoff), `YFex/CLAUDE.md` (YFex.Cqrs → YFex.Validation,
    new project), `docs/internal/cqrs-internals.md` + `messaging-internals.md` (pipeline), memory.

### 4. Acceptance (13 Phase 3) — how to prove it

- 09 §11 tests except rules/approval: stage order with spies; structured violations over `LocalDispatcher` AND over
  Fusion RPC (needs the new in-process client↔server fixture); invalid query not cached; coerce before cache key;
  invalid command never enqueued offline; replay rejection keeps violations in `ISyncFailureLog`.
- `YFex.Cqrs.csproj` has no FluentValidation reference; adapter tests green.
- End-to-end: `CreateCustomer` configured ONLY with fluent `.Validation(...)` → a VM with `[ValidatesAs<CreateCustomer>]`
  borrows its rules (proves G8) → server rejects over RPC → `ApplyServer<CreateCustomer, CustomerId>(result)` returns
  `Invalid` and the violation is on the mapped VM field (e.g. `Document` → `CpfCnpj`).
- Zero-allocation check on stage 1 for a valid command (`GC.GetAllocatedBytesForCurrentThread`), like Phase 1/2.

### 5. Gotchas carried over

- VMs with rules need BOTH generators referenced (State + Validation); `GeneratorHarness.RunWithState` for generator
  tests of VMs. Cqrs generator tests live in `Cqrs/YFex.Cqrs.SourceGenerator.Test`.
- `using YFex.State.Validation;` + `using YFex.Validation;` → CS0104 on `ValidationResult` (alias it). After step 1,
  `using YFex.Cqrs;` no longer brings a `ValidationResult`.
- xunit 2 sync context + blocking waits deadlock (`SyncContextScope(null)` + `SpinWait`); DEBUG owner-thread assert on
  StateObjects (no `await` between VM calls in tests).
- `yfex.slnx` restore fails (missing `../YFex.System/YFex.System.Tests`) → build/test projects individually;
  `YFex.Persistence.Tests` has broken references (pre-existing). YFex.Cqrs references sibling repos
  (`YFex.Authorization`, `YFex.Resilience`, `YFex.Tenancy`) — build them if restore complains.
- Generators: netstandard2.0, Roslyn 4.11 pinned, new diagnostic ids go to `AnalyzerReleases.Unshipped.md` (RS2008).
- AOT: YFex.Validation/YFex.State/YFex.Cqrs paths must stay reflection-free; re-run `Validation/YFex.Validation.Smoke`
  (native AOT publish) and add a dispatch case to it if feasible.

## 2026-09-29 · D-P3 · planned

- Built: D-P3 handoff written at the end of the D-P2 session (continued in the docs planned entry of this date)

### Detail

Everything below was verified against the code on 2026-09-29 (file names are under `YFex/src/` unless noted).
Line numbers drift — search for the quoted identifiers.

> **Decisions taken at the start of the Phase 3 session (2026-09-29): D23–D28 in README** — P2 `.Validation`, P7 opt-in
> handler, Q-A invoker decorator, Q-B serializable typed results, Q-C per-`(member, rule)` compiled list (refines the
> per-type flag proposed below), Q-D hard replace. Baseline that session: State 358, Validation 45, Validation.Generator 39,
> Messaging 120 (+2 skipped; LiveGeneratorTests fixed by side session b), Cqrs.SourceGenerator 6 (+1 skipped).

### 0. Session start protocol

1. Read: README (decisions D1–D22), this file (Phase 2 log above + this section), 09 (§1–5, 7, 8 "enqueue time"
   only, 9, 9.1, 11), 03 §4 + §6, 01 §3, 10 §6, 11 §1–2, and `docs/internal/cqrs-internals.md` +
   `docs/internal/messaging-internals.md` (09 asks for them).
2. `git status` in `C:/Dev/YFex/YFex`: two side sessions started at the end of Phase 2 may have landed —
   (a) field-form `[Observable] private T _x` fix in `State/YFex.State.Generator/ObservableEmitter.cs`,
   (b) cross-thread `LiveGeneratorTests` fix in `Messaging/YFex.Messaging.Tests/Generator/LiveGeneratorTests.cs`.
   Don't redo them; rebase your understanding on what's there.
3. Baseline before coding: `dotnet test` on `State/YFex.State.Tests` (352), `Validation/YFex.Validation.Tests` (45),
   `Validation/YFex.Validation.Generator.Tests` (39), `Messaging/YFex.Messaging.Tests` (known failures: see Phase 2 log
   unless side session (b) fixed them), `Cqrs/YFex.Cqrs.SourceGenerator.Test`. Record the numbers.
4. **Ask the user before coding** (use AskUserQuestion; record answers as D23+ in README):
   - **⚑D23** — fluent method name `.Validation(v => …)` (proposed) vs `.Rules(r => …)`.
   - **⚑D24** — opt-in `IValidatedCommandHandler<TCmd,TResult>` receiving `Valid<TCmd>` (existing handler interfaces unchanged).
   - **Q-A (new) — where the SERVER pipeline runs.** Today nothing validates on the server (§2 below). Options:
     (1) a validating `IHandlerInvoker` decorator registered by `AddYFexMessagingRpcServer…` (one place, covers the
     generated `RpcContractImpl`, Wolverine and replay) — *recommended*; (2) emit stages into the generated
     `RpcContractImpl` (Cqrs SourceGenerator); (3) Wolverine middleware only.
   - **Q-B (new) — how `Error` crosses the RPC wire.** The client route throws `"Command failed."` and drops the error
     (§2). Options: make `Error`/`QueueableResult`/`Result` serializable by the Fusion RPC serializer in use (verify
     which — ActualLab default, likely MemoryPack; `Error` has no `[MemoryPackable]` today) and return the typed
     result through `FusionMessageBus` — *recommended*; or map to an exception type carrying violations.
   - **Q-C (new) — compile-time vs runtime fluent rules.** `.Validation(v => …)` executes at registry build too. The
     generator compiles the constant rules into `T.Validate`; the runtime builder must then register ONLY what the
     generator could not compile (non-constant args, `Invariant` lambdas → `RuntimeRules<T>`), or rules run twice.
     Proposed: generator emits `internal static bool __HasCompiledFluent => true` (or a `[CompiledFluentRules]`
     assembly attribute listing types); the builder checks it via a generic static (`CompiledFluent<T>.IsSet`, set by the
     module initializer) — no reflection.
   - **Q-D (new) — breaking vs shims.** 01 §3 says replacing `YFex.Cqrs.ValidationResult`/`ValidationError` is
     breaking. Usages are all inside this repo (Cqrs builders/registry, `LocalDispatcher`, `Messaging.Tests`
     `ComplianceTests.cs` + `Rpc/OutboxTtlTests.cs`); `YFex.Devices`/`YFex.Fiscal` hits are unrelated types. Confirm the
     hard replace (recommended) vs `[Obsolete]` shims.

### 1. Current state (what exists today)

**Cqrs (`Cqrs/YFex.Cqrs`)**
- `ValidationResult.cs`: `record ValidationError(PropertyName, Message, ErrorCode?)` + struct `ValidationResult(IsValid,
  IReadOnlyList<ValidationError>)`, `Success()`, `Failure(...)`. Strings only (D6 violation).
- `Error.cs`: `readonly struct Error { List<ErrorDetail> Details = new(); Type/Message via LINQ FirstOrDefault }` →
  `default(Error).Details` is **null** (NRE on `Type`/`Message` of a default error) and allocates a list per error.
  `ErrorType`: `None, NotFound, Fail, Unauthorized, ValidationProblem, Conflict` (add `ApprovalRequired` only in Phase 4).
- Results: `QueueableResult`, `QueueableResult<T>`, `QueueableResult<T0,T1>` (`[Union]` tag structs, `Fail(string)` →
  `ErrorType.Fail`); `CacheableQueryResult<T>` has `ValidationProblem(string)`, `Unauthorized`, `NotFound`, `Fail`.
- `Configuration/CommandConfigurationBuilder.cs` (both `<TCommand>` and `<TCommand,TResult>`) and
  `QueryConfigurationBuilder.cs`: `Validate(Func<T, CancellationToken, ValueTask<ValidationResult>>)`,
  `Validate<TValidator>() where TValidator : ICommandValidator<T>` / `IQueryValidator<T>` (`Configuration/Interfaces.cs`),
  `UseFluentValidator<TValidator>()` (uses FluentValidation directly; LINQ `Select`). The csproj references
  `FluentValidation 11.11.0` — to be moved to a new `Cqrs/YFex.Cqrs.FluentValidation` project (task 7).
- `Registration/Descriptors.cs`: `ValidatorDescriptor { Kind: Inline | TypeRef | FluentTypeRef }`.
- `CompiledMessagingRegistry.cs` → `BuildCompositeValidator`: compiles **only Inline** descriptors into
  `CommandPolicy.Validate` / `QueryPolicy.Validate` (`Func<object, CancellationToken, ValueTask<ValidationResult>>`,
  sync fast path). **`Validate<TValidator>()` type-ref validators are silently ignored** (comment: "handled by Plan 3
  dispatcher" — no dispatcher does it). Fixing this = task 3 (context rules via `ContextRuleFactory<T>`).

**Dispatchers (`Messaging/*`)**
- `YFex.Messaging.Rpc/LocalDispatcher.cs` (client / in-process): online path = `policy.Validate` → authorize →
  CustomLogic → handler. Validation failure → commands: `QueueableResult.Fail(FormatErrors(r))` (**`ErrorType.Fail`**,
  a "; "-joined message string); queries: `CacheableQueryResult.ValidationProblem(string)`. Unauthorized commands return
  `Fail("Unauthorized.")` (not `ErrorType.Unauthorized`). **Offline path (`OfflineCommandAsync`) enqueues without any
  validation** (task 6).
- `YFex.Messaging.Rpc/FusionMessageBus.cs` (client over Fusion RPC): **no validation at all**; `QueryDispatchEntry` /
  `CommandDispatchEntry` return `object?`, filled by the generated `RegisterRoutes` which does
  `if (r.TryGetValue(out var v)) return v!; throw new InvalidOperationException("Command failed.")` → **the server's
  `Error` never reaches the caller** (Q-B).
- Server: generated `{Aggregate}RpcContractImpl` (`Cqrs/YFex.Cqrs.SourceGenerator/RpcContractCodeBuilder.cs`) forwards
  to `IHandlerInvoker.InvokeAsync` and returns `QueueableResult<T>.Ok` / `Result<T>.Ok`; only
  `ResultConversionException` (Wolverine middleware, `Messaging/YFex.Messaging.Rpc.Wolverine/WolverineExceptionMiddleware.cs`)
  becomes an `Error`. `WolverineLocalDispatcher.cs` invokes the bus directly — **no validation**. So today a command
  sent over RPC is **never validated server-side** (Q-A).
- Handler interfaces: `YFex.Messaging.Rpc/HandlerInterfaces.cs` (`IQueryHandler`, `ICommandHandler<T>`,
  `ICommandHandler<T,TResult>`); invoker: `IHandlerInvoker`, `LocalHandlerInvoker(Registry).cs`; handler/outbox
  registration generator: `Messaging/YFex.Messaging.Rpc.Generator/OutboxCommandGenerator.cs` (`YFexLocalHandlerRegistrations`).
- Replay: `OutboxReplayer.cs` → a rejected replay (`QueueableResult` error) goes through `ConflictPolicy`; escalation writes
  `SyncFailure(..., string Reason, ...)` (`ISyncFailureLog.cs`; JSON via `RpcInternalJsonContext`) with reason `"conflict"`
  or `Error.Message` — no structured violations.
- Serialization: outbox payloads = System.Text.Json source-gen contexts (`OutboxCommandPayload.cs`); `[MemoryPackable]`
  only on `OutboxEntry` (`IOutbox.cs`) and `RpcEventEnvelope`; Fusion RPC wire format not configured explicitly.

**Tests touching this**: `Messaging.Tests/Compliance/ComplianceTests.cs` (lines ~75, ~118: inline `.Validate` +
`ValidationResult.Failure("Name", …)`), `Rpc/OutboxTtlTests.cs` (~254: rejecting validator drives replay rejection),
`Cqrs/RegistryTests.cs` (`registry.Validate(...)` = configuration-completeness check, unrelated to message validation).
There is **no in-process Fusion RPC client↔server test fixture** — Phase 3 acceptance needs one (ActualLab.Rpc test
client or a real in-process host).

**From Phase 2 (ready to use)**
- `YFex.Validation`: `ValidationResult`/`ViolationList`/`Violation`/`FieldPath`/`RuleCode`, `ViolationWriter.Begin(out var w)`,
  `ViolationCollector` (async), `ValidationSlot<T>` + `ValidationSlots.Register<T>()` (module initializer per assembly),
  `IContextRule<T>`, `IAsyncValueRule<T>`, `Validator.Check/AssumeValid`, `Valid<T>`, `RuntimeRules<T>`, `ProfileId`.
- View models: generated `ApplyServer<TContract>(in ValidationResult)` (`Validation/YFex.Validation.Generator/Emitter.Vm.cs`
  → `EmitContracts`) and `ValidationBag.ApplyServer(in ValidationResult)`; `ServerOutcome { Ok, Queued, Invalid, Failed }`
  in YFex.State. VMs borrow `T.Rules.X.Check(value, ref w, in path, ProfileId)` only when
  `Parser.IsValidatableType(T)` is true.

### 2. Gaps Phase 3 must close (beyond 13's task list)

| # | Gap | Where | Task |
|---|---|---|---|
| G1 | Server never validates RPC commands/queries | `RpcContractImpl` → `IHandlerInvoker`; `WolverineLocalDispatcher` | 3 (Q-A) |
| G2 | Client drops the server `Error` (throws "Command failed.") | generated `RegisterRoutes`, `FusionMessageBus` | 4 (Q-B) |
| G3 | Type-ref validators (`Validate<TValidator>()`) never run | `CompiledMessagingRegistry.BuildCompositeValidator` | 3 |
| G4 | Validation failure = `ErrorType.Fail` + joined string; Unauthorized = `Fail` | `LocalDispatcher` | 1, 3 |
| G5 | `default(Error)` NRE; LINQ + list per error | `Error.cs` | 1 |
| G6 | Offline enqueue skips shape validation | `LocalDispatcher.OfflineCommand*Async`, `FusionMessageBus.OfflineCommand*Async` | 6 |
| G7 | Replay rejection loses structure (string `Reason`) | `OutboxReplayer`, `SyncFailure` (JSON) | 4 |
| G8 | Fluent-only contracts are invisible to `[ValidatesAs]` | `Parser.IsValidatableType` | 2 |

## 2026-09-29 · D-P2 · built

- Built: YFex.State validation moved to YFex.Validation through generator hooks
- Decisions: user decided ⚑D22
- Tests: YFex.State.Tests 352, .Generator.Tests 39

### Detail

  `ConfigureValidation(bag)` (generated code only: `Show`, default `Profile`), `ValidationServices` (async rules; default empty).
- New `ValidationBag` (07 §2) + `ErrorItem`, `ValidationMessages.Catalog`, `FieldState` union, `AsyncValidationTicket`,
  `EmptyServiceProvider`; `[ValidationOptions]`, `[ValidateOn]`, `ValidateOn`, `ShowErrors`, `ServerOutcome`;
  `[Debounce]` now also targets properties/fields (delays async rules). `MvvmStateObject` INDEI = visible only, `ErrorItem`s.
- Validation generator: `Parser.Vm.cs` / `Emitter.Vm.cs`; `[ValidatesAs<T>(Prefix, Profile)]` and `[MapsTo]` in YFex.Validation;
  YFV0020–0025; every member's `Rules.X` also gets `Check(value, ref w, in path, ProfileId profile)` (runs Profile rules too).
- Tests: `YFex.State.Tests` 352 (36 new: `Validation/ViewModelValidationTests.cs`), `.Generator.Tests` 39
  (9 new: `ViewModelGeneratorTests.cs`; `GeneratorHarness.RunWithState` runs both generators so VM output is compiled).
  Dependents rebuilt: Mvvm, Collections, History (+Tests 60 ✔), Blazor, State.Smoke, YFex.Mvvm, Messaging(.Fusion/.Rpc),
  Validation.Smoke. YFex.State / State.Mvvm build with zero CS/IL warnings.

Acceptance: Phase 0 tests pass on the new path ✔ (only change: INDEI returns `ErrorItem`, so one assertion reads
`.Message`); 07 §10 ✔ except `ApplyServer` → `Queued` (needs the Cqrs results, Phase 3); `CustomerFormVm` end-to-end ✔
(borrowed rules, `[MapsTo]` both ways incl. `Address.City`, VM invariant, contract invariant via `ValidateAll`);
setting a valid value on a validated property (field rules + invariant re-run) = **0 bytes** ✔.

Deviations from 07 / 03 (normative text updated where noted):
- Hooks take `in T` and the batch hook goes through `OnUpdateCompleted` (D22; 03 §7 updated).
- Bag (07 §2 updated): `ReplaceAll(source, owner, ReadOnlySpan<Violation> | ref ViolationWriter | in ValidationResult)` —
  no `IPathMap?` parameter (it would box struct maps); map first with `MapPaths`. Added `ClearStale(path)` (Server +
  submit results, called by every hook), `HasFieldErrorsFor(path)` (invariant gate — `HasErrorsFor` would count the
  invariant's own output and make it skip itself), `ReplaceSubmitResult<TMap>`, `ApplyServer(in ValidationResult)`,
  `Profile`, `Show`, `ResetInteraction()`, `ToResult()`, `GetVisibleItems`/`GetAllVisibleItems`/`HasVisibleErrors`.
  Owner ids under `Field`: `FieldOwner = 0` (sync, own + borrowed), `AsyncOwner = 1`, `SubmitOwnerBase = 0x8000` (+ contract index).
- `ViolationSource.Manual` is always visible (like Server/Rule): app code that adds one wants it shown. Obsolete
  `Set(name, message, severity)` / `GetError` / `GetErrors` kept (Manual violation with `Detail`).
- Compatibility: a VM using the obsolete typeof attributes and no `[ValidationOptions]` gets `Show = Immediately` (old behaviour).
- `ValidateAll(string? profile = null)` exists on the ROOT generated VM; derived VMs chain through protected virtual
  `__vValidateAll` / `__vTryGetConstraints` / `__vTouch`. `IValidationSource` is implemented explicitly. `ValidateAll`
  does not re-run async rules (keeps their last result).
- Submit pass per contract: `T.Validate(in ToT(), ref w, profile)` remapped to VM paths; field violations the per-field
  rules already reported (same path + code) are dropped; stored under `SubmitOwnerBase + i`, cleared on edit of the path.
- Profiles: a `[ValidatesAs(Profile = p)]` contract is active when `bag.Profile.Includes(p)`; the bag starts with the
  first declared contract's profile. YFV0024 fires only for contracts that can be active together (no profile / same profile).
- `When` rules on VMs: changing the When member re-validates the guarded member. Borrowed per-keystroke checks skip the
  contract's `When` rules (they need the contract instance) — `ValidateAll` covers them.
- `ApplyServer` (Phase 2 half): generated `ApplyServer<TContract>(in ValidationResult)` → `Ok`/`Invalid` (`typeof`
  switch, folded by JIT/AOT) + `bag.ApplyServer` for identity paths. The `QueueableResult`/`CacheableQueryResult`
  overloads (`Queued`/`Failed`) are Phase 3 — they need `Error.Violations`.
- `ToT()`: positional parameters by name + initializer for settable/init members, nested members built recursively;
  unmapped required input → `public partial T ToT();` (you implement it, YFV0020 lists them); a user-written `ToT()` wins.
- New **YFV0025** (Warning): rules that cannot run on change (not a writable `[Observable]` of this class), and contract
  members matching a property inherited from a base VM (declare `[ValidatesAs]` on the declaring class — D22).
- YFex.Validation: `ViolationList.FromOwnedArray` (non-copying wrap for immutable exact-size arrays).
- Field display names: `ErrorItem` uses `"<VmType>.<Path>"` then the catalog's humanized fallback; the contract-key
  fallback of 10 §5 is not implemented yet.
- Name clash: a file with both `using YFex.State.Validation;` and `using YFex.Validation;` gets CS0104 on
  `ValidationResult` until the obsolete State type is removed → `using ValidationResult = YFex.Validation.ValidationResult;`.

Found while verifying (pre-existing, NOT caused by Phase 2):
- Field-form `[Observable] private T _x;` does not compile in the State emitter (it emits a `public partial` property
  without a definition part + a duplicate field: CS9249/CS0102). The Validation generator mirrors the field rule anyway.
- `YFex.Messaging.Tests` `LiveGeneratorTests`: tests `await` then call `Deactivate()` on another thread → DEBUG
  owner-thread assert (4–5 of 7 fail in isolation). `YFex.NavigatR.Tests`: 5 failures (route parsing / navigation
  direction; NavigatR does not reference YFex.State; `Navigator.cs` has uncommitted edits from another session).

## 2026-09-29 · D-P1 · built

- Built: core types, `YFex.Validation`, `YFex.Validation.Generator`, `.Testing`, `.Smoke` (native AOT clean)
- Decisions: user decided ⚑D21
- Tests: Validation.Tests 45, Validation.Generator.Tests 30

### Detail

attributes, `BuiltIn` checks + `BuiltInMessages` en/pt), `YFex.Validation.Generator` (types, module
initializer, `messages*.json` catalogs, YFV0040), `YFex.Validation.Testing`, `YFex.Validation.Smoke`
(native AOT publish: zero IL warnings, runs green), `.Tests` (45) and `.Generator.Tests` (30).
Acceptance status: 0 bytes for valid objects ✔ (hand-written and generated); invalid = one result array ✔;
diagnostics tested for every Phase-1 id ✔ (YFV0003/0004/0011 are fluent-only → Phase 3); caching test ✔;
YFex.Validation references only YFex core ✔.

Generator deviations (03 not yet rewritten):
- `[Pattern]` → cached `internal static readonly Regex` (CultureInvariant, 1 s timeout), **not** `[GeneratedRegex]`:
  a generator cannot rely on another generator (the Regex generator never sees our partial method).
- `Profile` is name-based: `ProfileId(string? Name)`; `Validate(in v, ref w, ProfileId profile)`; `default` = all.
  (Byte ids per compilation would not match across assemblies.)
- `Rules.X.Check(value, ref w, in path)` holds only **unconditional** rules; `When`/`Profile` rules run in the
  owner-aware `__Validate_X(in v, ref w, profile)` used by `Validate`/`ValidateMember`. Constraints come from
  unconditional rules only.
- `[Each]`: Required/NotEmpty stay on the collection (path `"Tags"`); every other rule targets elements (path
  `Rules.Tags.ItemPath` = `"Tags[]"` + index, `CheckItem`, `ItemConstraints`). A collection-level Length together
  with `[Each]` is therefore not expressible (use an invariant).
- `ValidateAt` = `Validator.ValidateAt<T>` (validates into an inner writer, re-targets paths with
  `FieldPath.Prefixed`; the combined template allocates only on failure). Nested members and validatable
  elements use it.
- Length codes: `len` (min,max), `len.min` (min), `len.max` (max). `NotEmpty` projects as `minLength: 1`.
- Async rules (`IAsyncValueRule<T>` via `[ValidateWith]`) are metadata only (`Rules.X.HasAsyncRules`); they run in
  the Cqrs context stage / State debounced path (Phases 2–3).
- Module initializer calls `ValidationSlots.Register<T>()` (the `&T.Validate` pointer is taken inside
  YFex.Validation → consumers need no `AllowUnsafeBlocks`). Generic, private and protected nested types are skipped.
- Inheritance: a derived validatable runs `Base.Validate` first; field ids continue after the base's members;
  lookups fall back to the base.
- StateObject-derived types are skipped until Phase 2 (partial-void hooks, 03 §7).
- YFV0012 = cycle through **non-nullable** nested members only (nullable links are normal trees).
- New: YFV0041 (invalid messages JSON). YFV0040 implemented in the generator: active only when the project has
  `messages*.json`; default culture = `messages.json` + `messages.<YFexDefaultMessageCulture>.json` (default `pt-BR`).
- Messages class = `<RootNamespace>.<LastSegment>Messages` (override: MSBuild `YFexMessagesClass`, needs
  `CompilerVisibleProperty`). `services.AddYFexMessages(...)` DI registration not done (YFex core has no DI
  abstractions reference) — compose with `new MessageCatalog(layers…)`.

Deviations from 02/03 (normative text not yet updated):
- **`using var w = new ViolationWriter(); X.Validate(in v, ref w);` does not compile** (CS1657: a
  `using` variable cannot be passed by `ref`). **Fix (02 §4 updated):** `using var scope = ViolationWriter.Begin(out var w);`
  — `[UnscopedRef] out` lets `Begin` return a `ViolationScope` holding a `ref` to the writer's storage;
  `w` stays an ordinary stack local passed by `ref` (no indirection, no allocation, same IL cost as
  try/finally). Writer state moved to an internal non-ref `ViolationStorage` (CS9050 forbids ref fields of
  ref struct type); the spill uses `ArrayPool<Violation>` directly instead of `RefArrayPoolBufferWriter`
  (a ref struct). Generated code and `Validator` use this pattern.
- `IndexPath` has no `AsSpan()` (a readonly struct cannot return a span over its own inline array);
  use `Count`, the indexer or `CopyTo(Span<int>)`. `RuleArgs` exposes `Buffer` (copy) for the same reason.
- `RawValue` adds `TryCompareTo` (non-throwing), `From(bool/TimeOnly/DateTime/Guid)`, `AppendTo(ref StableHash64)`;
  an `EnumCode` compares with Int32/Int64 by underlying value; units compare with plain numbers by amount.
  `FromEnum` stores the value **and** the `[EnumCode]` text (formatting uses the code).
- `OptionSet` distinguishes `IsEmpty` (= unrestricted, the default) from `AllowsNothing` (empty intersection).
- `Valid<T>` carries `Warnings`; `Validator.AssumeValid` exists for infrastructure that already ran the checks (Cqrs).
- `ValidationResult.MapPaths`: paths the map rejects become object-level.
- `RuntimeRules<T>` uses delegate `RuntimeRule<T>(in T, ref ViolationWriter)` + `RegisterConstraints`/`Clear`.
- `Quantity` moved to namespace **`YFex`** (2026-09-30; was legacy `Act.Utils`). Generators now reference `global::YFex.Quantity`.
- `MessageCatalog` lookup is culture-major (exact culture across all layers, then parent culture).


**2026-09-29 — Phase 2 done (D22 = ⚑D22 confirmed with refinements).**
- YFex.State → YFex.Validation. Old `IValidator`/`IAsyncValidator`/`ValidationResult`/`ValidationSeverity` and
  `[ValidateWith(typeof)]`/`[ValidateAsync(typeof)]` are `[Obsolete]` and still honoured — by the **Validation** generator
  through the hooks (`YFex.State.Validation.LegacyValidation`: code `state.legacy`, the old message in `Violation.Detail`).
- State generator: every writable, non-Task-notifier `[Observable]` gets `__OnValidate_X(in value);` after `NotifyChanged`
  + `partial void __OnValidate_X(in T value);`; every class gets `protected override void OnUpdateCompleted()` →
  `partial void __OnBatchValidated();`. `Validate_X` emission and the validator fields of the models are deleted
  (`ObservablePropertyModel.HasValidationHook` = the rule the Validation generator mirrors in `Parser.HasStateHook`).

## 2026-09-29 · D-P0 · built

- Built: `ObservableEmitter` fixed (bugs 1–3) plus INDEI wiring, CAS on the lazy bag, async fault route

### Detail

**2026-09-29 — Phase 0 done.** `ObservableEmitter` fixed (bugs 1–3). Extras found while fixing:
`StateObject.OnValidationCreated` (Mvvm INDEI is now wired automatically — before, `ErrorsChanged`
only fired after a manual `EnsureValidationWired()`), CAS on the lazy `Validation` bag (a thread-pool
async continuation could create a second bag), `StateObject.OnAsyncValidationFaulted` (fault route;
`[StateCommand]` has no error route yet either). Async results resume via `ConfigureAwait(true)`
(UI thread when a SynchronizationContext exists). Tests: `YFex.State.Tests/Validation/GeneratedValidationTests.cs`.

## 2026-09-29 · docs · decided

- Decisions: user decided ⚑D1–D20 in the design conversation; design approved

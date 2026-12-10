# 09 — Migration phases and acceptance

Each phase's state is in the README Phases table; what was built, deviations and test counts are in [log.md](log.md) and
[log-archive.md](log-archive.md).

## 1. Working rules (every phase)

1. **The decisions a phase needs ([decisions.md](decisions.md)) must be answered first.** A phase that depends on an open decision does not start.
2. `C:\Dev\YFex` is **not** a git repository: edits are live. Before a phase, copy every file the phase will touch to
   `C:\Temp\authz-backup\<phase>\<relative path>`. Write multi-line edit scripts to `C:\Temp\yfex-edits\*.py` (heredocs mangle
   backslashes and quotes).
3. **Other sessions:** YFex.Logging Phase 2 will touch `YFex.Cqrs` (logging stage), `YFex.Messaging.Rpc` (`TracingHandlerInvoker`,
   `CallContextMiddleware` propagation). Privacy Tier 1 is editing YFex core (`src/YFex/Privacy`) and `YFex/CLAUDE.md`. Before
   editing a shared file, check its modification time (`find … -newermt`). If it changed in the last hours, re-read it and coordinate.
   List every touched file in the phase's log entry.
4. Build/test with `--artifacts-path C:\Temp\authz-art -p:NuGetAudit=false` (RoselYn locks generator DLLs in `bin/`).
5. After each phase, record test counts (before → after) in the phase's log entry. A phase is done only when every listed suite is green, except
   the 5 known NavigatR failures (01 §4).
6. AOT: `YFex.Capabilities.AotSmoke` and `YFex.Validation.Smoke` publish with 0 trim/AOT warnings at the end of phases 1, 2, 5.

## 2. Z-P0 — Leaf contracts and `ValidityPeriod` (⚑Z1, ⚑Z2, ⚑Z3, ⚑Z13)

- YFex core: `ValidityPeriod` (`src/YFex/ValidityPeriod.cs`, converters, `ILogValue`) + tests in `YFex.Tests`.
- `YFex.Authorization.Public`: `ActorIdentity`, `ActorKind`, `ActorRelation`, `ActorScope`, `ActorContext` (AsyncLocal, `Enter`
  returns a restoring activation) + tests (flow across `await`, nesting, restore).
- **Leaf guard:** a test in Authorization.Tests asserts `.Public` references only `YFex` + BCL assemblies (no Tenancy, no DI).
- `YFex.Rules.csproj` gains a reference to `.Public` (nothing uses it yet); `YFex/CLAUDE.md` layer rule: "Rules may reference
  `YFex.Authorization.Public` only" (coordinate: the Privacy session also edits CLAUDE.md — edit only that line).

**Acceptance:** every suite of 01 §4 has the same counts; `YFex.Tests` and Authorization.Tests = previous + new; no behaviour change.

## 3. Z-P1 — Authorization core upgrade (repo + mechanical renames in consumers)

- Catalog syntax (⚑Z2): `[Permission("id", Name, Description)]` on `static partial Permission` properties; generator emits the
  property bodies, `Ids` consts, `All`, `Manifest`, module-initializer registration. Migrate every existing catalog (test catalogs,
  `ShopPermissions`, Capabilities/Search tests) and `Values.X` → `X`, attribute arguments → `Ids.X`.
- `PermissionKey.Declare`/`Ordinal` + process interner; `PermissionSet` (+ builder); unknown token ids dropped and counted.
- `[Union]` `Requirement`, `CompiledPolicy`, `AuthorizationVerdict`, `Denial`; evaluator `IsVisible/Authorize/AuthorizeAsync`.
- `IPermissionSource` + built-in sources; roles resolved once into a case-insensitive role set (D4).
- `IAuthorizationContext` rename (⚑Z4) everywhere (incl. `CallContext.Caller`); `Scope` as canonical text.
- `IAuthorizationConfiguration`/`AuthorizationBuilder` moved to `.Public`; `PolicyKey → CompiledPolicy` registry built lazily from DI.
- AspNetCore: `YFexAuthorizationMiddleware` + `AuthorizationContextCache`; accessor reads only (D6); problem details with reason.
- Generator: merge all `[RequirePermission]`, view-model command rows, metadata-name VM detection, catalog properties,
  AUTH006–007 (AUTH005 reserved, ⚑Z6).
- New `YFex.Authorization.Testing` and `YFex.Authorization.Benchmarks` (⚑Z18; budgets of 03 §8).

**Acceptance:** Authorization.Tests ≥ 41 + new (catalog syntax, sets, sources, verdicts, generator snapshots, analyzers);
AspNetCore.Tests ≥ 3 + (401/403 reason, one context per request); budgets met; all consumer suites unchanged.

## 4. Z-P2a — One message gate (⚑Z5–⚑Z8, ⚑Z17)

- Cqrs builder verbs record `Requirement`s; `.Authorize(Func<IAuthorizationContext,T,bool>)`, `.Authorize<TRequirement>()`,
  `.RequirePolicy`, `.RequireAnyPermission`; delete `AuthorizerKind/AuthorizerDescriptor/ICommandAuthorizer/IQueryAuthorizer`,
  `CommandPolicy.Authorize/QueryPolicy.Authorize`, `Build` evaluator parameters, `RequireRoles(string[])`.
- `CqrsAuthorizationConfiguration` exported automatically (message attributes merged, ⚑Z6); `IMessageAuthorization` called by
  LocalDispatcher, ValidatingHandlerInvoker, CallContextMiddleware, WolverineLocalDispatcher (full check) and FusionMessageBus (quick).
- Delete `CallAuthorization` + `[ThreadStatic]`, `AddYFexCqrsAuthorization`. Fail-closed startup check.
- Denials map to the **existing** `Error` for now (`ErrorType.Unauthorized` + message naming the missing permission) — the typed
  cases arrive in 2b.
- Authorization event descriptors (07 §5) + `Denied` emission through `Operations.MarkWith` (rate-limited per subject).

**Acceptance (new tests):**
- D1: requirements declared through `b.ForMessage<T>()`, through Cqrs configuration and through `[RequirePermission]` on a record
  are denied on LocalDispatcher, on a real RPC round-trip (Messaging.Rpc.Tests fixture) and on Wolverine.
- D3: `.RequirePolicy` with a registered handler allows and denies on dispatch; `.Authorize<TRequirement>()` sync + async.
- D4: role case-insensitivity identical on every path. D5: an uncatalogued Cqrs permission fails startup, listing it.
- `Denied` event captured with `LogCapture` (YFex.Logging.Testing) or a fake engine.
- Counts: Messaging.Tests ≥ 150 (+2 skipped), Messaging.Rpc.Tests ≥ 41, Rules.Admin.Tests 22 (adapted to the new verbs).

## 5. Z-P2b — `[Union]` Cqrs `Error` (⚑Z11)

- `Error` → `[Union]` tagged struct with `ErrorKind` and the cases of 03 §5.1; `Error.From(verdict)`; factories kept
  (`Validation`, `ApprovalRequired`); `ErrorResultException` unchanged in shape.
- Mechanical migration of the 114 `ErrorType` references (24 files: Cqrs, Messaging, Messaging.Rpc, Rules.Admin, Capabilities.Cqrs,
  tests); `RpcResultFormatters` write tag + case payload (wire v3); `WireFormatTests` updated.
- Client/VM helpers (`ApplyServer`, result extensions) switch on `Kind`.

**Acceptance:** `Forbidden(Denial)` with the missing permission and `Unauthenticated` round-trip over RPC; `ApprovalRequired` and
`ValidationProblem` round-trip unchanged in content; all suites of 2a still green with the same counts.

## 6. Z-P3 — Snapshots, versions, signals, actor writers (⚑Z9, ⚑Z3; split by ⚑ZD1–ZD7)

### 6.1 Z-P3a

- Move versions/signals/snapshot/context cache to Authorization; Rpc subscribes (invalidate `ICallPermissions`, disconnect on revoke).
- `ICallPermissions` returns `PermissionSnapshot` (payload only, ⚑ZD2); regenerate and re-check the proxy golden test.
- Client `UseServerPermissions()` → `SnapshotPrincipalAccessor`, **online only** (⚑ZD1, ⚑ZD3).
- `ActorContext` written by the adapters (HTTP, RPC, desktop session ⚑ZD4, client feed); Cqrs per-user cache scope reads it (⚑ZD5).

**Acceptance:** existing D29 tests (versioned reload, client refresh, revoke disconnect, anti-spoofing) pass unchanged in meaning;
new: client sees server grants and follows a signalled change; desktop host signals without RPC; HTTP applies a signalled change
on the next request; handlers run inside the caller's actor scope; a per-user query is never cached without a subject.

### 6.2 Z-P3b (⚑ZD8–ZD13)

- The server signs each snapshot it hands out as a `SignedBundle` (kind `authorization.snapshot`, [offline 05 §2](../offline/05-protecting-offline-data.md)) through
  YFex.Cryptography (`SignedPayload`, key rings, rotation); the client verifies before use and persists the signed bytes.
- Validity in the envelope (default 72 h, configurable); checked against trusted time when `YFex.Time` exists (⚑ZD7, [time](../time/README.md)).
- Offline start uses a persisted snapshot only after an offline sign-in established the subject (⚑ZD3, offline Phase 3).

**Acceptance (moved from 3):** offline start within/after validity; **a tampered snapshot (permission added, validity extended,
other subject) is rejected**.

## 7. Z-P4 — Rules, Rules.Admin, approvals (⚑Z2, ⚑Z12 as amended by crypto ⚑K12; ⚑ZD14–ZD18)

### 7.1 Z-P4a — no cryptography

- Typed `Permission` in Rules directives/tables/`ApprovalRequest`; Rules.Dynamic resolves ids at publish (unknown id → violation).
- `RuleAdminPermissions` catalog, typed options, gate requirements (`TablePublishRequirement` and friends); delete
  `Demand/PermissionFor`; actor and approver ids are subjects, not display names.

**Acceptance:** Rules.Tests 65, Rules.Admin.Tests ≥ 22, Messaging `RulesStageTests` green; new: unknown permission in a dynamic rule
rejected at publish; RuleAdmin publish actions visible only to holders of a publish permission (`IMessageAuthorization.IsVisible`);
option remap honoured; undeclared table permission fails startup.

### 7.2 Z-P4b — approvals on YFex.Cryptography (⚑ZD14–ZD22)

- Token family → Authorization as `ApprovalToken` v2 (⚑ZD16, ⚑ZD17, ⚑ZD19) on YFex.Cryptography (`MessageAuthentication`, ring
  `approvals/server`, `SignedPayload` with the installation evidence key for device tokens); **v1 dropped (⚑ZD22)**: `OverrideToken*`,
  `IDeviceKeyStore`, the v1 golden and its tests deleted, no cut-off option; split offline caps (amount cap in Rules, age policy in
  Authorization); `IDecisionBound` → Cqrs; `IApprovalBound` + `.RequireApproval`; `YFex.Cqrs.Approvals` (⚑ZD15) with
  `Approve(permission, digest)` (⚑ZD18); `IPermissionDirectory` replaces `IApproverDirectory` (⚑ZD21 actions); `IApprovalPolicySource` +
  separation of duties (⚑ZD20); `ApprovalEvents.Issued`/`Accepted`.

**Acceptance:** ~~golden test of v1 tokens~~ (dropped by ⚑ZD22); `.RequireApproval` round-trip incl. offline device token flagged; refusals
of 06 scenarios (other decision, other bound value, other scope, expired, tampered).

### 7.3 Z-P4c — approval-policy table (⚑ZD20; ⚑AP1–AP9)

- `YFex.Rules.Approvals`: `ApprovalPolicyTable` as a Rules.Admin rule-data host and an `IApprovalPolicySource`; per-scope,
  effective-dated rows change the approver, separation of duties or whether the approval is needed.

**Acceptance:** a published row changes the approval the gate asks for in its scope only; loosening needs `approvals.policies.relax`;
an offline replay uses the policy of the decision date; rows for messages without an approval are refused; clients follow versions
through `RuleSetSync` and refuse tampered signed versions; AOT smoke clean.

## 8. Z-P5 — Capabilities, Search, NavigatR, view-model commands (⚑Z19)

- Capabilities on `CompiledPolicy` per `PolicyKey`; `ActionGate` `[Union]` + `NeedsApproval`; remove reflection; search filters.
- NavigatR: verdict-based denial text; optional re-check on signals.
- State generator hook `__OnCanExecute_<Command>` + Authorization generator implementation (⚑Z19) + re-check on signals.

**Acceptance:** Capabilities 28 / 7 / 5 ≥, NavigatR 129 passed (+ new), State tests unchanged + hook tests; D12 regression test (a
capability whose message needs two permissions is hidden from a caller holding one); AotSmoke clean.

## 9. Z-P6 — Impersonation (⚑Z14)

- `PolicyTenantImpersonationGate`, `ImpersonationRestrictions`, `ActorContext` relation on HTTP; RPC `AllowImpersonation()`;
  `ImpersonationStarted` event.

**Acceptance:** Tenancy.Tests 27 ≥, Web.Data.Tests 30 ≥; new: role-granted `tenant.impersonate` works; restricted permission
denied with `RestrictedWhileImpersonating`; real actor visible in `ActorContext` for the whole request; RPC parity.

## 10. Z-P7 — With the features that need them (Tier 2)

### 10.1 Z-P7a — Site presence (⚑Z20)

- `Requirement.SitePresence(maxAge)`, `DenialKind.SitePresenceRequired`, Cqrs `ErrorKind` + RPC
  mapping (like `ReauthenticationRequired`), `.RequireSitePresence(TimeSpan)`, `IAuthorizationContext.PresenceAt` reading the
  `presence_at` claim. Built ahead of its producer (authentication AN-P7 / installations I6), tested with a fake claim. **Acceptance:** fresh presence allows; missing, old or
  unparseable presence denies with the typed reason; visibility unchanged; AOT 0 warnings.

### 10.2 Z-P7b — Run-as resolver (⚑RA1–RA12)

- [10](10-run-as-context.md), requested by Jobs D2 and, since 2026-11-27, by YFex.Studio Reactions (⚑RA12): the caller for a stored actor through the configured sources. Blocks Jobs D2b and Studio CR1 step R6. **Acceptance:** as in 10 §6, plus a reaction run as its author is refused after the author loses the permission.

### 10.3 Z-P7c — Reasons for denials (⚑Z21)

- Request from [rules 04](../rules/04-explanations-for-ui.md) ⚑RX29, approved 2026-11-23 (⚑Z21): `Denial.ToWhy(IMessageCatalog, CultureInfo)`
  → core `YFex.Reasons.WhyReport` (kind `Denied`; items for the missing permission's title, the policy, step-up / presence
  requirements, the unavailable module via `ExplainUnavailable`), so a "why" control explains a disabled command with the same
  model Rules uses. No wire change: `Forbidden` already carries the `Denial`, the client builds the report. **Acceptance:** each
  `DenialKind` gives a report with a stable `WhyKey` (`permission:{id}`, `policy:{name}`); texts from the catalog in en + pt.

### 10.4 Z-P7d — The other Tier 2 items

Temporary grants service + store (⚑Z13), justification requirement, Audit core-contract emission of the authorization events (⚑Z17),
`YFex.Authorization.Data` (⚑Z18), user impersonation, Privacy reveal integration (07). Each lands with its feature and its own
acceptance tests.

## 11. Documentation updates (end of each phase)

`YFex.Authorization/README.md`; `YFex/CLAUDE.md` (solution map + Common Tasks rows "Caller identity", "Require permissions");
`docs/internal/authorization-design.md` and `authorization-capabilities-overview.md` status → "Superseded by
authorization-consolidation/"; audit 02 (ActorContext lives in `YFex.Authorization.Public` per ⚑Z3, `audit.reveal*` dropped per ⚑Z15, events via core probes per ⚑Z17); [privacy
08 §10](../privacy/08-integrations.md) (catalog registration via module initializer); validation 13 (D34 tokens moved/renamed).


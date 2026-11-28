# YFex.Authorization — Consolidation of every "who may do/see what" mechanism — Design

> **Status:** APPROVED (2026-10-02). All decisions **⚑Z1–Z19 are confirmed** by the user (table at the end, with the final wording).
> Implementation follows [09-phases-and-acceptance.md](09-phases-and-acceptance.md) (Phases 0–6 done; **4c built 2026-11-27** on the
> recommendations of ⚑AP1–AP9, which stay **pending** until the user reviews them — table "Phase 4c decisions" below; Phase 3 decisions
> P1–P7, Phase 3b decisions S1–S6 and Phase 4 decisions A1–A5 at the end). No NuGet package is
> added: everything uses the BCL (`HMACSHA256`, `ECDsa`, `FrozenDictionary`) and projects that already exist.
> **Audience:** the sessions that implement the phases. Read this file, then the file your phase needs.
> **Normative vs sketch:** names in code blocks are normative unless marked `// (sketch)`. Where a decision changed a detail of a
> later file, **this README's decision table wins**.
> **Supersedes:** `../authorization-design.md` and `../authorization-capabilities-overview.md` (most of them was implemented;
> [01](01-current-state-and-inventory.md) §1 lists what exists).
> **Out of scope, separate design:** offline operation on a standalone device vs a shop LAN with a local "store server", including
> how cached authorization data is protected against tampering — `../offline/` (separate session). This design only
> defines the snapshot format and its integrity hook (05 §2).

## Why

YFex already has a good authorization library. Most libraries consume its contracts. The problems are the **seams around it**
(full inventory with paths: [01](01-current-state-and-inventory.md)):

- **D1 (security):** `[RequirePermission]` on a message and `b.ForMessage<T>()` fill a table that **no CQRS dispatcher reads**. Only
  HTTP enforces it.
- **D2/D3:** Cqrs has its own authorizer vocabulary over `ClaimsPrincipal`. `.RequireAuthorization("x")` and `.Authorize<T>()`
  **always deny**. Messaging.Rpc needs a `[ThreadStatic]` hand-off to avoid rebuilding the caller's context.
- **D7/D8:** permission versions, change signals and the permission snapshot live inside the RPC transport. Desktop/HTTP hosts and
  client UIs cannot use them.
- **D9/D10:** Rules has a private approval-token system and Cqrs a second "does user X hold P" directory. Privacy reveal,
  impersonation and plain commands need the same mechanism.
- **D11:** impersonation reads a raw case-sensitive claim, ignores roles, works only over HTTP and loses the real actor.
- **D12:** search/AI show actions using one permission per capability, then dispatch denies them.
- **D5:** Cqrs and Rules permissions are never checked against catalogs, so a typo is an approval nobody can give.

## The mental model

```
   DECLARE (once, where it belongs)            COMPILE (startup, one table)                 ASK (runtime, one evaluator)
 ┌───────────────────────────────────┐    ┌───────────────────────────────────────┐    ┌────────────────────────────────────────┐
 │ catalogs   [PermissionCatalog]    │    │ catalog check (Cqrs, Rules, routes…)  │    │ IMessageAuthorization  (dispatchers)   │
 │ messages   aggregate configuration│───►│ PolicyKey → CompiledPolicy            │───►│ IPolicyEvaluator.IsVisible (UI/search) │
 │            (attribute also works) │    │   permission mask + roles + resource  │    │ verdict: Allowed | Unauthenticated |   │
 │ screens    [RequirePermission] VM │    │   + policy + approval + justification │    │  Forbidden(missing) | ApprovalRequired │
 │ commands   [RequirePermission]    │    │ caller context per (subject, scope,   │    │  | JustificationRequired               │
 │            on [StateCommand]      │    │   version) — bitset, cached           │    │ events → core probes (logging/audit)   │
 │ data       [Sensitive] (Privacy)  │    │                                       │    │                                        │
 └───────────────────────────────────┘    └───────────────────────────────────────┘    └────────────────────────────────────────┘
```

## One example, end to end

```csharp
// ✍ Dev writes — the catalog declares Permission properties; the generator implements them (⚑Z2)
[PermissionCatalog]
public static partial class SalesPermissions
{
    [Permission("sales.void", Name = "Cancelar venda")]                 public static partial Permission SaleVoid { get; }
    [Permission("sales.void.approve", Name = "Aprovar cancelamento")]   public static partial Permission SaleVoidApprove { get; }
}

b.Command<VoidSale, Receipt>()                                                     // aggregate configuration
    .RequirePermission(SalesPermissions.SaleVoid)
    .RequireApproval(SalesPermissions.SaleVoidApprove, bind: command => command.SaleId);

public partial class SaleViewModel : PageViewModel
{
    [StateCommand, RequirePermission(SalesPermissions.Ids.SaleVoid)] private Task VoidAsync(CancellationToken ct) => …;   // attributes use Ids
}
```

**Result, with no other code:** the Void button is disabled for cashiers without `sales.void`. Search and the AI agent offer "Cancelar
venda" only to holders. The server (LocalDispatcher, RPC, Wolverine, HTTP) denies non-holders with `Error` case
`Forbidden(missing: sales.void)`. A holder gets `ApprovalRequired`, which opens the same supervisor dialog the rules engine already
uses. The approval is a signed token bound to that sale. Offline tokens are capped and flagged. Issuance, use and server-side denials
are emitted as authorization events through the core probes, with the real actor, even during impersonation.

## Files

| # | File | Content |
|---|---|---|
| 01 | [01-current-state-and-inventory.md](01-current-state-and-inventory.md) | every seam with paths, defects D1–D19, false positives, test baseline |
| 02 | [02-target-model.md](02-target-model.md) | home, layering, ownership table, thin adapters, public surface |
| 03 | [03-permissions-and-evaluation.md](03-permissions-and-evaluation.md) | catalogs, interned ordinals + `PermissionSet` (with real usage examples), caller context + sources, `Requirement`/`CompiledPolicy`, verdict + `[Union]` `Error`, startup validation, analyzers, budgets |
| 04 | [04-gates-messages-routes-capabilities.md](04-gates-messages-routes-capabilities.md) | CQRS single gate (before/after), Rules.Admin, NavigatR, view-model commands, Capabilities/Search/AI, HTTP |
| 05 | [05-snapshots-versions-signals.md](05-snapshots-versions-signals.md) | what moves out of Messaging.Rpc, signed `PermissionSnapshot`, client + offline hook, signals |
| 06 | [06-approvals-grants-impersonation.md](06-approvals-grants-impersonation.md) | approvals (from Rules), temporary grants + core `ValidityPeriod`, impersonation, `ActorContext`, justification |
| 07 | [07-data-access-privacy-audit-logging.md](07-data-access-privacy-audit-logging.md) | reveal = classification × requirement, one reveal family, consent ≠ permission, logging, events through core probes |
| 08 | [08-old-to-new-mapping.md](08-old-to-new-mapping.md) | every old type/member → new, with phase |
| 09 | [09-phases-and-acceptance.md](09-phases-and-acceptance.md) | working rules, phases 0–7, acceptance criteria, doc updates, implementation log |

## Open questions (not blocking Phases 0–6)

- **Farms:** which shared store backs `IPermissionVersions` (Postgres row, Redis, bus-fed in-memory)? Today in-memory only.
- **Roles catalog:** should app roles get a `[RoleCatalog]` (display names + default role → permission map for an admin screen),
  like permissions? Today roles are free strings from the identity provider.
- **Identity provider claims shape** for `scoped_role`/`scoped_permission` and the RFC 8693 `act` claim (user impersonation).
- **Offline/LAN topology** — owned by the `offline` (YFex.Offline) design (see the status block).

## Decisions (⚑Z) — CONFIRMED 2026-10-02

| ⚑ | Decision (final) | Details |
|---|---|---|
| **Z1** | Repo **`YFex.Authorization`** is the single home. **No authorization contract in YFex core.** The leaf assembly `YFex.Authorization.Public` (references only YFex core + BCL) carries the types lower libraries need. YFex core only gains the generic `ValidityPeriod` (Z13). | 02 §2 |
| **Z2** | `Permission`/`PermissionKey` stay in `.Public`. YFex.Rules may reference **`.Public` only** (YFex/CLAUDE.md layer rule updated in Phase 0) and takes typed `Permission`; dynamic JSON specs keep strings, resolved against declared ids at publish ("both options"). **Catalog syntax:** `[Permission("id", Name = "…")] public static partial Permission X { get; }`; the generator implements the property and emits `Catalog.Ids.X` (`const string`) for attribute arguments. Code uses `SalesPermissions.SaleVoid` (no `Values.`); attributes use `SalesPermissions.Ids.SaleVoid`. Ids are always explicit (never derived from names). | 03 §1 |
| **Z3** | `ActorIdentity`, `ActorKind`, `ActorRelation`, `ActorScope`, `ActorContext` live in **`.Public`** (owner = the writer = Authorization adapters; Audit/Logging/Tenancy/Cqrs only read). `.Public` must stay a leaf (core + BCL; a test enforces it), so `IAuthorizationContext.Scope` is the canonical scope **text**, not `ScopeIdentity`. Supersedes `YFex.Auditing.ActorContext` in audit 02. | 06 §4 |
| **Z4** | Hard renames, no shims: `IAuthContext`→`IAuthorizationContext` (+ `AuthorizationContext`, `IAuthorizationContextFactory`), `[PermissionMeta]`→`[Permission(...)]` (Z2), Capabilities `Authz`→`Authorization`, `CallContext.Auth`→`Caller`. | 08 |
| **Z5** | One message policy table: Cqrs configuration verbs record `Requirement`s exported to the Authorization registry; every dispatcher asks `IMessageAuthorization`. Behaviour change: `ForMessage<T>()` rows and `[RequirePermission]` on message types become enforced on CQRS dispatch. | 04 §2 |
| **Z6** | **No AUTH005 for now.** `[RequirePermission]` on CQRS records keeps working and feeds the same table (enforced per Z5); configuration stays the recommended place. | 04 §2.3 |
| **Z7** | Break the Cqrs authorize API: lambdas get `IAuthorizationContext`; `ICommandAuthorizer/IQueryAuthorizer` → `IAuthorizationRequirement<T>` / `IAsyncAuthorizationRequirement<T>` (DI singletons, actually executed); `RequireRoles(string[])` removed; `RequireAuthorization(string)` → `RequirePolicy(PolicyName)`. | 04 §2.2 |
| **Z8** | Server dispatch = full (async-capable) check with a synchronous fast path; UI/search = quick check, undecidable = hidden, refined by `VisibleWith` on requirement classes; inline lambdas don't affect visibility. | 04 §2.4 |
| **Z9** | Versions/signals/snapshot move to Authorization; clients `UseServerPermissions()`; the persisted snapshot is **server-signed and verified before use**, offline validity configurable. Storage protection, LAN "store server" and trust/pairing are delegated to the `offline` (YFex.Offline) design. | 05 |
| **Z10** | Interned ordinals (declared ids only) + `PermissionSet` bitset; undeclared token ids dropped (never granted); no runtime-registered permissions for now (possible later "runtime catalog" for Composer). | 03 §2 |
| **Z11** | `[Union]` `AuthorizationVerdict`, **and the Cqrs `Error` becomes a `[Union]` tagged struct** (`ErrorKind` tag; cases `NotFound`, `Failed`, `Unauthenticated`, `Forbidden(Denial)`, `ValidationProblem`, `Conflict`, `ApprovalRequired`) as its own step in Phase 2 (2b). | 03 §5 |
| **Z12** | Approvals move to Authorization as `ApprovalToken*` (rename of `OverrideToken*`, byte-identical payload, golden test); `IDecisionBound` → Cqrs; `IApproverDirectory` → `IPermissionDirectory`; `.RequireApproval(permission, bind)` + `Approvals.Commands.Approve` replace `RuleAdmin.Commands.ApproveDecision`. | 06 §1 |
| **Z13** | `TemporaryGrant` (no escalation, ≤ 24 h default, signals on start/expiry, events) lives in Authorization; its validity window is the new reusable core type **`ValidityPeriod`** (also used by `ApprovalToken`, `PermissionSnapshot`, later rules/consent/legal holds/logging TTL). Logging's verbose override stays in Logging, protected by `logging.verbose.enable`. | 06 §2 |
| **Z14** | Impersonation through `PolicyTenantImpersonationGate` (`tenant.impersonate` on the real actor), `ImpersonationRestrictions` mask, `ActorContext` relation; RPC parity in Phase 6; user impersonation with its feature. | 06 §3 |
| **Z15** | One reveal family `privacy.reveal.personal/identifier/sensitive` (library-level data protection, domain-agnostic); Audit keeps only `audit.read` / `audit.read.all`. | 07 §2 |
| **Z16** | YFex.Jobs execution policy untouched, no rename. | 01 §2.7 |
| **Z17** | Authorization events are emitted through the **core probe contracts** (`YFex.Diagnostics.Operations` now; Audit's core contract when Audit Phase 0 exists). No `IAuthorizationEvents` interface. Only server-side (authoritative) denials, rate-limited per subject. | 07 §5 |
| **Z18** | New now: `YFex.Authorization.Testing`, `YFex.Authorization.Benchmarks`. Later with a role-admin feature: `YFex.Authorization.Data`. | 02 §2 |
| **Z19** | Phase 5: the Authorization generator implements a new State hook `__OnCanExecute_<Command>` + re-check on signals. | 04 §4 |

## Phase 3 decisions — CONFIRMED 2026-10-04

The cryptography design (approved 2026-10-04, after this one) reserves every signature to YFex.Cryptography (⚑K3), whose signing
APIs arrive in its Phase 2; the offline design made the persisted snapshot a `SignedBundle` of kind `authorization.snapshot`.
**User rule:** questions about signing, cryptography or hashing wait until YFex.Cryptography is done in its own session. Existing
code that already meets a need may be used; anything else is set apart in 09 ("Deferred until YFex.Cryptography").

| # | Decision (final) | Where |
|---|---|---|
| **P1** | Phase 3 is split. **3a** (now): versions, signals, context cache, snapshot moved to Authorization; `ICallPermissions` returns the (unsigned) `PermissionSnapshot`; client `UseServerPermissions()` online only; actor writers. **3b** (after YFex.Cryptography Phase 2 and the offline bundle format): signing, verification, persisted offline copy. No interim ECDsa inside Authorization. | 09 Phase 3 |
| **P2** | `PermissionSnapshot` is **payload only** (subject, authenticated, scope, version, sorted permission ids, sorted roles, relation). Issue time, validity, key id and signature belong to the signed envelope (3b). Supersedes the `Validity`/`KeyId`/`Signature` members of the 05 §2 sketch. | 05 §2 |
| **P3** | A persisted snapshot is used offline **only after an offline sign-in established the subject** (offline design: "no snapshot, no offline login"). Until then a client started without a connection is anonymous. The 09 acceptance "offline start within/after validity" moves to 3b / offline Phase 3. | 05 §3 |
| **P4** | Desktop/POS hosts get a **process-wide session actor** (`ActorContext.SetSession`/`Session`) under the `AsyncLocal` scope; `AmbientPrincipalAccessor` is process-wide (`SignIn`/`SignOut`, re-resolved after a signal). Request adapters always enter a scope (`ActorScope.Anonymous` for anonymous callers) so a server never falls back to a session. | 06 §4 |
| **P5** | `ICacheScopeContext.User : ClaimsPrincipal` → `string? Subject`; default = `ActorContext.Current` subject; a `ScopedByUser()` query with no subject is **not cached** (it used to share one key across users; `Identity.Name` was not unique either). | 08 |
| **P6** | `ICallPermissions` changes its return type (hard break, like ⚑Z7); proxies regenerated through the golden test. | 08 |
| **P7** | Snapshot validity uses a plain `TimeProvider` until trusted time exists; the reusable trusted-time library is `../time/README.md` (⚑T1–T7 approved 2026-10-04). | 05 §3, `../time` |

## Phase 3b decisions — CONFIRMED 2026-10-15

Context: YFex.Cryptography (signatures, rings), YFex.Installations (`SignedBundle`, `BundleVerifier`, `BundleStore`, `BundlePublishers`)
and YFex.Time (`TimeProvider.GetTrustedNow()`) exist, so 3b builds on them. No interim crypto in Authorization (P1).

| # | Decision (final) | Where |
|---|---|---|
| **S1** | **Own publisher key.** Snapshots are signed by the ring `authorization/snapshots` (publisher `"authorization"`), never by the tenant's roster key. The ring's public keys reach installations in a tenant-signed `authorization.publishers` bundle. The endorsement code is the generic Installations version (`PublisherKeySet`, `EndorsedPublisherKeys`, central `PublisherEndorsement`), and its payload is byte-identical to Offline's `offline.publishers`. | 05 §2 |
| **S2** | **Transport = a new plain RPC call**, `IPermissionSnapshotIssuer.IssueAsync()`, which returns the `SignedBundle` wire bytes. The server signs only the snapshot it resolved itself, for the authenticated `CallContext` caller × the asserted installation (audience). The client asks again when the live snapshot changes and when the stored copy is past half its validity. `ICallPermissions` is unchanged. Plain calls carry the bus headers through the new public Messaging.Rpc `CallContextClientHeaders`. | 05 §3 |
| **S3** | **The time policy is configurable.** `ISnapshotTimePolicy` with the built-ins `SnapshotTimePolicy.Refuse` (default, fail closed: refused when `TrustedInstant.IsUsableForSecurity(10 min)` fails) and `SnapshotTimePolicy.AllowFlagged` (device clock, result flagged `TimeTrusted = false`), or an app implementation. Supersedes P7's "plain TimeProvider". | 05 §3, `../time` ⚑T11 |
| **S4** | Two projects in the Authorization repo. **`YFex.Authorization.Installations`** (installation side, no central code; the user's offline rule) holds the kinds, the codec, the RPC contract and proxy, `SignedPermissionSnapshots` (store + restore) and the refresh service. **`YFex.Authorization.Installations.Central`** holds `PermissionSnapshotSigner`, the issuer service and the endorsement wiring. | — |
| **S5** | Envelope fields: kind `authorization.snapshot`, audience = the asserted installation, stream = `authorization.snapshot/` + hex(SHA-256(subject · 0 · scope))[..32] (ASCII, no personal data in stream names), version = issue time in Unix ms (max(previous + 1), so it survives restarts; the permission version stays in the payload). Validity is 72 h by default, configurable from 1 h to 14 d. | 05 §2 |
| **S6** | Nothing is restored automatically at start (P3). Offline sign-in calls `TryRestoreAsync(subject, scope)`. The result is `Restored` (applied to `SnapshotPrincipalAccessor` by `RestoreAndApplyAsync`), `Missing` or `Refused(reason)`. Storage is the installation's `BundleStore` (floors, re-verified at every load). | 05 §3 |

## Phase 4 decisions — CONFIRMED 2026-10-04

Context: YFex.Cryptography delivered the library side of approval tokens (crypto 12 §5 "Handoff to Authorization": HMAC key ring
`approvals/server`, domain `yfex.approval.v2`, v1 verification through `MessageDomain.Raw`, signing keys, v1 golden
`YFex.Rules.Tests/Golden/approval-token-v1.tsv`). **Crypto ⚑K12 supersedes the "byte-identical payload" part of ⚑Z12:** new tokens
are v2 (SHA-256 decision digest, domain separation); v1 tokens keep verifying for one validity window. **All token cryptography uses
YFex.Cryptography** (user, 2026-10-04).

| # | Decision (final) | Where |
|---|---|---|
| **A1** | Phase 4 is split. **4a** (no cryptography): typed `Permission` in Rules (directives, tables, `ApprovalRequest`; Rules.Dynamic resolves ids at publish), `RuleAdminPermissions` catalog, typed `RuleAdminOptions`, gate requirements instead of `Demand`/`PermissionFor`. **4b**: approval tokens v2 on YFex.Cryptography, `.RequireApproval`, the Approve command, `IPermissionDirectory`, approval events. | 09 Phase 4 |
| **A2** | The Approve command lives in a new project **`YFex.Cqrs.Approvals`** (YFex repo, next to Cqrs; imports the Messaging.Rpc targets like Rules.Admin so its RPC contract is generated). YFex.Cqrs cannot host it: it has no RPC generation and cannot reference the token issuer. | 06 §1.1 |
| **A3** | `IApprovalBound`, `ApprovalToken`, `IApprovalTokenIssuer`/`IApprovalTokenVerifier` live in **`.Public`** (the gate in the runtime reads the tokens off any message); `IDecisionBound : IApprovalBound` lives in YFex.Cqrs; implementations in the Authorization runtime on YFex.Cryptography. | 06 §1.1 |
| **A4** | v2 token body = kind, approver **subject** (never the display name), permission id, decision digest (`Hash256`), **approver scope** (a supervisor of store A cannot approve for store B), validity (`ValidityPeriod`), key id. | 06 §1 |
| **A5** | Wire break (like ⚑Z7/P6): `Error.ApprovalRequired` also carries the digest (RPC wire v5); `Approve(permission, digest)` replaces `ApproveDecision(permission, fingerprint)`. `.RequireApproval(p, bind: c => c.X)` digests the message type + the bound value; bound values are `string`, `Guid`, integers or core types with canonical bytes. | 06 §1.3 |

| **A6** | (confirmed 2026-10-15) **Device tokens are signed by the installation's evidence key** (TPM, YFex.Installations) and verified through `IInstallationKeyDirectory`; the v2 body names the `InstallationId` and the evidence `KeyId` (installations 07 §4). **Age is measured against the decision time** of the offline envelope (`Provenance.DecidedAt`, Offline Phase 3; falls back to now until then), not the replay time (fixes F7). The token's installation must be the installation that decided the command (site-broker tokens, `ApprovalTokenKind.Site`, are the Offline Phase 4 exception). `IDeviceKeyStore` stays `[Obsolete]` in Rules until the v1 cut-off. | 06 §1, installations 07 §4 |
| **A7** | (confirmed 2026-10-15) **Configurable approval policies, in two steps.** 4b builds the mechanism: `IApprovalPolicySource` (the code-declared `.RequireApproval` is the default; a data source may tighten or override it) and **separation of duties** (the approver may not be the requester; on by default, opt-out per policy). A later phase (4c) adds a Rules.Admin approval-policy table (published, cached, signed like rule data). "A category" = a permission held through a role; "a person" = a permission granted to that person only (no new approver concept). | 06 §1.3 |

| **A8** | (confirmed 2026-10-15) **Approver that cannot be re-checked** (device/site tokens), configurable per situation, never a startup exception (a startup warning when device approvals are on and no `IPermissionDirectory` is registered): `WhenNoDirectory` (default `Refuse`), `WhenUnknownApprover` (default `Refuse`), `WhenDirectoryUnavailable` (default `Defer` = review queue, retried; behaves like `Refuse` with the reason kept until Offline Phase 3's queue exists); alternatives `AcceptAndFlag` or a custom `IUnverifiedApproverHandler`. Every non-refused outcome is flagged ("approver not re-checked"). `IPermissionDirectory` has no default implementation; Testing ships `FakePermissionDirectory`. | 06 §1 |

| **A9** | (confirmed 2026-10-15) **v1 is dropped.** No deployment uses the Rules approval tokens, so there is nothing in flight: 4b builds v2 only, deletes `OverrideToken*`/`IDeviceKeyStore`, the v1 golden (`approval-token-v1.tsv`) and its tests, and needs no cut-off option. Supersedes crypto ⚑K12's "v1 verified for one `MaxAge`" and installations 07 §4's `[Obsolete]` period. | 09 Phase 4b |

All Phase 4 decisions are confirmed. **4b DONE 2026-10-16** (A9 re-confirmed by the user that day; files, deviations and counts in the 09
log). **4c BUILT 2026-11-27** (⚑AP1–AP9 pending, table below).

## Phase 4c decisions — PENDING (built on the recommendations 2026-11-27; the user reviews them later)

4c is the Rules.Admin approval-policy table of ⚑A7: rows that admins publish (versioned, effective-dated, signed and synced like rule
data) change who approves a message, whether separation of duties applies and whether the approval is needed, per scope. Build log:
09 "Phase 4c". The user said on 2026-11-27 to build it and check the decisions later, so each row below is the built option and stays
pending; changing one is a follow-up change.

| ⚑ | Topic | Built (recommended) | Rejected alternatives |
|---|---|---|---|
| **AP1** | Hosting | `ApprovalPolicyTable : IRuleSetHost, IApprovalPolicySource` in the new project `YFex.Rules/src/YFex.Rules.Approvals` (references YFex.Rules + `YFex.Authorization.Public` only), rule set `authorization.approvals`, table `approval-policies`. Rules.Admin's `PublishTable`, history, diff, `IRuleAuditSink`, `IRuleDataSigner`, `GetSignedRuleData`, `RuleSetSync` and `KeyValueRuleDataCache` run on it unchanged; `Simulate` returns an empty report, "rule as applied" returns nothing. YFex.Rules gained `RuleCatalog.Of(...)` so a non-generated host lists its table. | a new `RuleDataKind` with its own commands (second pipeline); a real `[DecisionTable]` (outputs are rule directives, not policy fields); YFex.Tenancy scoped overrides (A7 chose Rules.Admin; no signing or sync there) |
| **AP2** | Row shape | `ApprovalPolicyRow(Id, Message, Approval?, ApprovedBy?, SeparationOfDuties, Required, Note)`; `Message` is the value object `ApprovalMessageName` (type full name, `Of<T>()`, `Is(Type)`, `TryParse`, implicit `string`); switches are `ApprovalSwitch {Unchanged, On, Off}`. Stored as the Rules row document `{"rows":[{"id","note","cells":{…}}]}`. First matching row wins. | free JSON rules; combining rows of several scopes |
| **AP3** | Scope | One tier, `Scope`, holding the `TenancyPath` text (`ApprovalPolicyTable.TierPathOf(scope)`; `TenancyPath.None` = every scope). Lookup: the caller's scope, then each parent, then the code policy. Avoids the 4-tier limit of Rules (`TenancyPath` has 8 levels). | one Rules tier per `TenancyPath` level |
| **AP4** | Hook signature (breaking, `.Public`) | `IApprovalPolicySource.Resolve(in ApprovalPolicyQuery query, ApprovalPolicy current)`; `ApprovalPolicyQuery(MessageType, Scope, At)`; the Cqrs gate fills the caller's scope and `ApprovalOrigin.DecidedAt ?? now`. | the source reads the caller itself (hidden dependency; a replay would use the replay time) |
| **AP5** | Loosening | Publishing needs `approvals.policies.publish` (the table's `PublishPermission`, checked by the RuleAdmin gate). Rows that switch an approval off or switch separation of duties off also need `approvals.policies.relax`, checked at publish against `IPrincipalAccessor` (no caller = refused). | publish permission alone; a `sealed:` flag on `.RequireApproval` (touches the Cqrs builder) |
| **AP6** | Which messages | New `.Public` contract `IApprovalDeclarations` (`ApprovalDeclaration(MessageType, Declared?, RaisedByRules)`), implemented by `YFex.Cqrs.Approvals` (`RegistryApprovalDeclarations`, from the `CompiledMessagingRegistry`; registered by `AddYFexCqrsApprovals`). A row naming another message, or an approval a `.RequireApproval`-only message never asks for, is refused at publish; without declarations every row is refused. The table cannot add an approval to a message on its own. | any message bound to its type only (one token would approve every operation) |
| **AP7** | Search/AI "needs approval" | Not in 4c: request to YFex.Capabilities (`ActionGate.NeedsApproval` should ask the policy sources; today it reads `RulesStage.DeclaredApproval`). The server check stays authoritative. | building it here |
| **AP8** | Time and offline | The version in force on the decision date (UTC date of `ApprovalPolicyQuery.At`), newer version on the same date wins; the last 16 versions per scope are kept (`keepVersions`). Devices get the table through `RuleSetSync`, verified when an `IRuleDataVerifier` is registered. | always the newest version; the tenant's local date (needs a zone source) |
| **AP9** | Atlas F32 / F40 | Not settled by 4c. F32 (⚑EG5) gets a note: both approval patterns end in the same tokens and the table configures both. F40 (⚑EG13) gets a note: Jobs' `IJobChangePolicy` could read `IApprovalPolicySource`. | settling ⚑EG5 / ⚑EG13 here |

**Ecosystem fit (4c):** used — YFex.Rules (store, row document, diff, signing hooks), Rules.Admin (publish pipeline, gate, sync),
YFex.Authorization.Public (hook, `Permission`, `IPrincipalAccessor`), YFex.Cqrs (gate) and YFex.Cqrs.Approvals (declarations), core
`TenancyPath`, YFex.Validation (violations), YFex.Localization (`ApprovalPolicyText` keys, pt texts, permission titles), YFex.Offline.Rules
(signing, through `IRuleDataSigner` / `IRuleDataVerifier`), YFex.Persistence (device cache), YFex.Audit (through `IRuleAuditSink`, no new
code). Fits, the library lacks a feature — YFex.Capabilities (⚑AP7); YFex.UI data grid / YFex.Studio for an editor screen (no editor in 4c).
Better placement — none found. Not a fit — the other libraries of the map (no role in policy lookup or publishing).

**Requests to other libraries (4c):**

| Library | Change | Breaking | Decision | Needed by |
|---|---|---|---|---|
| YFex.Capabilities | `ActionGate.NeedsApproval` resolves the declared approval through the registered `IApprovalPolicySource`s (caller scope, now) instead of only `RulesStage.DeclaredApproval` | no | ⚑AP7 | search/AI hints after a published row (not the server check) |

## Handheld decision — CONFIRMED 2026-10-20 (installations [11](../installations/11-mobile-handhelds.md), authentication request R8)

| ⚑ | Decision | Details |
|---|---|---|
| **Z20** | **`RequireSitePresence(maxAge)`**: a new `Requirement` case that reads the caller's `presence_at` fact (the last witness-signed presence verified by central, or the local statement offline) and denies with **`DenialKind.SitePresenceRequired`** (carrying `maxAge`) when it is missing or older. Visible (not hidden), like `RecentAuthentication`. **Optional and configurable per command** (user, 2026-10-20). It never reads IP, SSID or network fingerprint. Unknown presence fails closed. | 03 §4 table, 09 Phase 7 |

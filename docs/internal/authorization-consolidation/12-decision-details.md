# 12 — Decision details

Full wording of the decisions whose rows in [decisions.md](decisions.md) are shortened, and the context each group of decisions
was taken in. States live only in decisions.md.

## 1. Consolidation decisions (⚑Z)

Where a decision changed a detail of a later file, the decision row wins.

- **⚑Z2:** `Permission`/`PermissionKey` stay in `.Public`. YFex.Rules may reference **`.Public` only** (YFex/CLAUDE.md layer rule
  updated in Phase 0) and takes typed `Permission`; dynamic JSON specs keep strings, resolved against declared ids at publish ("both
  options"). **Catalog syntax:** `[Permission("id", Name = "…")] public static partial Permission X { get; }`; the generator implements
  the property and emits `Catalog.Ids.X` (`const string`) for attribute arguments. Code uses `SalesPermissions.SaleVoid` (no
  `Values.`); attributes use `SalesPermissions.Ids.SaleVoid`. Ids are always explicit (never derived from names). (03 §1)
- **⚑Z3:** `ActorIdentity`, `ActorKind`, `ActorRelation`, `ActorScope`, `ActorContext` live in **`.Public`** (owner = the writer =
  Authorization adapters; Audit/Logging/Tenancy/Cqrs only read). `.Public` must stay a leaf (core + BCL; a test enforces it), so
  `IAuthorizationContext.Scope` is the canonical scope **text**, not `ScopeIdentity`. Supersedes `YFex.Auditing.ActorContext` in
  audit 02. (06 §4)

## 2. Phase 3 decisions (⚑ZD1–ZD7)

The cryptography design (approved 2026-10-04, after this one) reserves every signature to YFex.Cryptography (⚑K3), whose signing
APIs arrive in its Phase 2; the offline design made the persisted snapshot a `SignedBundle` of kind `authorization.snapshot`.
**User rule:** questions about signing, cryptography or hashing wait until YFex.Cryptography is done in its own session. Existing
code that already meets a need may be used; anything else is set apart in the Z-P3a log entry ("Deferred until YFex.Cryptography").

## 3. Phase 3b decisions (⚑ZD8–ZD13)

Context: YFex.Cryptography (signatures, rings), YFex.Installations (`SignedBundle`, `BundleVerifier`, `BundleStore`, `BundlePublishers`)
and YFex.Time (`TimeProvider.GetTrustedNow()`) exist, so 3b builds on them. No interim crypto in Authorization (⚑ZD1).

- **⚑ZD8 (was S1) — own publisher key.** Snapshots are signed by the ring `authorization/snapshots` (publisher `"authorization"`),
  never by the tenant's roster key. The ring's public keys reach installations in a tenant-signed `authorization.publishers` bundle.
  The endorsement code is the generic Installations version (`PublisherKeySet`, `EndorsedPublisherKeys`, central
  `PublisherEndorsement`), and its payload is byte-identical to Offline's `offline.publishers`. (05 §2)
- **⚑ZD9 (was S2) — transport = a new plain RPC call**, `IPermissionSnapshotIssuer.IssueAsync()`, which returns the `SignedBundle`
  wire bytes. The server signs only the snapshot it resolved itself, for the authenticated `CallContext` caller × the asserted
  installation (audience). The client asks again when the live snapshot changes and when the stored copy is past half its validity.
  `ICallPermissions` is unchanged. Plain calls carry the bus headers through the new public Messaging.Rpc `CallContextClientHeaders`.
  (05 §3)
- **⚑ZD12 (was S5) — envelope fields:** kind `authorization.snapshot`, audience = the asserted installation, stream =
  `authorization.snapshot/` + hex(SHA-256(subject · 0 · scope))[..32] (ASCII, no personal data in stream names), version = issue
  time in Unix ms (max(previous + 1), so it survives restarts; the permission version stays in the payload). Validity is 72 h by
  default, configurable from 1 h to 14 d. (05 §2)

## 4. Phase 4 decisions (⚑ZD14–ZD22)

Context: YFex.Cryptography delivered the library side of approval tokens ([crypto 12 §5](../cryptography/12-phases-and-acceptance.md)
"Handoff to Authorization": HMAC key ring `approvals/server`, domain `yfex.approval.v2`, v1 verification through
`MessageDomain.Raw`, signing keys, v1 golden `YFex.Rules.Tests/Golden/approval-token-v1.tsv`). **Crypto ⚑K12 supersedes the
"byte-identical payload" part of ⚑Z12:** new tokens are v2 (SHA-256 decision digest, domain separation); v1 tokens keep verifying
for one validity window (later dropped by ⚑ZD22). **All token cryptography uses YFex.Cryptography** (user, 2026-10-04).

- **⚑ZD19 (was A6) — device tokens are signed by the installation's evidence key** (TPM, YFex.Installations) and verified through
  `IInstallationKeyDirectory`; the v2 body names the `InstallationId` and the evidence `KeyId`
  ([installations 07 §4](../installations/07-migration.md)). **Age is measured against the decision time** of the offline envelope
  (`Provenance.DecidedAt`, Offline Phase 3; falls back to now until then), not the replay time (fixes F7). The token's installation
  must be the installation that decided the command (site-broker tokens, `ApprovalTokenKind.Site`, are the Offline Phase 4
  exception). `IDeviceKeyStore` stays `[Obsolete]` in Rules until the v1 cut-off. (06 §1)
- **⚑ZD20 (was A7) — configurable approval policies, in two steps.** 4b builds the mechanism: `IApprovalPolicySource` (the
  code-declared `.RequireApproval` is the default; a data source may tighten or override it) and **separation of duties** (the
  approver may not be the requester; on by default, opt-out per policy). A later phase (4c) adds a Rules.Admin approval-policy table
  (published, cached, signed like rule data). "A category" = a permission held through a role; "a person" = a permission granted to
  that person only (no new approver concept). (06 §1.3)
- **⚑ZD21 (was A8) — approver that cannot be re-checked** (device/site tokens), configurable per situation, never a startup exception
  (a startup warning when device approvals are on and no `IPermissionDirectory` is registered): `WhenNoDirectory` (default `Refuse`),
  `WhenUnknownApprover` (default `Refuse`), `WhenDirectoryUnavailable` (default `Defer` = review queue, retried; behaves like `Refuse`
  with the reason kept until Offline Phase 3's queue exists); alternatives `AcceptAndFlag` or a custom `IUnverifiedApproverHandler`.
  Every non-refused outcome is flagged ("approver not re-checked"). `IPermissionDirectory` has no default implementation; Testing
  ships `FakePermissionDirectory`. (06 §1)

## 5. Approval-policy table (⚑AP1–AP9, Z-P4c)

Z-P4c is the Rules.Admin approval-policy table of ⚑ZD20: rows that admins publish (versioned, effective-dated, signed and synced
like rule data) change who approves a message, whether separation of duties applies and whether the approval is needed, per scope.
Build record: log 2026-11-27 Z-P4c. The user said on 2026-11-27 to build it and check the decisions later, so each row is the built
option, recorded `taken`; changing one is a follow-up change.

- **⚑AP1 — hosting:** `ApprovalPolicyTable : IRuleSetHost, IApprovalPolicySource` in the new project
  `YFex.Rules/src/YFex.Rules.Approvals` (references YFex.Rules + `YFex.Authorization.Public` only), rule set
  `authorization.approvals`, table `approval-policies`. Rules.Admin's `PublishTable`, history, diff, `IRuleAuditSink`,
  `IRuleDataSigner`, `GetSignedRuleData`, `RuleSetSync` and `KeyValueRuleDataCache` run on it unchanged; `Simulate` returns an empty
  report, "rule as applied" returns nothing. YFex.Rules gained `RuleCatalog.Of(...)` so a non-generated host lists its table.
- **⚑AP2 — storage of the row:** the Rules row document `{"rows":[{"id","note","cells":{…}}]}`.
- **⚑AP6 — which messages:** new `.Public` contract `IApprovalDeclarations` (`ApprovalDeclaration(MessageType, Declared?,
  RaisedByRules)`), implemented by `YFex.Cqrs.Approvals` (`RegistryApprovalDeclarations`, from the `CompiledMessagingRegistry`;
  registered by `AddYFexCqrsApprovals`). A row naming another message, or an approval a `.RequireApproval`-only message never asks
  for, is refused at publish; without declarations every row is refused. The table cannot add an approval to a message on its own.

**Ecosystem fit of Z-P4c** (the README's table holds the outcomes): used — YFex.Rules (store, row document, diff, signing hooks),
Rules.Admin (publish pipeline, gate, sync), YFex.Authorization.Public (hook, `Permission`, `IPrincipalAccessor`), YFex.Cqrs (gate)
and YFex.Cqrs.Approvals (declarations), core `TenancyPath`, YFex.Validation (violations), YFex.Localization (`ApprovalPolicyText`
keys, pt texts, permission titles), YFex.Offline.Rules (signing, through `IRuleDataSigner` / `IRuleDataVerifier`), YFex.Persistence
(device cache), YFex.Audit (through `IRuleAuditSink`, no new code). Fits, the library lacks a feature — YFex.Capabilities (⚑AP7);
YFex.UI data grid / YFex.Studio for an editor screen (no editor in 4c). Better placement — none found. Not a fit — the other
libraries of the map (no role in policy lookup or publishing).

**Request of Z-P4c to YFex.Capabilities (⚑AP7):** `ActionGate.NeedsApproval` resolves the declared approval through the registered
`IApprovalPolicySource`s (caller scope, now) instead of only `RulesStage.DeclaredApproval`; not breaking; needed by search/AI hints
after a published row (not the server check).

## 6. Handheld decision (⚑Z20)

From installations [11](../installations/11-mobile-handhelds.md) and authentication request R8.

**⚑Z20 — `RequireSitePresence(maxAge)`:** a new `Requirement` case that reads the caller's `presence_at` fact (the last
witness-signed presence verified by central, or the local statement offline) and denies with **`DenialKind.SitePresenceRequired`**
(carrying `maxAge`) when it is missing or older. Visible (not hidden), like `RecentAuthentication`. **Optional and configurable per
command** (user, 2026-10-20). It never reads IP, SSID or network fingerprint. Unknown presence fails closed. (03 §4 table, 09 §10.1)

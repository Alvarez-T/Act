# 11 — Phases and acceptance

**Plan update 2026-10-14:** the phases below were re-cut after YFex.Cryptography (Phases 0–3), YFex.Time (T0–T3, T13),
YFex.Networking (Phases 0–6) and YFex.Installations (I0–I4) were built. Everything those libraries now own was removed from
Phases 1–5 and is listed in §2 with its status. What remains here is the offline **operating model**: modes, authority,
envelopes, custody, budgets and claims, the site feed, offline login, reconciliation and the broker services. The superseded
plan is in git history and in `C:\Temp\offline-backup\plan-update-2026-10-14\`.

Phase states are in the README Phases table; what each build did, with commits and tests, is in [log.md](log.md) and
[log-archive.md](log-archive.md).

## 1. Working rules (every phase)

- `C:\Dev\YFex\YFex` is now a git repository (the docs and core live there); sibling repos (`YFex.Installations`, `YFex.Time`, …) are
  their own git roots. Commit nothing unasked. For files outside a git root, copy them to `C:\Temp\offline-backup\<phase>\` with the
  same relative path before editing.
- Check modification times before editing shared files. Owners: Authorization consolidation (Cqrs, Messaging.Rpc CallContext, Rules
  approvals, snapshots), Installations (identity, keys, friends, peer channels, relay, bundles, pairing), Time (clock rules), Logging
  and Audit (their shippers and relays), Privacy (core, `CLAUDE.md`). Coordinate through their docs' implementation logs; when no
  session is running, make additive changes only and log them in the owner's §5, as the Installations sessions did.
- Use the RoselYn MCP tools for C# exploration and `dry_run_compile` before writing non-trivial edits. Never guess an API from these
  design docs: the source of YFex.Installations, YFex.Time and YFex.Cryptography is the reference.
- No new NuGet package without asking the user. Everything here is BCL + YFex libraries (+ the ASP.NET Core shared framework only on
  central).
- Record test counts before and after in §5, and update the memory file `yfex-offline.md`.
- Native AOT smoke must stay at 0 warnings for every touched library that has one.

## 2. Dependencies on other designs

Status as of 2026-10-14 (checked in each design's implementation log).

| This design needs | From | Status | Phase here |
|---|---|---|---|
| `IRootKeyProvider`, key rings, sealed value v3, storage encryption | YFex.Cryptography Phase 0 | ✅ 2026-10-04 (offline Phase 0 moved onto it) | 0 (done) |
| core `Hash256`, `KeyId`, `DetachedSignature`, `SignatureAlgorithm`, `ICanonicalValue<T>` | YFex core (cryptography ⚑K2) | ✅ 2026-10-04 | 1 |
| `CanonicalWriter`, `MessageAuthentication`, `PasswordHashing` | YFex.Cryptography Phases 0–1 | ✅ 2026-10-04 | 1 (codecs), 3 (offline login) |
| `SignedPayload`, `SignatureVerifier`, `IPublicKeyDirectory`, `RecipientSealing` | YFex.Cryptography Phase 2 | ✅ 2026-10-05 | 1 (envelopes, receipts), 3 (sealed personal fields) |
| `HashChain` (installation sequence), `CertificateAuthority`/`CertificateTrust` | YFex.Cryptography Phase 3 | ✅ 2026-10-05 (the CA and trust are used by Installations, not here) | 1 (sequence) |
| CNG-held key-agreement key (`IRecipientKey`) | YFex.Cryptography (crypto 13 §6) | ⏳ not built | only Fiscal's offline NFC-e A1 delivery; not an Offline blocker |
| `TrustedTimeProvider`, `TrustedInstant`, `TimeReply`, `CreateReply`, central anchor | **YFex.Time** T0–T2 (⚑T1–T12, ⚑O10) | ✅ 2026-10-05 | 1 (adopt) |
| anchored peers as unauthenticated fill-in (⚑T13) | YFex.Time (built by the Installations I4 session) | ✅ 2026-10-14; "peers strictly after NTP" and peer-raised `RollbackDetected` still open ([time log](../time/log.md) 2026-10-14 ⚑T13) | 4 |
| `IServerConnection`, `ServerConnectionChangedEvent`, core `INetworkConditions`, `EndpointHealth`, `Hysteresis` | **YFex.Networking** Phases 0–1 (⚑N4) | ✅ 2026-10-07 | 1 (`IConnectivity`) |
| beacons, `InMemoryNetwork`, `NetworkFingerprint` | YFex.Networking Phases 2/5 | ✅ 2026-10-13 (used through Installations) | 1 (harness) |
| core `InstallationId`, `InstallationRole`, `InstallationStatus`, `InstallationIdentity`, `LocalInstallation`; core `BundleKind`/`BundleHeader`/`BundleAudience` | **YFex.Installations** I0 (⚑O1, ⚑I9) | ✅ 2026-10-07 | 1 |
| `IInstallationKeyStore` (transport + evidence keys, TPM first), `IInstallationKeyDirectory`, certificate profile, `SignedBundle`, `BundleVerifier`, `BundleStore`, `BundlePublishers`, version floors, roster, revocations, `InstallationTrust` | YFex.Installations I1 (⚑O4, ⚑O5, ⚑O8) | ✅ 2026-10-07 | 1–3 |
| tenant CA operation, enrollment codes, enrollment + renewal, central registry (in memory), installation assertion on RPC (`UseInstallationAssertion`, `WithInstallation()`) | YFex.Installations I2 (⚑I11) | ✅ 2026-10-08, reworked 2026-10-13; SQL registry not built | 2 |
| `PeerEndpoint` (mTLS 1.3), `IInstallationFriends`, `FriendSet`, discovery, `InstallationAnnouncementSigner/Verifier`, `InstallationHarness` | YFex.Installations I3 (⚑O6, ⚑O25, ⚑O30) | ✅ 2026-10-14 (TPM keys cannot be a Schannel **server** credential: ⚑I25; Linux/macOS not run) | 1 (harness), 4 |
| `time` channel + `UseSiteAnchor()`/`UsePeerTime()` (⚑I19), `relay` channel (`IInstallationRelay`, central `IRelayItemConsumer`), `bundles` gossip, sharing scopes in the roster | YFex.Installations I4 (⚑O19 → ⚑O26, ⚑O27–O29) | ✅ 2026-10-14 | 3 (envelopes over relay), 4 |
| SAS pairing, site issuing CA, provisional status, hardware-key policy, rotation drills, chaos suite | YFex.Installations I5 (⚑O7, ⚑I14) | ⏳ next in Installations | 5 |
| core `ActorContext`/`ActorIdentity` (⚑Z3) | Authorization Phases 1–3a | ✅ 2026-10-04 | 3 |
| `PermissionSnapshot` moved out of Rpc + client `UseServerPermissions()` (⚑Z9) | Authorization 3a | ✅ 2026-10-04 (payload only, online) | — |
| **signed + persisted** `PermissionSnapshot` (bundle kind `authorization.snapshot`) | Authorization 3b | ✅ 2026-10-15 (`YFex.Authorization.Installations`: offline sign-in calls `RestoreAndApplyAsync`; per-site validity from `OfflineLimitKeys.PermissionSnapshotValidity` still to be wired in Phase 3; Offline may move to the generic `PublisherKeySet`/`EndorsedPublisherKeys`/`PublisherEndorsement` of Installations — authorization 09 "Phase 3b") | 2 (signing), 3 (offline start) |
| typed permissions in Rules/approvals (⚑Z2) | Authorization 4a | ✅ 2026-10-05 | — |
| approval tokens v2 (device tokens signed by the installation evidence key, `IInstallationKeyDirectory` as the directory), `.RequireApproval` | Authorization 4b (⚑Z12, [installations 07 §4](../installations/07-migration.md)) | ✅ 2026-10-16 (`DeviceApprovalTokenIssuer`, `AddYFexDeviceApprovalVerification()`; `Site` refused as `UnsupportedKind`); Offline supplies `IApprovalOriginAccessor` and the queue behind `Defer`; no as-of approver check yet (⚑O15) | 3 (as of), 4 (`ApprovalTokenKind.Site`) |
| `Shipping(s => s.ThroughFriends())`, audit relay + node-head signing | Logging / Audit sessions over `IInstallationRelay` | ⏳ their sessions | none (no longer an Offline task, ⚑O26) |
| `CallContextClientBuilder.SendHeader` (extra headers next to the token) | Messaging.Rpc (Installations I2 rework) | ✅ 2026-10-13 | 3 |

**What this means for the order (updated 2026-10-17):** Phases 1 and 2 are done; Authorization 3b and 4b are built and the Phase 3
decisions are confirmed, so Phase 3 can start. Phase 4 needs Phase 3 and the ⚑O31 decision (✅ 2026-10-19: peer channels). Phase 5 waits for Installations I5. Installations I5 does
not block Offline 1–4.

## 3. Phases 0–2

### 3.1 O-P0 — Fix existing defects (was Phase 0)

| Task | Change | Acceptance |
|---|---|---|
| 0.1 F1 | `Persistence.Encryption`: random 32-byte storage key generated once, stored wrapped (since 2026-10-04 the key ring `device/storage` on YFex.Cryptography) | two-process test: write, restart, read back. Unreadable values logged once as `StorageKeyMismatch` |
| 0.2 F2 | AES-GCM with associated data store + key (sealed value v3 since 2026-10-04; `0x01`/`0x02` still read) | value copied to another key fails; legacy value readable and re-sealed on write |
| 0.3 F3 | `yfex-idempotency` header on every command call (online + replay); server `IIdempotencyStore` (in memory) | same command sent twice after a simulated lost reply → handler ran once, second call gets the stored result |
| 0.4 F4 (interim) | `OutboxEntry` captures `Subject`, `Scope`, sequence at enqueue; replay sends the captured scope. Full fix in Phase 3 | cross-scope replay impossible |
| 0.5 F5 | replay order by sequence; expired entries kept by default | clock set back between enqueues does not reorder |
| 0.6 F12 | single `EncryptionKeySource`; `YFex/CLAUDE.md` map corrected | builds; doc paths exist |

### 3.2 O-P1 — Offline contracts, connectivity and the YFex.Offline repo (was Phase 1)

Removed from the earlier plan (now in other libraries): the core `YFex.Installations` types and `IInstallationKeyStore` (Installations I0–I1),
`BundleKind`/`BundleHeader`/`SignedBundle` and the bundle codec + verifier (Installations I1, core `YFex.Installations`), the
`YFex.Offline.Windows` package (keys are `YFex.Installations.Windows` over `CngSigningKeyStore`), clock types (YFex.Time) and
`IDeviceKeyStore` → directory (Authorization 4b over `IInstallationKeyDirectory`, [installations 07 §4](../installations/07-migration.md)).

- Core `YFex/src/YFex/Offline/` (namespace `YFex.Offline`, types only): `SiteTopology`, `UpstreamRoute`, `ConnectivityMode`,
  `IConnectivity`, `Reachability` (on core `EndpointHealth`, 04 §1), `ConnectivityChange`, `OfflineProvenance`, `OfflineFlags`
  (incl. `ProvisionalInstallation`, `ClockRollback`, `Unanchored`), `OfflineEnvelope` header types. Envelopes and provenance carry
  core `YFex.Time.TrustedInstant` and `InstallationId`.
- Repo `C:\Dev\YFex\YFex.Offline` (`offline.slnx`, net11.0, AOT):
  - `YFex.Offline`: `OfflineEnvelope` codec (`CanonicalWriter`), signed with the installation **evidence key** from
    `IInstallationKeyStore` through `SignedPayload` (domain `yfex.offline.envelope.v1`; the TPM signs batches/heads, crypto handoff);
    installation sequence over `HashChain`; `OfflineBundleKinds` (`Manifest`, `Allowance`, `CredentialVerifiers`,
    `SiteAuthorization`) registered with Installations' bundle store and verifier (`Peers(p => p.GossipBundles(...).Publishers(...))`, store
    from YFex.Installations.Persistence); `IConnectivity` implementation composing the
    central `IServerConnection`, `INetworkConditions` and `IInstallationFriends` (is the coordinator a reachable friend, does any friend
    reach central) with `Hysteresis` (04 §4); `AddYFexOffline(o => o.Terminal())` reading identity, keys and trust from
    `AddYFexInstallations` (refuses to start without it).
  - `YFex.Offline.Testing`: harness on top of `InstallationHarness` / `InMemoryNetwork` (several installations on one simulated LAN) +
    YFex.Time's fake clock.
  - `.Tests`, `.AotSmoke`.
- **Acceptance:** golden encodings pinned for the envelope and provenance; an envelope signed on one installation verifies at central
  through `IInstallationKeyDirectory` and fails after one byte changes or under a revoked key (as of `RevokedAt`); the envelope carries a
  `TrustedInstant` and the rollback/unanchored flags; a provisional installation's envelopes carry `ProvisionalInstallation`; a
  not-enrolled installation cannot create one; `IConnectivity` switches Central → Site → Standalone and back in the harness with the
  04 §4 hysteresis (central unreachable, broker friend lost, broker friend back); AOT smoke at 0 warnings.

### 3.3 O-P2 — Offline signed data at central (was Phase 2)

Removed: tenant CA, enrollment codes, installation certificates, revocation and roster bundles, `IBundleSigner`, installation
assertion on the WebSocket upgrade (all Installations I1–I2; the assertion is `UseInstallationAssertion()` + `WithInstallation()`).

- `YFex.Offline.Central`: `SiteManifest` (02 §5, now citing `RosterVersion`; no installation lists), `OfflineLimits`,
  `Sites.Commands.Configure` (`sites.configure`), allowance bundles, delivery receipts. Offline signs its bundles with its own
  publisher key (`SigningKeyRing` + `SignedPayload`); installations bind the Offline kinds to that publisher in `BundlePublishers`, so a
  manifest verifies only against Offline's keys. Central hands them out with the roster through `PullableBundles(...)` on
  `AddYFexInstallationsCentral`, and friends pass them on through `bundles` gossip (audience-checked).
- Rules.Admin publish pipeline signs rule-data versions (kind `rules.data`); `RuleSetSync`/`KeyValueRuleDataCache` verify with
  `BundleVerifier` and floors (fixes F6). Coordinate with the Rules owner.
- Signed `PermissionSnapshot` = **Authorization 3b** (that session's work; Offline only consumes the bundle kind).
- **Decisions confirmed 2026-10-15** (README): ⚑O11 — typed `OfflineLimit<T>` keys, built-ins in `OfflineLimitKeys`, app keys with
  defaults and hard bounds, precedence admin value (manifest) → app default → library default, out-of-bounds refused when saved, rule
  based limits through the optional `YFex.Offline.Rules` (`OfflineFacts` via `[SituationSource]`); ⚑O14 — allowances optional per
  declared `AllowanceKey`, Phase 2 builds grants + the `offline.allowance` bundle; ⚑O23 — the manifest's `SiteFeed` switch per site,
  only for commands the developer marked; ⚑O18 — Phase 2 builds delivery receipts and `MaxOfflineAge`.
- Terminal side: Offline's kinds bound to Offline's publisher (`Peers(p => p.Publishers(...).GossipBundles(...))`), the manifest
  verified with `BundleVerifier`/`BundleStore` floors and its topology applied to `OfflineConnectivity.Topology`.
- **Acceptance:** S4 (tampered table) passes; a manifest older than the stored one is never applied; a manifest version reaches a
  connected installation within one push and a LAN friend within one gossip round (Installations already proves this for revocations;
  re-run here for the Offline kinds); out-of-bounds limit values are refused; custom limits round-trip; golden encodings pinned for the
  manifest and allowance bundles.

## 4. Phase 3 — the lone terminal, end to end (O-P3a–O-P3e)

**Slices (2026-10-17):** 3a declarations (Cqrs feature slot, `ErrorKind.Unavailable`, `.Offline(...)`, `OfflinePolicyTable`) · 3b offline
login (verifiers, lockout, signed sessions, offline profile, limit keys) · 3c terminal envelopes, replay and relay transport · 3d central
reconciliation, findings, review queue, approvals as of the decision · 3e durable stores (`YFex.Offline.Data`), acceptance scenarios,
property test, benchmarks.

Needs Authorization 3b (persisted snapshot, offline start) and 4b (device approval tokens v2) — both ✅ (2026-10-15/16).

**Decisions confirmed 2026-10-17** (README ⚑O12, O13, O15, O17, identity-provider question; the log):
- Offline login reads verifiers from an **app-chosen credential source**; the built-in operator credential (operator code + offline
  secret, PBKDF2 verifier at central, shipped in the site verifier bundle) is optional. Capturing the secret for the terminal's cached
  verifier when the app's online login never sees it is the app's job. Limits (cached users, verifier age, lockout, session length) are
  new `OfflineLimitKeys`. The **offline profile** (signed per site in the manifest, off by default) is built here.
- `.Offline(...)` attaches through a new **domain-neutral typed feature slot** on the Cqrs `CommandConfigurationBuilder`/`CommandPolicy`
  (Cqrs owner: additive change, logged in Cqrs' docs); `ErrorKind.Unavailable` is a new additive union case with a reason.
- Approvals: Offline supplies `IApprovalOriginAccessor` (envelope installation + `Provenance.DecidedAt`); the approver re-check **as of**
  the operation time needs a new additive, optional Authorization interface (`HeldAtAsync` over a permission change history; Authorization
  owner — additive change logged in authorization 09). Site tokens and the site's daily cap (an ⚑O14 `AllowanceKey` per approval
  permission) are Phase 4.
- `UnverifiedApproverAction.Defer`: a fact is applied with a finding; a request is parked in `IOfflineReviewQueue` (Accept re-runs it,
  Reject refuses it with a receipt).
- Also from Authorization 3b: offline sign-in calls `RestoreAndApplyAsync`; the snapshot signer gets the per-site
  `OfflineLimitKeys.PermissionSnapshotValidity` (clamped 1 h–14 d); optional move of Offline's publisher endorsement onto Installations'
  generic `PublisherKeySet`/`EndorsedPublisherKeys`/`PublisherEndorsement`.

- Offline login (cached verifiers with `PasswordHashing`, sessions, lockout, credential source, offline profile); `.Offline(...)` verb (`RecordsFact`, `Consumes` +
  `.WhenExhausted(Refuse | RequireApproval | AllowAndFlag)` (⚑O14), `ClaimsUnique`, `SharedWithSite<TProjection>` (layer 1 of ⚑O23; the
  manifest's `SiteFeed` is layer 2), `.WhenRulesDiffer(RuleVersionPolicy.KeepAndReport | Reevaluate)` / `.WhenRulesDiffer<TResolver>()`
  with `IRuleVersionResolver<TCommand>` (⚑O18), `Lane`) next to the existing `.OnOffline<T>()`, compiled availability — a source
  generator should compile the `.Offline(...)` chains into the `OfflinePolicy` table —, `ErrorKind.Unavailable` (additive);
  allowance amounts `.FromRules<T>().CappedBy(...).DefaultPerSubject(...)` and per-terminal grants (⚑O14); envelopes replace the outbox
  payload; installation replay with the envelope actor (full F4 fix).
- **Transport to central:** RPC when central is reachable; otherwise the Installations **`relay`** channel (`RelayItemKind`
  `offline.envelope`, central `IRelayItemConsumer`). The envelope's idempotency key travels inside the signed bytes and reaches central's
  `IIdempotencyStore` unchanged on both paths (constraint agreed with Installations, 05 §4.1). `HeldByFriend` is not custody: the
  terminal keeps its copy until central's receipt.
- Central reconciliation pipeline (08 §3) with facts/requests, `IFactReconciler<T>`, findings, `IOfflineReviewQueue` (in-memory +
  query); approvals as of the operation time (F7); budgets granted directly to terminals.
- Durable central stores, **last step of this phase** (⚑O17, 2026-10-17): new `YFex.Offline.Data` on YFex.Data with the shared
  `IIdempotencyStore` (≥ 30 days, open since Phase 0), the review queue, site settings, publications and delivery receipts. In-memory
  versions come first; Phase 3 closes only when replays survive a central restart.
- **Acceptance:** a create whose id already exists with other content or scope is refused with a finding, never applied as an
  overwrite (⚑O21, 08 §5; moved here from Phase 1, which has no central apply). S2 (standalone column), S3, S5, S6 pass in the harness. Property test "exactly once + no overspend" under random
  partitions passes (also through the relay path, with a friend that drops items). Benchmarks meet 10 §4.

## 5. Phase 4 — the site broker services (O-P4a–O-P4f)

Removed: Kestrel mTLS host, peer validator, discovery (manifest + beacon), site/peer time transport, logging/audit relays and bundle
distribution to terminals (Installations I3–I4: `PeerEndpoint`, `InstallationTrust`, beacons, `time`/`relay`/`bundles` channels).

Decisions for this phase: ⚑O34–O41 (asked 2026-10-20, the old list D1–D8), with the full text in [14](14-phase-4-decisions.md)
§1–§8; the feed-ordering refinement of ⚑O35 and the 4e sub-spec are 14 §9 and 14 §10.

Note for ⚑O37–⚑O39 (user question 2026-10-20): budgets stay optional (⚑O14). A command with `.Consumes(...)` and **no grant on the
terminal** is treated as exhausted, so with the default `Refuse` it is refused offline — until the broker reserves from the site grant
(this phase), a site-level grant alone needs per-terminal shares or `AllowAndFlag`. Budget use is never gossiped between terminals:
without the broker each one spends only its own share (06 §4.1).

**Build order (cut 2026-10-21, like 3a–3e):**

| Step | Content | Closes when |
|---|---|---|
| **4a** | Broker plumbing: `YFex.Offline.Broker` (`AddYFexOfflineBroker()`), the four channels with one versioned request/reply/push codec (golden-pinned), "only the roster's `Active` `SiteBroker` answers" (Installations: roster status on `Friend`, DI-level channel registrations), a request ledger that answers a repeated request id with the first reply, pushes with catch-up on (re)connect (channel sequence + store epoch), terminal-side `OfflineBrokerLink` with retry of the same id; the coordinator is the `Active` broker only | dormant broker refuses; retry after a lost reply returns the first answer; a terminal that reconnects catches up on missed pushes; codecs golden |
| **4b** ✅ 2026-10-29 | Site sessions: the sealed `authentication.verifiers` bundle (⚑O40 step 2, newest version only), broker verification of code + PIN/secret with lockout and TPM re-wrap (⚑O40 step 1), broker-signed sessions, ⚑O34 flag + per-site "offline profile only", ⚑O41 step-up records, terminal sign-in through the broker in `Site` mode; ⚑O40 step 3/⚑O40 step 4 on terminals | S2 site column (sign-in part); verifier file useless off the PC |
| **4c** ✅ 2026-10-30 | Custody: site journal, signed receipts R1, R2 relayed down, forwarding in site-sequence order, hand-over from `Standalone`, backup copy until R2, failover of the terminal between `Site` and `Standalone` | S1; broker lost mid-outage → terminals re-send to central, nothing twice |
| **4d** ✅ 2026-10-30 | Coordination: reservations from the site grant, broker-signed slices, unique claims, `ApprovalTokenKind.Site` + daily cap, `IFactReconciler<T>` (⚑O38) | S8, S9 |
| **4e** ✅ 2026-10-30 | Site feed: broker ordering, `ISiteFeedProjection<T>`, peer-to-peer latest-wins without the broker (⚑O35) | S11 |
| **4f** | Broker choice (ranking on diagnostics, `Active`/`Standby` in the roster, pinning, hysteresis), site time table + `time.*` findings, `YFex.Hosting` with the architecture test, 30-terminal benchmark, TLS negative tests on the channels | S10 and the Phase 4 acceptance list below |

- **⚑O31 ✅ decided 2026-10-19: Installations peer channels** `offline.session`, `offline.coordination`, `offline.custody`,
  `offline.feed`, registered by `AddYFexOfflineBroker()` with `Peers(p => p.Channel(channel, handler, FriendScope.SameSite))`, the
  roster deciding who may open them; only the roster's `Active` `SiteBroker` answers (a dormant broker refuses every `offline.*`
  request). No Kestrel/ASP.NET Core on store PCs, no second Fusion peer. Offline owns: small versioned binary codecs per message
  (golden-pinned, like the envelope/session/receipt codecs), **catch-up on (re)connect + versioned pushes** (budget changed, feed entry,
  approval granted, custody receipt) turned into local `IEventBus` events and local services that view models read with
  `[Live(Cache = Local)]`/`[Subscribe<T>]` (view models unchanged; `[Live]` with `ServerShared` still means central), a **retry with
  the same envelope id** for calls in doubt (the broker's durable ledger deduplicates reservations and custody by it) before the
  hysteresis drops the terminal to `Standalone`, and per-kind logging. Terminal-to-terminal `offline.feed` without the broker only
  where the roster says `Mesh = AllInstallations`; ordering such entries while the broker is off: latest trusted decision time wins, re-ordered by the broker/central on return (⚑O35).
- `YFex.Offline.Broker`: the broker services as a **module**, `AddYFexOfflineBroker()`, composed with `AddYFexInstallations(i =>
  i.SiteBroker()…)` (machine-scope keys, peer endpoint always on) inside the **shared generic service host** (no app code, ⚑O20) — not an
  executable of its own: the store's broker PC runs one YFex service with every module it needs (hosting ⚑H1 decided 2026-10-19: new
  repo `YFex.Hosting`, built in this phase; see
  [hosting](../hosting/README.md)). Enrollment through `IInstallationEnrollment` with the code as a start-up argument until YFex.Installer
  exists.
- **Site verifier bundle (⚑O12 + authentication ⚑AN18, contract settled 2026-10-19):** central's publisher reads
  `ISiteCredentialSource.ListAsync(siteScope)` (built-in source: YFex.Authentication.Offline.Central) and signs the
  `SiteCredentialVerifier`s (operator code, subject, scope, PIN or secret, unpeppered PBKDF2 of the NFC secret, set at) into
  `authentication.verifiers` for the site; the broker verifies code + PIN/secret with its own rate limit and lockout. Terminals still
  keep their own password verifiers (`OfflineSignIn.RememberAsync`, fed by YFex.Authentication.Offline after an online sign-in).
- Broker services: failover state machine for terminals (04 §4–§6), custody + site journal + signed receipts R1/R2, coordination
  (budget reservations and slices, unique claims; the coordinator is the roster's `Active` `SiteBroker`, ⚑O27, no election),
  site feed + `ISiteFeedProjection<T>` (store price override, S11, ⚑O23) on `offline.feed`, site sessions and the verifier bundle,
  `ApprovalTokenKind.Site` (with Authorization 4b).
- **Broker choice (⚑O2, 02 §4.1):** dormant broker installations on every eligible PC; central ranking policy (opening-hours uptime,
  can listen, terminal reachability, hardware key, admin pin) writing `Active`/`Standby` into the roster while online; re-rank with
  hysteresis; `Sites.Commands.Configure(PinnedSiteBroker: …)`. Needs from Installations: terminals report friend reachability,
  firewall-rule presence (I5) and a fix for ⚑I25 on candidates — **✅ built 2026-10-19** ([log](log.md)): `peers.ReportDiagnostics()` (signed
  relay item `installations.diagnostics`), `peers.CheckWindowsFirewall()` (rule "YFex Installations peer"), central
  `CollectDiagnostics()` → `IInstallationDiagnosticsStore.SummarizeAsync(candidate, since)`; ⚑I25 = software transport key for listeners
  (`TransportKeyPlacement`, automatic for `SiteBroker`) and `RequireHardwareEvidenceKeys(InstallationRole.SiteBroker)` at central.
- **Site time (what is left of ⚑T12):** the broker's site time table + findings `time.device-skew` / `time.rollback` /
  `time.disagreement` + resync requests, fed by the `TimeReply` every friend already exchanges on the `time` channel. The transport,
  `UseSiteAnchor()` and `UsePeerTime()` are built (Installations I4). Optional SNTP server on the broker = ask first.
- **Acceptance:** S1, S2 (site column), S8, S9, S10, S11 pass. A terminal whose Windows clock is set back shows up in the site time table
  within one probe. TLS negative tests (10 §3) re-run against the Offline channels. 30 simulated terminals on one site broker. An
  architecture test proves the broker host references no app assembly. Broker choice: a site with three candidates promotes the one
  with the best opening-hours uptime; a dormant broker answers nothing on `offline.*`; an outage changes no roster status; a pinned
  machine stays `Active` while reachable; re-ranking does not flap on a one-day difference. (The site-anchor acceptance — terminals anchored to the broker
  with its uncertainty, broker off → peers flagged `Unauthenticated` — passed in Installations I4.)

## 6. Phase 5 — hardening and UI (O-P5)

Removed: SAS pairing, provisional certificates, the site issuing CA, the hardware-key policy and the chaos harness (Installations I5).

- Offline behaviour of provisional installations: envelopes flagged, approvals refused, review items when central rejects the pairing
  later; chaos and property suites for the Offline scenarios on top of the I5 chaos harness; operations checklist (10 §2) for the future
  YFex.Installer; status bar + review-queue UI with the Avalonia phase.
- **Acceptance:** S7 passes (jointly with Installations I5). Every scenario test is green. AOT smoke at 0 warnings.
- **Handhelds (⚑O32, 2026-10-20; with Installations I6):** the optional off-site rule for offline sessions and the presence record in
  envelopes (new envelope version tag if the codec output changes). **Acceptance:** a handheld enrolled by QR sells/counts in `Site`
  and `Standalone` modes like a checkout; a handheld paired offline is provisional (envelopes flagged, no approvals); off-site offline
  work is flagged at reconciliation; a handheld revoked from a site terminal during the outage is refused by the broker at once.

## 7. Docs to update when the phases land

`YFex/CLAUDE.md` (solution map row for `YFex.Offline`), `YFex.Messaging/docs/03-rpc-and-offline.md` (modes, envelopes, `.Offline`),
`docs/public/messaging.md`, `authorization-consolidation/05` and `06` (signed snapshot, site approvals, as-of checks), `installations/06 §3`
(what Offline actually took), [time 03](../time/03-site-time.md) (site time table built), `privacy/05 §5` (sealed intake), `validation/13` (D34 refinement),
`docs/index.md` row status. [Logging 05 §6](../logging/05-correlation-and-distribution.md) and [audit 05 §6](../audit/05-write-path-and-durability.md) no longer depend on Offline (relay = Installations `relay` channel).


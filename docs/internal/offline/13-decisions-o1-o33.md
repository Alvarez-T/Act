# 13 — Decisions ⚑O1–O33 as first written

The full text of each ⚑O row of the old README decision table (question, recommendation with its later notes, alternatives,
details), kept word for word when the rows moved to [decisions.md](decisions.md) in the doc-format migration. The rows there
hold the short form and the state; read the section here for the reasoning and the dated notes.

## 1. ⚑O1 — Where does this live?

- Recommendation: ✅ **`YFex.Offline`**: core namespaces **`YFex.Installations`** (`InstallationId`, `InstallationIdentity`, `LocalInstallation`, `InstallationRole`; used online too) and **`YFex.Offline`** (modes, trusted time, bundles, provenance, envelope) + sibling repo **`C:\Dev\YFex\YFex.Offline`** (`YFex.Offline`, `.Broker`, `.Central`, `.Windows`, `.Testing`, `.Tests`, `.AotSmoke`; `.Data` later)
- Alternatives: inside Messaging.Rpc (Audit/Logging/Privacy could not use installation identity or the trusted clock without the transport); inside Authorization (trust of machines ≠ permissions of people)
- Details: 02 §2, 11 §3 **2026-10-05 (⚑N6):** the core namespace `YFex.Installations` stays, but the identity types, keys and trust come from the new sibling repo **`YFex.Installations`** (⚑I1), not from the YFex.Offline repo — [../installations](../installations/README.md). **2026-10-14:** built (I0); the core `YFex.Offline` namespace keeps modes, provenance and envelope types only (bundles are core `YFex.Installations`, time is core `YFex.Time`), and the repo has no `.Windows` package (keys = `YFex.Installations.Windows`) — 11 §3 Phase 1.

## 2. ⚑O2 — Roles and brokers per site?

- Recommendation: ✅ **confirmed 2026-10-15 (amended by the user).** Closed role set `Central/SiteBroker/Terminal`; **one active broker per site, chosen automatically by central** while online and **saved in the signed roster** (`RosterEntryStatus.Active`, the others `Standby`). Central ranks the dormant broker installations of the site (02 §4.1) and changes the choice only while online, so no broker state ever has to be shared between machines. An admin may **pin** a machine. During an outage nothing changes: no election, no promotion; without the saved broker, terminals are `Standalone`
- Alternatives: elections during an outage (consensus, leases, terms, fencing, state hand-over: possible later per-site opt-in on top of the `Standby` list, 02 §4.1); continuous replication between machines (Raft-like, too heavy); a person chooses the broker (users forget, the broker ends up on a PC that is off)
- Details: 02 §2, §4, §4.1

## 3. ⚑O3 — Who do terminals talk to while central is up?

- Recommendation: ✅ **confirmed 2026-10-15: `CentralFirst`** by default (broker = warm standby); `ThroughSiteBroker` per site for bad uplinks. Since ⚑O26 logs, audit and envelopes reach central through any friend in both routes
- Alternatives: always through the broker (manager PC off = whole store standalone)
- Details: 02 §4

## 4. ⚑O4 — LAN trust?

- Recommendation: **Tenant private CA** at central, installation certificates with URN SANs (installation, site, role), **mutual TLS 1.3** pinned to the tenant root, no hostname checks; to central: public TLS + signed **installation assertion**
- Alternatives: PSK (one stolen terminal exposes all); trust on first use; plain TLS + bearer tokens; AD CS (most pharmacies have no domain)
- Details: 03 §3–§4, §8 **2026-10-05:** mechanism (CA operation, certificate profile with `urn:yfex:scope:` instead of `…:site:`, validator) implemented by YFex.Installations (⚑I6, ⚑I7); assertion to central in `YFex.Installations.Rpc`, online too (⚑I11). **Built I1–I3 (2026-10-07…14).**

## 5. ⚑O5 — Installation keys?

- Recommendation: Two ECDsa P-256 keys per installation (transport, evidence), **CNG persisted non-exportable, TPM first**; one identity shared by approvals, audit, logging, privacy (fixes F11); `IDeviceKeyStore` (Rules) → `IInstallationKeyRegistry`; central may require hardware keys for brokers
- Alternatives: one key for everything (lifetimes clash); keep per-library keys (three enrollments per terminal)
- Details: 03 §2. Mechanism: YFex.Cryptography `ISigningKeyStore` + `CngSigningKeyStore` (cryptography ⚑K8, Phase 2) **2026-10-05:** decision stands; `IInstallationKeyStore` and the central `InstallationKeyDirectory` (was `IInstallationKeyRegistry`) live in **YFex.Installations** (⚑I4, ⚑I15) — [installations 04 §1](../installations/04-keys-enrollment-certificates.md). **Built I1:** `IInstallationKeyStore` (`installation/transport`, `installation/evidence`), `IInstallationKeyDirectory`; the Rules `IDeviceKeyStore` move is Authorization 4b.

## 6. ⚑O6 — Discovery?

- Recommendation: Manifest addresses → signed UDP **beacon** → typed address; discovery never implies trust; YFex.Devices remoting reuses the certificates and the validator
- Alternatives: manual IP only (DHCP changes break stores); full mDNS (more code, same trust result)
- Details: 04 §2, 03 §8 **2026-10-05:** discovery mechanics in YFex.Networking; one signed beacon kind `yfex.installation` owned by YFex.Installations (⚑I12, agreed with the Networking session). **Built:** Networking Phase 5 + Installations I3 (2026-10-14).

## 7. ⚑O7 — Pairing while central is unreachable?

- Recommendation: Allowed via **SAS code comparison** + manager permission; provisional certificate ≤ 72 h from a short-lived site issuing CA held by the broker; **disabled by default**, enabled per site
- Alternatives: never (a dead terminal waits for the internet); always on (more attack surface)
- Details: 03 §6 **2026-10-05:** implemented by YFex.Installations (⚑I14); this policy unchanged. **Not built yet:** Installations I5; Offline Phase 5 follows it.

## 8. ⚑O8 — Format for offline data from central?

- Recommendation: One **`SignedBundle`** (ECDsa P-256 over canonical binary header + payload hash), per-stream monotonic versions, audience, validity, **version floors**; `BundleKind` app-extensible
- Alternatives: per-feature formats
- Details: 05 §2. Header uses core `KeyId`, `Hash256`; signature = core `DetachedSignature` made by YFex.Cryptography `SignedPayload` (cryptography ⚑K8) **2026-10-05:** format, verifier and version floors move to YFex.Installations (core `BundleHeader`/`BundleKind`, ⚑I9) because the roster is a bundle and the mesh gossips bundles; Offline keeps its kinds and payloads. **Built I1/I4:** `SignedBundle`, `BundleVerifier`, `BundleStore`, `BundlePublishers` (kinds bound to a publisher), `bundles` gossip.

## 9. ⚑O9 — Encryption at rest fix?

- Recommendation: Random storage key generated once, **wrapped** by `IRootKeyProvider`; package-free **`CngRootKeyProvider`** (also proposed for Privacy instead of the `ProtectedData` package); envelope v2 **AAD** = store + key
- Alternatives: keep DataProtection (F1 stays); DPAPI via the `System.Security.Cryptography.ProtectedData` package (needs approval)
- Details: 05 §3. ✅ Implemented 2026-10-04 through YFex.Cryptography (cryptography Phase 0): `CngRootKeyProvider` in `YFex.Cryptography.Windows`, ring `device/storage`, sealed value v3, no DataProtection

## 10. ⚑O10 — Device time?

- Recommendation: **`TrustedTimeProvider : TimeProvider`**: max(wall + anchor offset, high-water + monotonic); rollback detected and flagged; anchors from central and broker. **2026-10-05: implemented by the shared YFex.Time library (`../time`, ⚑T1–T12); the broker serves and compares site time (05 §4.1)**
- Alternatives: trust the wall clock (expiry and order become editable)
- Details: 05 §4

## 11. ⚑O11 — Offline validity defaults?

- Recommendation: ✅ **confirmed 2026-10-15 (amended by the user): one mechanism for built-in and custom limits.** Typed keys **`OfflineLimit<T>`** (values: TimeSpan, int, long, decimal, bool, text); built-in keys in **`OfflineLimitKeys`**: permission snapshot 72 h (= ⚑Z9), site authorization 72 h, verifiers 7 d, allowance 24 h, rule data flagged after 7 d (`MaxOfflineAge`), certificate grace 7 d; apps declare their own keys with a default and hard bounds. **Precedence:** per-site admin value saved at central (`Sites.Commands.Configure`, signed into the manifest) → app default in code (`AddYFexOfflineCentral(c => c.Limits(...))`) → library default; an admin value outside the bounds is **refused when saved**. Limits based on a rule go to YFex.Rules through the optional package **`YFex.Offline.Rules`** (it fills an `OfflineFacts` situation field — mode, hours without central, snapshot age, coordinator present, flags — via `[SituationSource]`, so YFex.Offline never references YFex.Rules); admins edit rule parameters and tables in Rules.Admin, signed as `rules.data` bundles; central may also derive a built-in value per bundle from a rule set
- Alternatives: fixed defaults per site only (no app keys: every app invents its own config file); limits as rules only (a rule engine on the critical path of every bundle)
- Details: 05 §7, 02 §5

## 12. ⚑O12 — Offline login?

- Recommendation: ✅ **confirmed 2026-10-17 (amended by the user).** Verifiers come from an app-chosen credential source (built-in operator credential optional; identity provider per project); the numbers (20 cached users, verifier age, lockout 5 tries / 5 min doubling, session 12 h) are **`OfflineLimitKeys`** (⚑O11 precedence and bounds); capturing the secret when the app's online login never sees it is the app's job; the **offline profile** is built in Phase 3, off by default. *Original recommendation:* Terminal: **cached verifier** from the last online login (PBKDF2-SHA256 600 000, ≤ 20 users, ≤ 7 d, passwords only); broker: **site verifier bundle** (operator code + offline password set in YFex); **short PINs only when the broker verifies** them; lockout
- Alternatives: no offline login (F8 stays); PINs everywhere (offline brute force of a stolen verifier)
- Details: 05 §5

## 13. ⚑O13 — How do messages declare offline behaviour?

- Recommendation: ✅ **confirmed 2026-10-17.** As recommended, plus: `.Offline(...)` is an extension method of YFex.Offline stored through a new **domain-neutral typed feature slot** on the Cqrs `CommandConfigurationBuilder`/`CommandPolicy` (Cqrs never names Offline); `Unavailable` is a new additive `ErrorKind` case (after `ApprovalRequired = 7`) with a reason. Existing **`.OnOffline<T>()`** = the terminal's handler; new **`.Offline(o => o.RecordsFact().Consumes(…).ClaimsUnique(…).SharedWithSite<TProjection>().Lane(…))`** in aggregate configuration; defaults: non-`IQueueable` = central-only, `IQueueable` = queued request; new additive **`ErrorType.Unavailable`** (wire v2)
- Alternatives: attributes on records (violates "configuration over attributes")
- Details: 06 §2, 04 §3

## 14. ⚑O14 — How do terminals decide without double spending?

- Recommendation: ✅ **confirmed 2026-10-15 (amended by the user): budgets are optional, off unless the app declares an `AllowanceKey`.** Central grants per site; the broker cuts signed slices per terminal (Phase 4); **`.Consumes(key, subject, amount)`** reserves before the handler and **`.WhenExhausted(Refuse \| RequireApproval \| AllowAndFlag)`** decides what happens when the budget runs out (Phase 3). Amounts: code default → admin-edited rule data in Rules.Admin per tenant or store → an app query capping it to the real balance (`.FromRules<T>().CappedBy(...).DefaultPerSubject(...)`). Phase 2 builds the grants and the `offline.allowance` bundle. Unique claims at the broker and caps in the rules engine (`OfflineFacts`) stay as recommended
- Alternatives: caps only (exposure = cap × installations); no offline credit
- Details: 06 §4

## 15. ⚑O15 — Approvals at the site?

- Recommendation: ✅ **confirmed 2026-10-17.** As recommended (device tokens Phase 3, site tokens Phase 4), plus: the approver is re-checked **as of** the operation time through a new additive, optional Authorization interface (`HeldAtAsync` over a permission change history; without it the verifier keeps today's "holds now"); the site's daily cumulative approval cap **reuses ⚑O14 allowances** (an `AllowanceKey` per approval permission, consumed by the broker). New **`ApprovalTokenKind.Site`** signed by the broker's evidence key, approver verified by the broker; site daily budget; all tokens verified **as of the operation time** (fixes F7); device approvals need the approver's cached snapshot on that terminal
- Alternatives: device tokens only (weaker, smaller caps, even when the manager is in the room)
- Details: 06 §6

## 16. ⚑O16 — Replay envelope and custody?

- Recommendation: ✅ (confirmed with Phase 0, 2026-10-03; envelope built in Phase 1) **`OfflineEnvelope`** (idempotency key, installation + sequence, actor, session, scope, provenance, used bundle versions, trace, signature); replays authenticated as the **installation** with the actor from the envelope (fixes F4); custody moves only on signed receipts; terminal keeps a backup until central's receipt; server **`IIdempotencyStore`** (fixes F3)
- Alternatives: keep `OutboxEntry` + connection identity (F3/F4 stay)
- Details: 08 §2, 04 §5

## 17. ⚑O17 — Facts vs requests and review?

- Recommendation: ✅ **confirmed 2026-10-17.** As recommended, plus: Authorization's `UnverifiedApproverAction.Defer` = a fact is applied with a finding, a request is **parked** in the review queue (reviewer Accept re-runs it, Reject refuses it with a receipt); the durable central stores (`IIdempotencyStore` ≥ 30 days, review queue, site settings, publications, delivery receipts) are built on YFex.Data **inside Phase 3** (`YFex.Offline.Data`). **`.RecordsFact()`**: facts always applied, checks become **findings** (severity, grouped), optional `IFactReconciler<T>`, never expire in the outbox; **`IOfflineReviewQueue`** at central (UI with the Avalonia phase)
- Alternatives: treat everything as requests (rejecting a sale cannot undo it)
- Details: 06 §3, 08 §7

## 18. ⚑O18 — Rule versions used offline?

- Recommendation: ✅ **confirmed 2026-10-15.** Terminal cites the version (incl. store overrides); central accepts the newest version **delivered** to that installation (signed **delivery receipts** prove "delivered"), flags a rollback or anything older than `MaxOfflineAge`; **facts are never re-priced** (difference = finding). Per-command override: `.WhenRulesDiffer(RuleVersionPolicy.KeepAndReport \| Reevaluate)` or `.WhenRulesDiffer<TResolver>()` with `IRuleVersionResolver<TCommand>`; a source generator should later compile `.Offline(...)` chains into the `OfflinePolicy` table (Phase 3). Phase 2 needs only delivery receipts and `MaxOfflineAge`
- Alternatives: re-evaluate facts with today's tables (re-prices history)
- Details: 06 §8

## 19. ⚑O19 — Logging/audit relays?

- Recommendation: **The broker is the relay** for both (signed end to end, relay needs no trust); one LAN endpoint, one identity
- Alternatives: separate relays per library (three pairings, F11)
- Details: 07 §1–§2 **2026-10-05:** superseded by the `relay` channel of YFex.Installations: signed items travel to central through **any friend** that reaches it, the broker being one of them (⚑O26, confirmed 2026-10-07, built I4) — [installations 06 §2.1](../installations/06-site-mesh.md).

## 20. ⚑O20 — What is the site machine?

- Recommendation: ✅ **Generic broker service**, no app code, no central secrets, no business data; Windows service under its own account, keys in the TPM; updated with the YFex.Offline protocol, not with app releases; terminals keep their own caches
- Alternatives: local application server with site handlers and a business database (app code and data on a store PC; rejected by the user)
- Details: 02 §3, 07 §2, §4 **2026-10-05:** the generic broker host composes YFex.Installations (enrollment, peer endpoint, TLS) + the Offline broker services; recommendation to run those services on peer channels instead of a second Fusion peer ([installations 05 §4.1](../installations/05-friends-and-peer-channels.md), Offline's decision in Phase 4 → **⚑O31**).

## 21. ⚑O21 — Identifiers created offline?

- Recommendation: ✅ **confirmed 2026-10-14.** Client-generated **`Guid.CreateVersion7()`**; human numbers from per-installation series. Security rules (08 §5): an id is neither a secret nor a clock; central never overwrites on a create whose id already exists
- Alternatives: server ids + temporary-id remapping table (complex, error-prone; signed envelopes cannot be rewritten)
- Details: 08 §5

## 22. ⚑O22 — Fix F1–F5/F12 now?

- Recommendation: **Yes, Phase 0**, independently of the other decisions (live data-loss and duplicate-sale bugs)
- Alternatives: wait for the whole design (bugs stay live)
- Details: 11 §3

## 23. ⚑O23 — Which changes may be shared through the site feed?

- Recommendation: ✅ **confirmed 2026-10-15 (amended by the user): three layers, each only narrowing the one before.** (1) The developer marks a command **`.SharedWithSite<TProjection>()`**; (2) an admin switches it on or off **per site** in the signed manifest (`SiteManifest.SiteFeed`), but never on for an unmarked command; (3) the command's normal rules and validation run before the envelope exists, so a change they refuse is never shared. Payloads are signed and readable by the site's terminals; personal fields stay sealed for central. **Nothing marked means no feed.** *Original recommendation:* only messages on the manifest's **allow-list** (`OfflineLimits.SharedWithSite`). Start with store-tier price within central's guardrails (e.g. never above PMC), blocking a product/lot for sale, customers registered at the counter. Payloads signed and readable by the store's terminals; personal fields already sealed for central
- Alternatives: any queueable message shared (more conflicts, wider blast radius); nothing shared (checkouts disagree on prices during an outage); payloads encrypted end to end to central (then other terminals cannot project them)
- Details: 06 §5, 09 S11

## 24. ⚑O24 — Name of the identity concept?

- Recommendation: ✅ **Installation** (`InstallationId`, `InstallationIdentity`, `InstallationRole`, `IInstallationKeyStore`, permissions `installations.enroll/revoke/pair`). It is distinct from a Tenancy scope (whose data) and from the actor (who)
- Alternatives: "Node" (too vague), "Device" (clashes with YFex.Devices), "Machine" (wrong for cloud instances)
- Details: 02 §2

## 25. ⚑O25–O30 — Site mesh (who listens, what any friend may carry, scarce resources, no shared caches, sharing per channel, discovery vs trust)

- Recommendation: ✅ confirmed 2026-10-07, recorded in the installations decision table ([installations](../installations/README.md)); built in Installations I3–I4
- Alternatives: —
- Details: installations 05, 06

## 26. ⚑O31 — How do terminals reach the broker services (sessions, coordination, custody, site feed)?

- Recommendation: ✅ **confirmed 2026-10-19.** **Installations peer channels** `offline.session`, `offline.coordination`, `offline.custody`, `offline.feed` on the broker's existing peer endpoint: one port, one framing, no ASP.NET Core or Kestrel on the store PC, the same path terminal-to-terminal traffic already uses. Offline keeps the message contracts and handlers; the envelope's signed bytes (with the idempotency key) travel unchanged
- Alternatives: a second Fusion RPC peer over its own TLS host on the broker (04 §3 as first written: two ports, Kestrel on the store PC, a second trust check to keep in line with `InstallationTrust`)
- Details: 04 §3, 07 §2, [installations 05 §4.1](../installations/05-friends-and-peer-channels.md). **Decided by the user 2026-10-19** after a scenario walk-through: app view models do not change (`[Live]` still means central; broker values reach them as local `IEventBus` events and local Offline services read with `[Live(Cache = Local)]`/`[Subscribe<T>]`); Offline builds catch-up on (re)connect + versioned pushes in both directions and its own retry keyed by the envelope id (safety comes from that key either way); terminal-to-terminal `offline.feed` only when the roster says `Mesh = AllInstallations`. Listening installations use a software transport key (⚑I25, same day)

## 27. ⚑O32 — Android handhelds offline? (added 2026-10-20, installations [11](../installations/11-mobile-handhelds.md))

- Recommendation: ✅ **confirmed by the user 2026-10-20** ("it must handle offline scenarios"). Handhelds are ordinary **terminals** here: `Site` mode through the broker and `Standalone`, offline sign-in (⚑O12), budget slices (⚑O14), envelopes signed by their Keystore evidence key, custody and receipts. No new Offline concept. Two **optional, configurable** additions: (1) the off-site rule for **offline sessions** (re-authenticate after N hours without a fresh witness-signed presence, the same rule as authentication ⚑AN27); (2) each envelope **records the presence it relied on** (witness id + time, or none), so reconciliation can flag off-site offline work. The exact field is decided when built (envelope version tag rule)
- Alternatives: handhelds online-only (refused by the user)
- Details: [installations 11 §4.2](../installations/11-mobile-handhelds.md), §5.3, §7

## 28. ⚑O33 — A local model for site terminals? (added 2026-11-18, [inference](../inference/README.md) ⚑IF18)

- Recommendation: ⚑ **pending:** **later**: handhelds and terminals run rules only; the site broker's host may serve a local YFex.Inference model over a peer channel (Messaging RPC) for suggestions
- Alternatives: ship model files to every terminal (size, RAM, updates)
- Details: [inference 01 §11](../inference/01-use-cases.md)

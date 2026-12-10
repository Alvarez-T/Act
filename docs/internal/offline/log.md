# YFex.Offline — Log

Entries for phases that reached pushed are in [log-archive.md](log-archive.md).

## 2026-12-04 · docs · built

- Built: converted to the yfex-doc-format layout. README → Status line, Now, Goal, Files, Phases, Ecosystem fit, Requests; the old README sections Why, mental model, example, builds-on notes and open questions → 12; the old decision table → decisions.md (short rows) and 13 (full text); the Phase 4 list D1–D8 → ⚑O34–O41 (14, with the ⚑O35 refinement and the 4e sub-spec); 11 keeps rules, dependencies and phase detail (§3–§6); its implementation log → this file and log-archive.md (entries for phases that reached pushed). Phases renamed Phase 0–5, 3a–3e, 4a–4f → O-P0–O-P5 (was Phase 0, …); ⚑O25–O30 written as rows from installations README (where they were defined); 09 scenario headings numbered.
- Decisions: ⚑O4, ⚑O5, ⚑O6, ⚑O8, ⚑O10 kept open: built by Installations/Time, but no confirmation by the user is recorded for the Offline rows (question in questions.md); ⚑O7 and ⚑O33 open as before
- Deviations: push states come from YFex.Offline origin/main checked during the migration (dates not recorded); O-P0 stays built: its commit was not recorded and the code moved with the repo split

## 2026-12-04 · O-P4e · pushed

- Built: found in YFex.Offline origin/main (and YFex origin/main for the core parts) while converting
- Commits: YFex.Offline d34ddc3, YFex.Offline acb3749
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked; the rest of 4e was committed with other pending work in acb3749 (2026-11-05)

## 2026-12-04 · O-P4d · pushed

- Built: found in YFex.Offline origin/main (and YFex origin/main for the core parts) while converting
- Commits: YFex.Offline cba0e8c
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked

## 2026-12-04 · O-P4c · pushed

- Built: found in YFex.Offline origin/main (and YFex origin/main for the core parts) while converting
- Commits: YFex.Offline cba0e8c
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked

## 2026-12-04 · O-P4b · pushed

- Built: found in YFex.Offline origin/main (and YFex origin/main for the core parts) while converting
- Commits: YFex.Offline 96d2f50
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked

## 2026-12-04 · O-P4a · pushed

- Built: found in YFex.Offline origin/main (and YFex origin/main for the core parts) while converting
- Commits: YFex.Offline 4f022c7
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked

## 2026-12-04 · O-P3e · pushed

- Built: found in YFex.Offline origin/main (and YFex origin/main for the core parts) while converting
- Commits: YFex.Offline 4f022c7
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked

## 2026-12-04 · O-P3d · pushed

- Built: found in YFex.Offline origin/main (and YFex origin/main for the core parts) while converting
- Commits: YFex.Offline 4f022c7, YFex e2187ec
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked

## 2026-12-04 · O-P3c · pushed

- Built: found in YFex.Offline origin/main (and YFex origin/main for the core parts) while converting
- Commits: YFex.Offline 4f022c7, YFex e2187ec
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked

## 2026-12-04 · O-P3b · pushed

- Built: found in YFex.Offline origin/main (and YFex origin/main for the core parts) while converting
- Commits: YFex.Offline 4f022c7, YFex 1b86ed2
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked

## 2026-12-04 · O-P3a · pushed

- Built: found in YFex.Offline origin/main (and YFex origin/main for the core parts) while converting
- Commits: YFex.Offline 4f022c7, YFex 1b86ed2
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked

## 2026-12-04 · O-P2 · pushed

- Built: found in YFex.Offline origin/main (and YFex origin/main for the core parts) while converting
- Commits: YFex.Offline 0781c3f
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked

## 2026-12-04 · O-P1 · pushed

- Built: found in YFex.Offline origin/main (and YFex origin/main for the core parts) while converting
- Commits: YFex.Offline 0781c3f
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked

## 2026-10-30 · docs · decided

- Decisions: user decided the ⚑O35 refinement (ranking inside the trusted-time window; 14 §9)

### 2026-10-30 — D2 refinement flagged (docs only, not built)

The user confirmed the recommendation for ⚑O35: the coordinator ranks the sources while it is live and signs the ranking, and the rank only
breaks ties inside the trusted-time window. The design and the options are in the log, under the ⚑O35 table. Build in 4e; factor A
waits for 4f. The O7 pairing policy is still open (user decision pending).

## 2026-10-20 · docs · decided

- Decisions: user decided ⚑O34–O41 (the Phase 4 list, asked the same day as D1–D8; 14 §1–§8)

### 2026-10-20 — D7 settings and D8 decided; Phase 4 decisions complete (docs only)

**⚑O40** agreed on condition that it is configurable: existing per-site `OfflineLimitKeys` plus three new settings (require a TPM key for
verifiers, verifier-bundle versions kept at central, Authentication's "PIN at central only from an enrolled device"); two fixed safety
floors (no PIN on a standalone terminal, encrypted credential store). **⚑O41** as recommended: a signed step-up record in the offline
session (broker: PIN; standalone terminal: password), cited by envelopes and checked by central against the command's `maxAge`.
**All Phase 4 decisions (⚑O34–O41) are now made.** Later: ⚑O7 (Phase 5, with Installations I5); Android handheld online-only or offline
(analysis session, question 1).

### 2026-10-20 — D7 decided (docs only)

**⚑O40:** all five hardening steps. The user asked how a terminal signs in with broker and central down if passwords are "not stored":
they still are (a verifier of the password from the last online login, ≤ 7 days, ≤ 20 users), now wrapped with the PC's TPM key; step 3
only refuses to start when that store is not encrypted. Still open: **⚑O41** (offline step-up).

### 2026-10-20 — D2 and D4 decided (docs only)

**⚑O35:** (b) the latest change wins (per feed key, latest trusted decision time, tie by installation id) while the broker is off on
`Mesh = AllInstallations` sites; the broker or central re-orders by that time on return and decides; entries are flagged for review. The
user accepts the clock-manipulation risk for this rare case (broker and central both off). **⚑O37:** even split stays; weights only for a
real case. Still open: **⚑O40** (verifier-theft hardening) and **⚑O41** (offline step-up).

### 2026-10-20 — D1, D3, D5, D6 decided; D7, D8 added (docs only)

User answers: **⚑O34** (a) + (b); **⚑O36** no SNTP server (YFex.Time checked: SNTP client and W32Time monitor only); **⚑O38** build
`IFactReconciler<T>` in Phase 4; **⚑O39** keep "first to arrive", arbiter only for a real case. **⚑O35** and **⚑O37** explained again, still open.
New from the user's questions: **⚑O40** verifier theft at the broker/terminal (same PIN as central, unpeppered copies, unencrypted bundle
history) with five hardening steps; **⚑O41** no offline step-up today (`RequireRecentAuthentication` commands fail at replay). Android
device authorization (QR enrollment, network/timer re-authorization) is analysed in a separate session; ownership is mostly Installations
and Authentication.

### 2026-10-20 — Phase 4 decision list (docs only, no code)

The user asked how budgets behave (optional? shared between terminals with central and broker off? who wins at sync?) and asked to
record the gaps as decisions. Added a decision table at the top of the log: ⚑O34 second factor (the question above), ⚑O35 feed order
without the broker, ⚑O36 SNTP, and three new ones — **⚑O37** weighted per-terminal shares, **⚑O38** build `IFactReconciler<T>` (designed in
08 §3, not built), **⚑O39** an optional arbiter for competing Requests/claims (today: first to reach central wins). Also noted there: a
`.Consumes` command with no grant on the terminal is refused offline by default, and budget use is never gossiped between terminals.
Also observed: the Windows firewall check is Windows-only; Linux/macOS report `FirewallRuleState.Unknown` and ranking relies on measured
inbound connections (installations 09; Linux/macOS still not run).

## 2026-10-19 · docs · built

- Built: note from authentication AN-P4: the site credential contract (⚑AN18) settled with this library

### 2026-10-19 — Note from authentication AN-P4 (additive, not an Offline phase)

The authentication session (user: "you can change those other libraries … align the design plan") settled ⚑AN18 with this library:
- **New contract** `ISiteCredentialSource` + `SiteCredentialVerifier` + `SiteCredentialKind` (`SignIn/SiteCredentials.cs`): where Phase
  4's verifier-bundle publisher gets a site's staff verifiers. Implemented by YFex.Authentication.Offline.Central.
- **`OfflineSignIn.CheckAsync(SignInRequest)` → `OfflineCredentialCheck`**: checks a secret against the kept verifier without signing in
  (unlock of a running session while central is unreachable), same lockout as `SignInAsync`.
- **Secrets are NFC-normalised** before PBKDF2 in `RememberAsync`/`SignInAsync`/`CheckAsync`, like YFex.Authentication's verifiers
  (an ASCII secret is unchanged, so existing verifiers keep working).
- Phase 4 text: the broker becomes a module of the shared service host ([hosting](../hosting/README.md), ⚑H1 open), and the verifier
  bundle reads `ISiteCredentialSource`. 69 Offline tests green, Offline AOT smoke OK.
- **⚑H1 decided the same day:** the shared host is a new repo `YFex.Hosting`, built together with this library's Phase 4.

## 2026-10-17 · docs · decided

- Decisions: user decided ⚑O12, ⚑O13, ⚑O15, ⚑O17 and the identity-provider question (12 §5)

### 2026-10-17 — Phase 3 decisions confirmed (docs only, no code)

The user went through the Phase 3 decisions one at a time. Sources checked first: the Authorization repo README and authorization 09
(3b ✅ 2026-10-15, 4b ✅ 2026-10-16 and their open items for Offline), current `IPermissionDirectory`/`ApprovalTokenVerifier`
(re-check is "holds now" only), Cqrs `CommandConfigurationBuilder` (fixed verbs, no extension slot) and `ErrorKind` (ends at
`ApprovalRequired = 7`). No login code exists in YFex or YFex.Farma.

- **Identity provider:** YFex.Offline stays independent of it; it differs per project (future external provider, YFex accounts, not
  decided). The operator credential is a built-in, optional credential source.
- **⚑O12 (amended):** mechanism as recommended; numbers as `OfflineLimitKeys`; secret capture when the online login never sees it = the
  app's job; offline profile built in Phase 3, off by default.
- **⚑O13 (amended):** as recommended; `.Offline(...)` through a generic typed feature slot in Cqrs; `ErrorKind.Unavailable` additive.
- **⚑O15 (amended):** as recommended; as-of approver re-check through a new optional Authorization interface (`HeldAtAsync`); the site's
  daily approval cap reuses ⚑O14 allowances.
- **⚑O17 (amended):** as recommended; `Defer` = fact applied + finding, request parked in the review queue; durable stores
  (`YFex.Offline.Data`) inside Phase 3.
- **⚑O16:** marked ✅ in the README (confirmed with Phase 0).

Changed: README (status, identity-provider question, ⚑O12/O13/O15/O16/O17 rows); 11 §2 (4b row, order note), §3 Phase 3 (decisions
block, task wording, durable stores step). Still open for later phases: **⚑O31** (before Phase 4); Installations asks for Phase 4
(friend reachability, ⚑I25); ⚑O7 policy and Installations I5 (Phase 5).

## 2026-10-15 · docs · decided

- Decisions: user decided ⚑O2, ⚑O3 (before O-P1), then ⚑O11, ⚑O14, ⚑O18, ⚑O23 (before O-P2)

### 2026-10-15 — ⚑O11, ⚑O14, ⚑O18 and ⚑O23 confirmed (docs)

The user confirmed four decisions before Phase 2 (relayed by the planning session):

- **⚑O11 (amended):** one mechanism for built-in and custom validity limits — typed `OfflineLimit<T>` keys (TimeSpan, int, long,
  decimal, bool, text), built-ins in `OfflineLimitKeys` (snapshot 72 h, site authorization 72 h, verifiers 7 d, allowance 24 h, rule
  data flagged after 7 d via `MaxOfflineAge`, certificate grace 7 d), app keys with a default and hard bounds; precedence per-site
  admin value (`Sites.Commands.Configure`, signed into the manifest) → app default (`AddYFexOfflineCentral(c => c.Limits(...))`) →
  library default; out-of-bounds admin values refused when saved. Rule-based limits go to YFex.Rules through the optional package
  `YFex.Offline.Rules` (`OfflineFacts` situation field via `[SituationSource]`; rule data edited in Rules.Admin and signed as
  `rules.data`); central may derive a built-in value per bundle from a rule set.
- **⚑O14 (amended):** budgets are optional (off unless an `AllowanceKey` is declared); `.Consumes(...)` reserves before the handler,
  `.WhenExhausted(Refuse | RequireApproval | AllowAndFlag)` (Phase 3); amounts code default → admin rule data → app cap query; Phase 2
  builds the grants and the `offline.allowance` bundle.
- **⚑O23 (amended):** site feed in three narrowing layers — developer marks `.SharedWithSite<TProjection>()`, admin switches it per
  site in the signed manifest (never on for an unmarked command), the command's rules run before the envelope exists. Nothing marked
  means no feed.
- **⚑O18:** central accepts the newest version delivered (delivery receipts), flags rollback or `MaxOfflineAge`, never re-prices facts;
  per-command `.WhenRulesDiffer(...)` / `IRuleVersionResolver<TCommand>`; a source generator compiles `.Offline(...)` chains into the
  `OfflinePolicy` table later (Phase 3). Phase 2 needs only delivery receipts and `MaxOfflineAge`.

Changed: README ⚑O11/O14/O18/O23 rows; 02 §5 (manifest `SiteFeed`, resolved limits, `Configure` example, app limit defaults);
05 §2 note, §2.3 (`offline.publishers` key chain), §7 (keys, precedence table, rules package); 06 §2 (`.WhenExhausted`,
`.WhenRulesDiffer`, generator note), §4.1 (optional budgets, exhaustion table, amount sources), §4.2 (`OfflineFacts`), §5 (three
layers), §8 (delivery receipts, override); 11 Phase 2 (decisions, terminal side, acceptance) and Phase 3 (verbs).

### 2026-10-15 — ⚑O2 and ⚑O3 confirmed (docs only)

The user proposed an election among the remaining PCs (confirmation by all others, never self-elected, ties fall back to Standalone,
central as a helper, manual option kept). Discussed: a safe election needs a strict majority of the fixed roster, one vote per term,
leases and fencing, and above all a state hand-over (the old broker's budget and claims), which means sharing broker memory. The user
preferred not to have people choose the broker and to have "a machine elected at least once and saved". Decision: **⚑O2 = central
chooses automatically while online and saves it in the signed roster (`Active`/`Standby`), admin may pin, nothing changes during an
outage**; elections during an outage stay a possible later opt-in. **⚑O3 = `CentralFirst`.** Changed: README ⚑O2/⚑O3 rows; 02 §4 +
new §4.1 + `Configure(PinnedSiteBroker)`; 07 §2 hosting; 10 §1 pitfall row; 11 Phase 4 task + acceptance; [installations 06 §4](../installations/06-site-mesh.md) note.

## 2026-10-14 · docs · decided

- Decisions: user decided ⚑O21

### 2026-10-14 — ⚑O21 confirmed (docs only)

The user asked whether client-generated ids are a security concern and said to proceed if not. Confirmed with five rules, now in 08 §5:
no overwrite on an existing id, ids are not clocks, ids are not secrets, ids of personal data stay internal, number series are expected.
Phase 1 acceptance gains: a create with an existing id and different content is refused with a finding (harness test). README ⚑O21 row
updated. ⚑O2 (user proposal: automatic successor election with confirmations from the others) and ⚑O3 are under discussion.

## 2026-10-14 · docs · built

- Built: plan update after Cryptography, Time, Networking and Installations were built: 11 re-cut to Offline's own work, README notes, ⚑O25–O30 pointer rows and ⚑O31 added

### 2026-10-14 — Plan update after the dependencies were built (docs only, no code)

Requested by the user: bring the Offline plan up to date, because parts of it moved to YFex.Installations and its dependencies
(Cryptography, Time, Networking, Installations) are now built. Sources checked: the cryptography implementation log ([cryptography log](../cryptography/README.md)) (incl. the 2026-10-05 "Handoff to
Offline"), [time README#phases](../time/README.md) and [time log](../time/log.md), networking 06, [installations 07 §7](../installations/07-migration.md) and 08 §5, authorization-consolidation 09, and the YFex.Installations
public API through RoselYn (`InstallationsBuilder`, `InstallationPeersBuilder`, `CentralInstallationsBuilder`, bundle types). Backup:
`C:\Temp\offline-backup\plan-update-2026-10-14\`.

**Changed**
- 11: header note; §1 working rules (YFex is a git repo now; owners list; additive-only rule when no owner session runs); §2 rewritten
  with a status column; §3 Phases 1–5 re-cut to Offline's own work, each with a "Removed" line naming where the work went; §4 doc list.
- README: status and "Builds on" lines, Installations/Time/Networking notes, terminal example on `AddYFexInstallations`, ⚑O1/O4–O8/O19/O20
  notes with build status, new rows ⚑O25–O30 (pointer, confirmed) and **⚑O31** (broker services on peer channels vs a second Fusion
  peer), file table row for 03.
- 02 §5: manifest without installation lists (roster), `RosterVersion`; terminal, central and broker composition on the built APIs.
- 03: "built in Installations I1–I3" note with the two build findings (⚑I25 TPM server credential, macOS TLS 1.3).
- 04 §1: `Reachability` on `EndpointHealth`, coordinator and `AnyFriendReachesCentral`; §2 built note; §3 ⚑O31 note.
- 05 §2 and §4.1: built notes (the `time` channel replaces `Sites.Queries.Health` for `TimeReply`; peers fill in per ⚑T13).
- 07: trusted clock, logging and audit rows on the `time`/`relay` channels; broker diagram without Kestrel.
- 10 §3: harness on `InstallationHarness` + YFex.Time fake clock; TLS tests against the `offline.*` channels.
- `docs/index.md`: Offline row status.

**Not changed:** 01 (historical inventory), 06, 08, 09 (their content is Offline's own and still valid; 06's pointer to 03 §6 for
provisional pairing now leads to the superseded note there).

**Open for the user:** ⚑O31 (before Phase 4); the remaining ⚑O decisions (O2–O8, O10–O15, O17–O19, O21, O23) still say
"recommendation". Phase 1 needs O2 and O3 (roles, route in `SiteTopology`/`UpstreamRoute`) and O21 (ids in envelopes); Phase 2 needs
O11 (validity defaults) and O23 (feed allow-list in `OfflineLimits`); O8's mechanism is built by Installations, so only its Offline kinds remain.

## 2026-10-04 · O-P0 · built

- Built: (was Phase 0, addendum) encryption at rest moved onto YFex.Cryptography (cryptography Phase 0)

### Addendum 2026-10-04 — encryption at rest moved onto YFex.Cryptography (cryptography Phase 0)

The user approved the shared cryptography library (docs/internal/cryptography, ⚑K1–K18) and asked to update this design accordingly.
What changed in the Phase 0 code (log: the cryptography implementation log ([cryptography log](../cryptography/README.md))):

| Offline Phase 0 (2026-10-03) | Now |
|---|---|
| `IKeyWrapper`, `CngKeyWrapper`, `DataProtectionKeyWrapper` | `IRootKeyProvider` (YFex.Cryptography), `CngRootKeyProvider` (YFex.Cryptography.Windows, byte-compatible blobs); DataProtection dropped |
| `WrappedKeyProvider` + `{KeyName}.storage-key` | key ring `device/storage` in `{KeyDirectory}\{KeyName}\` (`store.key` + `.keyring`, HMAC-tagged); the old file is imported once as the ring's first key |
| `IValueProtector`, `AesGcmValueProtector` (layout `0x02`, `'|'` AAD, one shared `AesGcm`) | `SealedValue` v3 (`0x03`, key id + algorithm in the header, length-prefixed context, one pooled `AesGcm` per key: cryptography C1) |
| `UnprotectStatus`, unreadable value → `null` + event | `OpenResult` union; `EncryptedKeyValueStore.TryGetAsync` → `StoredValueStatus`; `GetAsync` throws `StorageIntegrityException` (cryptography C10, ⚑K15) |
| `AddYFexStorageEncryption(EncryptionKeySource, byte[]?, configure)` | `AddYFexStorageEncryption(storage => …)` (`StoreName`, `KeyRing`, `KeyName`, `KeyDirectory`, `MachineScope`, `PreferHardwareKey`, `RotateEvery`, `ImportLegacyStorageKey`, `UseKey(bytes)`); the old overload is `[Obsolete]` for one release |
| `ActivatorUtilities` to build the inner store | keyed re-registration `"yfex.storage.inner"` (no reflection helpers; cryptography C8); package marked `IsAotCompatible` |

Kept: the default key directory `%LOCALAPPDATA%\YFex\Keys` (`%PROGRAMDATA%` with `MachineScope`), the decorator-order rule above, the
`StorageKeyMismatch` log (once per kind), `ReadFailed`, `UnreadableValues`, `LegacyValuesRead`. Tests: Persistence.Encryption.Tests 15
(golden `0x02` values produced by the interim code before the move; `0x01`; import of a real interim `.storage-key`; restart; erase;
reload after another installation rotates), Messaging.Tests 167 (+2 skipped), YFex.Persistence.Smoke encryption scenario all green.

## 2026-10-03 · O-P0 · built

- Built: (was Phase 0) existing defects F1, F2, F3, F5, F12, F14, F15 and the scope half of F4 fixed
- Decisions: user decided ⚑O9, ⚑O16, ⚑O22

### Phase 0 — DONE 2026-10-03 (user confirmed ⚑O9, ⚑O16, ⚑O22)

Coordinated live with the authorization-consolidation session (its Phases 2a/2b edited the same Messaging.Rpc/Cqrs files the
same morning; it re-read every file listed below before its own edits). Backups: `C:\Temp\offline-backup\phase0\`.

**Tasks**

| Task | Done | Where |
|---|---|---|
| 0.1 F1 storage key | Random 32-byte key generated once, stored only wrapped: `WrappedKeyProvider` (file `<KeyDirectory>\<KeyName>.storage-key`, temp-file + move so concurrent first starts agree, never regenerates silently → `StorageKeyUnavailableException`), `IKeyWrapper` + `KeyProtection {Hardware, Software, DataProtection}`, `CngKeyWrapper` (RSA-OAEP-SHA256 under a persisted non-exportable CNG key, TPM first with a verified round trip, software KSP fallback, user or machine scope), `DataProtectionKeyWrapper` (cross-platform, Protect/Unprotect of the key — not a KDF), `StorageEncryptionOptions` (`StoreName`, `KeyName` = entry assembly, `KeyDirectory`, `MachineScope`, `PreferHardwareKey`). `DataProtectionKeyProvider` (internal) deleted | `YFex.Persistence/src/YFex.Persistence.Encryption/` |
| 0.2 F2 associated data | `IValueProtector.Protect(plaintext, associatedData)` / `TryUnprotect(…) → UnprotectStatus {Opened, OpenedLegacyLayout, AuthenticationFailed, UnsupportedVersion, Malformed}` (old one-argument calls kept). Layout `0x02`; `0x01` still read (`OpenedLegacyLayout`) and re-sealed on the next write; a `0x02` blob relabelled `0x01` fails. `EncryptedKeyValueStore(inner, protector, storeName, logger)`: AAD `"yfex.store|" + store + "|" + key`, `ReadFailed` event, `UnreadableValues`/`LegacyValuesRead` counters, first failure of each kind logged once as `StorageKeyMismatch` (keys never logged) | same project |
| 0.3 F3 idempotency | Client: `yfex-idempotency` header on every command dispatch (`Guid.CreateVersion7()`), replay re-sends the entry's key (`OutboxReplayContext`). Server: `IIdempotencyStore` + `InMemoryIdempotencyStore` (24 h) + `IdempotentExecution`, run by `ValidatingHandlerInvoker` **before** validation/rules/authorization; key = business key (`.IdempotencyKey(…)`) or header, bound to message type + scope header; only successful executions are remembered; concurrent duplicates await the first | `YFex.Messaging.Rpc/Idempotency.cs`, `ValidatingHandlerInvoker.cs`, `FusionMessageBus.cs`, `RpcMessagingExtensions.cs` |
| 0.4 F4 (interim) | `OutboxEntry(…, Subject, Scope, Sequence)` captured at enqueue by `IOutboxCallerCapture` (`DefaultOutboxCallerCapture`: `IPrincipalAccessor` + `IScopeContext`) inside the outbox implementations (so `LocalDispatcher`'s enqueue is covered too); replay sends the **captured** scope; a different signed-in subject → warning + `SyncStatus.ReplaysUnderAnotherSubject` | `IOutbox.cs`, `InMemoryOutbox.cs`, `StorageBackedOutbox.cs`, `OutboxReplayer.cs`, `SyncStatus.cs` |
| 0.5 F5 | Persisted monotonic sequence (`outbox-sequence` key, outside the `outbox:` prefix); `OutboxEntry.CompareReplayOrder` (sequence, then enqueue time for legacy 0); `OutboxOptions.KeepExpiredEntries = true` (default): expired entries are kept and replayed with a one-time warning | same files |
| 0.6 F12 | Duplicate `EncryptionMode`/`EncryptionKeySource` enums and the never-read `Encryption`/`EncryptionKeySource` client options removed (F15); `StorageDirectory` `[Obsolete]`; `CLAUDE.md` map (Messaging.Rpc line, Persistence tree, Layer 5) corrected | `YFexMessagingRpcClientOptions.cs`, `CLAUDE.md` |
| **F14** (found while implementing) | The client never used the durable outbox: `OutboxPair` now picks `StorageBackedOutbox` + `StorageBackedSyncFailureLog` when `Storage != InMemory` and the registered store is not `MemoryKeyValueStore` | `OutboxPair.cs`, `RpcMessagingExtensions.cs` |

**Files touched** (for sessions re-reading before their edits): Persistence.Encryption — `IValueProtector.cs`, `AesGcmValueProtector.cs`,
`EncryptedKeyValueStore.cs`, `EncryptionServiceExtensions.cs`, `.csproj` (description), new `IKeyWrapper.cs`, `CngKeyWrapper.cs`,
`DataProtectionKeyWrapper.cs`, `WrappedKeyProvider.cs`, deleted `DataProtectionKeyProvider.cs`; new project
`YFex.Persistence.Encryption.Tests` (+ `yfex.slnx`). Messaging.Rpc — `IOutbox.cs`, `InMemoryOutbox.cs`, `StorageBackedOutbox.cs`,
`OutboxReplayer.cs`, `SyncStatus.cs`, `FusionMessageBus.cs` (HeadersAsync + 2 command call sites), `ValidatingHandlerInvoker.cs`
(public InvokeAsync → idempotency → renamed `InvokeValidated*`), `RpcMessagingExtensions.cs` (client outbox block, server idempotency
registration), `YFexMessagingRpcClientOptions.cs`, new `Idempotency.cs`, `OutboxPair.cs`. Tests — Messaging.Tests
`Rpc/OutboxTtlTests.cs` (opts out explicitly + new kept-by-default test), new `Rpc/OutboxPhase0Tests.cs`; Messaging.Rpc.Tests new
`IdempotencyTests.cs`. Docs — `YFex.Messaging/docs/03-rpc-and-offline.md`, `04-storage-and-backends.md` (rewritten: it described
extensions that do not exist), `docs/public/messaging.md` (client example + encryption section), `YFex/CLAUDE.md`.

**Deviations from §3 (with reason)**

1. 0.1 names: `CngKeyWrapper` + `WrappedKeyProvider` + `DataProtectionKeyWrapper` instead of one `CngStorageKeyProvider` — wrapping
   (platform) and file handling (portable) are separate concerns, and the same `WrappedKeyProvider` serves both platforms.
   `DataProtectionKeyProvider` was internal, so it was deleted rather than obsoleted.
2. 0.1 two-process test: done as a real two-process run with a file-based app (`YFex.Persistence/tools/twoprocess/twoprocess.cs`: process
   13692 wrote with a TPM-wrapped key, process 35956 read `Opened`), plus in-process restart tests (independent providers, two DI
   containers). An xunit test spawning a child process was not added (slow, fragile on CI).
3. 0.3: idempotency is a step inside `ValidatingHandlerInvoker`, not a separate outer decorator: `LocalDispatcher` unwraps
   `ValidatingHandlerInvoker` by type and the Wolverine adapter re-runs `Decorate` — a separate decorator would have needed edits to
   both (owned by the authorization session for Phase 2b) or run validation twice in-process. Semantics are the planned ones
   (duplicates answered before every stage).
4. 0.4: capture lives in the outbox (`IOutboxCallerCapture`) instead of the dispatchers, so `LocalDispatcher` needed no change.
5. 0.6: F15 (dead options) and F14 (durable outbox never wired) were not in the plan; both are live data-loss/false-security bugs
   in files Phase 0 already touched.

**AOT:** Messaging.Rpc (`IsAotCompatible`) builds with no IL/CA1416 warning in any touched file; Persistence.Encryption has no
warning (CNG calls are guarded by `[SupportedOSPlatform("windows")]` / `OperatingSystem.IsWindows()`). No AOT publish was run.

**Tests**

| Suite | Before | After |
|---|---|---|
| YFex.Persistence.Encryption.Tests (new) | — | **15** |
| YFex.Messaging.Tests | 148 + 9 failing (authorization 2a in progress) + 2 skipped | **164** + 2 skipped (+5 outbox, +1 TTL) |
| YFex.Messaging.Rpc.Tests | (authorization added tests the same day) | **55** (+6 idempotency over real RPC) |
| YFex.Rules.Admin.Tests | 22 | 22 |
| YFex.Persistence.Tenancy.Tests | 9 | 9 |
| YFex.Persistence.Smoke | 146/149 | 147/149 (the 2 remaining failures are pre-existing) |
| YFex.Persistence.Tests | does not compile (pre-existing: references `YFex.State`, `UndoContext`, `MemorySnapshotStore`) | unchanged |

**Open items**

- **Identity at replay** is still the connection's (F4 full fix = signed envelope, Phase 3). Retrying a dead letter
  (`ISyncFailureLog.RetryAsync`) loses `Subject`/`Scope` because `SyncFailure` has no such fields.
- **Shared `IIdempotencyStore`** (SQL over YFex.Data, ≥ 30 days) for farms and server restarts — needed before production use of
  replays across server restarts.
- **Decorator order with tenancy:** register `AddYFexStorageEncryption` **before** the `ScopedKeyValueStore` decorator so the
  encryption sees the scope-prefixed key in its associated data (`Scoped(Encrypted(store))`); the reverse order leaves tenants
  separable only by prefix. Document/enforce in `YFex.Persistence.Tenancy` (not changed here).
- `YFex.Persistence.Tests` does not compile (pre-existing); `docs/public/messaging.md` still lists the old
  `YFex.Messaging.Rpc.Sqlite/IndexedDb/Encryption` names in its header line and later sections.
- The parallel "shared cryptography library" evaluation (`docs/internal/cryptography`, separate session) may relocate
  `IKeyWrapper`/`CngKeyWrapper`/`WrappedKeyProvider`; the on-disk formats (`.storage-key` `0x01`, value layout `0x02`) are the
  compatibility contract to keep. → **Done 2026-10-04**, see the addendum below.

## 2026-10-02 · docs · decided

- Built: design proposed 2026-10-02 and revised the same day (name `YFex.Offline`, identity namespace `YFex.Installations`, site
  **broker** instead of a local application server, store-shared changes).
- Decisions: user decided ⚑O1, ⚑O20, ⚑O24 ("Confirmed by the user on 2026-10-02: the name **`YFex.Offline`**, a separate core
  namespace **`YFex.Installations`** for identity, **"Installation"** instead of "Node", and the **broker model** (no app code on the
  site machine). They are recorded in O1, O20 and O24.")

### Status paragraph of the old README (last written 2026-11-18)

**Status:** PROPOSAL (2026-10-02, revised the same day: name `YFex.Offline`, identity namespace `YFex.Installations`, site
**broker** instead of a local application server, store-shared changes). **Phase 0 DONE 2026-10-03**; **Phase 1 DONE 2026-10-15** (repo `C:\Dev\YFex\YFex.Offline`); **Phase 2 DONE 2026-10-15**; **Phase 3 DONE 2026-10-19** (3a–3d 2026-10-17: declarations, offline login, envelopes and replay, central reconciliation; 3e 2026-10-19: durable stores `YFex.Offline.Data`, acceptance S2/S3/S5/S6, property test, benchmarks, per-terminal grants, automatic delivery receipts; log in log-archive.md); Phases 4–5 not started; **⚑O31 decided 2026-10-19** (broker services on Installations peer channels). **Phase 3 decisions ⚑O12, O13, O15, O17 and the
identity-provider question confirmed 2026-10-17**; Authorization 3b/4b are built, so Phase 3 is unblocked.
**Plan updated 2026-10-14** after the libraries this design depends on were built: the phases in
[11](11-phases-and-acceptance.md) now hold only Offline's own work, and 11 §2 lists every dependency with its status. Decisions

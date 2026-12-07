# 08 — Phases, acceptance and implementation log

## 1. Working rules (every phase)

- `C:\Dev\YFex` is **not a git repository** and edits are live. Before touching an existing file, copy it to
  `C:\Temp\installations-backup\<phase>\` with the same relative path.
- Check modification times before editing shared files. Parallel sessions own: YFex.Networking (its repo + core `YFex.Networking`),
  YFex.Offline design/implementation, Authorization consolidation (Rules approvals, Messaging.Rpc `CallContext`), YFex.Time,
  YFex.Cryptography. Coordinate through `ListAgents`/`SendMessage` and their implementation logs.
- Use the RoselYn MCP tools for C# exploration and `dry_run_compile` before writing non-trivial edits.
- No new NuGet package without asking. Every key, signature, certificate and keyed hash goes through YFex.Cryptography (its
  architecture test must stay green with **no** new allow-list entry).
- Build with `--artifacts-path C:/Temp/installations-artifacts`; native AOT smoke at 0 warnings for every new library.
- Record test counts before and after in [log.md](log.md) and update the memory file `yfex-installations.md`.

## 2. Dependencies

| Needs | From | Status | Phase here |
|---|---|---|---|
| `ISigningKeyStore`, `CngSigningKeyStore`, `SignedPayload`, `SignatureVerifier`, `IPublicKeyDirectory`, `CertificateAuthority`, `CertificateTrust`, `MessageAuthentication`, `SealedValue`, `Hashing` | YFex.Cryptography Phases 0–3 | built | I1–I3 |
| CNG-held `IRecipientKey` (key-agreement key) | YFex.Cryptography ([crypto 13 §6](../cryptography/13-document-signatures-and-certificates.md)) | **done 2026-10-27** ([crypto 14 §10](../cryptography/14-platform-signing-key-stores.md): `IRecipientKeyStore`, `StoreRecipientKeysInCng()` / `StoreRecipientKeysInFiles(…)`, key `"installation/key-agreement"`) | I5 |
| `FileSigningKeyStore` (Linux/macOS v1) and an Apple Keychain/Secure Enclave store (09 §5) | YFex.Cryptography | `FileSigningKeyStore` **built 2026-10-18** ([crypto 14 §2](../cryptography/14-platform-signing-key-stores.md)); `YFex.Cryptography.Apple` and the Linux TPM store **written, not run** on their OS ([crypto 14 §8](../cryptography/14-platform-signing-key-stores.md), opt-in) | I1 (Linux/macOS) |
| `YFex.Cryptography.Android` (⚑K19): Keystore `ISigningKeyStore` + attestation, Keystore root key, `AndroidKeyPaths` | YFex.Cryptography | **built 2026-10-27** ([crypto 14 §9](../cryptography/14-platform-signing-key-stores.md)): 11/11 on the Android 15/16 emulators, trim 0 warnings; **real handheld pending** (StrongBox/TEE timing, StrongBox with `DIGEST_NONE`, Google attestation root) | I6 |
| ⚑I21–I23 | user | decided 2026-10-07 (user wrote L21–L23; approved recommendations and implementation) | I1 |
| `IAnnouncementSigner/Verifier`, beacons, `InMemoryNetwork`, `Hysteresis`, `NetworkFingerprint` | YFex.Networking Phases 2/5 | built (Networking Phase 5, 2026-10-13; API confirmed by that session for I3) | I3 |
| core `YFex.Time` types, `TimeBuilder` | YFex.Time T-P0–T-P2 | built; ⚑T13 rule added to `TimeSelection` in I4 (no Time session was running; logged in [time log](../time/log.md) 2026-10-14 ⚑T13) | I4 |
| `ScopeIdentity` | YFex.Tenancy | built | I1 |
| `CallContext` extension point | Messaging.Rpc (authorization session) | exists | I2 |
| user decisions ⚑I1–I3, ⚑I5–I20 | user | decided 2026-10-07 | — |
| ⚑I4 (storage of keys/state, 12 §6), ⚑O25–O30, ⚑T13 | user | decided 2026-10-07; peers vote with NTP | prerequisites approved |

### 2.1 Requests from other libraries

| # | From | Request | Breaking | Decision | Status |
|---|---|---|---|---|---|
| R-AN32 | YFex.Authentication AN-P7 (2026-11-27) | **Revocation hook at central:** `IInstallationRevocationObserver` in the main `YFex.Installations` package (`ValueTask OnRevokedAsync(InstallationRevocation revocation, CancellationToken)`, `InstallationRevocation(Tenant, Installation, RevokedAt, By)`), every registered observer called after **each** revoke path: `CentralEnrollmentService.RevokeAsync`, `RevokeFromSiteAsync`, `RevokeSelfAsync` and the broker's site-revocation adoption (⚑I42, which calls the registry directly today). Plus a catch-up query on the registry ("installations revoked since *t*") so an observer that restarted or runs on another node of a farm misses nothing — fits the durable registry being built now. Authentication implements the observer with `SessionManager.EndInstallationAsync` (ends every session bound to the installation at once, ⚑AN28) | no (additive) | authentication ⚑AN32, decided 2026-11-27 by the user (request, not built from the Authentication session); here ⚑I60 | requested; the Authentication side is built and waits for the hook |

## 3. Phases

### 3.1 I-P0 — Core types

- `YFex/src/YFex/Installations/`: `InstallationId` (`ICanonicalValue`, `ILogValue`, formatting/parsing), `InstallationRole`,
  `InstallationStatus`, `InstallationIdentity`, `LocalInstallation`; `BundleKind`, `BundleAudience`, `BundleAudienceKind`,
  `BundleHeader` (⚑I9). `CLAUDE.md` solution map row.
- **Acceptance:** YFex.Tests + new tests (canonical golden bytes of an id, round-trip text, `LocalInstallation.Publish` raises
  `Changed` once per change). Core AOT unchanged.

### 3.2 I-P1 — Repo, local state, keys, trust

Open after the build: the platform spike was deferred (log 2026-10-07 I-P1).

- **Platform spike first** (09 §4 R1–R5): TLS 1.3 / 1.2 negotiation and client certificates with non-exportable keys on Windows 10,
  Windows 11, Linux (container) and macOS; macOS Local Network permission; atomic writes with Unix modes. Results decide ⚑I22.
- Repo `C:\Dev\YFex\YFex.Installations` (`installations.slnx`): `YFex.Installations`, `.Windows`, `.Testing`, `.Tests`,
  `.Windows.Tests`, `.AotSmoke`, `.Benchmarks`.
- Local state (id minted at first run, `AdoptExistingId`, sealed `installation.state`, publish `LocalInstallation`),
  `IInstallationKeyStore` (CNG + in-memory), `InstallationCertificate` (URN read/write), `InstallationTrust` + `PeerCheck`, roster and
  revocation payloads + codec, `SignedBundle` codec, `IBundleVerifier`, `IBundleStore` + floors, `InstallationKeyDirectory`.
- **Acceptance:** golden encodings (roster, revocations, enrollment request, assertion, beacon payload); TPM key non-exportable
  (Windows test); tampered state file → `StateUnreadable`; validator refuses foreign root, revoked, expired-past-grace, other scope
  not in roster, wrong role; bundle verifier refuses older-than-floor and same-version-different-hash; bundle publishers (⚑I23): a vendor-kind bundle signed
  by the tenant key is refused. **The test suite runs on Windows and Linux** (and macOS when a machine is available); state files
  are 0600/0700 on Unix. AOT 0 warnings. Crypto architecture test green.

### 3.3 I-P2 — Central and enrollment

Reworked after review (log 2026-10-13 I-P2).

- `YFex.Installations.Central`: enrollment codes, issuing CA operation (root + installation issuing CA), registry (in-memory + SQL
  later — the durable `IInstallationRegistry` over YFex.Data is I-P2b, log 2026-11-27 I-P2b), enrollment/renewal endpoints, revocation, roster publication, `InstallationPermissions`, hint key derivation, `IEnrollmentPolicy` seam (⚑I23:
  seat limits for a future YFex.Licensing, hardware-key policy for brokers).
- **Licensing requests ([licensing 10 §2.1](../licensing/10-phases-and-acceptance.md))** to build in I2: R2 `IEnrollmentPolicy` inside the registry's enrollment transaction under a
  per-tenant lock and at code creation; R3 `EnrollmentCandidate { Tenant, Scope, Role, AppName, Replaces, Hint }`; R4
  `CreateEnrollmentCode(..., Replaces)` with atomic revocation of the replaced installation; R5 `EnrollmentRefused.PolicyCode`; R6 registry
  read API (counts by tenant/role/scope prefix) + durable `Enrolled/Revoked/EvidenceKeyChanged` events; R7 central forwards other
  publishers' bundles unchanged (gossip part in I4). R1 (bundle publishers with a publisher-owned `IPublicKeyDirectory`) is done in I1.
- `EnrollmentClient` + renewal loop; `YFex.Installations.Rpc` (assertion on the client, `ctx.WithInstallation()`, scope pinning,
  `RequireInstallation(role)`). No command-line tool: the installer is a future **YFex.Installer** (user, 2026-10-07).
- **Acceptance (harness):** enroll a terminal end to end; idempotent retry; id takeover refused; renewal rotates the transport key;
  revocation reaches a connected installation within one push; a call from CAIXA-02 (loja-centro) with scope loja-norte is refused
  online; `RequireHardwareKeys(SiteBroker)` refuses a software-key broker.

### 3.4 I-P3 — Friends and the peer endpoint

Open after the build: the TPM server credential (settled by ⚑I25) and Linux/macOS runs (log 2026-10-14 I-P3).

- `PeerEndpoint` (SslStream, ALPN, frames, channel registry, rate limits), `IInstallationFriends`, `FriendSet`, discovery order
  (last address → roster addresses → verified beacons → typed), `InstallationAnnouncementSigner/Verifier` on YFex.Networking,
  TLS helpers (`CreateServerOptions/CreateClientOptions`), `InstallationHarness` on `InMemoryNetwork`.
- **Acceptance:** 10 simulated installations on one LAN find each other; the "customer laptop" (no certificate) never appears in
  `FriendSet`; forged/replayed beacons rejected and counted; ARP-spoof simulation (candidate address points to a rogue host) →
  refused handshake; Loja Norte terminal on Loja Centro's LAN gets only `Tenant` channels; mTLS TLS 1.3 with TPM keys (Windows
  test); benchmark: handshake + first request ≤ 50 ms with software keys on the dev PC.

### 3.5 I-P4 — Mesh channels

Consumers are built in their own sessions; Linux/macOS runs are open (log 2026-10-14 I-P4).

- `time` channel + `UseSiteAnchor()` / `UsePeerTime()` (`ITimeSource`s; YFex.Time applies T13 when amended), `relay` channel
  (`IInstallationRelay`, hold + retry + dedupe), `bundles` gossip (audience-checked offers), sharing scopes from the roster.
- Consumers (with their sessions): Logging.Shipping `ThroughFriends()`, Audit relay + node-head signing, Offline Phase 4 broker
  services on peer channels (Offline's decision).
- **Acceptance:** S-time: internet down → terminals anchored to the broker with its uncertainty; broker off → peers fill in flagged
  `Unauthenticated`, `IsUsableForSecurity` false; relay: CAIXA-01 without internet delivers an audit batch through CAIXA-02, a friend
  that drops it causes a retry through another friend, central sees it once; gossip: revocation reaches every friend within one beacon
  interval + one request with central unreachable; a snapshot addressed to CAIXA-02 is never offered to CAIXA-01.

### 3.6 I-P5 — Pairing, hardening, key agreement

Built: pairing, key agreement, admin approval, rotation drills, chaos suite; its open items became ⚑I37–I40 (log 2026-10-27 I-P5).

- SAS pairing + site issuing CA + provisional status; hardware-key policy (`HardwareKeyEnrollmentPolicy`, built 2026-10-19); key-agreement
  key `installation/key-agreement` over `IRecipientKeyStore` (crypto built it 2026-10-27, 04 §1: `CngRecipientKeyStore` on Windows, files
  elsewhere), its public key in the enrollment request and the registry; rotation drills (issuing
  CA yearly, root overlap); chaos suite (partitions, restarts, disk-image restore) in the harness; firewall-rule presence reported by `IInstallationFriends`/diagnostics (creating it = future YFex.Installer) — **built early, 2026-10-19** (diagnostics reports + Windows rule check, log 2026-10-19 I-P5).
- **Acceptance:** offline S7 (spare PC paired with SAS during an outage, confirmed later) passes; a MITM during pairing produces
  different digits; provisional installation cannot issue approvals; all scenario tests green; AOT 0 warnings.

### 3.7 I-P6a, I-P6b, I-P6c — Mobile handhelds

After I5 and `YFex.Cryptography.Android`; design [11](11-mobile-handhelds.md), ⚑I26–I32. I-P6c is the real-handheld run
that the acceptance below still needs.

- ~~Spike first~~: 09 §4 R7 is **answered on emulators** (2026-10-27, [crypto 14 §9.5](../cryptography/14-platform-signing-key-stores.md)): a Keystore key is a TLS 1.3 client credential,
  so both handheld keys stay in the Keystore. Still to run on **one real handheld** (`androidKit test … --serial`): StrongBox/TEE
  signature cost, StrongBox with `DIGEST_NONE` (a refusal other than `StrongBoxUnavailableException` needs a crypto fix), Google attestation root.
- **I6a (I-P6a) — not blocked by I5** (crypto Android is built) — built 2026-10-27 (log 2026-10-27 I-P6a; real handheld still pending):
  - `YFex.Installations.Android` (`net11.0-android`, own `installations.android.slnx` so the main solution builds without the Android
    workload; device-test project run with androidKit): `UseAndroidKeyStore()` (both keys in the Keystore, never a software transport key:
    handhelds never listen), the state directory under `NoBackupFilesDir` (`InstallationStorageOptions` has no Android default and
    throws `PlatformNotSupportedException`), an Android hint source, the key-agreement key in `StoreRecipientKeysInFiles` under the same folder.
  - **Attestation at enrollment:** `IInstallationKeyStore` passes central's challenge when a key is created (the Keystore attests only at
    creation; `EnrollmentClient` already creates the keys after the challenge, but keys left by a failed earlier attempt keep their old
    attestation); the enrollment request carries the chains (wire version bump); central records them and `EnrollmentCandidate` exposes them
    to `IEnrollmentPolicy`.
  - **Lost Keystore keys:** `AndroidKeystoreKeyLostException` (uninstall/clear data/restore onto another device) must become an
    `InstallationStateUnreadable` reason (today it escapes from the ring load `_rings.GetAsync` in `InstallationStateStore` as an exception;
    `InstallationStateFailure` has only `InvalidLength`/`CannotOpen`/`InvalidContent`), so the app wipes and shows "scan a new QR".
  - `EnrollmentLink` v1 codec + golden vectors; sponsor + pending + SAS confirmation at central (online path).
- **I6b (I-P6b) — after I5:** the rest below (broker path, presence, revocation). **Step 1 built 2026-10-28** (log 2026-10-28 I-P6b): revocation from a site
  terminal through central and self-revocation; the offline site revocation (⚑I42) built 2026-10-29. **Step 2 built 2026-10-29** (log 2026-10-29 I-P6b): presence (`SitePresence`, channel `installations.presence`, `SponsoredBy` / `PresenceWitness` in the roster, presence on the
  assertion). **Step 3 built 2026-10-31** (log 2026-10-31 I-P6b): the broker path and the sponsor push. Left: the real-handheld run (I-P6c).
- `YFex.Installations.Android` (`UseAndroidKeyStore()`, state directory, hint); `EnrollmentLink` v1 codec + golden vectors; sponsor and
  pending/confirm at central (`EnrollmentCodeRequest` sponsor + confirmation, push to the sponsor) and at the broker (reuses I5 SAS
  and provisional certificates); `SponsoredBy` and `PresenceWitness` in the roster; `SitePresence` + channel `installations.presence`;
  presence in the installation assertion (`InstallationCallContext.Current.Presence`); revocation from any trusted terminal and
  self-revocation.
- **Acceptance (harness + one real Android device):** QR → pending → SAS confirm → enrolled; the same QR offline → provisional via
  the broker → confirmed by central later; a second device using the same QR is refused or rejected; a QR with an unknown central host,
  a wrong root hash or a wrong broker key is refused; presence from the broker and from the sponsor verifies at central, and a
  statement for another handheld, another site, an old challenge or a non-witness is refused; revocation from a site terminal while
  offline takes effect on the site at once; the trim/AOT gate of the Android build at 0 warnings.

## 4. Docs to update when phases land

`YFex/CLAUDE.md` (solution map row for core `YFex.Installations` + repo, common-task row "installation identity / friends"),
`docs/index.md` row status, offline 02/03/04/05/11 (pointer notes now, details when Offline Phase 1 starts), [crypto 12 §5](../cryptography/12-phases-and-acceptance.md) handoff
(addressee), [time 03](../time/03-site-time.md) (T13, `UseSiteAnchor` home), logging 02/05 (`InstanceId` = installation id, relay), audit 05/06 (node id,
evidence key, relay), [privacy 04 §5](../privacy/04-consent-and-purposes.md)/§7 and 05 §5.1 (installation id + evidence key), authorization-consolidation 06/09 (4b directory),
Devices plan §12 + `YFex.Devices/docs/04-serial.md:102`.

## 5. (removed, the implementation log moved to log.md and log-archive.md)

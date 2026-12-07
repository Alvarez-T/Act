# 12 — Why, model, packages and placement

The old README's first five sections, the storage table of ⚑I4 and its open questions, moved here unchanged when the design
was converted to the yfex-doc-format layout.

## 1. Why one installation library

Today the ecosystem has (or plans) **five** answers to "which machine is this?" and **four** ways to trust another machine on the LAN.
None knows about the others ([01](01-current-state-and-inventory.md) has file:line for each):

| Where | "Which machine?" | "Do I trust that machine?" |
|---|---|---|
| Logging `NodeIdentity.InstanceId` | random GUID in a file the app names (`LoggingEngine.cs:321-341`); `Guid.NewGuid()` per process when no file is set | logging relay: "edge node" with no identity rule ([logging 05 §6](../logging/05-correlation-and-distribution.md)) |
| Logging `NodeIdentity.DeviceId` | YFex.Profiling `SHA256(MachineGuid + salt)` (`WindowsHardwareFingerprint.cs:23-28`) | — |
| Audit `AuditOptions.NodeId` | **`Guid.CreateVersion7()` per process** (`AuditTrail.cs:13`) — a new "node" every restart | device key in DPAPI + own registry ([audit 06 §3](../audit/06-tamper-evidence.md)) |
| Privacy `ConsentEntry.DeviceId` | free string ([privacy 04 §5](../privacy/04-consent-and-purposes.md) `:201`) | device key pair "per installation" ([privacy 05 §5.1](../privacy/05-redaction-and-cryptography.md) `:177`) |
| Rules `IDeviceKeyStore` | free string `deviceId` (`OverrideTokens.cs:146-150`) | raw `ECDsa` private key handed in by the app (`:158`) |
| Devices remoting (plan §12) | — | `SslStream` + **PSK** + allow-list |
| Offline design 03 | `InstallationId` + CNG/TPM keys | tenant CA + mTLS (never built) |

The result would be three pairings per terminal, three trust stores and four key stores, and no answer to the question the user
actually asked: *"which other machines are my friends?"*

**This library gives one answer:** an **installation** is one enrolled, installed copy of an app (central instance, site broker,
terminal, the regional manager's laptop). It has one id, two keys in the TPM, one certificate from the tenant's private CA, and a
place in a **signed roster**. A **friend** is a peer whose certificate chains to the pinned tenant root, is not revoked, and is
listed in the roster with a relation that the channel allows. Everything that needs "which machine" or "is that machine one of
ours" — Offline, Logging, Audit, Privacy, Authorization approvals, Devices remoting, Time — reads it from here.

## 2. The mental model

```
                 CENTRAL (YFex.Installations.Central)
                 tenant CA · enrollment codes · installation registry (public keys forever) · signed ROSTER + REVOCATIONS
                       ▲ HTTPS enrollment / renewal (public TLS)        ▲ installation assertion on every RPC connection
                       │                                                │ (YFex.Installations.Rpc: "Ana, on CAIXA-02 of loja-centro")
   ┌───────────────────┴────────────────────────────────────────────────┴────────────────────────────────────────┐
   │ LOJA CENTRO (scope 0=farmaviva/1=loja-centro) — every box below is an INSTALLATION with transport+evidence keys │
   │                                                                                                              │
   │   PC-GERENTE (SiteBroker) ◄──mTLS peer channel──► CAIXA-01 (Terminal) ◄──mTLS──► CAIXA-02 (Terminal)        │
   │        ▲   beacon "yfex.installation" (YFex.Networking carries it; Installations signs and verifies it)      │
   │        └──mTLS── NOTEBOOK-REGIONAL (Terminal, enrolled at 0=farmaviva/1=regiao-sul, listed as visitor)       │
   │                                                                                                              │
   │   ✘ laptop of a customer on the shop Wi-Fi: hears beacons, has no certificate → handshake refused, never a friend│
   └──────────────────────────────────────────────────────────────────────────────────────────────────────────────┘
   YFex.Networking: "something at 192.168.0.10:7443 says it is PC-GERENTE"   (candidates, reachability)
   YFex.Installations: "it proved it with a tenant certificate, it is in the roster, it is a SiteBroker of my site" (friend)
   YFex.Offline: "so I may ask it for a session, a budget slice, custody of my envelope" (authority)
```

Three questions, three owners (unchanged from [offline 02 §2](../offline/02-topologies-and-configuration.md), `02-topologies-and-configuration.md:25-35`):

| Question | Owner |
|---|---|
| **Who** did it? (Ana) | Authorization `ActorContext` (⚑Z3) |
| **Whose data?** (`0=farmaviva/1=loja-centro`) | Tenancy `ScopeIdentity` |
| **On which installed copy?** (CAIXA-02) — and **is that other copy a friend?** | **YFex.Installations** |

## 3. Shape and packages

```
 YFex core (types only)                     YFex.Installations (repo, net11.0, AOT)                          consumers
 namespace YFex.Installations               ┌───────────────────────────────────────────────────────┐   ┌──────────────────────┐
 ┌─────────────────────────────┐            │ LocalInstallationState (id minted at first run, sealed) │──►│ Offline (modes,      │
 │ InstallationId               │◄───────────│ IInstallationKeyStore (transport, evidence) ─► Crypto  │   │  authority, broker)  │
 │ InstallationRole             │            │ EnrollmentClient · renewal · InstallationCertificate    │   │ Logging / Audit      │
 │ InstallationStatus           │            │ InstallationTrust (CertificateTrust + roster + revoked) │   │  (identity, relays)  │
 │ InstallationIdentity         │            │ SignedBundle codec/verifier + version floors (⚑I9)      │   │ Privacy (consent sig)│
 │ LocalInstallation (ambient)  │            │ Friends · FriendRelation · roster                       │   │ Authorization (device│
 │ BundleKind · BundleHeader    │            │ PeerEndpoint (mTLS 1.3) · channels · sharing scopes     │   │  /site approvals)    │
 └─────────────────────────────┘            │ announcement signer/verifier ─► YFex.Networking beacons  │   │ Time (site/peer)     │
                                            │ mesh channels: time, relay, bundles (⚑O25–O30)          │   │ Devices remoting     │
                                            └───────────────────────────────────────────────────────┘   └──────────────────────┘
```

| Package | Contents | Depends on |
|---|---|---|
| `YFex.Installations` | everything an installation runs: local state, key store contract, enrollment client, certificate profile, trust and friends, roster, signed bundles + floors, peer endpoint + channels, beacon signer/verifier, mesh channels, `ITimeSource`s for site/peer time | YFex core, YFex.Cryptography, YFex.Networking, YFex.Tenancy, YFex.Time (builder extension only), M.E.DI/Hosting abstractions |
| `YFex.Installations.MacOS` *(after the I1 spike)* | Keychain / Secure Enclave key store (or YFex.Cryptography's, 09 §5), `IOPlatformUUID` hint, launchd notes | the main package (+ a crypto Apple store if built there) |
| `YFex.Installations.Linux` *(later, needs approval of a native dependency)* | TPM 2.0 key store (tpm2-tss / PKCS#11), systemd notes. Linux v1 needs **no** extra package: software keys under the root key, `/etc/machine-id` hint, 0600/0700 files — all in the main package | the main package |
| `YFex.Installations.Android` *(Phase I6, ⚑I26)* | `UseAndroidKeyStore()` over `YFex.Cryptography.Android` (⚑K19), per-app state directory, Android hardware hint; handhelds are peer-channel clients only ([11](11-mobile-handhelds.md)) | the main package + YFex.Cryptography.Android |
| `YFex.Installations.Windows` | `UseWindowsKeyStore()` (CNG/TPM through `YFex.Cryptography.Windows.CngSigningKeyStore`, machine scope for services), service-account notes | the above + YFex.Cryptography.Windows |
| `YFex.Installations.Central` | enrollment codes, issuing CA operation, installation registry, roster and revocation publishing, renewal, `InstallationPermissions` catalog, `InstallationKeyDirectory` for verifiers at central | the above + YFex.Authorization, YFex.Cqrs (admin messages) |
| `YFex.Installations.Central.Data` (2026-11-27, ⚑I46) | the durable registry: `SqlInstallationRegistry` over schema module `yfex.installations`, `UseSqlRegistry` | `.Central` + YFex.Data (the host adds the engine package) |
| `YFex.Installations.Rpc` | installation assertion on the Messaging.Rpc connection (client) + `CallContext` installation and scope pinning (server) — online apps too (⚑I11) | the above + YFex.Messaging.Rpc |
| `YFex.Installations.Testing` | in-memory key store, test CA, `InstallationHarness` (N installations on YFex.Networking's `InMemoryNetwork`) | the above + YFex.Networking.Testing, YFex.Cryptography.Testing |
| ~~`YFex.Installations.Tool`~~ | **deferred (user, 2026-10-07):** command-line enrollment, firewall rules and service install belong to a future **YFex.Installer** library, built after everything else. Until then hosts call `IInstallationEnrollment` themselves (first-run screen, broker host argument) | — |
| tests, AotSmoke, Benchmarks | `.Tests`, `.Windows.Tests` (TPM + mTLS), `.AotSmoke` (publish, 0 warnings), BenchmarkDotNet (`InProcessEmitToolchain`) | |

## 4. What goes where

| Concept | Where | Was planned in |
|---|---|---|
| `InstallationId`, `InstallationRole`, `InstallationStatus`, `InstallationIdentity`, `LocalInstallation` | **YFex core** `YFex.Installations` (types only) | offline ⚑O1 (core namespace, unchanged) |
| `BundleKind`, `BundleHeader`, `BundleAudience` (format types) | **YFex core** `YFex.Installations` (⚑I9) | core `YFex.Offline` ([offline 05 §2](../offline/05-protecting-offline-data.md)) |
| installation keys, `IInstallationKeyStore`, enrollment, renewal, revocation, certificate profile (URN SANs), tenant CA operation | **YFex.Installations(.Central/.Windows)** | YFex.Offline + `.Central` (offline 03, ⚑O4/O5) |
| peer validation, friends, signed roster, revocation bundle | **YFex.Installations** | Offline `SitePeerValidator`, `SiteManifest.Installations` ([offline 03 §4.2](../offline/03-trust-enrollment-pairing.md), 02 §5) |
| `SignedBundle` codec, verifier, version floors, bundle gossip | **YFex.Installations** (⚑I9) | YFex.Offline (⚑O8) |
| discovery mechanics (beacon wire, multicast, mDNS, fingerprint, hysteresis) | **YFex.Networking** (agreed with that session, §5) | [Offline 04 §2](../offline/04-connectivity-and-failover.md) |
| beacon kind `yfex.installation`, its payload and signature | **YFex.Installations** | Offline (`yfex.site-broker`) |
| mTLS peer endpoint, channels, relay, time transport, site mesh substrate | **YFex.Installations** (⚑I13, ⚑O25) | Offline broker (O19/O20) |
| offline pairing with SAS, provisional certificates, site issuing CA | **YFex.Installations** (⚑I14, policy = ⚑O7) | [Offline 03 §6](../offline/03-trust-enrollment-pairing.md) |
| installation assertion to central | **YFex.Installations.Rpc** (⚑I11) | [Offline 03 §4.4](../offline/03-trust-enrollment-pairing.md) |
| modes (`IConnectivity`), authority ladder, `.Offline(...)`, budgets, unique claims, envelopes, custody + receipts, site feed, offline login, reconciliation, review queue, broker services, `SiteTopology`, `UpstreamRoute`, `OfflineLimits`, site time table + findings | **stays in YFex.Offline** | — |
| meaning of bundle payloads (snapshot, rule data, allowances, verifiers, manifest) | **stays with the owner** (Offline, Authorization, Rules.Admin) | — |
| hardware fingerprint | YFex.Profiling keeps its telemetry; Installations records a **keyed hint** at enrollment, never trust (⚑I16, ⚑O30) | [offline 03 §5](../offline/03-trust-enrollment-pairing.md) |

## 5. Coordination with YFex.Networking (agreed 2026-10-05; Networking approved by the user 2026-10-07, Phases 0–3 built)

The Networking session ("Design and build YFex.Networking library") accepted this split:

1. **Networking owns** beacon wire v1 (`YFXB`), groups/ports/abuse limits (⚑N19), mDNS, SSDP, `IAnnouncementSigner`/
   `IAnnouncementVerifier`, `BeaconCandidate`, `NetworkFingerprint`, `Hysteresis`, `EndpointHealth`, `InMemoryNetwork`. It never
   references Cryptography or Installations and never decides trust or tenancy.
2. **One beacon kind `yfex.installation`** for every enrolled installation (role inside the signed payload), owned by Installations;
   [networking 03 §2](../networking/03-discovery.md), §6, 05 §7 and README N19 were changed accordingly.
3. The verifier receives `AnnouncementToVerify` (kind, source, service port, sequence, payload, proof, signed part, adapter id,
   adapter category, received at). Replay protection is Installations' (issued-at trusted time inside the signed payload, ≤ 30 s).
4. Windows often classifies a shop LAN as **Public**. Networking added a per-kind `AllowPublicNetworkCategory()` opt-in, allowed only
   for kinds with a verifier; Installations enables it for `yfex.installation` (unverified datagrams are still dropped).
   **Confirmed on a real PC (Networking Phase 3, 2026-10-07):** Windows NLM classified a home LAN as Public (`NetworkAdapter.Category`,
   `WindowsNetworkConnection.Category`), so the opt-in is required; it ships with the beacons in Networking Phase 5.
5. Installations does not use mDNS for itself; `_yfex-device._tcp` stays Devices'. Devices remoting takes certificates from here.
6. The `NetworkFingerprint` key comes from Installations (derived per tenant); fingerprints only order candidates. **As built
   (Networking Phase 3):** Networking writes only canonical evidence bytes (no HMAC there, crypto rule); Installations supplies the
   keyed hash — `NetworkFingerprint.Compute(evidence, bytes => MessageAuthentication tag with the per-tenant key)` (05 §6). QUIC: reported by
   `NetworkingSupport.Quic`; Installations' peer channel v1 is TLS over TCP (⚑I10).
7. `Installations.Testing` builds the multi-installation harness on `InMemoryNetwork` (per-host adapter category, partitions).

## 6. Where keys and state live (⚑I4)

Confirmed by the user 2026-10-07; per-OS details in [09](09-platforms.md) §2.

| What | Where (recommended) | Why |
|---|---|---|
| **private keys** (transport, evidence) | YFex.Cryptography owns the configured `ISigningKeyStore`: Windows CNG/TPM; Apple Keychain/Secure Enclave when available; sealed software files for Linux/macOS fallback (09 §2/§5). Installations stores references and public certificates, not private-key bytes in its state or application database | protection is provider-specific: a TPM-held key cannot be copied in a disk image; software keys and their root key can be copied by a sufficiently privileged operator. Record actual `KeyProtection` and apply central policy |
| **local identity** (id, status, certificate, pinned tenant root, bundle-signing public keys) | a small **sealed file owned by the library** (`installation.state`, `SealedValue` v3 with the `device/storage` ring) | read synchronously at start-up before any host or store exists; independent of which `IKeyValueStore` the app chose; not erased when an app clears its cache |
| **received bundles + version floors** (roster, revocations, other owners' kinds) | **YFex.Persistence `IKeyValueStore`** registered by the app, with `AddYFexStorageEncryption` | many, growing items; the app's durable store already exists (SQLite, file system, IndexedDB) |
| **central registry** (installations, public keys forever, enrollment codes, rosters) | **YFex.Data** (SQL) in a later `YFex.Installations.Data` package; in-memory for tests and the first phases | the same split as every other server store in the ecosystem |

## 7. Open questions (not blocking Phase I0–I1)

- ~~**Mobile/browser installations**~~ **Android handhelds: decided 2026-10-20** (⚑I26–I32, [11](11-mobile-handhelds.md), Phase I6):
  full `Terminal` friends with offline work. **Browsers (Blazor WASM)** stay `NotEnrolled` clients (central-only), never friends.
  iOS would follow the same design over `YFex.Cryptography.Apple` when needed.
- **Windows firewall rule**: created by the future **YFex.Installer** (user, 2026-10-07) with administrator consent; until then by the
  site's technician. Installations only **checks** presence (YFex.Networking firewall-rule read) and reports it.
- ~~**Visitors at a site**~~ **decided 2026-10-28: central only (⚑I41).** (regional laptop): who adds a visitor to a site roster — the regional manager at central, or a store manager
  at the broker (needs `installations.pair`)? Recommendation: central only; the broker can show "unknown visitor" findings.

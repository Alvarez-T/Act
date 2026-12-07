# YFex.Installations — installation identity, enrollment, friends and the site mesh — Design

> Status: building 2026-10-07 · prefix ⚑I1–I60 · open 2 · next I-P6c
> Kind: infrastructure library · Repos: YFex, YFex.Installations · Origin: 2026-10-05, networking decision N6 of the time and networking sessions: installation identity and friends become their own library, not part of YFex.Offline

## Now

- next: I-P6c — the real-handheld run of I6 (StrongBox/TEE cost, StrongBox with `DIGEST_NONE`, Google attestation root)
- incoming: ⚑I45 ← ⚑IF17, ⚑I60 ← ⚑AN32
- todo: ⚑I36 and ⚑I37 are decided but not built; ⚑O25–O30 have no decision row in their owner design (06 §7)
- todo: ecosystem fit rows for the libraries the design does not name yet

## Goal

An **installation** is one enrolled, installed copy of an app (central instance, site broker, terminal, the regional
manager's laptop): one id, two keys in the TPM, one certificate from the tenant's private CA, and a place in a **signed
roster**. A **friend** is a peer whose certificate chains to the pinned tenant root, is not revoked, and is listed in the
roster with a relation the channel allows. Everything that needs "which machine" or "is that machine one of ours" —
Offline, Logging, Audit, Privacy, Authorization approvals, Devices remoting, Time — reads it from here (12 §1).
Not: discovery mechanics (YFex.Networking); modes, authority, budgets and envelopes (YFex.Offline); who acted
(YFex.Actors); licensing (a future YFex.Licensing, 10); the installer tool (a future YFex.Installer).

## Files

| File | Answers |
|---|---|
| [01-current-state-and-inventory.md](01-current-state-and-inventory.md) | every identity, pairing, trust store and relay concept in code and designs (file:line) and where each goes |
| [02-model-and-core-types.md](02-model-and-core-types.md) | installation ≠ scope ≠ actor, lifecycle, roles, core types, `LocalInstallation`, enrollment pins a scope |
| [03-api-and-examples.md](03-api-and-examples.md) | dev-side code first: Loja Centro, PC-GERENTE, CAIXA-01/02, the regional laptop, the customer's laptop, replacing a dead checkout |
| [04-keys-enrollment-certificates.md](04-keys-enrollment-certificates.md) | keys over YFex.Cryptography, certificate profile, enrollment protocol, renewal, revocation, SAS pairing, assertion to central, fingerprint hint |
| [05-friends-and-peer-channels.md](05-friends-and-peer-channels.md) | friend recognition, roster, signed bundles + floors, peer endpoint, channels, sharing scopes, beacons, TLS helpers |
| [06-site-mesh.md](06-site-mesh.md) | evaluation of the mesh proposal, channel by channel; what stays in Offline; scenarios; the mesh decisions ⚑O25–O30, ⚑T13 |
| [07-migration.md](07-migration.md) | before/after per existing identity (Logging, Audit, Privacy, Rules/Authorization, Devices, Profiling, Jobs, Offline) |
| [08-phases-and-acceptance.md](08-phases-and-acceptance.md) | working rules, dependencies and requests, what each phase builds and its acceptance, docs to update |
| [09-platforms.md](09-platforms.md) | Windows / Linux / macOS (and later mobile/browser): per-OS keys, directories, permissions, TLS, firewall, hints, services; spike risks; requests to YFex.Cryptography |
| [10-licensing-boundary.md](10-licensing-boundary.md) | why licensing is a separate library, what it gets from Installations, vendor vs tenant signer, the two hooks |
| [11-mobile-handhelds.md](11-mobile-handhelds.md) | Android handhelds: QR enrollment link, sponsor + SAS confirmation, offline pairing path, presence witnesses, revocation, risks |
| [12-why-model-packages.md](12-why-model-packages.md) | why one library, the mental model, packages, what goes where, the Networking split, where keys and state live, open questions |
| [13-decision-notes.md](13-decision-notes.md) | the full text of decisions too long for their row |
| [decisions.md](decisions.md) | every ⚑I decision |
| [log.md](log.md) | what was built, when, commits, tests (older entries in [log-archive.md](log-archive.md)) |

## Phases

| Phase | State | Needs | Builds | Done when |
|---|---|---|---|---|
| I-P0 | pushed 2026-12-04 | — | core types in `YFex/src/YFex/Installations` (id, role, status, identity, `LocalInstallation`, bundle header types) | 08 §3.1 acceptance |
| I-P1 | pushed 2026-12-04 | I-P0 | repo, local state, keys, certificate profile, trust, roster, revocations, signed bundles + floors | 08 §3.2 acceptance |
| I-P2 | pushed 2026-12-04 | I-P1 | `.Central` (codes, issuing CA, registry, enrollment, renewal, revocation, roster), enrollment client, `.Rpc` assertion | 08 §3.3 acceptance |
| I-P2b | pushed 2026-12-04 | I-P2 | durable central registry `YFex.Installations.Central.Data` over YFex.Data (⚑I46–I59) | restart survival and the last-seat race pass on SQLite and PostgreSQL |
| I-P3 | pushed 2026-12-04 | I-P2 | peer endpoint, friends, discovery order, beacon signer/verifier, TLS helpers, harness | 08 §3.4 acceptance |
| I-P4 | pushed 2026-12-04 | I-P3 | mesh channels: time, relay, bundle gossip, sharing scopes | 08 §3.5 acceptance |
| I-P5 | pushed 2026-12-04 | I-P4 | SAS pairing, site issuing CA, provisional status, key-agreement key, rotation drills, chaos suite | 08 §3.6 acceptance |
| I-P6a | pushed 2026-12-04 | I-P4 | `YFex.Installations.Android`, attestation at enrollment, lost Keystore keys, `EnrollmentLink` + sponsor confirmation | 08 §3.7 acceptance (harness part) |
| I-P6b | pushed 2026-12-04 | I-P5, I-P6a | revocation from the site and self-revocation, presence, broker path, sponsor push | 08 §3.7 acceptance (harness part) |
| I-P6c | planned | I-P6b | the I6 acceptance on one real Android handheld | 08 §3.7 acceptance on a real device |

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex core | used | core namespace `YFex.Installations`, types only | ⚑I1, ⚑I2 |
| YFex.Cryptography | used | every key, signature, certificate and keyed hash; key stores per OS | ⚑I4, ⚑I21 |
| YFex.Networking | used | beacons, candidates, fingerprints, `InMemoryNetwork`; never decides trust | ⚑I12 |
| YFex.Tenancy | used | scopes pinned by enrollment | ⚑I2 |
| YFex.Time | used | site and peer time sources ride the peer channel | ⚑I19 |
| YFex.Authorization | used | `InstallationPermissions` catalog in `.Central` | ⚑I17 |
| YFex.Cqrs | used | admin messages of `.Central` | ⚑I20 |
| YFex.Messaging | used | installation assertion on the RPC connection (`.Rpc`) | ⚑I11 |
| YFex.Data | used | durable central registry (`.Central.Data`) | ⚑I46 |
| YFex.Persistence | used | received bundles and floors in `IKeyValueStore`; not used for the registry | ⚑I59 |
| YFex.Offline | fits | consumer: modes, authority and broker services over the peer channels | ⚑I13 |
| YFex.Logging | fits | consumer: instance id = installation id, relays through friends | ⚑I15 |
| YFex.Audit | fits | consumer: node id and evidence key; enrollment facts later | ⚑I15, ⚑I57 |
| YFex.Privacy | fits | consumer: consent signatures with the evidence key | ⚑I15 |
| YFex.Authentication | fits | ends sessions bound to a revoked installation | ⚑I60 |
| YFex.Jobs | fits later | untouched; optional CA-rotation job package | ⚑I18, ⚑I37 |
| YFex.Licensing | fits | future library over bundle publishers and `IEnrollmentPolicy` | ⚑I23 |
| YFex.Inference | fits | model files as a bundle kind | ⚑I45 |
| YFex.Actors | fits later | `decidedBy` / `RevokedBy` as actors | ⚑I58 |
| YFex.Backup | fits later | per-tenant export of the registry module | ⚑I56 |
| YFex.Cluster | not used | a lease outside the database does not fence the commit | ⚑I54 |
| YFex.Resilience | not used | no retries inside the registry | ⚑I53 |
| YFex.Profiling | not used | keeps its own telemetry fingerprint; Installations records a keyed hint | ⚑I16 |

## Requests

None.

# YFex.Cryptography — Design

> Status: building 2026-10-04 · prefix ⚑K1–K30 · open 4 · next K-P5b
> Kind: infrastructure library · Repos: YFex.Cryptography, YFex, YFex.Persistence, YFex.Messaging, YFex.Web, YFex.Payment · Origin: 2026-10-03, the user asked for one cryptography library after YFex.Offline found crypto code duplicated across projects

## Now

- next: K-P5b — `YFex.Cryptography.Linux`: the TPM store fails its first Linux run (14 §8.1)
- waiting on user: ⚑K24, ⚑K29, ⚑K30
- incoming: ⚑K19 ← ⚑I26, ⚑K20 ← ⚑IF17

## Goal

One generic library, `YFex.Cryptography` (sibling repo, BCL only, AOT), owns key material, keyed operations and every encrypted,
authenticated or signed byte format of the ecosystem: sealed values, recipient sealing, MACs and tokens, derivation, passwords,
signatures, certificates, hash chains and Merkle trees, with platform key stores in satellites (`.Windows`, `.Linux`, `.Apple`,
`.Android`, `.Xml`). Before it, four designs held 3 key-id shapes, 3 encryption layouts, 4 key rings and the defects F1, F2, C1–C11
(15 §2). YFex core gets only the value types other contracts name (⚑K2).
Not: the meaning of keys (Privacy: pseudonyms, vault, shredding; Offline: installation identity, bundles, envelopes; Audit: chains,
anchors; Authorization: approvals), protocol-mandated algorithms and non-adversarial hashing (`StableHash64`), which stay put (⚑K3).

## Files

| File | Answers |
|---|---|
| [01-current-state-and-inventory.md](01-current-state-and-inventory.md) | 28 uses classified S/P/N with file:line, the same concept defined 3–4 times, defects F1/F2 + C1–C11, alignment items, measured baseline and platform probe |
| [02-should-there-be-one-library.md](02-should-there-be-one-library.md) | the answer, options A–E with costs, the boundary (security vs protocol vs non-adversarial), the StableHash64 line, enforcement, domain-agnostic rules |
| [03-home-layering-and-dependencies.md](03-home-layering-and-dependencies.md) | core contracts (normative), repo layout, dependency graph, no cycles, what each consumer keeps, CLAUDE.md changes |
| [04-primitives-catalog.md](04-primitives-catalog.md) | one API per primitive: sealing, derivation, MAC + tokens, hashing, signatures, recipient sealing, passwords, random, constant time, certificates, chains/Merkle, capabilities |
| [05-formats-and-canonical-encoding.md](05-formats-and-canonical-encoding.md) | normative byte layouts (sealed value v3, legacy L1–L3, recipient seal, verifier, signatures, token, key-ring file), algorithm and domain registries, canonical rules |
| [06-keys-rings-rotation-and-storage.md](06-keys-rings-rotation-and-storage.md) | `SecretKey`, rings and statuses, root-key ladder, stores, signing keys and the 32 ms TPM budget, rotation, shredding, large streams and escrow |
| [07-modern-dotnet-and-api-style.md](07-modern-dotnet-and-api-style.md) | spans and one-shots, modern features used, union results, AOT/trim bans, platform matrix, thread safety (C1), naming, observability |
| [08-post-quantum-and-crypto-agility.md](08-post-quantum-and-crypto-agility.md) | what net11 ships (probed), why sealing goes first, hybrid ML-KEM plan, signatures later, what agility is not |
| [09-migration-map.md](09-migration-map.md) | every implementation → its replacement, compatibility, how F1/F2 are fixed, golden tests, doc amendments |
| [10-usage-examples.md](10-usage-examples.md) | before/after: terminal storage, offline sale envelope, approval token, CPF sealed for central, audit chain, tenant key rotation, offline login |
| [11-performance-and-testing.md](11-performance-and-testing.md) | budgets vs measured baseline, benchmark plan, KATs, goldens, Wycheproof/ACVP vectors, negative/concurrency/restart/AOT/fuzz tests |
| [12-phases-and-acceptance.md](12-phases-and-acceptance.md) | working rules, cross-design dependencies, what each phase builds and its acceptance, the questions put to the user (⚑K21–K28) |
| [13-document-signatures-and-certificates.md](13-document-signatures-and-certificates.md) | `YFex.Cryptography.Xml` (NF-e/eSocial XML-DSig, AOT-safe), where signing certificates live (A1, A3, cloud, central), certificate sources |
| [14-platform-signing-key-stores.md](14-platform-signing-key-stores.md) | `FileSigningKeyStore`, F-P1, Apple, Linux TPM 2.0, pending platform verification, Android Keystore, named recipient keys |
| [15-why-and-model.md](15-why-and-model.md) | the question and the answer, what the inventory found (defects table), the mental model, one example end to end, full wording of shortened rows |
| [16-named-recipient-keys.md](16-named-recipient-keys.md) | named recipient (key-agreement) keys: `IRecipientKeyStore`, CNG/TPM and sealed-secret stores |
| [decisions.md](decisions.md) | every ⚑K decision |
| [log.md](log.md) | what was built, when, commits, tests (older pushed entries in [log-archive.md](log-archive.md)) |

## Phases

| Phase | State | Needs | Builds | Done when |
|---|---|---|---|---|
| K-P0 | pushed 2026-12-04 | ⚑K1, ⚑K2, ⚑K4, ⚑K6, ⚑K7, ⚑K13, ⚑K15 | core value types, minimal library (sealing, rings, root keys, CNG), Persistence.Encryption on the library | 12 §3 K-P0 acceptance |
| K-P1a | pushed 2026-12-04 | K-P0, ⚑K5, ⚑K16 | `MessageAuthentication`, `MessageToken`, `KeyDerivation`, `PasswordHashing`, KATs | 12 §3 K-P1 acceptance |
| K-P1b | built 2026-10-04 | K-P1a | Web.Data `SealedSecretProtector`, L2 reader, derived per-tenant keys (C2) | two tenants use different derived keys; an L2 secret re-seals with `y3.` |
| K-P1c | pushed 2026-12-04 | K-P1a | EventChannel audience tokens on `MessageToken` (C4) | a token expires; tokens verify on a second node sharing the ring |
| K-P1d | built 2026-10-05 | K-P1a | Payment idempotency fingerprint on canonical bytes (C9) | 12 §3 K-P1 acceptance |
| K-P1e | planned | K-P1a | Automation `SealedFileSecretStore` with plain-file migration (C7) | Linux secret files are 0600; no plain `*.secret` remains after first read |
| K-P1f | planned | K-P1a | `ICanonicalValue<T>` on `Cpf`, `Cnpj`, `Money`, `Quantity`, `ValidityPeriod` | 12 §3 K-P1 acceptance |
| K-P2a | pushed 2026-12-04 | K-P1a, ⚑K8, ⚑K9, ⚑K12 | signing key rings, `SignedPayload`, `SignatureVerifier`, CNG/TPM signing store, approval token v1 golden | 12 §3 K-P2 acceptance |
| K-P2b | pushed 2026-12-04 | K-P2a | `RecipientSealing` (ECIES), `RecipientKeyRing`, `KeyPurpose.KeyAgreement` | recipient-seal golden and negative cases pass |
| K-P3a | pushed 2026-12-04 | K-P2a, ⚑K11 | `CertificateAuthority`, `CertificateTrust`, `CertificateFiles`, `HashChain`, `MerkleTree` | 12 §3 K-P3 acceptance |
| K-P3b | pushed 2026-12-04 | K-P3a, ⚑K25, ⚑K26 | `YFex.Cryptography.Xml` (AOT-safe XML-DSig) and the P-256 tenant root | byte-identical to the `SignedXml` goldens |
| K-P4 | planned | K-P3a | adoption by Privacy Tier 2, Offline, Audit (owned by those designs) | architecture test: no parallel primitives |
| K-P5a | pushed 2026-12-04 | K-P2b, ⚑K10, ⚑K21 | hybrid recipient sealing `0x11` (ML-KEM-768 + P-256), automatic per host, forced overloads | frozen golden + spec re-derivation test |
| K-P5b | building 2026-10-27 | K-P5e, ⚑K28 | `YFex.Cryptography.Linux`: TPM store through tpm2-openssl, Secret Service root key | 14 §8.1 checklist passes on Linux |
| K-P5c | building 2026-10-18 | K-P5e | `YFex.Cryptography.Apple`: Keychain root key, Secure Enclave store | 14 §8.3 checklist passes on a Mac |
| K-P5d | pushed 2026-12-04 | K-P2a, ⚑K19 | `YFex.Cryptography.Android`: Keystore signing keys, Keystore root key, key folders outside Auto Backup | 14 §9.5 device tests; a real handheld run |
| K-P5e | pushed 2026-12-04 | K-P2a, ⚑K23, ⚑K27 | `FileSigningKeyStore`, F-P1, `ISecretStore`, certificate sources, named recipient keys, `ICertificateKeyStore` | 14 §2.6 acceptance |
| K-P5f | planned | K-P5a, ⚑K18 | WASM storage-encryption design (WebCrypto), `CompositeMLDsa` re-check | design written; status recorded |

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex core | used | `Hash256`, `KeyId`, `SignatureAlgorithm`, `DetachedSignature`, `ICanonicalValue<TSelf>`: types only | ⚑K2 |
| YFex.Persistence | used | `Persistence.Encryption` is a thin adapter over `SealedValue` | ⚑K15 |
| YFex.Messaging | used | EventChannel audience tokens on `MessageToken`; dead RPC encryption options removed | ⚑K16, ⚑K15 |
| YFex.Web | used | Web.Data secrets sealed with derived per-tenant keys | ⚑K24 |
| YFex.Authorization | used | approval tokens v2 on `MessageAuthentication` and `SignedPayload` (Authorization Phase 4b) | ⚑K12 |
| YFex.Audit | used | `Hash256` digests; chains, anchors and Merkle proofs on the library | ⚑K11 |
| YFex.Privacy | fits | pseudonyms, vault, intake sealing (Tier 2) build on rings and recipient sealing | ⚑K6 |
| YFex.Offline | used | installation keys, tenant CA, bundles, envelopes, storage encryption | ⚑K8, ⚑K26 |
| YFex.Installations | used | named signing and recipient keys per OS; Android Keystore | ⚑K19 |
| YFex.Authentication | used | verify-only RSA, imported P-256 keys, `OneTimePassword` | — |
| YFex.Time | used | `YFex.Time.Cryptography`: keyed high-water tag, RFC 3161 | ⚑K14 |
| YFex.Payment | used | idempotency fingerprint on canonical bytes | — |
| YFex.Fiscal | fits later | NF-e/NFC-e signing through `YFex.Cryptography.Xml` and certificate sources | ⚑K25, ⚑K27 |
| YFex.Inference | fits | model files checked with `Hashing.Sha256Async` against a signed bundle | ⚑K20 |
| YFex.Rules | used | `Decision.ComputeDigest()` for approval binding, core only | ⚑K12 |

## Requests

None.

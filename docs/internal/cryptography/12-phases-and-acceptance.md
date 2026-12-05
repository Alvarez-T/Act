# 12 — Phases and acceptance

## 1. Working rules for implementing sessions

- `C:\Dev\YFex` is **not** a git repository. Back up every file you change to `C:\Temp\cryptography-backup\<phase>\` (same relative
  path) before editing.
- Other sessions work in parallel: Audit (`YFex.Audit` started 2026-10-03, `YFex.Audit.Public`), Authorization (phases in
  authorization-consolidation/09), Logging Phase 2, Privacy Tier 1 follow-ups. Before touching a shared file (core `YFex.csproj`,
  `Persistence.Encryption`, `Messaging.Rpc`, `Rules/Approvals`), check its modification time and the other design's implementation log.
- Build with `--artifacts-path C:\Temp\yfex-art` (the RoselYn MCP may lock generator DLLs in `bin/`). Build projects individually if
  `yfex.slnx` restore fails.
- Write multi-line edit scripts as Python files in `C:\Temp\yfex-edits\` with the Write tool (bash heredocs mangle backslashes).
- **No NuGet package** beyond those already approved (DI abstractions, BenchmarkDotNet in benchmarks, xunit in tests). Anything else is ⚑K14.
- After each phase: append to the log ([log.md](log.md)) with date, files, deviations, gotchas, test counts and benchmark numbers;
  update the memory file `yfex-cryptography.md`.

## 2. Dependencies on other designs

| This design needs | From | Status |
|---|---|---|
| `CanonicalWriter` spec (05 §10) | Audit ⚑A31 | the audit engine built its own entry codec (audit format, stays). The shared writer is built in the library (⚑K2/K11 confirmed 2026-10-04); the audit codec may adopt it later |
| `ValidityPeriod` | core (⚑Z13) | **done** (`YFex/src/YFex/ValidityPeriod.cs`) |
| `[Sensitive]`, `DataSensitivity` | core Privacy Tier 1 | **done** |
| approval token move | Authorization ⚑Z12 | **done (Authorization 4b, 2026-10-16)**: v2 tokens on `MessageAuthentication` (ring `approvals/server`) and `SignedPayload` (evidence key); v1 dropped by the user (Authorization A9), so the v1 golden and `MessageDomain.Raw` verification are not used |
| `TrustedTimeProvider` | Offline ⚑O10 | pending; the library takes any `TimeProvider` |

| Other designs need from this one | Their phase | This phase |
|---|---|---|
| Offline Phase 0 (F1, F2 fix, ⚑O22) | 0 | **0** |
| Offline installation keys, CA, bundles, envelopes, verifiers | 1–3 | 2–3 |
| Privacy Tier 2 (pseudonyms, vault, intake sealing) | Tier 2 / Phase 4 | 1–2 |
| Audit chains, anchors, Merkle proofs | 4–6 | 3 |
| Authorization approval tokens v2 | Z12 phase | 2 |
| Authentication C1 verify-only RSA, C5 imported P-256 key (⚑AN11) | AN-P3 | **done 2026-10-18** ([log](log.md)) |
| Authentication C2 `OneTimePassword` TOTP/HOTP (⚑AN12) | AN-P5 | **done 2026-10-19** ([log](log.md), 04 §13) |

## 3. Phases

### 3.1 K-P0 — core value types, minimal library, storage encryption on the library (F1/F2/C3/C10 interim-fixed by offline Phase 0; C1, C8, C11 here)

Needs ⚑K1, K2, K4, K6, K7, K13, K15.

0.0 **Goldens first:** with the current code, generate `persistence-v1.hex` (L1), `web-secret-v1.txt` (L2) and `approval-token-v1.hex`
    (L3) as described in 09 §3.
0.1 Core (**types only**, ⚑K2): `Hash256`, `KeyId`, `SignatureAlgorithm`, `DetachedSignature` (`YFex.Cryptography`
    namespace) and the `ICanonicalValue<TSelf>` contract (`YFex.Canonical`) + tests in `YFex.Tests`. The writer/reader come in 0.3.
0.2 Repo `C:\Dev\YFex\YFex.Cryptography` scaffold (03 §1), `Directory.Build.props`, `cryptography.slnx`.
0.3 Library: `CanonicalWriter`/`CanonicalReader`, `Hashing`, `SecretKey`/`KeyLease`, `KeyPurpose`, `KeyRing`/`KeyRingProvider` (rotation by time and count, two-phase, reload on unknown
    key), `IRootKeyProvider` + `Environment`/`Provided`/`File` providers, `FileKeyRingStore` (05 §7), `SealedValue` v3 + `SealContext` +
    `OpenResult`, `LegacyFormats.OpenPersistenceVersion1`/`OpenPersistenceVersion2`, `AeadInstancePool`, `CryptographyCapabilities`, `AddYFexCryptography`.
0.4 `.Windows`: `CngRootKeyProvider` (TPM → OAEP-SHA1 fallback → software KSP), `UseCngRootKey()`.
0.5 Persistence.Encryption moved from offline Phase 0's interim code onto the library (09 §1 update; keep the CNG key name and the
    wrapped storage key, read `0x01`/`0x02` as legacy): keyed inner registration, `StorageIntegrityException`, `TryGetAsync`, `LegacyKey`,
    DataProtection package removed, `yfex-storage report`. (Messaging.Rpc dead options: already removed by offline Phase 0.)
0.6 Tests: AES-GCM KATs, goldens, negative cases, restart (F1), AAD (F2), concurrency on Windows **and** Linux (C1; a Linux container if
    available, otherwise recorded as a gap), WASM capability check (C11: `PreferredSealing == null`), architecture test, AotSmoke,
    benchmark rows for sealing.

**Acceptance:** a value written, the host restarted and the value read back opens (software KSP and, where present, TPM). A value moved to
another key returns `AuthenticationFailed`. 16-thread seal/open passes on Windows and Linux. L1 golden values open and re-seal. Unreadable
legacy values raise `StorageIntegrityException`, and `StorageKeyMismatch` is logged once. `YFex.Persistence.Encryption` no longer
references `Microsoft.AspNetCore.DataProtection` and has no IL2026 warnings. AotSmoke 0 warnings. Seal/Open budgets met or logged as gaps.
Existing Persistence and Messaging tests stay green.

### 3.2 K-P1a–K-P1f — MACs, tokens, derivation, passwords + their consumers (C2, C4, C7, C9)

Rows: K-P1a library, K-P1b Web.Data (C2), K-P1c EventChannel (C4), K-P1d Payment (C9; wiring waits for the Payment rewrite),
K-P1e Automation (C7; deferred by the user), K-P1f `ICanonicalValue<T>` on core value objects.

Needs ⚑K5, K16.

`MessageDomain`, `MessageAuthentication` (subkey cache), `MessageToken`, `KeyDerivation` (deterministic derived ids), `PasswordHashing`,
`Hashing`, recipient-free KATs (HKDF, HMAC, PBKDF2). Consumers: `EventChannel` audience tokens (I7), Web.Data `SealedSecretProtector`
+ `ISecretProtector` location overloads + L2 reader + derived per-tenant keys (I10, I11), Automation `SealedFileSecretStore` with plain-file
migration (I15), Payment fingerprint on canonical bytes (I18, Payment owner), `ICanonicalValue<T>` on `Cpf`, `Cnpj`, `Money`, `Quantity`,
`ValidityPeriod`.

**Acceptance:** an audience token expires and is refused after expiry. Tokens verify on a second node sharing the ring. Two tenants' secrets
use different derived keys (C2 test) and an L2 secret opens and is re-sealed with `y3.`. Linux secret files are 0600 and no plain
`*.secret` remains after first read. KATs pass. Budgets for MAC/token/derivation met.

### 3.3 K-P2a, K-P2b — signatures, recipient sealing, approval tokens v2 (C5, C6)

Rows: K-P2a signing slice, K-P2b recipient sealing. Approval tokens v2 are Authorization Phase 4b (§2).

Needs ⚑K8, K9, K12 and the ⚑Z12 implementation slot.

`ISigningKey`, `ISigningKeyStore` (in-memory, file, `CngSigningKeyStore`), `SignedPayload`, `SignatureVerifier` + public-key pool,
`IPublicKeyDirectory`, `PublicKeyRecord`, `RecipientSealing` (ECIES, 05 §3), `IRecipientKey` (software). Authorization: `ApprovalToken`
v2, `ApprovalTokenVersion1Codec`, `Decision.ComputeDigest()` in Rules (core only).

**Acceptance:** v1 golden payloads byte-identical, v1 signatures verify. v2 tokens fail on a changed decision digest, wrong domain or revoked
key. Device-token verify ≤ 125 µs with a cached key. Recipient-seal golden and negative cases pass. A CNG signing key is non-exportable
(`ExportPolicy None`), and the TPM test runs where a TPM exists. AotSmoke covers signing.

### 3.4 K-P3a, K-P3b — certificates, hash chains, Merkle trees; XML signatures

Rows: K-P3a certificates, chains, Merkle trees; K-P3b `YFex.Cryptography.Xml` (⚑K25, 13).

Needs ⚑K11.

`CertificateAuthority`, `CertificateTrust`, `CertificateCheck`, PKCS#12 export helpers, `HashChain`, `MerkleTree` (+ RFC 6962 vectors).

**Acceptance:** root → issuing CA → leaf with URN SANs built with a TPM-held CA key, and validated with custom root trust while the OS store
is ignored. Expired and revoked cases. Merkle inclusion proofs verify for trees of 1…1 025 leaves. Chain genesis/next goldens.

### 3.5 K-P4 — consumer adoption (owned by the other designs)

Privacy Tier 2 (pseudonyms, vault, intake sealing), Offline (installation keys via `CngSigningKeyStore`, tenant CA, bundles, envelopes,
offline verifiers), Audit (sequencer chains, anchors, day seals). This design only tracks that they use the library and add no parallel
primitives (architecture test).

### 3.6 K-P5a–K-P5f — post-quantum and platforms (⚑K10, ⚑K18)

Per-recipient capability (published with the recipient's public key; no fleet survey, open question 1) → hybrid recipient sealing `0x11` when the recipient supports ML-KEM. ChaCha20-Poly1305 path
for devices without AES-GCM. Android Keystore and Linux libsecret providers. Re-check `CompositeMLDsa` status. WASM storage encryption
design (WebCrypto interop).

| Row | Builds |
|---|---|
| K-P5a | hybrid recipient sealing `0x11` with automatic per-host choice and forced overloads; the ChaCha20-Poly1305 path was built in K-P0 |
| K-P5b | `YFex.Cryptography.Linux`: Secret Service root key (`SecretServiceRootKeyProvider`), TPM 2.0 store through `tpm2-openssl` (⚑K28, 14 §6, 14 §8.1, 14 §8.2) |
| K-P5c | `YFex.Cryptography.Apple`: Keychain root key, Secure Enclave store (14 §5, 14 §8.3) |
| K-P5d | `YFex.Cryptography.Android` (⚑K19, 14 §9) |
| K-P5e | platform signing-key stores (14, requested by [installations 09 §5](../installations/09-platforms.md)): `FileSigningKeyStore` + F-P1 (14 §2, 14 §3), generic `ISecretStore` (⚑K23), certificate sources (⚑K27, 13 §6), named recipient keys (16 §1), `ICertificateKeyStore` |
| K-P5f | WASM storage-encryption design (WebCrypto interop); re-check `CompositeMLDsa` (still `[Experimental]` in .NET 11) |

## 4. Questions put to the user (⚑K21–K28)

Question n is ⚑K(20+n); the state of each is its row in decisions.md. The texts keep the user's words.

1. ⚑K21 — **Withdrawn 2026-10-18 (user): the library is generic, not built for one deployment.** There is no fleet survey to answer.
   Protection and post-quantum use are decided **per host at run time**: `CryptographyCapabilities` reports what the OS supports, the
   root-key ladder takes the best available level (`Hardware` → `OperatingSystem` → `File`/`Memory`), and a sender seals with `0x11` only
   when the recipient's published capability says ML-KEM. An app that runs many hosts (e.g. through YFex.Installations) may record the
   reported capabilities at enrollment, but that is the app's choice, not a library input. (Original question: Windows versions and TPM
   presence on POS checkouts.)
   **User 2026-10-18: "or manually configurable too".** Every automatic choice has an explicit override in the composition root:
   root key `UseCngRootKey(preferHardware: false)` / `UseFileRootKey` / `UseEnvironmentRootKey` / `UseRootKey(custom)`; signing keys
   `StoreSigningKeysInCng(preferHardware: …)` / `StoreSigningKeysInFiles` / `StoreSigningKeysIn(factory)`; secrets `StoreSecretsInFiles` /
   `StoreSecretsIn(factory)`. When hybrid sealing `0x11` is built (Phase 5), the sender's algorithm gets the same treatment: automatic from
   the recipient's capability by default, forced classic or hybrid by configuration.
2. ⚑K22 — **Answered 2026-10-05: nothing uses storage encryption yet.** So there is no F1 history to report, and `yfex-storage report`
   is dropped. (Original question:) **F1 history:** has any store already used `AddYFexStorageEncryption(OsKeyStore)` in production or pilots? If so, Phase 0's
   `yfex-storage report` should run there before upgrading, and the deploy rule (09 §2) should be communicated.
3. ⚑K23 — **Decided 2026-10-18 (user: "go with the best approach … configurable, a good interface API that doesn't need to know its
   implementation or how Automation is working so external can use it").** The library owns a generic, Automation-agnostic
   **`ISecretStore`** (`GetAsync`/`SetAsync`/`DeleteAsync` + `GetTextAsync`/`SetTextAsync`) with `FileSecretStore` (sealed files under
   the configured root key: TPM/CNG on Windows, 0600 file or environment key elsewhere) and `InMemorySecretStore` (.Testing); the app
   picks the store with `StoreSecretsInFiles(…)` or `StoreSecretsIn(factory)` (a vault client later). Automation then implements its own
   `ISecretStore` contract over it (or switches to it) and migrates `DpapiSecretStore`/plain-text `*.secret` files once (read old →
   `SetAsync` → delete old). That step is Automation's, not done here. (Original question: keep `DpapiSecretStore` or move to the CNG root?)
4. ⚑K24 — **Web.Data tenants with their own key lifecycle (10 §6):** needed at launch, or is the derived per-tenant key enough for now?
   *(2026-10-05: user "maybe"; benefits explained in chat. Nothing to build: `ScopedKeyRings.CreateDedicatedRingAsync` (Phase 1)
   already gives one tenant its own ring on demand, and `ApiEndpointSecretMigration` re-seals into it.)*
5. ⚑K25 — **Fiscal:** when NF-e signing is built, approve `System.Security.Cryptography.Xml` then (⚑K14), or look for a trimming-safe XMLDSig
   implementation (own canonicalization code = a large review surface)?
   *(2026-10-05: user asked whether a dedicated signature library or a variant of this one is better. Recommendation in the K-P3a log entry: a satellite package **`YFex.Cryptography.Xml`** in this repo. It must be AOT-safe because NFC-e is signed at the checkout,
   and the net11 `SignedXml` package still declares IL2026/IL3050. **User 2026-10-05: create it.** Built, see 13 and §5.)*
6. ⚑K26 — **Tenant root CA curve:** [offline 03 §3](../offline/03-trust-enrollment-pairing.md) says the tenant root is ECDsa **P-384**. The library's CA signs with P-256 only (⚑K8 keys,
   TPM support). Recommendation: a P-256 root (128-bit security for a 10-year root; TPM 2.0 guarantees P-256 but not P-384). Otherwise
   P-384 must be added to `SignatureAlgorithm` (core) and to the signing stores. **User 2026-10-05: P-256.** [Offline 03 §3](../offline/03-trust-enrollment-pairing.md) is
   amended by the Offline session (handoff in §5).
7. ⚑K27 — **Approved 2026-10-18 (user: "agree"):** abstraction + PKCS#12 and Windows-store sources first; `YFex.Cryptography.IcpBrasil` when
   Fiscal needs it; PKCS#11 when a real token/HSM case appears (13 §6). **Abstraction + PKCS#12 + Windows-store sources BUILT 2026-10-18**
   ([log](log.md)). (Original question:) **Certificate sources (13 §6):**
   approve the `ISigningCertificate` / `ISigningCertificateSource` abstraction and a
   `YFex.Cryptography.IcpBrasil` satellite (CNPJ/CPF from OtherName, ICP-Brasil roots, LCR)?
   *(2026-10-07: a generic PKCS#11 signing store (14 §6 route B) is the natural shape for A3 tokens and HSMs on every OS. Consider it
   with this question.)*
8. ⚑K28 — **Linux TPM 2.0 (14 §6):** approve a native dependency for a `.Linux` TPM store: distro packages `tpm2-openssl` + `tpm2-tss`, access to
   `/dev/tpmrm0` (the `tss` group), keys through the BCL `SafeEvpPKeyHandle.OpenKeyFromProvider` (route A, recommended; it also gives TLS
   with the TPM key)? Until then Linux keys are `FileSigningKeyStore` (`KeyProtection.File`).
   **Approved 2026-10-18 (user): route A.** The dependency is optional at run time: the `.Linux` store reports `Hardware` only when the
   `tpm2` provider loads and `/dev/tpmrm0` is accessible, otherwise the app falls back to `FileSigningKeyStore`. Spike per 14 §6
   (swtpm in a container or a Linux PC with a TPM). *(2026-10-18: no Linux environment yet. Since 2026-10-27 there is one: WSL distro
   `yfex-linux` driven by the `linuxKit` script, with swtpm; first run in [log](log.md).)*
   **2026-10-18 (user: create it, keep the testing pending):** `YFex.Cryptography.Linux` written and compiled; run pending (14 §8).

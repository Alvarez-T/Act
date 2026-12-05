# 15 — Why, the answer and the model

The old README's first sections, kept whole: the question and its answer, what the inventory found, the mental model and one
example end to end. States live in [decisions.md](decisions.md) and the README Phases table.

- **Audience:** the user first, then the sessions that implement the phases. Read the README, then the file your phase needs
  ([12-phases-and-acceptance.md](12-phases-and-acceptance.md)).
- **Normative vs sketch:** names in code blocks are normative unless marked `// (sketch)`.
- **Converges (does not compete with):** privacy 05 (keys, envelope, pseudonym mechanics, intake sealing), offline 03/05 (installation
  keys, CNG root, CA, bundles, verifiers), audit 06 (Hash256, chains, anchors, ⚑A31), authorization-consolidation 06 (approval tokens, ⚑Z12).

## 1. The question and the answer

**Question (user, 2026-10-03):** while designing YFex.Offline we found encryption, signing and key code duplicated and inconsistent
across projects. Should there be one dedicated, generic, reusable library "only for that", built with modern .NET?

**Answer: yes, with a firm boundary** ([02](02-should-there-be-one-library.md)).

- **`YFex.Cryptography`** (sibling repo, BCL only, AOT) owns key material, keyed operations and every encrypted, authenticated or signed
  **byte format**.
- **YFex core** gets only the pure value types other contracts must name: `Hash256`, `KeyId`, `SignatureAlgorithm`,
  `DetachedSignature`, and the canonical writer.
- **`YFex.Cryptography.Windows`** holds CNG/TPM key storage.
- The **meaning** stays with its owner: Privacy (pseudonyms, vault, shredding), Offline (installation identity, bundles, envelopes),
  Audit (chains, anchors) and Authorization (approvals) build on the library.
- **Not moved:** protocol-mandated algorithms (JA3 MD5, ESP MD5, webhook HMAC formats, driver signing, future NF-e XMLDSig) and
  non-adversarial hashing (`StableHash64`, cache keys, file identity).

Cost of the alternatives, in short: leaving crypto in each library means ≥ 4 formats, rings and device keys, and the bugs below. Putting
it all in core drags platform code and stores into every app. Putting it in Privacy couples approvals and mTLS to personal-data
handling. A third-party engine needs packages and loses the TPM.

## 2. Why now: what the inventory found ([01](01-current-state-and-inventory.md))

The four designs agree on the algorithms and disagree on everything around them: 3 key-id shapes, 3 encryption layouts, 4 key rings,
3 root-key contracts, 4 device-key stores, 2 canonical encodings, 3 domain-separation spellings. The live code has these defects:

| # | Defect | Evidence |
|---|---|---|
| **F1** | the storage key changes on every start, so queued offline sales disappear after a restart | `DataProtectionKeyProvider.cs:26-33` |
| **F2** | no associated data, so ciphertexts can be swapped between keys and scopes | `AesGcmValueProtector.cs:56,75` |
| **C1** | one `AesGcm` shared by concurrent calls (not thread-safe on the OpenSSL backend; *plausible*, to confirm on Linux) | `AesGcmValueProtector.cs:26,31-40` |
| **C2** | `TenantSalt` is documented as per-tenant isolation and **never used**: all tenants' secrets share one key | `SecretProtectionOptions.cs:12-16`, `AesSecretProtector.cs:31` |
| **C3** | `rpc.Encryption = EncryptionMode.AesGcm` is **never read**: the outbox stays plain text | `YFexMessagingRpcClientOptions.cs:18-19` |
| **C4** | event-audience tokens never expire, have no key id and no domain | `EventChannel.cs:37-40,154-175` |
| **C5** | approval tokens bind a non-cryptographic XXH64 fingerprint, payload without domain separation | `Evaluator.cs:738-774`, `OverrideTokens.cs:29-44` |
| **C6** | device-token verify re-imports the key per call (513 µs vs 111 µs) and pins no curve | `OverrideTokens.cs:191-195` |
| **C7** | Linux/portable secret stores write plain text, world-readable with the usual umask | `LinuxSecretStore.cs:39`, `PortableSecretStore.cs:43` |
| **C8** | reflection (`ActivatorUtilities`) + the DataProtection package on POS clients | `EncryptionServiceExtensions.cs:61` |
| **C9** | payment idempotency fingerprint: ambiguous `'|'` join + unkeyed hash containing the CPF | `CreatePaymentValidator.cs:59-66` |
| **C10** | authentication failure = "missing" (`null`), which is what makes F1 silent | `EncryptedKeyValueStore.cs:22-27` |
| **C11** | AES-GCM unavailable in Blazor WASM, no capability check (*plausible*) | `AesGcmValueProtector.cs:39` |

**Status 2026-10-04:** F1, F2, C3 and C10 were fixed on 2026-10-03 by offline Phase 0, directly in Persistence.Encryption (random
storage key wrapped by `CngKeyWrapper`/`DataProtectionKeyWrapper`, layout `0x02` with AAD, `UnprotectStatus`, dead RPC options
removed). C1 (shared `AesGcm`) and C8 (`ActivatorUtilities`, DataProtection package) are still open there. Library Phase 0 moves
that interim code onto the library (09 §1 update).

Measured on this machine (.NET 11 preview 4, Windows 11 26200): AES-GCM 64 B 258 ns, HMAC 264 ns, ECDsa P-256 verify 111 µs,
**TPM ECDsa sign 32 ms**, **TPM RSA-OAEP unwrap 75 ms**, ML-KEM-768 11/18 µs, ML-DSA-65 sign/verify 549/44 µs, PBKDF2 600k 55 ms.
ML-KEM and ML-DSA are supported and **not** experimental. Composite ML-DSA and SLH-DSA are experimental. Ed25519 and Argon2 are not in the BCL.

## 3. The mental model

```
 YFex core            Hash256 · KeyId · SignatureAlgorithm · DetachedSignature · ICanonicalValue<T>   (types only, no logic: ⚑K2)
     ▲                (CanonicalWriter/Reader, Hashing and every other computation live in YFex.Cryptography)
 YFex.Cryptography    keys ─ SecretKey (pinned, zeroed) · KeyRing (Pending/Active/OpenOnly/Destroyed) · KeyRingProvider · IRootKeyProvider
     ▲                seal ─ SealedValue v3 (algorithm + key id + AAD context) · RecipientSealing (ECDH→HKDF→AES-GCM)
     │                prove ─ MessageAuthentication · MessageToken · SignedPayload (domain ‖ payload) · SignatureVerifier
     │                derive ─ KeyDerivation (HKDF) · PasswordHashing (PBKDF2)   evidence ─ HashChain · MerkleTree
     │                trust ─ CertificateAuthority · CertificateTrust            report ─ CryptographyCapabilities · OpenResult unions
 YFex.Cryptography.Windows   CngRootKeyProvider (TPM → software KSP) · CngSigningKeyStore (non-exportable ECDsa)
     ▲
 Privacy · Offline · Audit · Authorization · Persistence.Encryption · Messaging.Rpc · Web.Data · Automation   (meaning + policy)
```

Five rules make it hard to misuse:

1. **No nonce, no AAD-less, no raw key in public APIs.** `SealedValue.Seal` generates the nonce and requires a `SealContext`. Keys come
   only from rings (random once, wrapped at rest) ([04](04-primitives-catalog.md), [06](06-keys-rings-rotation-and-storage.md)).
2. **Algorithm and key id on the wire, header authenticated.** Rotation and post-quantum switches are configuration, not format
   changes ([05](05-formats-and-canonical-encoding.md), [08](08-post-quantum-and-crypto-agility.md)).
3. **Domain-separated, canonical bytes.** Everything signed or MACed is `domain ‖ canonical payload`, never JSON (05 §9–§10).
4. **Expected failures are values.** `OpenResult` (`[Union]`), `SignatureCheck`, `TokenCheck`, `PasswordCheck`. Exceptions only for
   programmer errors ([07](07-modern-dotnet-and-api-style.md)).
5. **One device identity.** The TPM-held evidence key signs envelopes, approvals, audit heads and consent. It signs batches, never per
   entry (32 ms each).

## 4. One example, end to end

```csharp
// ✍ Terminal composition root of YFexFarma.Desktop
services.AddYFexCryptography(cryptography => cryptography.UseCngRootKey().StoreKeyRingsInFiles(AppPaths.Data("keys")));
services.AddYFexSqliteStorage(AppPaths.Data("farma.db"));
services.AddYFexStorageEncryption(storage => storage.StoreName = "farma");   // ring "device/storage" by default
services.AddYFexOffline(offline => offline.Terminal().UseWindowsKeyStore());   // installation keys from CngSigningKeyStore
```

**Result:** at first start a random storage key is created and wrapped by the TPM. Every later start unwraps the same key (F1 fixed).
Each stored value is bound to its store and key (F2 fixed). During an outage Ana's offline sale is sealed in the outbox and signed with the
checkout's evidence key. Maria's CPF, typed at the counter, is sealed for central with the tenant's public intake key, so the checkout
cannot read it back. Carla's approval for a 12 % discount binds the SHA-256 digest of that exact outcome. At sync, central verifies each
signature **as of when it was made**, opens Maria's CPF and re-seals it with her subject key, ready for crypto-shredding. App code does
not touch `AesGcm`, `ECDsa` or `HMACSHA256` once ([10](10-usage-examples.md)).

## 5. Decision notes

The full wording of the rows that decisions.md shortens to fit a row, as the user confirmed them on 2026-10-04 (⚑K14's later
approvals included). The table legend then read: "All rows were confirmed as recommended. K2 was refined (core = types only),
and K4's version byte moved to `0x03` (see the row)."

| ⚑ | Question | Recommendation | Alternative (cost) | Details |
|---|---|---|---|---|
| **K2** | What goes to YFex core? | **Types only, no implementations** (user refinement): `Hash256` (value semantics, no hashing), `KeyId`, `SignatureAlgorithm`, `DetachedSignature` (namespace `YFex.Cryptography`) and the contract `ICanonicalValue<TSelf>` (`YFex.Canonical`). `CanonicalWriter`/`CanonicalReader` and all computation live in `YFex.Cryptography` (amends ⚑A31). Leaf contracts that may not reference the library (Rules, Audit.Public, Authorization.Public) hash with the BCL one-shot `SHA256.HashData` into `Hash256` | contracts like `ISigningKey` in core (pulls async/key concepts into core); canonical writer under `YFex.Auditing` (Offline/Privacy/Rules import "Auditing") | 03 §2 |
| **K4** | Encrypted value format | **Sealed value v3**, version byte **`0x03`** (`0x02` was taken on 2026-10-03 by offline Phase 0's interim layout): `0x03 ‖ algorithm ‖ key class ‖ key id(16) ‖ nonce(12) ‖ ct ‖ tag(16)`, AAD = header + **length-prefixed** context (47 B overhead, same as privacy's draft, which it replaces). Legacy readers L1/L1b (Persistence `0x01`/`0x02`), L2 (Web.Data, new values prefixed `y3.`), re-seal on write | keep privacy's draft (no algorithm byte, `'|'`-joined AAD is ambiguous); a schema column for the format (privacy draft) instead of the `y3.` prefix | 05 §1–§2 |
| **K14** | Packages | **None now.** Future candidates, each needing approval when its feature comes: `System.Security.Cryptography.Xml` (NF-e XMLDSig, Fiscal), `System.Security.Cryptography.Pkcs` (RFC 3161 timestamps, CMS) — **approved 2026-10-14 for `YFex.Time.Cryptography` (RFC 3161 time source), version 10.0.13 for the CVE-2026-84008/70162 fixes (time ⚑T16)**, Argon2id (Konscious managed or NSec/libsodium native), NSec/BouncyCastle for Ed25519/X25519, Microsoft `BannedApiAnalyzers`, Wycheproof vectors (third-party data) — **Wycheproof + NIST ACVP ML-KEM vectors approved and added 2026-10-27 as test data (log.md)**. BenchmarkDotNet only in benchmarks (already approved, ⚑L21) | adopt now (scope creep, native assets, AOT work) | 04, 11 §3 |

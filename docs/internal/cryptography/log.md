# YFex.Cryptography — Log

## 2026-12-04 · docs · built

- Built: converted to the yfex-doc-format layout. The old README's sections "The question and the answer", "Why now", "The
  mental model" and "One example" moved to 15; its decision table became decisions.md (the full wording of the rows shortened
  to fit, ⚑K2, ⚑K4, ⚑K14, is in 15 §5); 12's open questions 1–8 became ⚑K21–K28 (texts stay in 12 §4); 12's "Implementation
  log" became this file and [log-archive.md](log-archive.md). Phases 0–5 renamed K-P0–K-P5 with one row per sub-phase (was
  Phase 0, Phase 1, Phase 2, Phase 3, Phase 4, Phase 5). The old Status paragraph and 12's Phase 5 status list are kept below.
- Decisions: ⚑K2 recorded as `changed` (the user refined the proposal to types only); ⚑K24 (was question 4, user "maybe") and
  ⚑K20 stay open
- Deviations: states come from the old texts; pushed states were checked in the repositories' origin/main on this date (entries
  above). K-P1b (Web.Data) and K-P1d (Payment) stay `built`: their files were not found in the pushed repositories checked.
- Not verified: no build or test was run for this conversion.

### Old Status paragraph (README)

> **Status:** APPROVED 2026-10-04: the user confirmed ⚑K1–K18, with K2 refined to **types only in core, no implementations**
> ("so logic does not bleed into core"). Done: core `Hash256` and the YFex.Audit.Public alignment (log in log.md). Offline Phase 0
> (2026-10-03) had already fixed F1, F2, C3 and C10 inside Persistence.Encryption and writes a `0x02` layout, so the converged
> format is **sealed value v3** (version byte `0x03`, 05 §1). **Phase 0 DONE 2026-10-04** (repo `C:\Dev\YFex\YFex.Cryptography`,
> Persistence.Encryption moved onto it; log in log.md). **Phase 1 library DONE 2026-10-04** (MACs, message tokens, key derivation,
> generic per-scope/tenant key rings, key retirement, password verifiers) **+ the Phase 2 signing slice Authorization needs** (signing
> key rings, `SignedPayload`, `SignatureVerifier`, CNG/TPM signing store, approval token v1 golden). Phase 1 consumers: Web.Data (C2)
> and EventChannel (C4) done; Payment (C9) written, not wired (Payment will be rewritten); Automation (C7) deferred by the user.
> **Phase 2 library DONE 2026-10-05**: recipient sealing (`RecipientSealing`, `RecipientKeyRing`, `KeyPurpose.KeyAgreement`); approval
> tokens v2 are Authorization's Phase 4b (the library side is ready). **Phase 3 DONE 2026-10-05**: `CertificateAuthority` (TPM-held CA
> keys), `CertificateTrust` (custom roots only), `CertificateFiles` (PKCS#12 with PBES2), `HashChain`, `MerkleTree` (RFC 6962). The
> library's own phases are complete apart from Phase 5. **2026-10-05 also:** tenant root CA = **P-256** (user), and
> **`YFex.Cryptography.Xml`** built (13). Phase 4 is adoption by Offline, Audit, Privacy and Authorization (12 §3). No NuGet package is added. Everything uses the BCL of .NET 11 (preview 4 probed on this machine).
> **2026-10-18:** `FileSigningKeyStore` (every OS, 14), the F-P1 file-permission fix and a generic `ISecretStore` + `FileSecretStore`
> (12 §4 question 3) are **built**. Linux TPM 2.0 route A approved (question 8, spike pending); **certificate sources built** the same
> day (question 7: `ISigningCertificateSource`, PKCS#12 from sealed secrets, Windows store / A3 token; 13 §6); `YFex.Cryptography.Apple` (Secure Enclave) is a spike for later. Open questions 1, 3, 7, 8 are answered (12 §4).
> **Phase 5 (2026-10-18):** hybrid recipient sealing `0x11` (ML-KEM-768 + P-256) **built and tested**, automatic per host with manual
> overrides. `YFex.Cryptography.Linux` (TPM via tpm2-openssl, Secret Service root key) and `YFex.Cryptography.Apple` (Secure Enclave /
> Keychain) **written, opt-in, not yet run on their OS**: checklist and scripts in 14 §8. *(2026-10-27: first Linux run through
> `linuxKit` on WSL `yfex-linux`: file stores, Secret Service and ML-KEM pass, the TPM store fails; not fixed yet, the log.)*
> **2026-10-27:** `YFex.Cryptography.Android` (⚑K19) **built**: Keystore signing keys that work for TLS, a Keystore root key, and
> key folders outside Auto Backup. 11/11 device tests pass on the Android 15/16 emulators; the real-handheld run is pending (14 §9.4–9.5).
> Wycheproof + NIST ACVP vectors were added the same day (11 §3). Named recipient (key-agreement) keys `IRecipientKeyStore` too:
> CNG/TPM in `.Windows`, sealed secrets on every OS (16 §1; unblocks installations I5).
> **Audience:** the user first, then the sessions that implement the phases. Read this file, then the file your phase needs
> ([12-phases-and-acceptance.md](12-phases-and-acceptance.md)).
> **Normative vs sketch:** names in code blocks are normative unless marked `// (sketch)`.
> **Converges (does not compete with):** privacy 05 (keys, envelope, pseudonym mechanics, intake sealing), offline 03/05 (installation
> keys, CNG root, CA, bundles, verifiers), audit 06 (Hash256, chains, anchors, ⚑A31), authorization-consolidation 06 (approval tokens, ⚑Z12).

### Old status header of 14

> **Linux run 2026-10-27** (WSL `yfex-linux` through the `linuxKit` script; log in log.md): L1, L5, L7 and the AOT publish pass; the TPM
> steps L2–L4 and the L6 smoke fail in library code (key encoder, `object:` URI). Not fixed yet; macOS still not run.
> **Status 2026-10-18:** §2 `FileSigningKeyStore` and §3 F-P1 **BUILT** (user go 2026-10-18; log in log.md). Linux run then still pending
> (no Linux environment until 2026-10-27). **Later the same day (user: "create it and keep the testing pending on those platforms"):** §6 Linux TPM route A
> and a Secret Service root key **WRITTEN** in `YFex.Cryptography.Linux`, §5 Apple Secure Enclave/Keychain store and Keychain root key
> **WRITTEN** in `YFex.Cryptography.Apple` — compiled and AOT-analysed on Windows, **NOT RUN on Linux/macOS**, opt-in only. The
> verification checklist and scripts are §8.
> **Original status:** DESIGNED 2026-10-07, nothing coded (user: "for all this plan, I just want it designed, do not change anything in code
> yet"). The user approved the `FileSigningKeyStore` design as proposed (§2, including the `FileKeyRingStore` permission fix §3), the
> Apple store as a **later spike in `YFex.Cryptography.Apple`** (§5), and tests on Windows now with the Linux run later (§4).
> The Linux TPM 2.0 store is only noted (§6): a native dependency that needs the user's approval.

### Old Phase 5 status list (12)

**Status 2026-10-18 (§5):**
- ✅ Hybrid recipient sealing `0x11` — **BUILT and tested** (Windows 11 with ML-KEM): `PostQuantumKeys` per ring (Automatic default),
  automatic sealer choice with a forced overload, 96-byte hybrid ring keys, frozen golden + spec re-derivation test.
- ✅ ChaCha20-Poly1305 path — built in Phase 0 (`SealingAlgorithm.ChaCha20Poly1305`, used only without AES-GCM).
- ⏳ Linux libsecret root key (`SecretServiceRootKeyProvider`) and Linux TPM store — **WRITTEN, not run on Linux** (14 §8.1).
- ⏳ Apple Keychain root key and Secure Enclave store — **WRITTEN, not run on macOS** (14 §8.3).
- Open: Android Keystore (needs a .NET-for-Android project with Java interop, so not in a BCL-only package), WASM design, `CompositeMLDsa`
  (still `[Experimental]` in .NET 11).
- **2026-10-20:** Android Keystore **designed** as the variant package `YFex.Cryptography.Android` (⚑K19, 14 §9; requested by installations
  11 for offline handhelds). Not coded; a real-device spike comes first ([installations 09 §4](../installations/09-platforms.md) R7).
- ✅ **2026-10-27:** `YFex.Cryptography.Android` **BUILT** (14 §9.4–9.5): 11/11 device tests on the Android 15 and 16 emulators;
  real-handheld run pending (`androidKit test … --serial`).

**Platform signing-key stores (14; requested by [installations 09 §5](../installations/09-platforms.md)):**
- ✅ `FileSigningKeyStore` + `StoreSigningKeysInFiles` + the `FileKeyRingStore` permission fix F-P1 — **BUILT 2026-10-18** (§5). Acceptance
  14 §2.6 met on Windows; the Linux run (Unix modes, direct `CopyWithPrivateKey`) is still pending.
- ✅ Generic `ISecretStore` + `FileSecretStore` (open question 3) — **BUILT 2026-10-18**. Automation's adoption is Automation's step.
- ✅ Certificate sources (open question 7) — **BUILT 2026-10-18** (§5): `ISigningCertificate`/`ISigningCertificateSource`,
  `Pkcs12CertificateSource` (sealed secrets), `.Windows` `WindowsCertificateStoreSource` (A1 installed / A3 token), builder
  `SigningCertificatesFrom*`. `.IcpBrasil` with Fiscal; PKCS#11 on demand.
- ⏳ `YFex.Cryptography.Apple` (`AppleSigningKeyStore`, `KeychainRootKeyProvider`) — **WRITTEN 2026-10-18, verification pending on a Mac**
  (14 §8.3, `scripts/verify-macos.sh`).
- ⏳ Linux TPM 2.0 through `tpm2-openssl` (`YFex.Cryptography.Linux` `LinuxTpmSigningKeyStore`) — **WRITTEN 2026-10-18, verification pending
  on Linux** (14 §8.1–8.2, `scripts/verify-linux.sh`; swtpm works). First run 2026-10-27 (§5): TPM steps L2–L4 and the AOT smoke
  fail in library code, not fixed yet.

## 2026-12-04 · K-P0 · pushed

- Built: library, core types (`Hash256`, `KeyId`, `ICanonicalValue`) and Persistence.Encryption found in origin/main while converting
- Commits: YFex.Cryptography a8ee2ad, YFex 9d3ceeb, YFex.Persistence 8868bae
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked

## 2026-12-04 · K-P1a · pushed

- Built: MACs, tokens, derivation, passwords found in origin/main while converting
- Commits: YFex.Cryptography a8ee2ad
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked

## 2026-12-04 · K-P1c · pushed

- Built: EventChannel audience tokens (`EventChannelAudienceTests`) found in origin/main while converting
- Commits: YFex.Messaging ff0c759, YFex.Cryptography a8ee2ad
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked

## 2026-12-04 · K-P2a · pushed

- Built: signing slice found in origin/main while converting
- Commits: YFex.Cryptography a8ee2ad
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked

## 2026-12-04 · K-P2b · pushed

- Built: recipient sealing found in origin/main while converting
- Commits: YFex.Cryptography a8ee2ad
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked

## 2026-12-04 · K-P3a · pushed

- Built: certificates, hash chains, Merkle trees found in origin/main while converting
- Commits: YFex.Cryptography a8ee2ad
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked

## 2026-12-04 · K-P3b · pushed

- Built: `YFex.Cryptography.Xml` found in origin/main while converting
- Commits: YFex.Cryptography a8ee2ad
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked

## 2026-12-04 · K-P5a · pushed

- Built: hybrid recipient sealing `0x11` found in origin/main while converting
- Commits: YFex.Cryptography a8ee2ad
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked

## 2026-12-04 · K-P5d · pushed

- Built: `YFex.Cryptography.Android` found in origin/main while converting
- Commits: YFex.Cryptography a8ee2ad
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked

## 2026-12-04 · K-P5e · pushed

- Built: `FileSigningKeyStore`, `ISecretStore`, certificate sources, named recipient keys, `ICertificateKeyStore` found in origin/main while converting
- Commits: YFex.Cryptography a8ee2ad
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked

## 2026-10-27 · K-P5b · building

- Built: First Linux run of `scripts/verify-linux.sh` (14 §8.1): partly FAILED, not fixed. Details below.

### Details

A Linux environment exists since 2026-10-27: WSL2 distro **`yfex-linux`** (Ubuntu 26.04, OpenSSL 3.5.5, systemd) driven by the
**`linuxKit`** script (skill `linux-testing`, `YFex/docs/agent/linux-testing.md`). Command: `linuxKit verify-crypto` =
`verify-linux.sh --require-tpm --require-secret-service` with swtpm behind `tpm2-abrmd` (`TPM2OPENSSL_TCTI=tabrmd:bus_type=session`)
and a GNOME Keyring Secret Service. Run folder: `C:\Dev\YFex\_ignore\linuxKit-runs\20261027-160632-verify-crypto-wsl` (exit 2,
"VERIFY LINUX: 2 step(s) FAILED").

- **Pass:** L1 (Unix modes, direct `CopyWithPrivateKey`; cryptography tests 235), L5 (Secret Service root key), L7 (ML-KEM: the hybrid
  smoke cases ran), and the Native AOT `linux-x64` publish.
- **Fail, in library code:** L2–L4 (3 TPM tests in `YFex.Cryptography.Linux.Tests`) and the L6 AOT smoke, which aborts on the TPM case.
  - Creating a key: `LinuxTpmSigningKeyStore.CreateKeyBlob` fails at `OSSL_ENCODER_to_data` ("no OpenSSL error queued").
  - Opening a blob: `SafeEvpPKeyHandle.OpenKeyFromProvider("tpm2", "object:<path>")` fails with `error:0080009A`, so the `object:` URI is
    the suspect that 14 §8.1 L3 names.
- **Not done:** no fix and no rerun yet, so 14 §8 stays open and the XML docs keep "not yet run". When fixed: rerun with
  `linuxKit verify-crypto`, then update 14 §8 and this log.

## 2026-10-27 · ⚑K14 · built

- Built: Wycheproof and NIST ACVP test vectors (⚑K14 data, approved by the user). Details below.

### Details

The user asked what the pending vectors were and approved the download from trustworthy sources only. Sources: Project Wycheproof
at `github.com/C2SP/wycheproof` (its community home; `google/wycheproof` points there), commit `d17cc89f…` (2026-10-23),
Apache-2.0; NIST `github.com/usnistgov/ACVP-Server`, commit `975de31e…` (2026-08-12), NIST software notice. Files were downloaded
into an empty scratch folder, inspected, then copied to `tests/YFex.Cryptography.Tests/Vectors/` (4.1 MB; commit, licence and SHA-256
of every original file in `Vectors/README.md`). Wycheproof files are unchanged; the ACVP files are trimmed to ML-KEM-768 (noted, as
the NIST notice asks). Backup: `C:\Temp\cryptography-backup\test-vectors-2026-10-27`.

**Rule kept:** a vector file is copied only when its inputs reach a library code path. HKDF, HMAC and PBKDF2 vectors would test only
the BCL behind our own labels (the RFC KATs already cover the byte order), so they were not copied.

| Test | Vectors | Library path |
|---|---|---|
| `WycheproofTests` signatures (7 files) | ECDSA P-256 SHA-256 P1363; RSA PKCS#1 v1.5 and PSS (MGF1-SHA-256, salt 32) at 2048/3072/4096 | `ExternalPublicKeys.TryCreate` (DER) and `TryCreateEcdsaP256` (same id) → `SignatureVerifier.VerifyHash` |
| ECDH | `ecdh_secp256r1_ecpoint` (355: edge cases, invalid-curve points, compressed and twist points) | ring `IRecipientKey.TryDeriveSharedSecret` (the on-curve check) |
| AES-GCM | the 256-bit key / 96-bit nonce / 128-bit tag groups (66, incl. modified tags) | `LegacyFormats.OpenPersistenceVersion2` |
| ML-KEM-768 | `mlkem_768_test` (201: decapsulation from the seed, implicit rejection, wrong key/ciphertext lengths); `mlkem_768_encaps_test` (265, incl. modulus overflow) | hybrid 96-byte ring key (`PublicKey`, `TryDecapsulate`); `RecipientSealing.Seal` refuses a bad encapsulation key |
| `AcvpMLKemTests` | keyGen (25), encapsulation-key check (10) | ring key publishes the FIPS 203 `ek` from d ‖ z; `Seal` accepts/refuses as ACVP says |
| `AcvpMLKemTests` (platform) | keyGen `dk`, decapsulation (10), decapsulation-key check (10) | BCL `MLKem` only: the library never imports an expanded key. ACVP encapsulation with a fixed m is not testable (the BCL takes no m) |

**Result:** all 15 new tests green on Windows 11 (ML-KEM available); no library change was needed. Cryptography tests **235**
(before 220). The ML-KEM tests return early on a host without ML-KEM, like the hybrid tests. No product code or AOT surface changed.

**Found (not caused by this work, not fixed):** `ArchitectureTests.Only_YFex_Cryptography_uses_the_cryptographic_primitives_it_owns`
fails because it scans the whole `C:\Dev\YFex` tree and finds `ECDsa.Create()` in the R7 probe scratch app
`_ignore/android-probe/Probe.cs` (2026-10-21). **Fixed the same day (user: skip it):** `_ignore` added to
`ArchitectureTests.SkippedDirectories` (scratch spikes and probes, not shipped code). Cryptography tests 235/235 green.

## 2026-10-19 · ⚑AN12 · built

- Built: Authentication request C2 (`OneTimePassword`, TOTP/HOTP) BUILT. Details below.

### Details

Requested by [authentication 14 §2.2](../authentication/14-phases-and-acceptance.md) (⚑AN12) for AN-P5; built by the AN-P5 session (no cryptography session was running; the user allows
changing other libraries with their docs aligned). Backup: `C:\Temp\authentication-backup\P5\other\YFex.Cryptography.tar`.

- `Authentication/OneTimePassword.cs`: `OneTimePassword` (HOTP RFC 4226 §5.3 dynamic truncation, TOTP RFC 6238 with T0 = epoch,
  floor steps before the epoch), `OneTimePasswordParameters` (default struct = 6 digits / 30 s / SHA-1 / window 1; validated `init`
  properties), `OneTimePasswordCheck`, `OneTimePasswordAlgorithm`, RFC 4648 base32 `EncodeSecret`/`TryDecodeSecret` (case-insensitive,
  spaces/hyphens/padding ignored, non-zero trailing bits refused). Shape in 04 §13.
- Architecture test: `HMACSHA1.HashData` added to the banned APIs (regex `HMACSHA(1|256|384|512)\.HashData`); no allow-list entry.

**Tests:** cryptography **220** (before 190; +30 `OneTimePasswordTests`): RFC 4226 appendix D (10 HOTP values), RFC 6238 appendix B (all
18 SHA-1/SHA-256/SHA-512 vectors at 8 digits, plus the 6-digit default), window ±1 accepted and ±2 refused unless configured, step
replay (`Replayed` for the same step and for an older step after a newer one was accepted), malformed codes (length, letters, spaces,
non-ASCII digits), base32 RFC 4648 §10 vectors and round trips, parameter bounds. AotSmoke **37/37** (new: RFC 6238 vector + replay),
0 IL warnings, exit 0.

## 2026-10-18 · ⚑AN11 · built

- Built: Authentication requests C1 (verify-only RSA for external keys) and C5 (fixed P-256 key from PKCS#8) BUILT. Details below.

### Details

Requested by [authentication 14 §2.2](../authentication/14-phases-and-acceptance.md) (⚑AN11) for AN-P3 (OpenID Connect). The user asked the Authentication session to build both here
("add C1 … and C5 … to YFex.Cryptography with tests and the AOT check, then start AN-P3"); the cryptography sessions were idle.
Backup: `C:\Temp\cryptography-backup\c1-c5-2026-10-18`. Golden generator: `C:\Temp\yfex-edits\rsa_golden.py`.

**C1 — verify-only RSA:**
- Core `SignatureAlgorithm.RsaPkcs1Sha256 = 2` (JWA RS256) and `RsaPssSha256 = 3` (PS256: MGF1-SHA-256, 32-byte salt). Documented as
  verify-only; every signer (`SigningKeyRing`, file/CNG/TPM/Apple/in-memory stores) still throws `NotSupportedException` for them.
- `SignatureVerifier` pools ECDsa **or** RSA per key id (the cache entry also matches the record's algorithm). RSA signature length
  = modulus length (else `Malformed`); a value above the modulus → `Invalid`. Default allowed set unchanged (ES256 only), so no existing
  verifier (Offline bundles, Installations enrollment, Messaging.Rpc central time) accepts RSA — those readers cast the algorithm byte
  from the wire, and an RSA record now fails as `AlgorithmNotAllowed`.
- New `ExternalPublicKeys`: `TryCreateRsa(n, e, algorithm, out record, validity?)`, `TryCreateEcdsaP256(x, y, …)`,
  `TryCreate(algorithm, spki, …)`. Untrusted input → false, never throws. The SubjectPublicKeyInfo is re-encoded by the platform and
  the id is `PublicKeyRecord.KeyIdOf` (a JWK `kid` is the caller's to map). Limits (internal `RsaKeys`): 2 048–8 192 bits, odd modulus,
  odd exponent ≥ 3 and ≤ 32 bits; leading zero bytes of `n` ignored; off-curve P-256 points refused (Windows CNG throws
  `PlatformNotSupportedException`, caught).
- `CryptographyCapabilities.IsSupported` reports both RSA algorithms (not in the browser).

**C5 — fixed imported signing key** (deviation from the request's "into a signing ring": rings rotate and a ring key id is ours,
while an issuer's key must never rotate here, so it is a standalone key):
- `ImportedSigningKey : ISigningKey` — `FromPkcs8(der)`, `FromPem(text)` (first `-----BEGIN PRIVATE KEY-----` block; Apple `.p8`),
  unencrypted PKCS#8 P-256 only (P-384, RSA, encrypted PKCS#8, SEC1 `EC PRIVATE KEY`, trailing bytes → `ArgumentException`). Holds the
  32-byte scalar, one pooled ECDsa; `Dispose` zeroes it and later signing throws `ObjectDisposedException`. `Id` = `KeyIdOf(SPKI)`,
  `ToRecord()` for a verifier directory.
- `ImportedSigningKeyExtensions` on `ISecretStore`: `ImportSigningKeyAsync(name, pem)` validates before storing the DER;
  `GetSigningKeyAsync(name)` → key or null (`Protection` = the `FileSecretStore`'s; a corrupt secret → `CryptographicException`).

**Tests:** cryptography **190** (before 175; +9 `ExternalKeyTests`, +6 `ImportedSigningKeyTests`), Windows 15, Xml 21 green;
architecture test green with no new allow-list entry.
- Independent RS256 and PS256 golden: a 2 048-bit key and signatures made in pure Python (EMSA-PKCS1-v1_5 / EMSA-PSS by hand, no
  crypto library) over a JWS signing input. The RFC 7515 A.3 ES256 vector is read through `TryCreateEcdsaP256` from the JWK `x`/`y`.
- Also covered: RSA refused by a default verifier and by a PS256-only verifier; padding confusion (a PS256 signature against an RS256
  record); an RSA key mislabelled ES256; wrong signature lengths; a value above the modulus; 1 024-bit keys (through `ExternalPublicKeys`
  and as a raw directory record); exponents 1, even and empty; a modulus over 8 192 bits; 2 048/3 072/4 096-bit platform signatures;
  brainpool and off-curve EC points.
- Imported keys: a PEM bundle with other blocks; a file secret store across a restart (the private scalar is absent from every file);
  64 parallel signatures; double dispose.

AotSmoke **36/36**, 0 IL warnings, exit 0 (new checks: an external RSA key verifies RS256 only when allowed; a PKCS#8 key is imported,
sealed, reloaded and signs). Consumers still build: Authentication (112 tests green), Installations, Offline.

| Benchmark (ShortRun, in-process, this PC) | Mean | Allocated |
|---|---|---|
| raw `RSA.VerifyHash` PKCS#1 2 048 | 11.83 µs | 0 B |
| `SignatureVerifier` RS256 2 048, key cached | 11.87 µs (ratio 1.00) | 0 B |
| `SignatureVerifier` PS256 2 048, key cached | 12.41 µs | 0 B |
| `ExternalPublicKeys.TryCreateRsa` 2 048 (per key on a JWKS refresh) | 11.06 µs | 3.8 KB |
| `ImportedSigningKey.SignHash` P-256 | 116 µs | 200 B |

Not done: Linux/macOS runs (as for the rest of the library); RS384/RS512/ES384 are not requested (no provider in authentication 06
needs them).

## 2026-10-18 · K-P5b · building

- Built: `YFex.Cryptography.Linux` (TPM via tpm2-openssl, Secret Service root key) written and compiled with K-P5a, not run on
  Linux; details in the K-P5a entry of 2026-10-18 in [log-archive.md](log-archive.md).
- Not verified: no Linux run (14 §8.1).

## 2026-10-18 · K-P5c · building

- Built: `YFex.Cryptography.Apple` (Keychain root key, Secure Enclave store) written with K-P5a, not run on macOS; details in the
  K-P5a entry of 2026-10-18 in [log-archive.md](log-archive.md).
- Not verified: no macOS run (14 §8.3, `scripts/verify-macos.sh`).

## 2026-10-07 · docs · decided

- Built: Platform signing-key stores: evaluation and design (14) — nothing coded. Details below.

### Details

Requested by [installations 09 §5](../installations/09-platforms.md): YFex.Installations must run on Windows, Linux and macOS (user requirement 2026-10-07). Its named keys
`"installation/transport"` and `"installation/evidence"` have a persisted store only on Windows (`CngSigningKeyStore`).

**User decisions 2026-10-07:**
- `FileSigningKeyStore` as proposed, plus the `FileKeyRingStore` permission fix.
- The Apple store is a later spike in `YFex.Cryptography.Apple`.
- Tests on Windows now, Linux later.
- **"For all this plan, I just want it designed, do not change anything in code yet"**, so this entry is design only. Backup of the
  docs and memory before the edits: `C:\Temp\cryptography-backup\platform-key-stores-design`.

**Design (14):**
- §2 `FileSigningKeyStore`: file format `yfex.signing-key-wrap.v1` (05 §7, §9), Unix 0600/0700, first writer wins, always
  `KeyProtection.File`, `CopyWithPrivateKeyAsync`, `StoreSigningKeysInFiles`.
- §3 F-P1 fix, through a shared internal `ProtectedFiles` helper.
- §5 Apple evaluation.
- §6 Linux TPM note.
- §7 answers to [installations 09 §5](../installations/09-platforms.md) and R1–R3.

**Measured / found:**
- **Windows probe** (`YFex.Cryptography/tools/probes/fsksprobe`, .NET 11 preview 4, Windows 11, Schannel), mutual TLS 1.3 over loopback `SslStream`:
  - certificate + `CopyWithPrivateKey(software ECDsa from PKCS#8)` → handshake **fails** (unexpected EOF: Schannel refuses ephemeral keys);
  - the same certificate after a PKCS#12 round trip (`X509CertificateLoader.LoadPkcs12`, `DefaultKeySet`) → **`Tls13`**, client
    certificate received.
  - So `CopyWithPrivateKeyAsync` does the round trip on Windows only.
- **F-P1:** `FileKeyRingStore` writes `store.key`, `.keyring` files and its directory without Unix modes (0644/0755 under the default
  umask). Contents are sealed, but the files break the 0600 rule and expose ring names, revisions and statuses. `FileRootKeyProvider`
  already uses 0600.
- **05 §7 doc drift corrected:** the store key is one `store.key` file per directory, not a field of every ring file.
- **macOS TLS (desk research):**
  - `SslStream` uses SecureTransport by default (TLS 1.2).
  - Client TLS 1.3 is opt-in since .NET 10 (`System.Net.Security.UseNetworkFramework`, dotnet/runtime#117428).
  - Server TLS 1.3 is not in .NET 11: dotnet/runtime#134260 is open, milestone 12.0.
  - So a macOS **listener** falls under installations ⚑I22's TLS 1.2 fallback.
  - Whether a Secure Enclave key works in `SslStream` is unverified (spike 14 §5.4).
- **Linux TPM (desk research):** the BCL `SafeEvpPKeyHandle.OpenKeyFromProvider` (since .NET 9) with `tpm2-openssl` gives an
  `ECDsaOpenSsl` usable for signing **and** TLS. The runtime has TLS tests with TPM keys (dotnet/runtime#113229). The .NET 9 handshake
  failures (#111251) came from loading `tpm2` without the `default` provider, which the multi-provider overload (#113118) fixes. Open
  question 8 asks to approve the native dependency.
- **No Linux environment** on the development PC at that time (no Docker, no WSL): the Unix-mode and direct-`CopyWithPrivateKey` tests
  were recorded as pending a Linux run. *(Superseded 2026-10-27: WSL `yfex-linux` + `linuxKit`; that run passed L1, see §5.)*

**Docs touched:**
- 14 (new)
- 05 §7, §9
- 06 §4, §5
- 12 §3 Phase 5, §4 questions 7–8
- README (status, files)
- [installations 04 §1](../installations/04-keys-enrollment-certificates.md), 08, 09 §2, §4, §5

**Next (when the user says go):** build 14 §2–§3 with the acceptance list in 14 §2.6; then the Linux run; then the `.Apple` spike on a Mac.

## 2026-10-05 · docs · built

- Built: Handoff to Offline (what the library gives Offline Phases 1–4). Details below.

### Details

The user asked for instructions the Offline session can act on. The library side of everything Offline needs from cryptography is done:

| Offline need ([offline 11 §2](../offline/11-phases-and-acceptance.md)) | Use | Notes |
|---|---|---|
| installation keys (transport, evidence) | `YFex.Cryptography.Windows.CngSigningKeyStore` — `GetOrCreateAsync("installation/transport")` / `("installation/evidence")`, TPM first, `ExportPolicy None` | `IInstallationKeyStore` stays a thin typed layer in YFex.Offline. `KeyId` = SHA-256(SPKI)[0..16) |
| TLS certificate with the non-exportable key | `CngSigningKeyStore.CopyWithPrivateKey(certificate, "installation/transport")` | tested: mutual TLS 1.3 over `SslStream` |
| tenant CA (central) | `CertificateAuthority.CreateRoot(rootKey, subject, 10 years, pathLength: 2)`, then `Issue(...)` for the installation issuing CA (path 1), the site CA (path 0) and installation certificates via `CertificateIssueRequest.FromSigningRequest(csr, subject, [urn:yfex:installation:…, urn:yfex:site:…, urn:yfex:role:…], usage, lifetime)` | **P-256 root** (user 2026-10-05). The root key = a `SigningKeyRing` key on central servers (`ring.For(KeyPurpose.Signing)`) or a CNG/TPM key. Lifetimes clamp to the issuer |
| peer validation (broker ↔ terminal) | `new CertificateTrust([tenantRoot]).Validate(peer, intermediates, now, isRevoked: serial in the revocation bundle, requiredUsage: Client/Server)` → `CertificateTrusted` / `Untrusted` / `Expired` / `Revoked` | OS store ignored, no downloads. Read the URN SANs from the trusted leaf |
| bundles (manifest, revocations, snapshots, rule data) | `SigningKeyRing` (central, rotating) + `SignedPayload.Sign` / `SignatureVerifier(IPublicKeyDirectory)`; payload = `CanonicalWriter` bytes; domains `yfex.bundle.v1`, … (05 §9) | verify as of `signedAt` |
| envelopes, receipts, installation assertion | `SignedPayload` with the evidence `ISigningKey` (the TPM signs **batches/heads**, about 22–32 ms per signature) | — |
| installation sequence | `HashChain.Genesis/Next` (05 §12) | — |
| personal data typed offline (customer CPF) | `RecipientSealing.Seal(in intakePublicKey, …)` on the terminal, `RecipientKeyRing` per tenant at central (Privacy owns the meaning) | the intake public key travels in the signed manifest |
| offline login verifiers | `PasswordHashing` (PBKDF2, 05 §4) | — |
| storage at rest | `AddYFexStorageEncryption` (on the library since Phase 0) | — |
| trusted time | `YFex.Time` (separate design); the library takes any `TimeProvider` | — |
| NFC-e signed offline at the checkout (Fiscal) | `YFex.Cryptography.Xml` with a **local** key (13 §5) | delivering an A1 to one installation needs a CNG key-agreement key (13 §6, not built) |

**Offline docs to amend (by the Offline session):**
- 03 §3: the root is ECDsa **P-256** (was P-384).
- 03 §2: the CNG key names above.
- 11 §2: mark the cryptography rows done (Phases 0–3 ).
- 11 §3: Phase 1 uses `CngSigningKeyStore` directly (no own CNG code); Phase 2 uses `CertificateAuthority`/`CertificateTrust`/`SigningKeyRing`.
- README: status line.

## 2026-10-05 · K-P1d · built

- Built: Phase 1 consumer: Payment idempotency fingerprint (C9, I18) — written, not wired. Details below.

### Details

**User direction (same day, after it was written):** YFex.Payment is out of scope. It will be rewritten completely, so nothing else is
changed there, and its build errors are not ours to fix. The code below stays as written.

**Findings:** `CreatePaymentValidator.Fingerprint` had **no callers**. `PaymentRecord` is never constructed. The repo does **not
compile** (since 2026-09-28): `AddYFexPayments` registers `CreatePaymentHandler`, `PaymentService`, `PaymentOperationsHandler`,
`WebhookHandler`, `PaymentQueriesHandler` and `PaymentReconciler`, and none of them exist. `tests/YFex.Payment.Tests` was empty. So no
unkeyed CPF hash was ever persisted.

**Written** (backups: `C:\Temp\cryptography-backup\phase1-payment`):
- `Internal/PaymentRequestFingerprints.cs`: the same fields as before, encoded with `CanonicalWriter`.
  - Free text is UTF-8 as typed, not NFC, so an `InvariantGlobalization` server does not refuse a payment because of an accent.
  - Keyed by `MessageAuthentication`, ring `payments/idempotency`, domain `yfex.payment-request.v1`.
  - Text form `pf1.` + base64url(key id ‖ tag), 68 characters.
  - `CompareAsync` returns `Same`/`Different`/`Unverifiable`. Unverifiable (destroyed key or foreign format) means a conflict. It
    reloads once on an unknown key.
- The unkeyed `Fingerprint` is deleted.
- `AddYFexPayments` adds the ring (MAC, yearly rotation, old keys kept) to the shared crypto builder.
- Project reference to the library added, plus a test project `tests/YFex.Payment.Tests` (csproj + 10 tests).
- **Tests: 10/10**, run in an isolated project (`C:\Temp\paytest`) that compiles Payment.Public + the two files. The golden
  fingerprint was computed independently in Python (`hmac`/`hashlib`).
- **Gotcha:** on this .NET 11 preview, `Base64Url.TryDecodeFromChars` **throws** `FormatException` on characters outside the alphabet
  (it does not return false). The library's own parsers already use the `OperationStatus` overloads, so they are not affected.

## 2026-10-04 · K-P1b · built

- Built: Phase 1 consumer: Web.Data secrets (C2, I10/I11) DONE. Details below.

### Details

**Findings before changing anything:** no production code in the ecosystem called `ISecretProtector` (only its tests), and
`SqlApiEndpointStore` / `ApiRow` read `Secret`, `Token`, `ApiKey` **as stored** — the documented pattern was "call `Unprotect` in
your synchronous row mapper". So C2 was latent (one key for everyone, `TenantSalt` never applied) and any app that followed the docs
had no location binding. Backups: `C:\Temp\cryptography-backup\phase1-webdata` (the L2 generator is now `YFex.Cryptography/tools/golden/goldengen-web`).

**Done:**

- **Step 0 golden L2:** `YFex.Web/src/Web/YFex.Web.Data.Tests/Golden/web-secret-v1.tsv` — 8 values (AES-256 and AES-128 keys
  `0xA0…`) produced by the unchanged `AesSecretProtector` (code of 2026-06-19).
- Library: `LegacyFormats.OpenWebSecretVersion1` + `GetWebSecretPlaintextLength` (L2 = `nonce ‖ ct ‖ tag`, no AAD, 16/24/32-byte keys);
  KAT theory over the GCM vectors without AAD.
- `YFex.Web` contract (`Credentials/ISecretProtector.cs`): `SecretLocation(Tenant?, Table, Column, Row)`, `UnprotectedSecret(Value,
  NeedsReprotect)`, `SecretIntegrityException`; `ProtectAsync`/`UnprotectAsync` as **default interface members** (an old
  implementation throws `NotSupportedException` on protect and reads through its legacy `Unprotect`), so no implementation breaks;
  `Protect(string)`/`Unprotect(string)` `[Obsolete]` (I11).
- `YFex.Web.Data`: `Security/SealedSecretProtector` (+ `SealedSecretProtectionOptions`): `ScopedKeyRings` family `web/secrets` (master
  rotated yearly) with dedicated rings `tenant/{tenant}/secrets`, scope `__global__` for rows without tenant, context
  `yfex.web.secret.v1 [tenant, table, column, row]`, text `"y3." + base64url(sealed value v3)`, one reload on `KeyUnknown` (peer
  rotated), `LegacyKey` reads L2 with `NeedsReprotect`. `AddYFexSecretProtection(…)`. `AesSecretProtector`, `SecretProtectionOptions`
  (+ `TenantSalt`), `AddAesSecretProtection` `[Obsolete]`. Project reference to YFex.Cryptography.
- Store wiring (additive): `SqlApiEndpointStore` constructor with an **async** mapper; `AddApiEndpoints<TRow>(table, (sp, row, ct) =>
  …)`; `ApiRow.ToEndpointAsync(row, protector, table)` / `ApiRow.ProtectAsync` / `ApiRow.LocationOf`; `AddProtectedApiEndpoints(table)`
  (opt-in: refuses plain-text columns). The existing overloads behave exactly as before.
- Docs: YFex.Web docs 01, 05 (section 5.5), 09, 10, 11 rewritten for the new API. Architecture allow-list reason for `AesSecretProtector` updated
  (obsolete, kept one release).

**Acceptance (Phase 1, Web.Data part):** two tenants' secrets use different derived keys and do not open across tenants ; an L2
secret opens and is re-protected with `y3.` (all 8 goldens); a value moved to another row/column/table/tenant fails ; master
rotation and a dedicated tenant ring keep old values readable with `NeedsReprotect` ; a second node sharing the store reads .

**Tests:** YFex.Web.Data.Tests 30 → **46** (`SealedSecretProtectorTests` 11, `ProtectedApiRowTests` 5), YFex.Web.Tests 32, Refit 14,
Generator 1 (unchanged, green), YFex.Cryptography.Tests 103 → **107** (L2 reader KAT ×4).

**Decision (user, 2026-10-04): (a) a one-off migration command**, never a transitional "accept plain text" mode (it would keep a
database writer able to plant credentials). No database uses the endpoint table yet. Built the same day:
`Security/ApiEndpointSecretMigration` (registered by `AddYFexSecretProtection`): `ProtectAsync(table, dryRun, …)` reads `Secret`,
`Token`, `ApiKey`; `y3.` under the current key → untouched, under an older key → re-sealed, not opening → `Invalid` (never
overwritten); no prefix → legacy `AesSecretProtector` value when it authenticates with `LegacyKey`, else plain text → sealed.
Updates are conditional on the cell still holding the value read (`ChangedConcurrently` otherwise); idempotent; the report never
holds secret values. Also the re-seal sweep after a dedicated ring or a master rotation (10 §6 `ResealAsync`). Tests on a real SQLite
table (`ApiEndpointSecretMigrationTests`, 5, incl. the end-to-end read through `AddProtectedApiEndpoints`): Web.Data.Tests **51**.

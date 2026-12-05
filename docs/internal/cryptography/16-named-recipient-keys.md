# 16 — Named recipient keys

Moved out of 14 (its section 10) to keep 14 under the size limit.

## 1. Named recipient (key-agreement) keys — `IRecipientKeyStore`

**Requested by:** installations I5 (08 §2 dependency table) and crypto 13 §6: each installation needs a third key, an ECDH P-256
**key-agreement key** next to its signing keys, so central can seal a secret (an A1 certificate) to that installation alone. Ring
recipient keys (`RecipientKeyRing`) are server-side and rotate; an installation's key is a single named key, like its signing keys.

```csharp
public interface IRecipientKeyStore                         // main library
{
    ValueTask<IRecipientKey> GetOrCreateAsync(string keyName, CancellationToken cancellationToken = default);
    ValueTask<IRecipientKey?> TryGetAsync(string keyName, CancellationToken cancellationToken = default);
    ValueTask DeleteAsync(string keyName, CancellationToken cancellationToken = default);
}
// IRecipientKey gained KeyProtection Protection => KeyProtection.Memory (default member; stores override it).

services.AddYFexCryptography(cryptography => cryptography
    .UseCngRootKey()
    .StoreSigningKeysInCng()
    .StoreRecipientKeysInCng());                            // Windows: TPM first, else the software KSP
//  .StoreRecipientKeysInFiles(AppPaths.Data("recipient-keys"))   // every OS: sealed secrets under the root key
//  .StoreRecipientKeysIn(sp => …)                                 // custom store

IRecipientKey agreement = await recipientKeys.GetOrCreateAsync("installation/key-agreement");
// enrollment publishes agreement.PublicKey; central: RecipientSealing.Seal(publicKey, pfx, context)
OpenResult opened = RecipientSealing.Open(agreement, sealedA1, context, plaintext);
```

| Store | Where | Protection | Algorithm |
|---|---|---|---|
| `SealedRecipientKeyStore(ISecretStore, KeyProtection, PostQuantumKeys)` (main library) | any `ISecretStore`; `StoreRecipientKeysInFiles` builds it over a `FileSecretStore` | as given (`File` from the builder) | **hybrid `0x11`** when the host runs ML-KEM (`PostQuantumKeys.Automatic`), else classic |
| `CngRecipientKeyStore` (`.Windows`) | CNG key `YFex.KeyAgreement.{name}`, `ExportPolicy None`, user or machine scope | `Hardware` (TPM) / `OperatingSystem` (software KSP) | classic `0x01` (a TPM has no ML-KEM) |

- **Key id:** `PublicKeyRecord.KeyIdOf(SPKI of the P-256 public key)` in every store, as for signing keys.
- **Stored record** (`SealedRecipientKeyStore`, secret `recipient-key/{name}`, 05 §7): `0x01 ‖ P-256 scalar (32) [‖ ML-KEM-768 seed (64)]`.
- **TPM finding (probe 2026-10-27, `C:\Dev\YFex\_ignore\cng-ecdh-probe`):** the Platform Crypto Provider creates ECDH P-256 keys only
  without `NCRYPT_ALLOW_KEY_AGREEMENT_FLAG` (the default usage works), and `ECDiffieHellmanCng.DeriveRawSecretAgreement` cannot
  use the key: it imports the peer key with flags the PCP refuses ("Invalid flags" / "handle invalid"). `NCryptImportKey(flags 0)` →
  `NCryptSecretAgreement` → `NCryptDeriveKey("TRUNCATE")` works on the TPM and the software KSP. The secret comes back little-endian
  and is reversed. So `.Windows` calls NCrypt through `LibraryImport` (AOT-safe, `AllowUnsafeBlocks`). One TPM agreement takes about 47 ms;
  the first use of a reopened key takes about 1 s (key load).
- **Same rules as ring keys:** an off-curve or malformed ephemeral point → `false` (the library's `RecipientSealing.IsOnCurve`, shared
  with `.Windows` through `InternalsVisibleTo`), never an exception. Creation proves an agreement against a software peer before the
  key is trusted; a TPM that fails falls back to the software KSP.
- **Across processes:** CNG creation is by name (first creator wins). `SealedRecipientKeyStore` serializes creation within a process;
  across processes the last writer wins, so the installation's own setup creates the key.
- **Not yet:** Android (Keystore `PURPOSE_AGREE_KEY`, API 31+), Linux TPM and Apple stores. Until then those OSes use
  `StoreRecipientKeysInFiles`.

**Tests (2026-10-27):** cryptography 241 (+6 `RecipientKeyStoreTests`: classic and hybrid round trip after reopen, id from the
public key, concurrent creation, record version check, builder + restart with files); Windows 20 (+5 `CngRecipientKeyStoreTests`: software
KSP **and TPM** seal → reopen → open, tamper refused, id + no export, shared secret = software ECDH, off-curve/compressed point
refused, no ML-KEM half, builder); AOT smoke (win-x64) 0 IL warnings with both stores.

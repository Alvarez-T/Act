# 11 — Phases & acceptance

Order principle: **declare → generate/inventory → primitives → consent → storage → rights → AI & remaining integrations → UI last**.
Each phase ends with green tests, a native-AOT smoke publish with zero warnings, unchanged pre-existing test counts in every touched
repo, and an entry in [log.md](log.md) (date, what was done, deviations, gotchas, test counts). This is the same protocol as the
validation and logging designs.

**Coordination with YFex.Logging:** logging Phase 0 puts `YFex.Diagnostics` in core and *uses* `DataSensitivity`/`[Sensitive]`. Privacy
Phase 0 must land first, or in the same session, so the logging probe contract compiles against the 7-value enum and `IClassifiedData<T>`.

## 1. Phases

> **Tiers vs phases (00 §3):** the first implementation is **Tier 1** = Phase 0 + Phase 1 *without* analyzers, conventions, snapshot and
> CLI + from Phase 2 only `Masks`, `TextScrubber` and the logging/UI integration. Everything else stays designed and is built when its
> trigger feature arrives (00 §3 Tier 2 table); Phase 1's analyzers/CLI and Phase 2's pseudonyms/blind indexes are Tier 3. The
> README's Phases table splits each phase Tier 1 built in part: `a` = the Tier 1 part, `b` = the rest. The UI mask presenter (a
> Tier 1 item) belongs to P-P7 and waits until the user asks for it (user rule 2026-11-05).

| Phase | Scope | Loads | Acceptance |
|---|---|---|---|
| **P-P0a/P-P0b — Core contract** (⚑P1–P5 confirmed) | `YFex/src/YFex/Privacy/`: `DataSensitivity`, `DataSensitivityExtensions`, `DataCategory` (+ well-known), `DataClassification` + flags, 4 attributes, `IClassifiedData(<T>)`, `Classified`, `IPersonalDataShape<T>`, `IPersonalDataVisitor`, `PersonalDataMember(+Source)`, `PersonalDataShapes`, `Masks` + `MaskPreset`, `CanonicalForm`. `[Obsolete]` on `YFex.Consent.*` | README, 02 | core still has no new dependency; `Masks.*` allocation-free (test with `GC.GetAllocatedBytesForCurrentThread`); fail-closed tests (wrong length, wrong literal → hidden); `DataCategory.Define` idempotent and thread-safe; YFex.Tests count +N, nothing else changes |
| **P-P1a/P-P1b — Generator, analyzers, inventory** (⚑P6, ⚑P7, ⚑P22, ⚑P23) | new repo `YFex.Privacy` + `privacy.slnx`; `YFex.Privacy.Generator` (classified types, unions, masks, canonical, `TryFind` wiring, shapes, module initializer, `PrivacySchema` text/inventory JSON, `[PurposeCatalog]`), analyzers YFP0001–YFP0030 + code fixes for 0001/0005/0008/0010, `PrivacyEmit.cs` shared file, `YFex.Privacy.Testing` (snapshot), CLI (`where`, `inventory`, `verify`); apply to `YFex.Entity.Public` (attributes, `TryGetValue` on `CpfCnpj`, `CompanyName` namespace fix) | 02, 03 | driver golden tests per emission; incremental caching test (unrelated edit → cached); `YFex.Entity.Public` builds with the analyzer-only reference; committed `PrivacySchema.verified.txt` for Entity.Public and Farma; running analyzers over all repos: **zero** YFP0001 on bare `Name`, every hit reviewed and listed in the log; `yfex-privacy where Cpf` lists the Farma, Brain and Payment holders |
| **P-P2a/P-P2b — Primitives** (⚑P11–P14, ⚑P18) | `YFex.Privacy`: `Pseudonymizer`/`Pseudonym`/domains, `KeyRing`, `IKeyVault` (in-memory, file), root providers (environment, provided, DataProtection adapter; DPAPI in a Windows package), `AesGcmEnvelope` v2, `Redactor` + `RedactionPolicy` + `RedactedValue`, `MaskPattern`, `TextScrubber` + built-ins + `ValueObjectDetector<T>`, `PropertyRedactor`, `ExceptionScrubbing`, `ITokenVault` (in-memory), benchmarks, AotSmoke. Migrations: Profiling/System hashing and scrubber (shims), `Persistence.Encryption` over the envelope (0x01 still readable), `TryFindIn` on `Cpf`/`Telefone` | 05, 06 | budgets of 05 §9 met; scrubber corpus green (no false positives on NF-e keys, EAN-13, dates, amounts); 10 000 no-match scrubs allocate 0 B; envelope tamper tests (flip a bit, move to another AAD, unknown key, destroyed key → `KeyDestroyed`); Profiling + Persistence + Messaging encryption tests still green |
| **P-P3 — Consent** (⚑P8, ⚑P9) | purposes runtime (`Purpose`, `PurposeRegistry`, `PurposeSet`), `LegalBasis` checks (YFP0022), notices + store, ledger (local JSONL, in-memory, contract tests), fold rules, `ConsentSnapshot`, `ConsentClient`, device signatures, policy per scope; Profiling + Security migration (presets, purpose-gated watchers, `consent.json` import, `ConsentEntryId` in queued events); Cqrs `.Privacy(...)` parsing + `PrivacyStage` + `Error.ConsentRequired` (wire v2); Rpc `IConsentQueries` compute method + invalidation | 04, 08 §5–§6, §12 | fold-rule tests (order, ±5 min "no" wins, expiry, material notice change, `NotRequired` for non-consent purposes); offline grant + online withdrawal round trip over the `Messaging.Rpc.Tests` in-memory bridge; consent proof survives a restart of the telemetry queue; `IsAllowed(ConsentLevel)` shim keeps old Profiling tests green |
| **P-P4 — Storage** (⚑P12, ⚑P13, ⚑P15, ⚑P16) | `YFex.Privacy.Data` (SQL key vault, ledger, notices, token vault, erasure log); YFex.Data generator `EntityPrivacy` + `.Privacy(p => p.Encrypt(...))` + blind index + QueryBuilder rewrite + backfill/re-encryption jobs; EventSourcing two-part payload + shredded reads + stream subject tags; Persistence mandatory-encryption startup check; `Web.Data` protector migration; `PortableSecretStore` encryption | 05 §5–§8, 08 §2–§4 | SQLite + Postgres contract suites; AAD binding (ciphertext moved to another column/tenant fails); KEK rotation re-wraps without touching data; field-key rotation leaves mixed versions readable; shredding test on SQL encrypted column, ES stream and audit-like store; offline intake sealing → server re-seal test |
| **P-P5 — Rights** (⚑P10, ⚑P20, ⚑P21) | `YFex.Privacy.Rights`: `PrivacyRequest` aggregate + messages, verification levels, generated subject resolver, participants (Data, ES, ledger, tokens, audit, devices, Brain, Search), export package, correction mapping, `ErasurePlanner` + dry run, retention rules + clocks + legal holds, sweeper `[Job]`, scheduled key destruction, erasure-log replay CLI, report renderer, `PrivacyPermissions` catalog; Fiscal module ships its retention rule | 07, 08 §9–§10 | Farma scenario 09 §8–§9 end to end, including the fiscal hold; executing a plan twice is harmless; **restore drill**: restore a pre-erasure database → `replay-erasures` → subject absent, and the startup check refuses to serve before the replay; overdue request raises an alert; every transition audited |
| **P-P6 — AI & remaining integrations** (⚑P17, ⚑P19) | `PseudonymizationSession`, `AiDataPolicy`; Automation `RedactingAiAgent`; Capabilities redacting JSON for tool results + placeholder restore for arguments; Validation `x-sensitivity`/`x-category`/`x-mask`; server-side omission + privacy metadata in results; DataMining shapes + erasure-log check on import; Search integration; Logging adoption (if the logging engine exists by then); optional `IncidentRegister` | 08 §5, §7, §8, §11 | prompt-capture test: a fake cloud provider receives **no** value classified `Personal` or higher over a corpus of 200 tool results and prompts; restore round trip; placeholder-injection test (unknown/forged placeholder rejected); schema snapshot shows `x-sensitivity` |
| **P-P7 — UI (last)** | YFex.Avalonia `PrivacyPresenter`, reveal (+ audit, justification, re-mask timer), consent prompt, preference center, operator consent with PIN pad, Blazor privacy portal (requests, downloads, preferences), request desk, sensitive-window capture exclusion | 08 §1 | masked by default for users without permission; every reveal audited; portal flows tested; dogfooding in Farma desktop |

## 2. Open questions to settle before Phase 0

1. ⚑P1–⚑P23 ([decisions](decisions.md)).
2. **Which app goes first?** Suggestion: Farma desktop + server. It has CPF na nota (legal obligation), loyalty (consent), future
   health data (art. 11), offline POS, and fiscal retention, so it exercises every part of the design.
3. **Root key hosting** on servers: environment variable (simple, weakest), file + OS permissions, DataProtection (already used by
   Persistence.Encryption), or a cloud KMS later (needs a package approval).
4. **Who provides the privacy portal** for end customers: the vendor (multi-tenant portal) or each tenant's own site (embedding the
   Blazor components)?
5. **Legal review** of the default retention numbers and the module-declared holds (fiscal 5 years is settled practice; SNGPC and other
   health records need the tenant's regulatory confirmation).
6. **AI providers**: which ones are approved for which tenants, and whether the providers' zero-retention options are contracted.

## 3. Migration order for existing code (no big bang)

1. Classify value objects in YFex.Domain (Phase 1). **No behaviour changes**; snapshots appear.
2. Fix YFP0001 hits in Farma/Payment/Brain one module at a time. Each fix is a type change caught by the compiler.
3. Swap hashing and scrubbing in Profiling/System behind shims (Phase 2). Pseudonyms change once, which is documented in the release
   notes (server-side joins on old hashes end).
4. Profiling consent → purposes, with the `consent.json` import (Phase 3). The `ConsentLevel` shim stays one release.
5. Persistence.Encryption → envelope v2 (Phase 2/4). Old blobs remain readable, and new writes use v2.
6. Data encryption per entity, opt-in, with backfill jobs (Phase 4).
7. Delete shims and `YFex.Consent` from core after one release.

## 4. What each session loads

| Session goal | Read | Skip |
|---|---|---|
| P-P0a, P-P0b | README, 02 | everything else |
| P-P1a, P-P1b | README, 02, 03 | 04–09 |
| P-P2a, P-P2b | README, 02 §6–§7, 05, 06 | 04, 07 |
| P-P3 | README, 04, 08 §5–§6, §12 | 06, 07 |
| P-P4 | README, 05 §5–§8, 08 §2–§4 | 04, 06 |
| P-P5 | README, 07, 08 §9–§10, 09 §8–§9 | 06 |
| P-P6 | README, 08 §5, §7, §8, §11, 06 §4–§5 | 07 |
| P-P7 | README, 04 §7, 08 §1, 09 §3 | 05–07 |

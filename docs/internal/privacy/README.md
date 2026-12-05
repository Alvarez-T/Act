# YFex.Privacy — Data Classification, Consent, Redaction & Data Subject Rights — Design

> Status: building 2026-10-02 · prefix ⚑P1–P29 · open 22 · next user
> Kind: infrastructure library · Repos: YFex, YFex.Privacy, YFex.Domain, YFex.Logging, YFex.Web, YFex.Automation, YFex.Profiling · Origin: 2026-10-01, a brief for one library that classifies personal data and handles consent, redaction and data-subject rights

## Now

- waiting on user: ⚑P5, ⚑P6, ⚑P8–P17, ⚑P19–P23, ⚑P25
- blocked: P-P1b by ⚑P5
- blocked: P-P2b by ⚑P11
- blocked: P-P3 by ⚑P8
- blocked: P-P4 by ⚑P12
- blocked: P-P5 by ⚑P10
- blocked: P-P6 by ⚑P17
- incoming: ⚑P26 ← ⚑IF3, ⚑P27 ← ⚑IF4, ⚑P28 ← ⚑IF41, ⚑P29 ← ⚑IF6
- todo: ecosystem fit rows for the libraries the design does not name yet

## Goal

One library that knows what data is, why it is processed, who may see it, how long it may be kept, and how to give it back or
make it disappear. Developers classify a value-object type once, and every library (logging, UI, persistence, AI, schemas,
rights tooling) applies the right treatment; purposes with one LGPD legal basis replace consent levels; masks, pseudonyms,
encryption, crypto-shredding and free-text scrubbing are the primitives. Today consent exists twice, scrubbing is key-name
based, personal values are hashed without keys and crypto is implemented four times (14 §2). Built in tiers (00 §1).
Not: domain knowledge such as CPF, NF-e or fiscal retention (the value objects and modules declare it, 14 §5); the audit trail
(YFex.Audit consumes the primitives).

## Files

| File | Answers |
|---|---|
| [00-requirements-and-scope.md](00-requirements-and-scope.md) | read first: what the law requires (R1–R20 with sources), when each feature becomes necessary, tiers, myths, decision changes |
| [01-current-state-and-inventory.md](01-current-state-and-inventory.md) | every consent/scrub/hash/mask/crypto/personal-data site across all repos, defects found, old → new mapping |
| [02-data-classification.md](02-data-classification.md) | `DataSensitivity`, `DataCategory`, `[Sensitive]`, `DataClassification`, `IClassifiedData<T>`, unions, mask language, resolution rules, core/library split |
| [03-generator-analyzers-and-inventory.md](03-generator-analyzers-and-inventory.md) | the generator's emitted code, personal-data shapes, `PrivacySchema` snapshot, analyzers YFP*, data inventory, ROPA, CLI |
| [04-consent-and-purposes.md](04-consent-and-purposes.md) | purposes, `LegalBasis`, `[PurposeCatalog]`, notices, consent ledger, withdrawal, proof, offline devices, per-tenant policy, integrations |
| [05-redaction-and-cryptography.md](05-redaction-and-cryptography.md) | `RedactionAction`, masks, HMAC pseudonyms, blind indexes, tokenization, AES-GCM envelope, key hierarchy, `IKeyVault`, rotation, crypto-shredding |
| [06-free-text-scrubbing.md](06-free-text-scrubbing.md) | `TextScrubber`: prefilter, `[GeneratedRegex]`, checksums, detectors from value objects, span API, exceptions/URLs/AI prompts |
| [07-data-subject-rights.md](07-data-subject-rights.md) | LGPD art. 18 requests: lifecycle, verification, participants, export, correction, anonymization, erasure, retention, legal holds, backups |
| [08-integrations.md](08-integrations.md) | per library: UI, Persistence, Data, EventSourcing, Cqrs/Validation, Messaging.Rpc, Logging, AI, Tenancy, Authorization, Search, Profiling |
| [09-usage-examples.md](09-usage-examples.md) | end to end in a pharmacy: classification, consent at the POS, a sale, logs, AI, export, erasure with fiscal hold |
| [10-pitfalls-and-suggestions.md](10-pitfalls-and-suggestions.md) | legal and technical pitfalls, what the brief does not mention, ecosystem suggestions |
| [11-phases-and-acceptance.md](11-phases-and-acceptance.md) | what each phase builds, its acceptance checks, open questions, migration order, what each session loads |
| [12-use-case-catalog.md](12-use-case-catalog.md) | 50+ scenarios by audience: situation, dev writes, result |
| [13-pharmacy-usage-examples.md](13-pharmacy-usage-examples.md) | 16 examples from real pharmacy features (controlled drugs, PBM, loyalty, rights, incidents, AI, children) |
| [14-overview-and-constraints.md](14-overview-and-constraints.md) | how to read the design, why it exists, the mental model, projects and layers, hard constraints |
| [decisions.md](decisions.md) | every ⚑P decision |
| [log.md](log.md) | what was built, when, commits, tests |

## Phases

| Phase | State | Needs | Builds | Done when |
|---|---|---|---|---|
| P-P0a | built 2026-10-02 | ⚑P1, ⚑P2 | Tier 1 core contract in `YFex/src/YFex/Privacy/` (9 types): `DataSensitivity`, `DataCategory`, `DataClassification` + flags, `SensitiveAttribute`, `IClassifiedData(<T>)`, `Classified`, `Masks` + `MaskPreset` | 11 §1 Phase 0 acceptance |
| P-P0b | planned | P-P0a | rest of the core contract: `DataSubjectKeyAttribute`, `NotPersonalDataAttribute`, `SensitiveTypeAttribute<T>`, personal-data shapes/visitor/registry, `CanonicalForm`, `SubjectKind`; `[Obsolete]` on `YFex.Consent.*` | 11 §1 Phase 0 acceptance |
| P-P1a | built 2026-10-02 | P-P0a | repo `YFex.Privacy`, generator for classified types and masks (YFP0008/9/12/13/17/18), AOT smoke; `YFex.Entity.Public` classified; logging capture of classified values | generator and logging tests green, AOT smoke 0 warnings |
| P-P1b | blocked 2026-12-04 by ⚑P5 | P-P1a, ⚑P5, ⚑P6, ⚑P22, ⚑P23 | Tier 3: per-value unions, conventions, `PrivacySchema` snapshot, inventory JSON, `[PurposeCatalog]`, analyzers YFP0001–YFP0030 + code fixes, `YFex.Privacy.Testing`, CLI | 11 §1 Phase 1 acceptance |
| P-P2a | built 2026-11-05 | P-P1a | Tier 1: `TextScrubber` + built-in detectors, logging `.Redaction(...)`, `IExtractable` detectors, `NameConventions` + `PropertyRedactor` (Profiling); leaks fixed in Web credential records and Automation secret stores | scrubber tests green, 10 000 no-match scrubs allocate 0 B |
| P-P2b | blocked 2026-12-04 by ⚑P11 | P-P2a, ⚑P11, ⚑P12, ⚑P13, ⚑P14 | `Pseudonymizer` (Profiling hashing, logging `Hash` mode, removing `TransportSaltKey`), `KeyRing`, `IKeyVault`, root providers, `AesGcmEnvelope` v2, `Redactor` + `RedactionPolicy`, `ExceptionScrubbing`, `ITokenVault`, `Persistence.Encryption` over the envelope | 11 §1 Phase 2 acceptance |
| P-P3 | blocked 2026-12-04 by ⚑P8 | P-P2b, ⚑P8, ⚑P9 | consent: purposes runtime, `LegalBasis` checks, notices, ledger, `ConsentSnapshot`, `ConsentClient`; Profiling + Security migration; Cqrs and Rpc integration | 11 §1 Phase 3 acceptance |
| P-P4 | blocked 2026-12-04 by ⚑P12 | P-P3, ⚑P12, ⚑P13, ⚑P15, ⚑P16 | storage: `YFex.Privacy.Data`, YFex.Data encryption + blind index, EventSourcing two-part payload, Persistence and `Web.Data` migration | 11 §1 Phase 4 acceptance |
| P-P5 | blocked 2026-12-04 by ⚑P10 | P-P4, ⚑P10, ⚑P20, ⚑P21 | rights: `YFex.Privacy.Rights` (requests, participants, export, erasure planner, retention, legal holds, sweeper, erasure-log replay) | 11 §1 Phase 5 acceptance |
| P-P6 | blocked 2026-12-04 by ⚑P17 | P-P5, ⚑P17, ⚑P19 | AI and remaining integrations: `PseudonymizationSession`, `AiDataPolicy`, redacting AI decorators, schema metadata, server-side omission, Search | 11 §1 Phase 6 acceptance |
| P-P7 | planned | P-P6 | UI (last): `PrivacyPresenter` (the UI mask presenter), reveal, consent prompt, preference center, Blazor privacy portal, request desk | 11 §1 Phase 7 acceptance |

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex core | used | declaration contract (`YFex.Privacy` namespace), `IExtractable<TSelf>`, `LogWriter` classified writes | ⚑P2 |
| YFex.Domain | used | value objects (`Cpf`, `CpfCnpj`, `Rg`, `Email`, `FullName`, `PartyName`) carry `[Sensitive]` and find themselves in text | ⚑P18 |
| YFex.Logging | used | consumer: classified capture, `.Redaction(...)` backed by `TextScrubber` | ⚑P18 |
| YFex.Web | used | credential records classified `Secret`, redacted `ToString` | — |
| YFex.Automation | used | secret stores sealed through YFex.Cryptography; redacting `IAiAgent` decorator later | ⚑P19 |
| YFex.Profiling | used | telemetry redaction through `PropertyRedactor`; consent presets later | ⚑P8 |
| YFex.Cryptography | used | sealed secret files for Automation | — |
| YFex.Tenancy | fits | the tenant is the controller; per-tenant keys and policy | ⚑P10 |
| YFex.Persistence | fits | `Persistence.Encryption` over envelope v2 | ⚑P13 |
| YFex.Data | fits | generated encrypted columns, blind indexes, erasure metadata | ⚑P15 |
| YFex.EventSourcing | fits | two-part event payload, crypto-shredding | ⚑P16 |
| YFex.Cqrs | fits | `.Privacy(...)`, `PrivacyStage`, server-side omission | ⚑P17 |
| YFex.Validation | fits | `x-sensitivity`/`x-category`/`x-mask` in schemas | — |
| YFex.Messaging | fits | Rpc consent queries, encryption migration | — |
| YFex.Capabilities | fits | redacting JSON for tool results, placeholder restore | ⚑P19 |
| YFex.Authorization | fits | reveal permissions, `PrivacyPermissions` catalog | — |
| YFex.Search | fits | participant for rights requests | ⚑P20 |
| YFex.Jobs | fits | retention sweeper and key destruction jobs | ⚑P21 |
| YFex.Audit | fits | consumes the privacy primitives; erasure under a legal hold decided with it | ⚑P25 |
| YFex.Actors | fits | actor subjects are data-subject keys for erasure (actors ⚑AC8) | ⚑P10 |
| YFex.Inference | fits later | bridge `YFex.Privacy.Inference` for model-assisted detection | ⚑P26 |

## Requests

None.

# 12 — Phases & acceptance

Order principle: **contract → engine → generators + Cqrs → store/server → migrate existing seams → change sources → privacy & lifecycle →
UI last**. Each phase ends with green tests, a native-AOT smoke publish with zero warnings, benchmarks for the budgets it touches, and a
entry in [log.md](log.md) (date, what was done, deviations, gotchas, test counts) — the same protocol as the
validation and logging designs.

## 1. Cross-design dependencies

| Needs | From | Used in phase | If not ready |
|---|---|---|---|
| `YFex.Diagnostics` subset: `TraceId`, `OperationId`, `TraceContext`, `OperationOutcome`, `FieldSpec`, `OperationDescriptor<T>`, `OperationDescriptorFor<T>`, capture writer (`CaptureWriter`, ⚑A3) | logging Phase 0 | 0 | implement exactly that subset as specified in logging 02 (with the ⚑A3 rename), log it in **both** implementation logs |
| `YFex.Privacy` core declarations (`DataSensitivity` 7 values, `[Sensitive]`, `IClassifiedData<T>`, `[DataSubjectKey]`) | privacy Phase 0 | 0–2 | same: implement the declaration subset as specified by privacy 02 |
| `YFex.Privacy` runtime (`Pseudonymizer`, `AesGcmEnvelope`, `IKeyVault`, `TextScrubber`) | privacy runtime phase | 6 | until then the engine **fails closed**: every value above `Internal` is written `Erased` (no clear personal data ever) |
| `YFex.Privacy.Rights` (`IPersonalDataStore`, legal holds) | privacy rights phase | 6 | purge job disabled (nothing is deleted) |
| YFex.Data adapter + `IBulkWriter` + `RowReader<T>` | YFex.Data stage 1 (in progress) | 3 | — (required) |
| YFex.Data `ITransactionParticipant` | proposal to YFex.Data (05 §2.2) | 3 | small; implemented in YFex.Data by this design's Phase 3 session with the owner's approval |
| YFex.Data stage 2 (generated row shapes, before-image dialects) | YFex.Data stage 2 | 5 | handlers call `AuditScope.Updated(before, after)` explicitly (manual, still typed and generated diffs) |
| Shared device identity (move of `IDeviceKeyStore`) | ⚑A17 | 1 / 4 | Phase 1 uses a local `IAuditDeviceKey` seam; Phase 4 switches to the shared one |

## 2. Phases

The README's Phases table splits each phase built in part on 2026-10-03: `a` = the part built, `b` = the rest.

| Phase | Scope | Loads | Acceptance |
|---|---|---|---|
| **A-P0 — Core contract** (⚑A2, ⚑A3, ⚑A20, ⚑A26, ⚑A31) | YFex core `YFex.Auditing`: ids, action/category, actor (+ `ActorContext`, `IAuditActorSource`), target, change kinds, treatments, approvals/decision, flags, durability, `ChangeWriter`, `IAuditChanges<T>`, `AuditEntityDescriptor`, `AuditDescriptor(<T>)` + `AuditDescriptorFor<T>`, `AuditScope` (API + no-op), `IAuditTrail` + `NullAuditTrail`, attributes, `CanonicalWriter`, `Hash256`, `HashChain` | README, 02, 03 §3/§7, 06 §2 | core has no new dependency; **golden canonical vectors** (≥ 30 entries incl. every value kind, NFC, decimal normalization) committed as test data; `HashChain` test vectors; with audit not installed, a generated `[AuditChanges]` hook and `IAuditTrail` calls cost 0 B and ≤ 2 ns (benchmark) |
| **A-P1a/A-P1b — Engine** (⚑A1, ⚑A13, ⚑A15, ⚑A17) | repo `YFex.Audit` (`audit.slnx`): trail, pooled scopes, encoder/decoder v1, protection pipeline (Clear/Digest/Erased/Omitted until Privacy), `AuditJournal` over `IKeyValueStore` (SQLite `synchronous=FULL`, group commit, cursors, cap/back-pressure, local retention), node chain + device signature, spill ring + crash file, actor sources, `AddYFexAudit`, `YFex.Audit.Testing` (capture, assertions, crash harness, fakes), AotSmoke, benchmarks | 02, 05, 06 §3 | 05 §9 budgets met; **crash test**: 1 000 random `kill -9` during group commit → zero lost, zero duplicated entries, node chain continuous; journal full → producers refused, nothing evicted; decoder round-trips the golden vectors; AOT zero warnings |
| **A-P2a/A-P2b — Generators + Cqrs + actor propagation** (⚑A4–⚑A8, ⚑A25, ⚑A26) | `YFex.Audit.Generator` (`[AuditChanges]` differs, `[Audit]` methods, schema tables, YFA diagnostics, shared emit file); Cqrs generator `.Audit()` / `b.Audit()` / `[Audited]` parsing + descriptor emission; `AuditStage` (LocalDispatcher + server `IHandlerInvoker` decorator), outcome mapping, denial coalescing, queued/replay linking; `AuditSchemaSnapshot`; Rpc `CallContext` actor fields + `CallContextAuditActorSource`; Web middleware `ActorContext` | 03, 04 §2, 02 §3 | generator golden + caching tests (Parse→Group→Emit, `EquatableArray`); in `Messaging.Rpc.Tests` (two hubs) an audited command produces **exactly one** server entry and none on the client; denied command audited before the error returns; offline queued + replay share the idempotency key; impersonated HTTP and RPC requests carry the real actor; existing test counts unchanged |
| **A-P3 — Store & server core** (⚑A16, ⚑A18, ⚑A19, ⚑A30 partial) | `YFex.Audit.Data` (Postgres + SQLite schema, roles, blocking triggers, RLS for readers, transactional inbox writer via `ITransactionParticipant`, `IBulkWriter` ingest, readers); `YFex.Audit.Server` (ingest RPC, node chain/signature checks, sequencer with leases, anchors, day seals + Merkle, verifier incl. projection check, gaps, queries, review queue, `AddYFexAuditServer`); `YFex.Audit.Client` shipper; `samples/YFex.Audit.Server.Host` | 05 §2/§6, 06, 07 | **tamper suite**: T1–T5 and projection tampering each detected at the right index/day; **atomicity**: business rollback → no entry, commit → entry; **offline POS simulation** (3 days, 10 000 entries, flaky network) → all sealed, zero gaps, chain verified; ingest ≥ 5 000 entries/s on a dev Postgres; RLS tests (a store admin never sees another store/tenant); SQLite passes the same store contract suite |
| **A-P4 — Migrate existing seams** (⚑A27, ⚑A28) | Rules (`RulesStage` decision/approvals, `RulePublisher`, `ApproveDecision` + device issuer, `[Obsolete]` sinks + forwarding adapters), Tenancy adapter, Jobs rename + governance facts, Hub forwarding, Rpc `Sync.*` facts, Payment event audit, Automation `AuditingStepObserver`, Security admin facts, Web credentials facts, shared device identity switch | 01 §3 | each seam: test proving the fact is audited with actor/tenant/trace; old interfaces still compile (obsolete) and forward; Rules/Rules.Admin/Jobs/Payment/Automation suites green with unchanged counts + new tests |
| **A-P5 — Change sources** (⚑A9–⚑A12) | YFex.Data stage-2 hooks + before-image per dialect; ES `EventMetadata` + audited aggregate entries (+ Marten mapping); Persistence optional; trigger mode | 04 | per-dialect before-image tests (SQLite always; Postgres ≥18 / <18, SQL Server, Oracle gated by env vars); continuation entries for 10 000-row changes in one transaction; ES metadata round trip in-house + Marten; out-of-band trigger test (DBA `UPDATE` → `OutOfBand | NeedsReview` entry, app writes not duplicated) |
| **A-P6 — Privacy & lifecycle** (⚑A21–⚑A24, ⚑A30) | treatments via YFex.Privacy (encrypt/pseudonymize/tokenize/scrub), reveal + permissions, meta-audit, `IPersonalDataStore` participant, retention classes + purge + tombstones, legal holds, WORM export (`.yaudit`), partial exports with proofs, `yfex-audit` CLI, witness seam, signing key rotation | 06 §8–§10, 07 §8–§9, 08 | **erasure test**: subject key shredded → values read "erased", chain verifies; **hold test**: purge refused while a hold exists; **purge test**: tombstone written, the next day's genesis verifies; export verified by the AOT CLI on a machine without the database; reveal and every query produce access entries |
| **A-P7 — UI (last)** (⚑A29) | `EntityHistoryViewModel`, review queue VM, explorer VM (YFex.Audit.Client); `YEntityHistory` in YFex.UI (Avalonia gallery page; Blazor via conversion); optional LoggY audit module | 09 | gallery page renders §2 of 09 from a sample server; unsaved overlay from State.History; badges for every status; localized labels; no per-page code beyond binding the target |

### What each session loads

| Session | Read | Skip |
|---|---|---|
| A-P0 | README, 02, 03 §3/§7, 06 §2, logging 02 §1–§5, privacy 02 | 07–11 |
| A-P1a, A-P1b | README, 02, 05, 06 §3, 10 §1 | 07–09, 11 |
| A-P2a, A-P2b | README, 02 §3, 03, 04 §2, logging 04 §2–§3, validation 09 (Cqrs pipeline), 11 §2–§6 | 06–08 |
| A-P3 | README, 05 §2/§6, 06, 07, YFex.Data `DATA-ACCESS-AND-BULK-WRITE.md`, `ROW-LEVEL-SECURITY.md` | 04, 09 |
| A-P4 | README, 01, 03 §6–§7, 11 §4–§7 | 06–08 |
| A-P5 | README, 04, event-sourcing-design.md | 06–09 |
| A-P6 | README, 06 §8–§10, 07 §8–§9, 08, privacy README + 05 + 07 | 03–04 |
| A-P7 | README, 07 §6–§7, 09, YFex.UI CLAUDE.md | 04–06 |

## 3. Open questions for the user

1. **⚑ decisions** A1–A31 in [decisions.md](decisions.md).
2. **Pilot.** Library-first like logging (samples + test suites), or is there a first app (Farma POS? fiscal emission?) to validate Phases 2–3?
3. **Retention periods per category.** Fiscal ≥ 5 years (+ margin) is known. Which other categories do your apps need, and for how long
   (cash, payments, controlled substances / SNGPC records, labor, security)? They become the default `[AuditCategories]` in the samples.
4. **Chain day = UTC day.** Acceptable, with reports filtered by local time (pitfall 2.22)? Alternative: tenant-local day chains (more complex
   for multi-region tenants).
5. **Anchor signing keys.** Software keys wrapped by the YFex.Privacy root key now, HSM/cloud KMS later through the seam — acceptable?
6. **External witness.** Do you want the daily tenant witness (e-mail/webhook) in the first release? RFC 3161 timestamping would need the
   `System.Security.Cryptography.Pkcs` package — approve now, later, or never?
7. **Access audit.** Do your apps need audit of **reads** at launch (patient/prescription data in Farma, customer profiles)? Should cache
   reads on devices be audited too (03 §5)?
8. **User impersonation** ("support acts as user", RFC 8693 `act` claim) — add it to YFex.Web as an explicit, audited feature?
9. **POS defaults.** Journal cap 256 MiB, local retention 30 days, refuse actions when the journal is full — acceptable for your terminals?
10. **YFex.Data stage 2 timing.** Until it lands, handlers call `AuditScope.Updated(before, after)` explicitly. OK, or should audit Phase 5 wait?
11. **Postgres version.** Require Postgres 18 (`RETURNING OLD`) for servers, or keep the lock-and-read path for older versions?
12. **Auditor formats.** Are CSV + JSONL + the signed `.yaudit` package enough? A PDF report would need a package (approval).
13. **AI agents.** Should every AI tool call that changes business data be `NeedsReview` by default?
14. **Actor names.** Resolving names at read time shows a person's *current* name. Is that acceptable, or do you want an encrypted
    name snapshot per entry (erasable through the subject key)?

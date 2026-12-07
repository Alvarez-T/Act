# 13 — Overview: why, model, projects, constraints

The first sections of the design (moved here from the README when it took the yfex-doc-format layout).

## 1. How to read this design

- **No 3rd-party package** is added without explicit approval. The design uses only the BCL (`SHA256`, `ECDsa` P-256, `AesGcm`
  through YFex.Privacy, `Guid.CreateVersion7`, `RandomNumberGenerator`).
- **Audience:** the user first, then the AI sessions that will implement it. Read the README, then only the files your phase
  needs (see [12-phases-and-acceptance.md](12-phases-and-acceptance.md)).
- **Normative vs sketch:** type names, member names and signatures in code blocks are **normative** unless the block is marked
  `// (sketch)`. Comments inside code explain *how it works*. Keep them (adapted) as XML docs when implementing.
- **Origin:** user decision L20 of the logging design (2026-10-01): audit is **not** part of YFex.Logging. This design
  supersedes sections 1–5 of [../logging/07-audit-privacy-compliance.md](../logging/07-audit-privacy-compliance.md) and the
  "Audit" phase (5) of the logging plan.
- **Parallel designs it aligns with (does not duplicate):** [YFex.Privacy](../privacy/README.md) (sensitivity, pseudonyms, subject
  keys, crypto-shredding, rights, legal holds) and the YFex.Data adapter + `IBulkWriter`
  (`C:\Dev\YFex\YFex.Data\docs\DATA-ACCESS-AND-BULK-WRITE.md`).

## 2. Why this exists

The ecosystem has **nine unrelated audit-like seams** and no audit trail (full inventory:
[01-current-state-and-inventory.md](01-current-state-and-inventory.md)):

- `IDecisionAuditSink` (Cqrs), `IRuleAuditSink` (Rules.Admin), `ITenantImpersonationAuditor` (Tenancy), Jobs `IJobStore.AppendAuditAsync`
  + Hub `HubAuditEntry`, Automation `IRunStore`, Compensation `ICommandJournal`, Rpc `ISyncFailureLog`, Orchestration `IDeadLetterSink`,
  Payment `PaymentStatusChanged`. Each one has its own shape, none is tamper-evident, most default to a **no-op**, and two of them
  pass `object` (boxing, no typed capture).
- Nobody can answer **"who changed the price of this product from 10 to 12, when, from which device, approved by whom?"**
- Impersonation is recorded once per HTTP request, but the commands executed during it do not know a **real actor** existed.
  Over RPC (`CallContext`) impersonation does not exist at all.
- Offline POS terminals need a fiscal/financial audit trail **even with diagnostics off**, and the only local durable queue
  (`IDurableQueue<T>`) deletes on dequeue, expires by TTL and runs SQLite with `synchronous=NORMAL`.

Goal: **one library that proves who did what, to which data, under which tenant, with which approval, and whether it was
allowed, that never loses an entry, detects any later modification, keeps entries for as long as the law requires, and still
lets a data subject's personal data disappear.** Developers do almost nothing: they mark an aggregate's commands as audited in the
configuration they already write, put `[AuditChanges]` once on an entity type, and every other fact (actor, tenant, trace,
approvals, rule decisions, field-level before/after) is captured automatically.

## 3. Audit is not logging (logging decision L20)

| | YFex.Logging (diagnostics) | YFex.Audit |
|---|---|---|
| Question | What did the system do, and why did it fail? | Who did what to which data, when, under which tenant, was it allowed, who approved it? |
| Readers | developers (LoggY, OTLP) | tenant admins, auditors, fiscal inspection, support, data subjects (inside the **business app**) |
| Loss | allowed under pressure (counted) | **never**: transactional or write-through, ack-based shipping, blocks instead of dropping |
| Sampling | yes (tail-based) | **never** |
| Mutability | deleted by retention | insert-only, **tamper-evident** (hash chains, signed anchors), retention by law |
| Volume | high | ~1000× smaller, so a per-entry durable journal is affordable |
| Content | technical telemetry | business facts and entity before/after diffs |
| Must work without the other | yes | **yes**: an offline POS keeps audit with diagnostics disabled |

**Shared core contracts** (YFex core, so neither library references the other): `TraceContext`/`TraceId`/`OperationId`,
`OperationOutcome`, `OperationDescriptor<T>` and its generated capture, `DataSensitivity` + YFex.Privacy classification. When
YFex.Logging is installed, each audit entry also becomes a **mark** in its trace (`audited #4f1c…`) and each audit view links to the
trace. Neither needs the other.

## 4. The mental model — declare once, scope per operation, seal on the server

```
     DECLARE (compile time)                    CAPTURE (per operation, any node)            SEAL & PROVE (server)
 ┌──────────────────────────────────┐   ┌──────────────────────────────────────┐   ┌─────────────────────────────────────────┐
 │ .Audit(a => …) in the aggregate  │   │ AuditScope (ambient, pooled)         │   │ inbox (insert-only, idempotent by id)   │
 │   configuration  / [Audited]     │──▶│  actor · real actor · tenant · trace │   │   ▼ sequencer (1 writer per chain)      │
 │ [AuditChanges] on entity types   │   │  targets · field before/after        │──▶│ chain per (tenant, retention class, day)│
 │ [Audit] partial methods (manual) │   │  reason · approvals · rule decision  │   │ signed anchors · day seal (Merkle root) │
 │ AuditSchema.verified.txt snapshot│   │  → canonical bytes (encode once)     │   │ verify · gaps · query · export · purge  │
 └──────────────────────────────────┘   │  → same DB transaction  (server)     │   └─────────────────────────────────────────┘
        generators reuse the logging    │  → durable local journal (device)    │        readers: entity history panel,
        operation descriptors + capture │     node chain + device signature    │        audit explorer, auditor export,
                                        └──────────────────────────────────────┘        offline verifier CLI
```

**Principle A — an audit entry is committed with the change it describes, or the action does not happen.** On a server the
entry is inserted **in the same database transaction** as the business change (transactional inbox). Where no shared transaction
exists, the entry is made durable **before** the result returns, and irreversible external actions write a durable **intent**
first (two-phase). Audit is never "best effort after the fact".

**Principle B — capture is declared on types and configurations, never per member.** Commands reuse the operation descriptor and
capture the logging generators already emit. Entities get generated, reflection-free field diffs from `[AuditChanges]` on the
type. Sensitivity comes from the value-object types through YFex.Privacy. A committed `AuditSchema.verified.txt` snapshot shows the
reviewer exactly what is audited and how each field is protected.

**Principle C — encode once, hash the bytes, never the JSON.** Each entry is encoded once into a canonical binary form. Those
bytes are what the node journals, ships, the server stores, the chain hashes and the auditor's offline verifier re-hashes. JSON
columns are projections for querying, checked against the bytes during verification.

**Principle D — nodes record, the server seals.** Devices keep their own chain (per node, signed with the device key) so gaps and
edits in transit are detectable. The legal chain is built **asynchronously by a single sequencer per chain** on the server, so business
transactions never contend on a "previous hash" lock.

**Principle E — erasure destroys keys, retention drops whole chains.** Personal fields are encrypted with YFex.Privacy subject keys
(crypto-shredding keeps chains valid). Chains are partitioned by **retention class**, so purging old entries deletes complete chains
and leaves a signed tombstone instead of breaking continuity.

**Principle F — reading the audit is itself audited.** Every query, reveal and export of audit data produces an access entry.

## 5. Projects

⚑A1: new sibling repo `C:\Dev\YFex\YFex.Audit`, `audit.slnx`, like Logging/Privacy/Tenancy/Jobs. ⚑A2 changed the core part:
the contract is the leaf assembly `YFex.Audit.Public`, so every "YFex core `YFex.Auditing`" below means `YFex.Audit.Public`.

```
YFex/src/YFex/Auditing/            (YFex core, ⚑A2) DECLARATION + PROBE CONTRACT ONLY (~25 small types, 02 §8):
                                    AuditEntryId, AuditAction, AuditCategory, AuditActor(+Kind, ActorRelation), AuditTarget, ChangeKind,
                                    ChangeWriter, IAuditChanges<TSelf>, AuditEntityDescriptor, AuditDescriptor(<T>), AuditDescriptorFor<T>,
                                    AuditScope (ambient), AuditChanges, IAuditTrail, AuditDurability, AuditApproval, AuditDecision,
                                    ActorContext, IAuditActorSource, CanonicalWriter, Hash256, HashChain (⚑A31), attributes
                                    ([Audited], [AuditChanges], [AuditEntity], [NotAudited], [Audit], [AuditName], [AuditCategories])
YFex.Audit/src/
  YFex.Audit                  engine: scope runtime, canonical encoder/decoder, local journal (IKeyValueStore, group commit), node chain
                              + device signatures, durability policies, actor sources, shipper (client side), two-phase intents,
                              adapters for existing seams, AddYFexAudit           (→ YFex core, YFex.Tenancy, YFex.Persistence, YFex.Privacy)
  YFex.Audit.Generator        netstandard2.0: [AuditChanges] differs, [Audit] partial methods, AuditSchema snapshot data, YFA0001–YFA0099;
                              shared emit file linked into the Cqrs, Data and EventSourcing generators (04 §2)
  YFex.Audit.Data             SQL store over YFex.Data: Postgres/SQLite schema + migrations, insert-only roles, transactional inbox writer,
                              IBulkWriter ingest, RowReader<T> read models, optional trigger mode (04 §4)   (→ Audit, YFex.Data)
  YFex.Audit.Server           ingest (RPC messages), sequencer, anchors + day seals, verifier, gap detection, queries (AuditQueries),
                              export + WORM targets, retention/purge jobs, legal holds, IPersonalDataStore participant, meta-audit
                              (→ Audit, Audit.Data, Cqrs, Messaging.Rpc, YFex.Jobs, YFex.Authorization, YFex.Privacy.Rights)
  YFex.Audit.Client           RPC shipping transport, local (offline) query, EntityHistoryViewModel + review queue VM (→ Audit, Messaging.Rpc, YFex.Mvvm)
  YFex.Audit.EventSourcing    optional: Marten sealed-stream store (⚑A19), ES aggregate change source helpers   (→ Audit, YFex.EventSourcing)
  YFex.Audit.Testing          AuditCapture + assertions, AuditSchemaSnapshot.Verify, tamper/crash harnesses, store contract suite, fake clock/keys
  tools/YFex.Audit.Cli        `yfex-audit verify | inspect | prove` over an export package, no database, no app assemblies (⚑A30)
  samples/YFex.Audit.AotSmoke · samples/YFex.Audit.Server.Host · benchmarks/YFex.Audit.Benchmarks · tests/*
YFex.UI (Avalonia first, Blazor by conversion): YEntityHistory control (09 §3), UI phase last
```

Thin integrations live **inside the owning libraries** and reference **only YFex core** (`YFex.Auditing` + `YFex.Diagnostics`):
the Cqrs `AuditStage` and generator parsing of `.Audit()`, the Rules decision/approval facts, the Messaging.Rpc actor source and
sync-failure facts, the YFex.Data stage-2 write hooks, the EventSourcing metadata, the Tenancy/Web impersonation propagation. The app's
composition root references `YFex.Audit` and calls `AddYFexAudit(...)`.

**Dependency layers**

```
Layer 0   : YFex core — YFex.Auditing contract (no dependencies), next to YFex.Diagnostics (logging) and YFex.Privacy (declarations)
Layer 1+  : Cqrs, Rules, Messaging.Rpc, Data, EventSourcing, Tenancy, Jobs, Payment, Automation … → core probes only
Engine    : YFex.Audit (→ core, Tenancy, Persistence, YFex.Privacy) — must NOT reference Cqrs/Data/Logging/UI (they call it through core)
Store     : YFex.Audit.Data (→ Audit, YFex.Data)
Server    : YFex.Audit.Server (→ Audit, Audit.Data, Cqrs, Messaging.Rpc, Jobs, Authorization, Privacy.Rights)
Client    : YFex.Audit.Client (→ Audit, Messaging.Rpc, Mvvm)       UI: YFex.UI controls (→ Audit.Client view models)
No cycle  : Privacy.Rights audits its own actions through core IAuditTrail; Audit.Server references Privacy.Rights, not the reverse
```

## 6. Hard constraints (apply to every file)

1. **AOT & trimming:** `IsAotCompatible=true`, trim analyzers on, `TreatWarningsAsErrors`. No reflection, no `Expression`, no `dynamic`,
   no `Enum.ToString()` on hot paths (generated name tables). JSON only through source-generated contexts. Generators use
   `ForAttributeWithMetadataName`, `EquatableArray<T>`, and the Parse → Group → Emit pipeline shape.
2. **Zero allocation on hot paths:** a non-audited message pays **nothing** (the stage is not installed). `[AuditChanges]` diffs write into a
   pooled buffer through the `ChangeWriter` ref struct, values through `IRawValue<T>`/`RawValue` (no boxing), generic constrained calls,
   no closures, no params arrays, no LINQ (own loops/iterators). Allocation budget per audited operation: **one** pooled scope (returned), and the
   unavoidable `byte[]` handed to `IKeyValueStore.SetAsync` or the ADO.NET parameter on the durable write (documented in 05 §9).
3. **`[Union]` + `IUnion` tagged structs** (pattern of `YFex.Cqrs/Result.cs`) on hot paths. The native `union` keyword only on cold paths
   (server read models, verification reports).
4. **Domain-agnostic base types.** The library owns closed sets it controls (actor kinds, change kinds, durability, verification status). It does
   **not** know Sale, NF-e, Money, stores or fiscal law. Actions, categories, retention classes, entity names and permissions are **app-declared**.
   Business names appear only in docs, tests and samples.
5. **Own types first** (`AuditEntryId`, `AuditTarget`, `ChangeWriter`, `AuditJournal`), BCL where it is the standard (`SHA256`, `ECDsa`,
   `Guid.CreateVersion7`). **BCL cryptography only.** No NuGet package without the user's approval.
6. **No per-member boilerplate.** `[AuditChanges]` goes on the type, actions in the aggregate configuration, sensitivity on value-object types
   (YFex.Privacy). Members are included by convention and reviewed in `AuditSchema.verified.txt`. `[NotAudited]` is the rare exception.
7. **Fail closed.** Unknown sensitivity → treated as personal. A missing subject key → value unreadable, never "returned in clear".
   A durable write that cannot happen → the action is refused when that is still possible (05 §5).
8. **Explicit names, no abbreviations.** `Id` is the only accepted short suffix, as in the existing `TraceId`/`OperationId`/`StreamId`;
   never `Aud`, `Op`, `Chg`, `Ctx`.
9. **net11 preview, `LangVersion=preview`.** `YFex.System` shadows `System`: generated code always uses `global::` qualified names.


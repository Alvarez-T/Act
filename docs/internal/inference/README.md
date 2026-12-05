# YFex.Inference — Design

> Status: proposed 2026-11-18 · prefix ⚑IF1–IF43 · open 43 · next user
> Kind: infrastructure library · Repos: none yet (working name YFex.Inference, ⚑IF1) · Origin: 2026-11-18, decision-model research for Search ([search 05](../search-capabilities/05-decision-models.md), ⚑SK45–SK54)

## Now

- waiting on user: ⚑IF1–IF22 (integration and placement, answer first)
- waiting on user: ⚑IF23–IF43 (internals)
- next: IF-P0 — spike that confirms or changes ⚑IF25, ⚑IF29, ⚑IF30
- todo: register prefix IF once the prefix registry exists

## Goal

Several libraries need the same small thing from AI: a text or JSON *state* and a **closed question** (yes/no, one of these
options, a score on these levels, or spans such as names / health terms) in, **probabilities** out, not prose. One
provider-neutral contract with three kinds of provider: **rules only** (always present, deterministic), **local** (in-process
ONNX) and **remote** (decision APIs, a self-hosted model server, a chat agent as the last fallback). It **abstains** when
nothing may or can answer, so every consumer works without a model. A judgment is **evidence**: YFex.Rules and the app decide.
Full summary and sketch: 02 §1.
Not: text generation or agents (YFex.Automation, ⚑IF23); verdicts (YFex.Rules, ⚑IF11, ⚑IF33); deciding alone about a person or profiling people (⚑IF31).

## Files

| File | Answers |
|---|---|
| [01-use-cases.md](01-use-cases.md) | PDV / ERP scenarios by area (deterministic part, question, what the user sees, ⚑), UI/UX patterns, feedback loop, what it simplifies, where not to use it |
| [02-summary-packages-platforms.md](02-summary-packages-platforms.md) | the full summary with a code sketch, package map, per-OS differences, mirror rows recorded in other plans |
| [decisions.md](decisions.md) | every ⚑IF decision |
| [log.md](log.md) | what was written or built, when |

## Phases

| Phase | State | Needs | Builds | Done when |
|---|---|---|---|---|
| IF-P0 | planned | — | Spike: ONNX Runtime + tokenizer in a Native AOT app (Windows, Linux via `linuxKit`); one decision model and one span model (GLiNER-class multi) on a PT-BR set of 300 items; latency and RAM on the reference desktop | numbers recorded; ⚑IF25, ⚑IF29, ⚑IF30 confirmed or changed |
| IF-P1 | planned | — | Contracts + engine: `.Public`, router, abstain, deadlines, cache, probes, rules-only judges, `.Http` (`state + questions`), guard seam | a consumer works with rules only and with a fake remote; zero AOT warnings |
| IF-P2 | planned | — | Local: `.Onnx` (judgments, spans, embeddings), verified model files | a local judgment within the purpose deadline on the reference desktop |
| IF-P3 | planned | — | Bridges: `YFex.Privacy.Inference`, DataMining worm, Automation trigger, `.ChatModels`; Search in SK-P8 | [search 05](../search-capabilities/05-decision-models.md) §5.1, §5.2, §5.4 run end to end with and without a model |

## Ecosystem fit

Every library in the [infrastructure map](../../agent/infrastructure-map.md); outcomes per [ecosystem-fit §1](../../agent/rules/ecosystem-fit.md).
When the relation needs more than the fixed outcome word (consumer, indirectly, deliberately, not now), the Role cell starts with it.

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex core (`src/YFex`) | used | `IExtractable<T>` (deterministic span finding the rules provider wraps), `Hash256` for model files, `[Union]`; no new core types (contracts stay in `.Public` until a second boundary must name them) | ⚑IF24 |
| core `Diagnostics` | used | probes: latency per provider, abstain rate, deadline misses, acceptance of suggestions; no raw text | ⚑IF32 |
| core `Localization` | not used | questions are instructions to a model, not user-facing text; option *labels* shown to users come from the consumer's catalog | — |
| core `Consent` | not used | processing is justified by Privacy purposes, not consent levels; `InferencePurpose` maps to them | ⚑IF4 |
| YFex.Persistence | used | session cache of judgments, stored embedding vectors | ⚑IF15 |
| YFex.Data | fits later | consumer now: DataMining lives in its repo; fits later: vector columns for record search | ⚑IF6 |
| YFex.Data.Placement / Tenancy.Registry (design) | not used | placement of tenants | — |
| YFex.Backup | not used | caches are rebuildable; model files belong to the install | — |
| YFex.Tenancy | used | per-scope policy: which providers, remote allowed or not, thresholds | ⚑IF16 |
| YFex.CustomLogic | fits | a tenant-specific rules judge | ⚑IF16 |
| YFex.Validation | not used | checks stay deterministic; a plausibility score would be a Rules warning | ⚑IF11 |
| YFex.Rules | lacks a judgment fact source | fits; whether it lacks the feature is still a question: a judgment probability as a fact a rule reads (e.g. `p(fraud) ≥ 0.9 → NeedsApproval`); the verdict stays in Rules | ⚑IF11, ⚑D39 |
| YFex.Expressions | not used | no formula concern | — |
| YFex.Studio (design, was YFex.Composer) | fits later | end-user screens could add a yes/no or choice question to a step | ⚑IF22 |
| YFex.Xml | not used | — | — |
| YFex.Cqrs | not used | not now: a judgment is not a command; an "ask" query may wrap it in the app | — |
| YFex.Messaging | fits later | handhelds asking a site-broker-hosted model over RPC | ⚑IF18 |
| YFex.State / NavigatR / Mvvm | not used | consumers' view models hold suggestions | — |
| YFex.UI | lacks a suggestion control | fits: one suggestion control (chip with confidence, ghost default, paste preview) bound to a passive shape in `YFex.UI.Public`; UI never references Inference | ⚑IF35, ⚑UI116 |
| YFex.Authentication | not used | — | — |
| YFex.Authorization | not used | who may change inference policy is ordinary settings permission | — |
| YFex.Licensing | fits later | model-backed features as a licensed module, through the Authorization availability hook | ⚑IF22 |
| YFex.Capabilities | used | through Search: help intent ("como faço sangria?") and settings search reach capabilities through Search's signals; no Capabilities change | ⚑IF43 |
| YFex.Search | used | consumer: intent boost, rerank, catalog embeddings through `YFex.Search.Inference`; help intent and settings search for Capabilities | ⚑IF5, ⚑IF43, ⚑SK45 |
| YFex.Files (design) | used | consumer: catalogue inbound partner CSVs before import (same column profiler as DataMining) | ⚑IF9 |
| YFex.Web | used | remote providers: per-scope endpoints and credentials, typed HTTP clients | ⚑IF13 |
| YFex.Cryptography | used | SHA-256 / `Hash256` verification of model files before load | ⚑IF17 |
| YFex.Privacy | lacks span merge in `TextScrubber` | consumer **and** used; consumer: names, health terms, addresses in free text; data-subject search in free text; used: remote-input guard from `AiDataPolicy` / `PseudonymizationSession` (⚑P19, not built); `TextScrubber` must accept extra spans | ⚑IF3, ⚑IF4, ⚑IF6, ⚑IF41, ⚑P26–P29 |
| YFex.Logging | used | consumer, not on the hot path: redaction stays deterministic; a later Jobs pass samples logs for leaks; Alerts (design) groups exceptions and incidents | ⚑IF19, ⚑IF42, ⚑L22, ⚑L23 |
| YFex.Actors | used | indirectly: an action taken on a judgment carries an agent/system origin through the executing pipeline | ⚑IF12 |
| YFex.Audit | lacks a model-involvement part | used indirectly: the executing pipeline records model id, version and probabilities (LGPD art. 20 review of automated decisions) | ⚑IF12, ⚑A32 |
| YFex.Time | used | `TimeProvider` for cache TTL and deadlines | — |
| YFex.Networking | not used | — | — |
| YFex.Installations | fits | model files inside signed bundles to sites | ⚑IF17 |
| YFex.Offline | fits later | rules only offline on handhelds; local models keep working on desktops | ⚑IF18 |
| YFex.Resilience | used | per-provider per-attempt timeout; no retries on interactive paths, retries for batch | ⚑IF14 |
| YFex.Orchestration | not used | a judgment is one step | — |
| YFex.EventSourcing | not used | — | — |
| YFex.Jobs | used | by consumers: batch cataloguing, log leak sampling, re-embedding after a model change | ⚑IF21 |
| YFex.Cluster / Provisioning (design) | not used | per-process providers | — |
| YFex.Hosting (design) | fits later | one host per machine may host a shared local model for its modules and site terminals | ⚑IF18 |
| YFex.Installer (design) | fits | installs and updates model files (hundreds of MB); the library never downloads at run time | ⚑IF17 |
| YFex.Notifications | used | consumer (inbound): triage of inbound replies and messages (queue, urgency) in an app inbound handler; Notifications stays the transport | ⚑IF36, ⚑N30 |
| YFex.Automation | used | consumer **and** provider: `AiDecisionTrigger` on `IJudge`; `IAiAgent` becomes the chat fallback provider | ⚑IF7, ⚑IF27 |
| YFex.System | not used | — | — |
| YFex.Profiling | not used | deliberately: no profiling of people by models (Microsoft's terms exclude it; LGPD risk) | ⚑IF31 |
| YFex.Security | fits later | screening text sent to AI agents (prompt injection), as a yes/no judgment | ⚑IF10 |
| YFex.Devices | not used | — | — |
| YFex Forms (design) | used | consumer: paste / AI fill: `IExtractable<T>` per field first, then spans for names and addresses; the user confirms (⚑FM23); suggested defaults and duplicate warnings | ⚑IF8, ⚑IF35, ⚑IF40, ⚑FM51, ⚑FM52 |
| Domain: YFex.Fiscal, YFex.Finance, YFex.Farma | used | consumers: NCM/CFOP suggestions, bank reconciliation and chart of accounts, supplier item matching, prescriptions; options are their tables, purposes are theirs | ⚑IF39 |
| YFex.DataMining (in YFex.Data) | used | consumer: column semantics as a choice over the project's declared types, from local profiles (shapes, hit ratios) | ⚑IF6 |
| YFex.Brain | fits later | master-data enrichment through the Privacy session | ⚑IF22 |
| `Microsoft.ML.OnnxRuntime`, `Microsoft.ML.Tokenizers` (MIT, outside) | used | in `.Onnx` only | ⚑IF25 |
| `Microsoft.Extensions.AI.Abstractions` (MIT, outside, already used by DataMining) | used | in `.ChatModels` only | ⚑IF20 |
| model weights (outside) | used | licence rules per ⚑IF30 | ⚑IF30 |
| LLamaSharp (in-process llama.cpp, outside) | not used | considered and rejected: native, large, AOT unknown; run GGUF models in an out-of-process server through `.Http` instead | ⚑IF25 |

## Requests

| ⚑ | Owner | Owner ⚑ | Change | Breaking | Needed by |
|---|---|---|---|---|---|
| ⚑IF3 | YFex.Privacy | ⚑P26 | `TextScrubber` accepts spans found elsewhere (merge, deterministic wins on overlap); `PrivacyLabels` for person name, health condition, address | no | IF-P3 |
| ⚑IF4 | YFex.Privacy | ⚑P27 | build `AiDataPolicy` + `PseudonymizationSession` (⚑P19) so remote providers have a guard | no (already designed) | IF-P1 (remote) |
| ⚑IF41 | YFex.Privacy | ⚑P28 | rights tooling (07) uses the span finder to find a subject in free-text columns, as candidates | no (already designed) | later |
| ⚑IF6 | YFex.Privacy | ⚑P29 | `SemanticClassificationMap` ([privacy 03 §5.3](../privacy/03-generator-analyzers-and-inventory.md)) fed by DataMining evidence | no (already designed) | IF-P3 |
| ⚑IF6 | YFex.Data (DataMining) | — | `ColumnProfiler` (shapes, `IExtractable<T>` hit ratios) and a typed worm replacing the free-text `AiSemanticWorm` | no (skeleton) | IF-P3 |
| ⚑IF7 | YFex.Automation | — | `AiDecisionTrigger` over `IJudge` with a threshold; `IAiAgent` adapter as a provider | yes (the trigger constructor; no callers outside tests) | IF-P3 |
| ⚑IF11 | YFex.Rules | ⚑D39 | a fact source that reads a judgment probability (optional) | no | later |
| ⚑IF5 | YFex.Search | ⚑SK45–SK53 | `YFex.Search.Inference` bridge | no | SK-P8 |
| ⚑IF17 | YFex.Installer (design) | installer IN9 | model files as install payload with hash | no (owner is a design only) | IF-P2 |
| ⚑IF17 | YFex.Installations | ⚑I45 | model files inside signed site bundles (a bundle kind) | no | IF-P2 |
| ⚑IF17 | YFex.Cryptography | ⚑K20 | none: built `Hashing.Sha256Async(Stream)` verifies model files | no | IF-P2 |
| ⚑IF35 | YFex.UI | ⚑UI116 | suggestion control + passive `FieldSuggestion` shape in `YFex.UI.Public` | no | IF-P3 |
| ⚑IF36 | YFex.Notifications | ⚑N30 | none in the engine; an inbound-handler pattern for triage, documented | no | later |
| ⚑IF19, ⚑IF42 | YFex.Logging | ⚑L22, ⚑L23 | Jobs pass for leak sampling; Alerts groups exceptions with a choice over known issues | no (design) | later |
| ⚑IF12 | YFex.Audit | ⚑A32 | an optional model-involvement part on audit entries (model id, version, probabilities) | no | IF-P3 |
| ⚑IF18 | YFex.Offline / YFex.Hosting (design) | ⚑O33, ⚑H23 | a host module serving a local model to site terminals | no (design) | later |
| ⚑IF8, ⚑IF35, ⚑IF40 | YFex Forms (design) | ⚑FM51, ⚑FM52 | paste/AI fill through Inference; suggested defaults; duplicate warning | no (owner is a design only) | IF-P3 |
| ⚑IF9 | YFex.Files (design) | ⚑F23 | inbound file cataloguing step in Exchange | no (owner is a design only) | later |
| ⚑IF22 | YFex.Studio (design, was YFex.Composer) | studio C6 | a composed step that asks a user-defined question | no (owner is a design only) | later |

# Jobs — Design

> Status: building 2026-06-17 · prefix ⚑J1–J72 · open 13 · next J-P3c
> Kind: infrastructure (Hub server, Worker and CLI: app/tool) · Repos: YFex.Jobs · Origin: 2026-06-17, the user asked for an embedded AOT job scheduler with an optional governance Hub

## Now

- next: J-P3c — Redis `IJobStore` with `SET NX` claim and lease
- waiting on user: ⚑J1, ⚑J10, ⚑J45–J48, ⚑J50–J53, ⚑J60, ⚑J72
- blocked: JT-P2b by ⚑RA9 (authorization-consolidation)
- blocked: J-P10 by ⚑J1
- blocked: JH-P1 by ⚑J51
- incoming: ⚑J66 ← ⚑T18
- todo: incoming request from filters ⚑FL102 (core local time to instant replaces `TimeZoneResolver.ResolveWallClockUtc`) once it is decided

## Goal

YFex.Jobs is the embedded, source-generated, AOT-safe job scheduler: a developer decorates a method and it runs on a
schedule with no external service (Product A, engine). Templates let admins create and configure jobs at run time
within limits the developer sets (Product D). An optional Hub governs many processes across machines (Product B), with
a per-host Worker that launches and watches processes (Product C). The engine never references the Hub; every Hub
need is a seam the engine ships with a local no-op.
Not: a workflow engine (long flows and sagas: YFex.Orchestration), a message bus, or an admin UI (YFex.UI or the app).

## Files

| File | Answers |
|---|---|
| [01-engine.md](01-engine.md) | principles, authoring shapes, generator, scheduling, pipeline, retries, store, CLI, Hub seams, risks, unions |
| [02-extensions.md](02-extensions.md) | triggers, runtime, conditions with Validation and Rules, system jobs, storage, control API, configuration layers |
| [03-ecosystem-integration.md](03-ecosystem-integration.md) | phases 6–10 content and acceptance; what every library expects from Jobs |
| [04-templates.md](04-templates.md) | Templates packages, engine prerequisites, scope vs placement, templates and instances, permissions |
| [05-templates-surface.md](05-templates-surface.md) | run-as, secrets, history and notifications, command templates, user surface, capabilities, D phases |
| [06-hub.md](06-hub.md) | the Hub: topology, transport, enrollment, policy engine, liveness, launch, persistence, read API |
| [07-hub-worker.md](07-hub-worker.md) | the Worker: lifecycle, manifests, launch, kill, liveness, orphan re-adoption, CLI |
| [decisions.md](decisions.md) | every ⚑J decision |
| [log.md](log.md) | what was built and pushed, when, commits, tests |
| [log-archive.md](log-archive.md) | the build records of phases 6–8 and the Templates phases |

## Phases

| Phase | State | Needs | Builds | Done when |
|---|---|---|---|---|
| J-P0 | pushed 2026-06-17 | — | `YFex.Jobs.Abstractions`: `JobDescriptor`, `IExecutionPolicy` + `PolicyDecision`, `IJobStore`, `JobContext`, attributes, enums (01 §13) | the contracts compile |
| J-P1 | pushed 2026-06-17 | J-P0 | source generator (`[Job]`, `[MultiJobs]`, factories, installer) + in-memory engine with `OpenPolicy` | standalone scheduling works end to end in memory |
| J-P2 | pushed 2026-06-17 | J-P1 | IANA zones and DST policy, calendars, retries and dead-letter, schedule override with its record | DST tests pass with a fake clock |
| J-P3a | pushed 2026-06-17 | J-P2 | `YFex.Jobs.Persistence.EntityFrameworkCore` (`JobsDbContext`) | rows survive a restart on EF Core |
| J-P3b | dropped 2026-11-03 | J-P3a | Dapper `IJobStore` (replaced by the YFex.Data store in J-P9, ⚑J62) | — |
| J-P3c | planned | J-P3a | Redis `IJobStore`: `SET NX` claim, lease, clustering per 01 §9.1 | two processes on one Redis never run the same fire twice |
| J-P4a | pushed 2026-06-17 | J-P3a | `yfexjobs` CLI (`run`, `list`, `status`, `override` stubs), `IJobObserver` + `NoopJobObserver` | the CLI and observer build |
| J-P4b | planned | J-P4a, J-P6 | CLI over `IJobControl` (and `catalog --out`), AOT publish gate in CI, generator cache tests, EF migrations for the phase 6–DP columns | the CLI fires and overrides a running host's jobs; CI fails on an AOT warning; identical recompiles do not re-emit |
| J-P5a | pushed 2026-06-17 | J-P4a | Hub seam: `ReportingPolicy` in core, `YFex.Jobs.Hub.Client` with a `HubPolicy` skeleton and `HubContractMapper` | the engine runs unchanged with and without `Hub.Client` |
| J-P5b | planned | J-P5a, JH-P1 | live `HubPolicy` over the Hub transport: permission round trip, per-job fail open or closed, control stream for push-stop | a gated job waits for the Hub's decision; a stop pushed by the Hub cancels it |
| J-P6 | pushed 2026-11-17 | J-P5a | host-ready core: fire now, wake-up, coalescing, no overlap, timeout, outcomes, network and placement conditions, KeyValue store, priority queue, AOT smoke, `IJobControl`, configuration layers S1–S4 (03 §1) | 03 §1 acceptance 6 |
| J-P7 | pushed 2026-11-17 | J-P6 | operations: signals, lifecycle triggers, missed runs, jitter, windows, trusted time, `IJobCondition` + `YFex.Jobs.Rules`, meters, audit sink, late flag, summary, history sampling | 03 §1 acceptance 7 |
| J-P8a | pushed 2026-11-17 | J-P7 | system-job engine: ownership, code bounds on YFex.Validation, change policy, per-scope fan-out, definition sets | 03 §1 acceptance 8 |
| J-P8b | pushed 2026-11-17 | J-P8a | engine prerequisites for Templates DP1–DP11 (was phase DP): instance keys, typed payloads, settings change and reset, delete, rows in definition sets, scope zones, preview, calendar fixes, placements | 05 §5 acceptance of DP |
| J-P9 | planned | J-P8b | advanced runtime: B3–B6, B8, C4, C6, C7, E1–E4, F2 YFex.Data store (02 §2–§6) | each feature's spec in 02 holds in a test |
| J-P10 | blocked 2026-12-07 by ⚑J1 | J-P9, ⚑J1, ⚑J10, ⚑J45, ⚑J46, ⚑J47, ⚑J66 | ecosystem integration, last: H1 contract in core, H2 seam, library timer loops on H1, conditions wired to their engines, Logging and Audit bridges, H3 with Hosting (03 §1) | 03 §1 acceptance 10: Offline's relay forwarder passes the same tests with and without Jobs; no library references `YFex.Jobs` |
| JT-P0 | pushed 2026-11-17 | J-P8b | `YFex.Jobs.Templates` user surface (was D0): catalog + JSON export, presets + preview, per-scope user settings and reset, pause until, action authorizer seam | 05 §5 acceptance of D0 |
| JT-P1 | pushed 2026-11-17 | JT-P0 | templates and instances (was D1): generator support, parameter manifest, `IJobInstances`, versions and missing templates, `YFex.Jobs.Templates.Authorization` | 05 §5 acceptance of D1 |
| JT-P2a | pushed 2026-11-17 | JT-P1 | secrets, history, notifications (was D2a): `IJobSecrets`, `YFex.Jobs.Templates.Cryptography`, owner-filtered history, `IJobNotifier` loop | 05 §5 acceptance of D2a |
| JT-P2b | blocked 2026-12-07 by ⚑RA9 | JT-P2a, [⚑RA9](../authorization-consolidation/decisions.md) | run-as and command templates (was D2b): run-as check in the template adapter, `YFex.Jobs.Templates.Cqrs` | 05 §5 acceptance of D2b |
| JT-P3 | pushed 2026-11-17 | JT-P1 | `YFex.Jobs.Capabilities` (was D3): capability source and invoker over `IJobInstances` | 05 §3 acceptance |
| JH-P0 | pushed 2026-06-22 | J-P5a | Hub contracts (was B0): `YFex.Jobs.Hub.Contracts` wire types, `YFex.Jobs.Hub.Abstractions` services (06 §18) | `Hub.Client` compiles against the frozen contracts |
| JH-P1 | blocked 2026-12-07 by ⚑J51 | JH-P0, ⚑J51, ⚑J53 | enrollment and admission (was B1): self-register → pending → approve, persisted admission registry, token admission + mTLS Worker identity, the YFex.Messaging transport | processes enroll; always-run processes run without the Hub |
| JH-P2 | planned | JH-P1 | policy tier (a) + reporting (was B2): reporting ingestion, manual hold, append-only audit, push stop and block | the Hub observes enrolled processes and can hold and stop them |
| JH-P3 | planned | JH-P2 | liveness and the Worker side (was B3): liveness aggregation, active-execution leases, restart reconciliation | leases free correctly when a process dies |
| JH-P4 | planned | JH-P3 | launch orchestration (was B4): `Launch` and exit flow through the Worker | the Hub starts a non-resident `.exe` on another host on demand |
| JH-P5 | planned | JH-P4 | policy tier (b) (was B5): concurrency caps over leases, time windows, group manual-order release queue | a cap of 2 across 3 processes admits 2 |
| JH-P6 | planned | JH-P5 | read API and reference CLI (was B6) (06 §12) | the Hub is operable headless |
| JW-P0 | pushed 2026-06-22 | JH-P0 | Worker skeleton and configuration (was C0): options + validator, single-instance guard, foreground `run` | the Worker starts, validates its configuration and stays up |
| JW-P1 | pushed 2026-06-22 | JW-P0 | manifest folder (was C1): schema, load, duplicate-id skip, debounced reload, `validate` / `manifests` CLI | invalid manifests are rejected and changes reload |
| JW-P2 | pushed 2026-06-22 | JW-P1 | Hub connection seam (was C2): `IWorkerHubTransport` + null default, reconnect backoff, re-register, buffered reports | the seam is unit-tested; the live connection is JW-P7 |
| JW-P3 | pushed 2026-06-22 | JW-P2 | launch and handle ownership (was C3): launcher, duplicate-launch policy, durable child records, launch acknowledgement | a launch spawns or reports the existing process per ⚑J41 |
| JW-P4 | pushed 2026-06-22 | JW-P3 | liveness sensing (was C4): exit monitor, heartbeat loop, buffering while disconnected | exits are reported at once; heartbeats list live PIDs |
| JW-P5 | pushed 2026-06-22 | JW-P4 | kill and resource limits (was C5): owned-PID kill, graceful then forced, Job Objects / cgroups v2 limiters | limits are enforced or reported as unenforced |
| JW-P6 | pushed 2026-06-22 | JW-P5 | restart re-adoption and service install (was C6): orphan re-adoption with PID-reuse guard, `install-service` | a Worker restart neither loses nor double-launches children |
| JW-P7 | planned | JW-P6, JH-P1, JH-P3 | live Hub round trip: a real `IWorkerHubTransport`, a harness that launches a real child against a fake Hub | launch, exit and kill reach a running Hub and back |

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex core | used | `INetworkConditions`, `ITrustedClock`, `LocalInstallation`, `ScopeOverride`, `Masks`; candidate home of the periodic-work contract H1 | ⚑J1 |
| YFex.Localization | not used | display keys are plain keys the app resolves | — |
| YFex.Validation | used | code bounds and setting checks (`JobSettingsProposal`), template parameters | ⚑J15 |
| YFex.Persistence | used | `IJobStore` over `IKeyValueStore` (`YFex.Jobs.Persistence.KeyValue`) | ⚑J7 |
| YFex.Expressions | not used | — | — |
| YFex.State | not used | — | — |
| YFex.Rules | used | run conditions and change policy through `YFex.Jobs.Rules` | ⚑J16 |
| YFex.Cqrs | fits later | command templates (`YFex.Jobs.Templates.Cqrs`, JT-P2b) and `[JobCommand<T>]` (J-P9 E4) | ⚑J24 |
| YFex.Messaging | used, lacks `EventChannelHost` registration | Hub transport and push channels (JH-P1); `Hub.Abstractions` already references `YFex.Messaging.Rpc` | ⚑J51 |
| YFex.NavigatR | not used | — | — |
| YFex.Mvvm | not used | — | — |
| YFex.UI (+ Forms) | lacks job admin screens | screens over `IJobCatalog` / `IJobInstances` are planned nowhere | ⚑J52 |
| YFex.Data | fits later | central store provider (F2, J-P9) replaces Dapper | ⚑J62 |
| YFex.Backup | not used | — | — |
| YFex.Tenancy (+ Registry) | used | job scope = `ScopeIdentity` / `TenancyPath`; per-scope fan-out | ⚑J21, ⚑J26 |
| YFex.CustomLogic | used | job bodies run inside `ScopeOverride` like custom logic | — |
| YFex.Studio (design) | not used | — | — |
| YFex.Xml | not used | — | — |
| YFex.Documents (design) | not used | — | — |
| YFex.Reports (design) | fits | scheduled reports are template instances | — |
| YFex.Barcodes (design) | not used | — | — |
| YFex.Interchange (stub) | fits | exchanges run as jobs | — |
| YFex.Datasets (stub) | fits | scheduled refreshes are jobs | — |
| YFex.Filters (design) | fits later, better placement | the local-time-to-instant rule moves to core `CalendarContext` | ⚑FL102 |
| YFex.Authentication | fits later | the delegation grant for run-as | [⚑RA9](../authorization-consolidation/decisions.md) |
| YFex.Authorization | used | template permissions and instance verbs (`YFex.Jobs.Templates.Authorization`); run-as context blocks JT-P2b | ⚑J19 |
| YFex.Capabilities | used | `YFex.Jobs.Capabilities` | ⚑J29 |
| YFex.Search | not used | — | — |
| YFex.Files (design) | fits | each exchange is a job; poll paused while offline (`RequiresNetwork`) | — |
| YFex.Web | not used | — | — |
| YFex.Cryptography | used | template secrets over `ISecretStore` (`YFex.Jobs.Templates.Cryptography`) | ⚑J23 |
| YFex.Privacy | used, lacks a Jobs rights participant | `[Sensitive]` parameters masked in history; retention sweeper is a per-scope job | ⚑J50, ⚑J69 |
| YFex.Logging | fits later | `LoggingJobObserver`, trace link per run, alerts consuming `JobLate` | ⚑J47, ⚑J48 |
| YFex.Actors | used | `JobKey.ToActor(scope)`, origin writers (Actors AC1b) | — |
| YFex.Audit | fits later | `IJobAuditSink` → `IAuditTrail` bridge in J-P10; history renamed per ⚑A28 | ⚑J49, ⚑J68 |
| YFex.Time | used, better placement | trusted time and clock jumps; core holiday contract replaces `IJobHolidayCalendar` | ⚑J21, ⚑J66 |
| YFex.Networking | used | `RequiresNetwork` over core `INetworkConditions`; live conditions source in J-P10 | — |
| YFex.Installations | used | installation-local jobs and placement; renewal timers move to H1 in J-P10 | ⚑J26 |
| YFex.Offline | fits later | relay and journal forwarders on H1; fallback placement | ⚑J26 |
| YFex.Resilience | used | retries run on YFex.Resilience | — |
| YFex.Orchestration | not used, better placement | long flows and saga timeouts stay there (02 §5) | — |
| YFex.EventSourcing | not used | — | — |
| YFex.Jobs | — | this design | — |
| YFex.Cluster (design) | not used | — | — |
| YFex.Provisioning (design) | not used | — | — |
| YFex.Hosting (design) | fits, lacks aligned job keys | Jobs always on in `yfex-host`; tray and CLI over `IJobControl`; the launcher module | ⚑J10, ⚑J45, ⚑J46, ⚑J53 |
| YFex.Notifications | fits later | `IJobNotifier` bridge `YFex.Jobs.Templates.Notifications` | ⚑J9 |
| YFex.Licensing | fits later | run condition in J-P10; run-as callers go through its mask | — |
| YFex.Installer (future) | not used | — | — |
| YFex.Automation | fits | agents reach jobs through `YFex.Jobs.Capabilities` | ⚑J29 |
| YFex.System, YFex.Profiling, YFex.Security | fits later | System: run conditions; Profiling: daily snapshot on H1 (J-P10) | — |
| YFex.Devices | not used | — | — |
| Outside libraries | used | Cronos (cron), MemoryPack (Hub wire types) | ⚑J31 |

## Requests

None.

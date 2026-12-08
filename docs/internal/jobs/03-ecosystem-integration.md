# 03 — Phases 6–10 and ecosystem integration

## 1. Phases 6–10: content and acceptance

| Phase | Content | Needed by |
|---|---|---|
| **6 — Host-ready core** (J-P6) | A1, A2, A3, B1, B2, B7, C1, C2, F1, F4, F5, G1; configuration S1–S4 | YFex.Hosting H0–H2 |
| **7 — Operations** (J-P7) | A4, A5, A6, A7, A8, A9, C3, C5, C8 (`YFex.Jobs.Rules` run conditions, ⚑J16), G2, G3, G4, G5, F3 | store roll-out, support |
| **8 — System-job engine** (J-P8a; DP is J-P8b) | D1, D3 (bounds via YFex.Validation ⚑J15; change policy via YFex.Rules ⚑J16), D5, D6 (prerequisites of Plan D) | Plan D |
| *(Templates, JT-P0–JT-P3)* | templates, user jobs, user-configurable surface | apps with admin-defined schedules |
| **9 — Advanced runtime** (J-P9) | B3, B4, B5, B6, B8, C4, C6, C7, E1, E2, E3, E4, F2 | as needed |
| **10 — Ecosystem integration, last** (J-P10) | H1 contract in core; H2 seam; **update the existing libraries**: move timer loops to H1 (Offline relay/journal forwarders, Installations renewal/bundle refresh, Profiling daily snapshot, retention and purge tasks), connect conditions to their engines (Networking, Time, System, Licensing, Consent), Logging/Audit integration in the libraries' own repos, H3 with Hosting/Plan C | done last, after the features above are stable |

**Acceptance (headline):**
- 6: a fired job starts in < 50 ms with `PollInterval` = 60 s; 100 fires during a run produce one extra run; a run past
  its timeout is cancelled and recorded; the KeyValue store survives a restart; the same job declared by attribute and
  by fluent code yields an identical schedule; a configuration value outside the bounds fails start-up with a clear
  error; AOT smoke 0 warnings.
- 7: a missed nightly run executes once after a restart; jittered fires are stable per installation; a job without
  success in its expected period raises a late flag; history sampling keeps every failure.
- 8: an override outside the developer's bounds is refused when saved; a per-scope job runs once per site under that
  site's scope; definitions from a source apply atomically.
- 10: Offline's relay forwarder runs as a `PeriodicTimer` without Jobs and as a system job with Jobs, with the same tests
  passing in both modes; no library references `YFex.Jobs`.

## 2. Ecosystem integration inventory (checked 2026-11-04)

Every design in `YFex/docs/internal` and every sibling repo was read for what it expects from Jobs, or offers to it. Status words: built · planned (where) · gap (nobody plans it, or the plans disagree). Each gap is a row of [decisions.md](decisions.md) (⚑J45–J52).

| Library | Integration | Status | Notes |
|---|---|---|---|
| YFex.Tenancy, YFex.CustomLogic | job scope = `ScopeIdentity`, body in `ScopeOverride`; per-scope fan-out | built (`custom-logic §11.3`; phase 8 D5) | — |
| YFex.Validation, YFex.Rules | code bounds, run conditions, change policy | built phases 7–8 (`YFex.Jobs.Rules`) | — |
| YFex.Persistence | `IJobStore` over `IKeyValueStore` | built phase 6 F1 | Hosting docs updated 2026-11-04 |
| YFex.Data | central store | planned phase 9 F2 | wait for the session that owns YFex.Data (RLS) |
| YFex.Time | trusted time, missed runs on clock jumps | built phase 7 | planned phase 10: flag a device whose zone differs from its site's (⚑J21). Jobs registers `TryAddSingleton(TimeProvider.System)`, so `AddYFexTime` replaces it (time README) |
| YFex.Networking | `RequiresNetwork` over core `INetworkConditions` | built phase 6 | planned phase 10: the engine's live conditions source |
| YFex.Installations | installation-local jobs, placement | built DP (InstallationJobPlacement untested) | planned phase 10: renewal and bundle-refresh timers → H1. planned Installations ⚑I37: optional `.Jobs` package for CA rotation (not built). ⚑I18: `ProcessIdentity.NodeId` may carry the installation id |
| YFex.Offline | relay/journal forwarders on H1; fallback placement central → broker → terminal | planned phase 10 (acceptance: relay forwarder in both modes; ⚑J26) | offline 07: no app jobs on the broker |
| YFex.Hosting | Jobs always on in `yfex-host` (⚑H10); run job / override from tray and CLI over `IJobControl`; profile overrides | planned Hosting H1–H2, H5 | gap: `Hosting 05 §1` writes profile keys `jobs:{key}:cron` / `:enabled`; Jobs reads `YFex:Jobs:{key}` and definition sets (D6). Align on D6 before H1. gap: change origins (⚑J27: central / UI / tray) are not built yet; Hosting H2 needs them |
| YFex.Logging | `LoggingJobObserver : IJobObserver` (logging 04); one new trace root per run with a `FollowsFrom` link to the trace that scheduled it (logging 05 §"Jobs") | planned Logging phase 7 (observer) | gap: the schedule row stores no creating trace, so the `FollowsFrom` link has nothing to point at: add a trace column with the Logging integration (phase 10). gap: Logging alerts plan `Absence` rules that read job schedules, while Jobs already raises `JobLate` (G4): the alert should consume `JobLate`, not recompute it |
| YFex.Logging (server) | ticks for alert rules, roll-ups, partition maintenance (`logs.partition.maintain`) | planned logging 08, 14 | ordinary system jobs; no Jobs change |
| YFex.Audit | history renamed (⚑A28) | built 2026-11-04 | planned phase 10: `IJobAuditSink` → `IAuditTrail` adapter. gap: audit 06 plans the chain sequencer's **lease "via YFex.Jobs"**, but Jobs has no lease API (only its own claim). **Decided 2026-11-04:** Audit uses `pg_try_advisory_lock` (`audit 06 §4` updated); `IJobStore.TryAcquireLeaseAsync` stays a single-process placeholder. Verify/purge/partition jobs are ordinary jobs. Actor recording: authorization-consolidation 10 ⚑RA2/⚑RA7 |
| YFex.Privacy | retention sweeper `[Job]` per tenant, daily (`privacy 07 §7.5`); `Privacy.Rights` references Jobs | planned Privacy phase 5 | fits D5 per-scope fan-out. gap: **Jobs is not a data-subject-rights participant**, although rows hold owner and run-as subjects, and instance parameters can be personal data (O6 masks only the history): add a Jobs participant (export/erase or reassign instances) to `privacy 07 §2` |
| YFex.Authorization | template permissions, instance verbs | built D1 (`Templates.Authorization`) | planned D2 run-as **blocked** on authorization-consolidation 10 (⚑RA1–⚑RA8) |
| YFex.Cryptography | secret parameters | built D2a `Templates.Cryptography` (2026-11-04) | key-rotation sweeps are jobs of the owning library (crypto 06) |
| YFex.Cqrs | command templates; `[JobCommand<T>]` | planned D2 `Templates.Cqrs`; phase 9 E4 | needs run-as for the caller |
| YFex.Messaging.Rpc | Hub transport (Plan B B1); Hub push channels | planned Plan B | gap: `EventChannelHost` is registered nowhere and the Jobs Hub push-channel interfaces have no implementation (cryptography 12, 2026-10-04 finding); B1 and Notifications N3 both need it |
| YFex.Notifications (new plan) | `IJobNotifier` bridge `YFex.Jobs.Templates.Notifications` | planned notifications N0 → Jobs D2 | Jobs keeps which outcomes notify and ⚑J28 |
| YFex.Capabilities | `YFex.Capabilities.Jobs` (`ICapabilitySource`, Mutating + Background) | planned `capabilities §3A`, P6 | built `YFex.Jobs.Capabilities` built 2026-11-04 (05 §3 / D3, ⚑J29) |
| YFex.Composer | generic `ComposedFlowJob` (payload = flow key + args) | planned composer §"Jobs" | `composer-design §16` updated 2026-11-04: one `composer.flow.run` template |
| YFex.Orchestration | built its own one-shot saga scheduler over `IKeyValueStore` | built (its own) | its reasons ("recurring only, stubbed payload, server/Hub-only") are partly out of date: typed payloads (DP), row delete and the KeyValue store exist now. Per-correlation one-shot timeouts at saga volume are still not a Jobs trigger, so keep them separate (02 §5: long flows belong in Orchestration); Orchestration docs should drop the stale reasons |
| YFex.Files | each exchange is a job; poll paused while `NoNetwork`; manual "poll now" | planned files 05, F4 (refs `YFex.Jobs.Abstractions`) | covered by `RequiresNetwork` + fire-now; no Jobs change |
| YFex.Profiling | daily snapshot → H1 | planned phase 10 | — |
| YFex.Licensing, consent, YFex.System | run conditions | planned phase 10 | Licensing masks service actors too (`licensing 06 §1`): run-as callers go through the same mask (`authorization 10 §2.1`) |
| YFex.Payment | reconciliation entry point "schedule it (YFex.Jobs, Hangfire, a hosted timer)" | app's choice | no Jobs change |
| YFex.UI | admin screens over `IJobCatalog` / `IJobInstances` | gap: not planned anywhere | 05 §4 says screens are app/YFex.UI work, but no UI plan has them |

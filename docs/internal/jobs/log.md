# Jobs — Log

## 2026-12-08 · docs · built

- Built: YFex.Jobs: the five root plans replaced by a one-line pointer each to this folder (user OK); `YFex.Jobs/docs/` and `.opencode/rules/phase-status.md` unchanged
- Not verified: links into the old plans' sections (`YFex.Jobs/AGENTS.md`, `YFex.Jobs/docs/README.md`, 12, 14; actors, notifications, authorization-consolidation designs) now land on the pointer, not on the section

## 2026-12-07 · docs · built

- Built: this design folder, migrated from the five YFex.Jobs root plans (Development Plan A, Extensions Plan A2, Hub Plan B, Worker Plan C, Templates Plan D) and `.opencode/rules/phase-status.md`. Plan A → 01, A2 §1–§10 → 02, A2 §12 → 03, D §1–§5 → 04, D §6–§10 → 05, B → 06, C → 07; the build logs of A2 and D → log-archive.md; A2 §11 and D §8 tables, the plans' default decisions, D §8.1 and the ⚠ gaps of the integration inventory → decisions.md. Prefix ⚑J kept (⚑J1–J29 not renumbered; registry owner moved here); new phase prefixes JT (Templates), JH (Hub), JW (Worker). Old phase names: Plan A 0–5 → J-P0–J-P5 (3 and 4 split into a/b/c by what source holds, 5 into a/b), A2 6–10 → J-P6–J-P10 (8 → J-P8a), DP → J-P8b, D0–D3 → JT-P0–JT-P3, B0–B6 → JH-P0–JH-P6, C0–C6 → JW-P0–JW-P6; JW-P7 is new (the live Hub round trip phase-status listed as not yet possible)
- Decisions: user approved the prefix, the file split and the phase list; added ⚑J30–J71 from the plans (taken rows for their assumed defaults, decided rows for points the plans record as resolved or confirmed by the user, open rows for the inventory's gaps); incoming ⚑J66 ← ⚑T18
- Deviations: phase states come from source and git, not plan text: Dapper was replaced by the YFex.Data store (A2 F2), so J-P3b is dropped although phase-status still listed it as next work; the CLI commands are stubs not wired to `IJobControl` (J-P4b); `HubPolicy` is a skeleton (J-P5b); the Hub has contracts only (JH-P0). Changes in YFex.Jobs that belong to other designs, not to a Jobs phase: Actors AC1a/AC1b (`a867a53`, `bda8ce0`, 2026-11-09), Localization LZ20 (`2cd3df6`, 2026-11-21), Resilience retries (`158c279`, 2026-11-05), csproj cleanup (`f461574`, 2026-11-24)
- Gotchas: phase-status.md's test counts are out of date (152 Product A; 176 today); ⚑J25's alternative sat in ⚑J28's row in Plan D §8 and is restored to ⚑J25
- Tests: `dotnet test jobs.slnx` on 2026-12-07: YFex.Jobs.Tests 176/176, YFex.Jobs.Hub.Worker.Tests 20/20
- Not verified: AOT smoke publish not run for this migration; the root plans in YFex.Jobs still exist (replaced by a pointer only with the user's OK)
- Next: J-P3c, or answer ⚑J1, ⚑J10, ⚑J45–J48, ⚑J50–J53, ⚑J60

## 2026-11-17 · JT-P3 · pushed

- Built: `YFex.Jobs.Capabilities` (`JobCapabilitySource`, `JobCapabilityInvoker`); Templates `CreateFromJsonAsync`, `SchedulePresetJson`
- Commits: YFex.Jobs b486626
- Tests: YFex.Jobs.Tests 152/152 at the build (log-archive 2026-11-04 JT-P3)

## 2026-11-17 · JT-P2a · pushed

- Built: `IJobSecrets`, `SetSecretAsync`, `ctx.GetSecretTextAsync`; `YFex.Jobs.Templates.Cryptography`; `GetHistoryAsync` (owner / view-all); `[JobTemplate(Notify)]`, instance narrowing, `IJobNotifier` loop with ⚑J28 repeat limiting; engine `OnFailedNoRetry`, `AddObserver`
- Commits: YFex.Jobs b486626
- Tests: YFex.Jobs.Tests 136/136 at the build

## 2026-11-17 · JT-P1 · pushed

- Built: `[JobTemplate]` + `IJobTemplate<T>` in the generator (adapter, typed keys, parameter manifest, YJOB007–009), `IJobInstances`, template versions and missing-template checks, `YFex.Jobs.Templates.Authorization`; follow-ups: UUIDv7 instance ids (⚑J17), history rename (⚑J68), `[Sensitive]` parameters masked (⚑J69)
- Commits: YFex.Jobs b486626
- Tests: YFex.Jobs.Tests 120/120 at the build

## 2026-11-17 · JT-P0 · pushed

- Built: `src/YFex.Jobs.Templates`: `IJobCatalog` + JSON export, `SchedulePreset` + `TryRecognize` + preview, `IJobUserSettings`, `IJobActionAuthorizer` (deny by default); engine `[UserConfigurable]`, `[JobDisplay]`, `ScheduleBounds.Presets`, `JobSettingsChange.Until`
- Commits: YFex.Jobs 5289e07
- Tests: YFex.Jobs.Tests 108/108 at the build

## 2026-11-17 · J-P8b · pushed

- Built: DP1–DP11: instance rows, typed payloads, run-time settings change and reset, delete, rows in definition sets, scope zones, preview, calendar fixes, placements, installation settings
- Commits: YFex.Jobs e54da44
- Tests: YFex.Jobs.Tests 93/93 at the build

## 2026-11-17 · J-P8a · pushed

- Built: `JobOwner`, `JobSettingsProposal` bounds on YFex.Validation, `IJobChangePolicy` + `ScheduleChange` rules, per-scope fan-out, `IJobDefinitionSource` / `IJobDefinitions`
- Commits: YFex.Jobs e54da44
- Tests: YFex.Jobs.Tests 83/83 at the build

## 2026-11-17 · J-P7 · pushed

- Built: signals with debounce and throttle, lifecycle triggers, missed runs, stable jitter, windows, trusted time, `IJobCondition` + `YFex.Jobs.Rules`, meters and log scope, `IJobAuditSink`, late flag, summary, history sampling and retention
- Commits: YFex.Jobs 209f470
- Tests: YFex.Jobs.Tests 70/70 at the build

## 2026-11-17 · J-P6 · pushed

- Built: fire now, wake-up, coalescing, no overlap, timeout, outcomes, network and placement conditions, `YFex.Jobs.Persistence.KeyValue`, priority-queue due lookup, `tests/YFex.Jobs.AotSmoke`, `IJobControl`, fluent and configuration layers
- Commits: YFex.Jobs 39a82a2, YFex.Jobs ca2b088
- Not verified: fire-now is in-process (not durable, not fenced across cluster nodes)

## 2026-11-03 · J-P3b · dropped

- Built: nothing; the Dapper adapter is replaced by the YFex.Data store (A2 F2, J-P9)
- Decisions: taken ⚑J62

## 2026-06-22 · JW-P6 · pushed

- Built: `OrphanReadopter` (durable records, PID-reuse guard by OS start time, `OrphanPolicy.Readopt` / `Terminate`), `ServiceInstaller` (Windows service via sc.exe, systemd unit with `Restart=always`), `install-service` CLI
- Commits: YFex.Jobs 4a063df
- Tests: YFex.Jobs.Hub.Worker.Tests 20/20 (all Worker phases together)
- Not verified: real spawn, kill and re-adoption against a live Hub (JW-P7)

## 2026-06-22 · JW-P5 · pushed

- Built: `KillService` (owned PID only, graceful then forced), `IResourceLimiter` with `WindowsJobObjectLimiter` (no kill-on-job-close, so re-adoption works), `LinuxCgroupLimiter` (cgroups v2), `NullResourceLimiter`, unenforced-limit reporting
- Commits: YFex.Jobs 4a063df
- Not verified: Job Object and cgroup enforcement on the real OS (platform-gated)

## 2026-06-22 · JW-P4 · pushed

- Built: `ExitMonitor` (`Process.Exited`), `HeartbeatLoop` (10 s default), buffering while disconnected and flush on reconnect
- Commits: YFex.Jobs 4a063df

## 2026-06-22 · JW-P3 · pushed

- Built: `ProcessLauncher` (reject unknown, duplicate-launch policy, argument precedence), `ChildProcessStore`, `ChildProcessRecord`, `DurableChildRecordStore`, launch acknowledgement through the additive `ProcessLaunched` wire type
- Commits: YFex.Jobs 4a063df

## 2026-06-22 · JW-P2 · pushed

- Built: `IWorkerHubTransport` seam + `NullWorkerHubTransport`, `WorkerHubClient` (reconnect with bounded exponential backoff and jitter, re-register, buffered-reports flush, push routing), `ReconnectBackoff`, `BufferedReports`, `HostIdentity`, mTLS certificate path in options
- Commits: YFex.Jobs 4a063df
- Not verified: a live Hub connection (no transport, no Hub server: JH-P1, JH-P3)

## 2026-06-22 · JW-P1 · pushed

- Built: `LaunchManifest` / `ResourceLimits` schema, `ManifestValidator`, `ManifestFolder` (per-file validation, duplicate-id skip, debounced `FileSystemWatcher` reload), `validate` / `manifests` CLI
- Commits: YFex.Jobs 4a063df

## 2026-06-22 · JW-P0 · pushed

- Built: new `src/YFex.Jobs.Hub.Worker` (`yfexworker` tool): `WorkerOptions` + validator, `SingleInstanceGuard` (named mutex on Windows, pidfile with stale-lock detection), foreground `run`, environment and flag configuration; `tests/YFex.Jobs.Hub.Worker.Tests`
- Commits: YFex.Jobs 4a063df

## 2026-06-22 · JH-P0 · pushed

- Built: `YFex.Jobs.Hub.Contracts` (net8.0;net11.0, MemoryPack wire types) and `YFex.Jobs.Hub.Abstractions` (net11.0: `IExecutionPolicyEngine`, `IHubStore`, ProcessControl / HostControl / Enrollment contracts on YFex.Messaging.Rpc); `Hub.Client` maps through `HubContractMapper` (06 §18)
- Commits: YFex.Jobs 4a063df
- Not verified: no implementation and no tests

## 2026-06-17 · J-P5a · pushed

- Built: `ReportingPolicy` in core; `YFex.Jobs.Hub.Client` with the `HubPolicy` skeleton and `IHubTransport` interface
- Commits: YFex.Jobs 4fab4cb

## 2026-06-17 · J-P4a · pushed

- Built: `yfexjobs` CLI (`run`, `list`, `status`, `override`, not wired to a host), `IJobObserver` + `NoopJobObserver`
- Commits: YFex.Jobs 4fab4cb

## 2026-06-17 · J-P3a · pushed

- Built: `EfCoreJobStore` with `JobsDbContext` (later phases added columns without a migration: J-P4b)
- Commits: YFex.Jobs 4fab4cb

## 2026-06-17 · J-P2 · pushed

- Built: `TimeZoneResolver`, `NextFireCalculator`, `RetryCalculator`, `CalendarService`, `ScheduleManager.OverrideAsync`
- Commits: YFex.Jobs 4fab4cb
- Tests: DST tests under `Category=DST`

## 2026-06-17 · J-P1 · pushed

- Built: generator discovers `[Job]` / `[MultiJobs]` and emits factories and the installer; in-memory engine end to end; `OpenPolicy`
- Commits: YFex.Jobs 4fab4cb

## 2026-06-17 · J-P0 · pushed

- Built: `YFex.Jobs.Abstractions`: `JobDescriptor`, `IExecutionPolicy` + `PolicyDecision`, `IJobStore`, `JobContext`, attributes, enums
- Commits: YFex.Jobs 4fab4cb

# Jobs — Log archive

Entries whose subject reached `pushed`, newest first. Each keeps the plan's original record under its fixed fields.

## 2026-11-04 · JT-P3 · built

- Built: new `YFex.Jobs.Capabilities` (was phase D3)
- Decisions: followed ⚑J29
- Tests: YFex.Jobs.Tests 152/152; Worker 20/20; AOT smoke 0 warnings

### Record (Plan D, "Phase D3 built (new package `YFex.Jobs.Capabilities`)")

Built ahead of D2b (blocked on the cross-repo run-as steps, 05 §1.1).

| Item | Built as |
|---|---|
| Templates additions | `JobTemplate.TemplateType`, `ParametersTypeInfo`, `ActionMessageType(op)` (the `CreateJobInstance<TTemplate>` … types, the policy keys of ⚑J19 C); `IJobInstances.CreateFromJsonAsync(JobInstanceJsonRequest)` (parameters read with the author's type info, then the normal create path; unreadable JSON → `jobs.instance.parameters-unreadable`); `SchedulePresetJson` (`TryRead` + `Schema`: `{"kind":"WeeklyOn","days":["Monday"],"at":"07:00"}`) |
| `JobCapabilitySource : ICapabilitySource` | per template `Job:{TemplateType}#create` (Mutating, Background + Deferred; permission hint = the template's permission, else `jobs.instances.create`; `PolicyKey.Message(CreateJobInstance<TTemplate>)`; display/description from `[JobDisplay]` keys when present, else seeded text); input JSON Schema from the generated manifest with the author's JSON names (matched ignoring case) and **enums as the author's JSON writes them** (numbers with a `0 = Pdf` description unless a string enum converter is used — probed with the author's type info); generic verbs `Job:IJobInstances#run-now / pause / resume / delete (Irreversible) / list / history` |
| `JobCapabilityInvoker` | `InvokeAsync(CapabilityKey, argumentsJson, JobCaller)` → `JobCapabilityResult` (status, message, instance key, violations; list/history as JSON). All writes go through `IJobInstances`. `list` returns the caller's own instances; `"all": true` needs `ViewAllHistory`. The agent gate (`ICapabilityAgentApi.CanInvoke`, confirmation for delete) stays the caller's step |
| Wiring | `t.AddCapabilities()` registers the source and the invoker |

**Differences from 05 §3:** no `jobs.system.<key>.run-now` capabilities — the user surface has no authorized run-now for system jobs
(`IJobUserSettings` changes settings only); add both together later. A template permission that no `[PermissionCatalog]` declares makes
`CompiledCapabilityRegistry.Build` fail (Capabilities' own rule), so apps must declare their template permissions.

Tests: 152 Product A (+16 `PhaseD3Tests`: descriptors, schema, policy key, permission hints, verbs, real registry build, undeclared
permission refused, invoker create/list/run/history/pause/resume/delete, numeric enum + validation paths, bad arguments, preset JSON
read/refuse), 20 Worker. AOT smoke: source contributes the template with its schema, the invoker creates and lists an instance;
publish win-x64 0 IL/AOT warnings, `AOT smoke OK`. `dotnet build jobs.slnx` green.

## 2026-11-04 · JT-P2a · built

- Built: new `YFex.Jobs.Templates.Cryptography`; secrets, history, notifications in Templates (was phase D2a)
- Decisions: followed ⚑J9, ⚑J23, ⚑J28
- Tests: YFex.Jobs.Tests 136/136; Worker 20/20; AOT smoke 0 warnings
- Next: JT-P3

### Record (Plan D, "Phase D2a built (secrets, history, notifications; new package `YFex.Jobs.Templates.Cryptography`)")

D2 split: **D2a** (D8, D9) built now; **D2b** (D10 run-as, D11 `YFex.Jobs.Templates.Cqrs`) waits for authorization-consolidation 10
(⚑RA1–⚑RA8, user decisions).

| Item | Built as |
|---|---|
| Engine (small, additive) | `IJobObserver.OnFailedNoRetry(ctx, reason)` (default interface method, raised after `OnFailed` on a no-retry failure); `services.AddObserver(sp => …)` adds observers next to the app's (`FanOutJobObserver`, added observers' exceptions swallowed; `UseObserver` still replaces only the app's); `JobMetrics.RecordNotificationDropped` (`yfex.jobs.notifications.dropped`) |
| D9 secrets (05 §1.2) | `IJobSecrets` (name-level Get/Set/Delete), `NoJobSecrets` default (start-up fails when a template has a `SecretRef` field), `InMemoryJobSecrets` (tests/dev), `t.UseSecrets(...)`. Names `jobs/{instanceId}/{ref}` (`JobSecretNames`, ≤ 200 chars). **Deviation from 05 §1.2:** the stored `SecretRef` is a name *relative to its instance* (the parameter keeps what the admin typed, e.g. `smtp`), so a reference can never reach another instance's secret, and the instance id need not exist before the parameters are written. `IJobInstances.SetSecretAsync` (edit permission; the ref must be held by a secret field; history row "secret 'x' set", no value); delete of an instance deletes its secrets; body reads `ctx.GetSecretTextAsync(ref)` / `GetSecretAsync` (bytes cleared by the text overload) |
| `YFex.Jobs.Templates.Cryptography` (⚑J23) | `CryptographyJobSecrets : IJobSecrets` over `ISecretStore`; `t.UseCryptographySecrets()` |
| D8 history (05 §1.3) | `IJobInstances.GetHistoryAsync(key, caller, limit)` → `JobInstanceHistory`: owner sees own, others need `ViewAllHistory` + the template permission |
| D8 notifications (05 §1.3, ⚑J9, ⚑J28) | `[JobTemplate(Notify = JobNotify.Failure \| DeadLetter)]` (generator reads it; a named property instead of a separate `[NotifyOn]`), instance narrowing `JobInstanceRequest.Notify` + `NotifyRecipients` (stored in `InstanceJson` `notify` / `recipients`). Observer → bounded channel (drop oldest, counted) → `JobNotificationLoop` (hosted) → `IJobNotifier` (default no-op). Code = the reason's leading `a.b-c` token, else `jobs.run.failed`; first failure notifies, same code again only after `RepeatAfter` (default 1 day, `t.UseNotifier(n, o => o.RepeatAfter = …)`) with the count; a new code notifies at once; one `Recovered` on the next success; `jobs.run-as.forbidden` always notifies. Recipients = owner + instance recipients |

**Gaps recorded:** `Late` is not a notification kind: the engine's late detection is per job and scope, not per instance row (instance lateness = engine work, A2 phase 9/10). `RepeatAfter` is app-wide only (not per template/instance, not `YFex:Jobs:Notifications` configuration). Streaks are in memory (a restart may notify once more). The body does not clear secret buffers for the author beyond `GetSecretTextAsync`.

Tests: 136 Product A (+16 `PhaseD2Tests`: secret stored/read/never in payload or history, ref outside the parameters refused, delete removes secrets, start-up fails without a store, Cryptography bridge registration, history permission, notification + recipients + repeat limit + new code + recovered, repeat with counts, instance narrowing, quiet template, failing notifier, app observer alongside, code parsing, generated `Notify`), 20 Worker. D1 tests now register `InMemoryJobSecrets` (d1.report has a `SecretRef`). AOT smoke: secret set + read by the body, incompatible instance notifies its owner, template `Notify` emitted; publish win-x64 0 IL/AOT warnings, `AOT smoke OK`. `dotnet build jobs.slnx` green (no new warnings).

## 2026-11-04 · docs · built

- Built: 05 §3 and phase D3; ⚑J29 opened

### Record (Plan D, "Capabilities source added (docs only)")

Added 05 §3 / ⚑J29 / phase D3: `YFex.Jobs.Capabilities` replaces the `YFex.Capabilities.Jobs` named in `capabilities-design §3A` (that doc updated to point here).

## 2026-11-04 · JT-P1 · built

- Built: ⚑J17 UUIDv7 instance ids, history rename (Audit ⚑A28), personal parameters masked
- Decisions: user changed ⚑J17
- Tests: YFex.Jobs.Tests 120/120; Worker 20/20; AOT smoke 0 warnings

### Record (Plan D, "Review follow-ups built: ⚑J17 UUIDv7, history rename (O5), personal parameters masked (O6)")

User: "Reopen J17, O3 ok, O4 create a new design plan, O5 no problem with breaking change, you can continue, O6 ok".

| # | Built as |
|---|---|
| ⚑J17 (O3) | `Ulid.cs` deleted; internal `JobInstanceIds` (`Guid.CreateVersion7(TimeProvider.GetUtcNow()).ToString("N")`, `IsValid` = 32 hex digits and version 7). Keys are `{template}#{32 hex}`; they still sort by creation time (millisecond prefix). Existing stored ULID keys keep working (keys are opaque text) |
| O5 (Audit ⚑A28) | **Breaking.** `AuditEntry` → `JobHistoryEntry`, `AuditKind` → `JobHistoryKind`, `IJobStore.AppendAuditAsync` / `QueryAuditAsync` / `PruneAuditAsync` → `AppendHistoryAsync` / `QueryHistoryAsync` / `PruneHistoryAsync`, `IJobControl.GetHistoryAsync` returns `JobHistoryEntry`; EF `AuditEntity` → `JobHistoryEntity`, `DbSet` `Audit` → `History`, table `yfex_audit` → `yfex_job_history`; KeyValue `StoredAudit` → `StoredHistory`, `MaxAuditEntries` → `MaxHistoryEntries`, key prefix `audit/` → `history/` (history written before is no longer read; no shipped data). Kept: `IJobAuditSink`, `JobAuditAction`, `JobAuditRecord`, `NoopJobAuditSink` (the governance seam to YFex.Audit, A2 G3) and the Hub's `HubAudit*` (⚑A28: the Hub keeps its operator view). Guides and agent rules updated; plans keep their historical text |
| O6 | Generator: `[Sensitive]` (core `YFex.Privacy`) on the member, its constructor parameter, its type or its element type → `JobParameterField.Sensitivity` (highest wins; `IsPersonal` = Personal or above; catalog JSON `sensitivity`). Engine seam **`IJobPayloadRedactor`** (Abstractions): `ScheduleManager.DescribeInstance` (history `NewValue`/`OldValue` and the `IJobAuditSink` old/new values) records the redacted payload; the row keeps the real one. Templates registers `JobTemplatePayloadRedactor`: personal fields (names matched ignoring case) become `Masks.Hidden`; a non-object payload of a template with personal fields is recorded as `Masks.Hidden` |
| O4 | `YFex/docs/internal/notifications` (README + 01–06, ⚑N1–⚑N12): `YFex.Notifications` takes the transports out of `YFex.Authentication.Delivery`; Logging alerts and the Jobs bridge `YFex.Jobs.Templates.Notifications` use it; 05 §1.3 updated |

Tests: 120 Product A (the ULID test is now `InstanceIds_AreUuidV7_ThatSortByCreationTime`; the D1 acceptance test checks the masked
`Recipients` in history and the real value in the row), 20 Worker. AOT smoke: the template key length check is 51, and a new check
asserts the masked recipients in history; publish win-x64 0 IL/AOT warnings, `AOT smoke OK`. `dotnet build jobs.slnx` green (no new
warnings).

## 2026-11-04 · docs · built

- Built: ownership review O1–O7 of DP–D1 and the D2 plan; notifications design started

### Record (Plan D, "Ownership review of DP–D1 and the D2 plan (docs only)")

Checked against the other designs in `YFex/docs/internal` and the sibling repos. Nothing changed in code; these are proposals.

| # | Finding | Where else it lives | Recommendation |
|---|---|---|---|
| O1 | Run-as has no Authorization API; Offline central solved the same problem privately (`FromSnapshot` + RPC `CallContext`) | `YFex.Offline.Central.Rpc/OfflineCentralRpc.cs:156` | request drafted: authorization-consolidation 10 (⚑RA1–⚑RA8) |
| O2 | Run-as recording differed from Audit's actor model; Audit has `Job`/`System` kinds that Authorization lacks, and no adapter reads Authorization's actor | `Audit 02 §3`, `YFex.Audit.Public/AuditFacts.cs` | aligned in `authorization-consolidation 10 04 §2.3–04 §2.4` (⚑RA2, ⚑RA7, ⚑RA8) |
| O3 | The internal `Ulid` in `YFex.Jobs.Templates` is the only ULID in the ecosystem; core YFex, Audit, Authentication, Installations, Offline and Payment use `Guid.CreateVersion7` (BCL, time-ordered) | e.g. `YFex.Audit.Public/AuditIdentity.cs` | **reopen ⚑J17's id format**: `{template}#{uuidv7:N}` removes the custom generator. **Done 2026-11-04** (user: reopen J17, O3 ok) |
| O4 | `IJobNotifier` (D2) is a third delivery path: `YFex.Authentication.Delivery` is built (SMTP / HTTP e-mail / phone senders, templates, endpoint store) and `YFex.Logging.Alerts` designs `INotifier` channels (`logging 08 §5`, ⚑L10) | those two | keep only the Jobs seam (⚑J9 stands); propose one shared delivery package (channels, templates, endpoints) that Authentication, Logging alerts and a Jobs bridge use, instead of a third set of senders. Repeat limiting (⚑J28) stays in Jobs. **Plan written 2026-11-04**: `YFex/docs/internal/notifications` (who changes: its 05) |
| O5 | Jobs still names its history `AuditEntry` / `AuditKind` / `AppendAuditAsync` / `IJobAuditSink`; Audit ⚑A28 proposes `JobHistory*` and forwarding governance facts to `IAuditTrail` | Audit README ⚑A28 | rename together with the A2 phase-10 Audit integration (one breaking change, not two). **Done 2026-11-04 instead** (user: breaking change is fine, continue); the forwarding to `IAuditTrail` stays phase 10 |
| O6 | D1 writes instance parameters in clear into the Jobs history (`schedule\|parameters=…`); parameters can be personal data (the D1 test template has e-mail `Recipients`) | core `YFex.Privacy.SensitiveAttribute` (`[Sensitive(DataSensitivity)]`) | the manifest reads `[Sensitive]` like it reads `SecretRef`, and history values mask those fields; D2 history filtering (05 §1.3) builds on it. **Done 2026-11-04** |
| O7 | `SecretRef` / `IJobSecrets`, `JobCaller`, the per-template action messages, `IJobScopeTimeZones` | — | in the right place: no equivalent elsewhere; Templates must not reference Authorization; ⚑J21 already decided |

## 2026-11-03 · JT-P1 · built

- Built: templates and instances; new `YFex.Jobs.Templates.Authorization` (was D1)
- Decisions: user decided ⚑J55–J59
- Tests: YFex.Jobs.Tests 120/120; Worker 20/20; AOT smoke 0 warnings
- Next: JT-P2a

### Record (Plan D, "Phase D1 built")

Decisions confirmed by the user before coding (decisions.md): the five D0 build-time choices; notifications stay D2; template support in
the existing generator; internal ULID; change origins (⚑J27) not in D1. Built in the YFex.Jobs repo on top of the committed D0
(5289e07); no other repository changed.

| # | Built as |
|---|---|
| Template contract | Templates: `[JobTemplate(key, Permission, Json, Version = 1)]` (class), `IJobTemplate<TParameters>.RunAsync(JobContext, TParameters, ct)` → `ValueTask<JobOutcome>`, `JobTemplateKey<T>`, `JobTemplate` → `JobTemplate<TParameters>` (JSON type info, `Serialize`, `Validate` via `ValidationSlot<T>`, `TryRead`, `Check`) → `JobTemplate<TTemplate, TParameters>` (adapter `RunAsync`, per-action messages); `JobTemplateJson.TypeInfo<T>(context, key)`; `JobTemplateProblem`, `JobTemplateCodes` (`jobs.template.incompatible`, `jobs.template.missing`, `jobs.instance.*`) |
| Generator (same project, user decision) | `[JobTemplate]` classes found next to `[MultiJobs]`; `TemplateParser` / `TemplateModel` / `TemplateEmitter`. Per template: an adapter `IJob` (descriptor = template key, class-level `[JobDisplay]` / `[ScheduleBounds]`, no trigger), a `JobTemplate<TTemplate, TParameters>` definition (type info from the author's context, ⚑J18), a parameter manifest (public properties incl. base types: name, C# type, `JobParameterKind`, required = non-nullable without a ctor default or `[Required]`, YFex.Validation attributes as text, enum members, element kind, `SecretRef` = secret), typed keys `{last namespace segment}JobTemplates.{class minus Job/Template}` and an internal `t.AddGeneratedTemplates()` (registers definitions + adapter jobs). Template keys count in YJOB002. New diagnostics YJOB007 (no / wrong `Json`), YJOB008 (context lacks `[JsonSerializable(typeof(TParameters))]`), YJOB009 (key with `#`, version < 1, not a concrete class, not exactly one `IJobTemplate<T>`) |
| Instances (04 §4) | `IJobInstances`: `CreateAsync<T>(JobInstanceRequest<T>, caller, approval?)`, `UpdateAsync<T>(key, request, …)` (full replacement; scope and template cannot change), `DeleteAsync` (also for a missing template), `GetAsync`, `ListAsync(JobInstanceSelector{Template, Scope (within), CreatedBy, ProblemsOnly})`, `FireAsync` / `PauseAsync` / `ResumeAsync` (`jobs.run-now` / `jobs.pause` + the template permission, checked — 04 §4 sent them to `IJobControl`, which checks no permission), `TryGetParameters<T>`. `JobInstanceRequest<T>(Template, Name, Scope, Trigger preset, Parameters)` + `Schedule`, `Calendar`, `CalendarMode`, `Enabled`, `Reason`. Result `JobInstanceResult` (`Created`, `Updated`, `Deleted`, `Accepted`, `NotFound`, `Refused`, `Denied`, `NeedsApproval`) with the key, typed violations and approvals. Write order: authorizer (verb: create / edit own / edit any, + template permission, in the instance's scope, with `CreateJobInstance<T>` / `EditJobInstance<T>` / … ) → raw non-preset schedule needs `WriteCron` → validation, all together: `Name`, `Parameters.*` (YFex.Validation on the parameter type), `Schedule` (preset not offered), `Schedule.*` (template bounds, `JobSettingsChecks.CheckOverride`) → `IJobControl.UpsertRowAsync` (change policy `Create`/`Edit`, one row write with `PayloadJson` = parameters, `InstanceJson` = template, version, name, created/updated by/at). Owner = `JobOwner.User(caller.Name, scope)`; an edit by another user keeps the owner. Key `{template}#{ULID}` (⚑J17): internal `Ulid` over `TimeProvider` + `RandomNumberGenerator` (no ULID type exists in YFex core, YFex.Tenancy or YFex.Validation) |
| Versions, missing templates (04 §4) | The adapter reads and validates the payload before resolving the body; failure → `JobOutcome.Failed("jobs.template.incompatible: …", retry: false)` (row stays active, next natural fire). Missing templates keep the DP behaviour (`jobs.template.missing`). `JobTemplatesStartup` (`IHostedLifecycleService`): the template set is built in `StartingAsync` (duplicate keys fail start-up); in `StartAsync` every instance that cannot run gets its problem as `LastStatus = Failed` / `LastError` (no audit record, no attempt change), so `JobStatus`, `IJobInstances` (`JobInstance.Problem`, message notes the saved version) and the catalog show it before the first run. Rows of a code job used as a template (DP rows that Templates did not write) are not judged |
| Catalog (05 §2, ⚑J25) | `JobCatalogEntryKind.Template` entries for every registered template (display, permission, bounds + presets, `JobCatalogTemplate`: version, manifest, instance and problem counts at/beneath the scope, `CallerCanCreate`); `JobCatalog.Problems` (`JobCatalogProblem`: instance, template, name, scope, problem); JSON: `template` block (version, counts, parameters with fields/kind/required/secret/rules/values) and a top-level `problems` array — parameter values never appear |
| Seam (04 §5) | `JobActionRequest.Message` (`JobInstanceAction`, the per-template action) + a new constructor; `IJobActionAuthorizer.AuthorizeAsync(request, ct)` (default interface method → `Authorize`) used by every instance write; `JobInstanceAction` (`Operation`, `Template`, `Instance`, `Scope`, `Owner`, `Caller`) and `CreateJobInstance<T>`, `EditJobInstance<T>`, `DeleteJobInstance<T>`, `RunJobInstance<T>`, `PauseJobInstance<T>` live in Templates (the generator cannot emit into the bridge's namespace, and Templates must not reference Authorization) |
| `SecretRef` (05 §1.2, type only) | `readonly record struct SecretRef(Name)` (validated name, JSON string converter) so the manifest can mark secret fields and payloads/audit hold names only; `IJobSecrets`, naming and cleanup stay D2 |
| Bridge (04 §1, 04 §5, ⚑J19 A + C) | New `src/YFex.Jobs.Templates.Authorization` (net11.0, AOT-compatible; → Templates, YFex.Authorization.Public, YFex.Authorization.Generator as analyzer). `JobPermissions` `[PermissionCatalog]` with the 8 verbs of 04 §5. `AuthorizationJobCaller : JobCaller` (holds `IAuthorizationContext`; `Name` = actor subject) + `context.AsJobCaller()`. `AuthorizationJobActionAuthorizer`: ConfigureSystem → the job's `[UserConfigurable(Permission)]` else `jobs.system.configure`; WriteCron → `jobs.schedule.cron`; instance verbs → `jobs.instances.create` / `.edit` / `.edit-any` / `jobs.run-now` / `jobs.pause` **and** the template permission; unparsable ids deny. Caller in the instance's scope: `IAuthorizationContextFactory` is in the YFex.Authorization runtime, not `.Public`, so the bridge takes `JobAuthorizationOptions.ResolveInScope(caller, scope)`, called inside `ScopeOverride.Enter(scope)` (apps pass `factory.Create(caller.Principal, caller.Token)`); without it a caller is used as is at or beneath the scope it was resolved in and denied elsewhere (fail closed). `AuthorizeAsync` then asks `IMessageAuthorization` (optional DI service) with the action message when `HasPolicy` — so `b.ForMessage<CreateJobInstance<SalesReportJob>>()` adds requirements. `t.UseAuthorization(a => …)`; `JobPermissionValidation` fails start-up (`JobsConfigurationException`) for template permission ids that do not parse (`StartingAsync`, before the scheduler) and for `[UserConfigurable(Permission)]` ids (`StartAsync`) |
| Engine (additive) | `[JobDisplay]` / `[ScheduleBounds]` may target classes; `InternalsVisibleTo YFex.Jobs.Templates` (bounds check before the change policy); audit values of instance rows (`ScheduleCreated/Updated/Deleted` and `JobAuditAction.Created/Updated/Deleted`) are `schedule|parameters=…|instance=…` instead of the schedule only |

Contract changes: Abstractions — attribute targets of `JobDisplayAttribute`, `ScheduleBoundsAttribute`. Templates (public, additive) —
the types above; `JobActionRequest` constructor + `Message`; `IJobActionAuthorizer.AuthorizeAsync`; `JobTemplatesBuilder.Jobs`,
`Add(JobTemplate)`, `Add(IEnumerable<JobTemplate>)` (its constructor now takes the jobs builder, internal); `JobCatalogEntry.Template`
/ `CallerCanCreate`; `JobCatalog.Problems` + constructor overload; `JobCatalogService` takes the template set and instances; JSON
format version stays 1 (fields added). Behaviour changes: instance audit values include parameters and the instance record;
`AddTemplates` also registers `IJobInstances`, `JobTemplateSet` and a hosted lifecycle service; the catalog does not list a
template as a system job.

Tests: 108 → 120 Product A (12 new in `PhaseD1Tests.cs`; templates in `PhaseD1Jobs.cs`): an admin creates an instance (ULID key,
record, preset round-trip, one row) and it runs with its parameters under its scope; audit carries the parameters with the secret
by name; list/update/pause/resume/delete; invalid name/parameters refused as `Name`, `Parameters.Recipients`, `Parameters.Days`,
too-frequent preset as `Schedule.Shortest`, a preset the template does not offer as `Schedule`, wrong template/type and unknown
template, nothing written; a user without the template permission (and one without the verb) is `Denied`, own vs other's instance
(`edit` / `edit-any`), run-now and pause verbs, cron needs `jobs.schedule.cron` unless the schedule is an allowed preset, a store
caller is allowed in its store and denied at another, deny-all default; bridge with `ResolveInScope` (runs inside the scope
override), a message-gate policy on `CreateJobInstance<T>`, a system job's `[UserConfigurable(Permission)]` vs `jobs.system.configure`,
a bad template permission id failing start-up; an incompatible stored instance fails every run with `jobs.template.incompatible`
(no retry, active) while other jobs keep running, problems recorded at start for not-yet-due and missing-template rows and shown in
`JobStatus`, `IJobInstances` and the catalog, an edit fixes it and it runs, a missing-template instance can be deleted but not run,
a raw DP row is not judged; catalog template entry with the manifest (rules, enum values, secret field) and the JSON export without
secret values; ULID format and time order; generator diagnostics YJOB007–009 and a clean template (Roslyn driver; the test project
now references the generator assembly and Microsoft.CodeAnalysis.CSharp 4.11). 20 Worker tests green. AOT smoke adds a generated
template (`smoke.sales-report`): create, run with parameters, refused parameters with typed paths, an incompatible row failing with
`jobs.template.incompatible`, the catalog manifest + problem + JSON, and the Authorization bridge (verbs + template permission,
scope, cron, message policy, generated `JobPermissions`): 0 IL/AOT warnings, `AOT smoke OK`.

Known gaps: no `IJobNotifier` — D1 meets "fails each run and notifies" with failure + audit + `JobStatus`/catalog; notifications
(⚑J9, ⚑J28) are D2. Change origins (⚑J27: `AllowChangesFrom`, `[UserConfigurable(Origins)]`, central lock) are not built. Run-as
(instances run with no actor), the secret store bridge, owner-filtered history and command templates are D2. Template permission
ids are checked for syntax only: a well-formed id no catalog declares is never granted and not reported. Scope re-resolution has
no cache (one `ResolveInScope` call per check). Only `[JobDisplay]` / `[ScheduleBounds]` are read from a template class; timeout,
retry, window, … for templates go through fluent `.Job(templateKey, …)` or configuration, and other attributes on a class are
silently ignored. Instances from definition sets (DP6 `set.Instance(...)`) have no typed Templates helper yet (rows only). A
template key colliding with a code job of another assembly is not detected (the registry keeps the first). The manifest uses member
names, not JSON names from `[JsonPropertyName]` or a naming policy. The start check writes the problem only when it differs from the
row's last error and adds no audit record. EF still has no migration.

## 2026-11-03 · JT-P0 · built

- Built: new `YFex.Jobs.Templates` (catalog, presets, user settings, action authorizer seam); engine `[UserConfigurable]`, `[JobDisplay]`, pause until (was phase D0)
- Decisions: taken ⚑J55 (D0 build-time choices, confirmed before D1)
- Tests: YFex.Jobs.Tests 108/108; AOT smoke 0 warnings
- Next: JT-P1

### Record (Plan D, "Phase D0 built (user surface, new package `YFex.Jobs.Templates`)")

Built in the YFex.Jobs repo on top of the committed phase DP (e54da44); no other repository changed. New project
`src/YFex.Jobs.Templates` (net11.0, `IsAotCompatible`, references `YFex.Jobs` only), in `jobs.slnx`; tests in
`tests/YFex.Jobs.Tests/PhaseD0Tests.cs`.

| # | Built as |
|---|---|
| S5 surface (core) | Abstractions: `[UserConfigurable(JobSettingKinds, Permission = …)]`, `[JobDisplay(nameKey, Description, Category)]`, `[ScheduleBounds(Presets = …)]`; types `SchedulePresets` (flags: `Every`, `Daily`, `Weekly`, `BusinessDays`, `Monthly`, `MonthlyLastBusinessDay`, `All`), `JobDisplay`, `JobUserConfigurable`; `ScheduleBounds.Presets` (default `All`), `JobDescriptor.Display/UserConfigurable`, `EffectiveJobSettings.Display/UserConfigurable`. Generator emits all three. Fluent `JobBuilder.Display(…)`, `.UserConfigurable(…)`, `ScheduleBoundsBuilder.Presets(…)` (also for `Job<T>`). Fluent replaces the attribute's display and configurable set; `Presets` may only narrow (`jobs.bounds.widen`); configuration, definition sets and per-scope layers refuse display/configurable (`jobs.surface.outside-code`) as they refuse bounds. The plan's `JobSetting` is the existing `JobSettingKinds` (same four members) |
| Catalog (⚑J25) | `IJobCatalog.GetAsync(scope, JobCaller)` → `JobCatalog` of `JobCatalogEntry`: key, kind (`System`; `Template` reserved for D1), group, display keys, configurable settings, permission, bounds incl. allowed presets, per-scope set, scope, row state, and `JobCatalogValue<T>` (value, `ValueSource`, scope) for schedule, enabled (+ `PausedUntil`), window and calendar, the recognised `Preset`, and the caller's `CallerCanChange` / `CallerCanWriteCron`. Built at run time from `JobRegistry.All` + `JobSettingsCatalog` + `JobOverrides` + the rows, so fluent, configuration, definitions and overrides are included. Value scope: the schedule from the row (`OverrideScope`) or the most specific override record; other values the widest parent scope that resolves to the same value from the same layer. `JobCatalogJson.WriteAsync / WriteFileAsync / ExportAsync(path, scope, caller)` writes `jobs-catalog.json` (format version 1) with `Utf8JsonWriter` |
| S6 presets (⚑J14) | `SchedulePreset` (`Every(TimeSpan)` / `Every(n, ScheduleUnit)`, `DailyAt`, `WeeklyOn`, `BusinessDaysAt(time, holidays?)`, `MonthlyOn`, `MonthlyLastBusinessDay(time, holidays?)`, optional zone: IANA, `"scope"` or null = the job's zone) → `Compile()` → `CompiledSchedule` (trigger + calendar + mode): Interval · Fixed · Cron `m h * * d,d` · Cron `m h * * 1-5` + holiday calendar, `Skip` · Cron `m h d * *` · Cron `m h L * *` + weekends and holidays, `Previous`. A preset without a calendar compiles to an empty calendar, which clears the previous preset's. `SchedulePreset.TryRecognize(schedule, calendar, mode, out preset)` maps back (value equality, normalised: `Every(120, Minutes)` = `Every(2, Hours)`); anything else is shown as cron. Preview: `IJobUserSettings.PreviewAsync(job, preset, count)` over `IJobControl.PreviewAsync` |
| Pause until | Engine: `JobSettingsChange.Until` (only with `Enabled = false` and in the future, else `jobs.enabled.until-invalid`), `JobOverrideRecord.EnabledUntil` (in-memory, KeyValue `StoredOverride`, EF `OverrideEntity` column). An expired enabled override is ignored when settings resolve; the scheduler loop ends it (`JobControl.EndExpiredPausesAsync`: override removed, settings re-resolved, rows reactivated, `OverrideReset` + `JobAuditAction.Reset` by `scheduler`) and waits no longer than the next end. One user action = one `ScheduleOverridden` + one `Changed` record whose value says `enabled false until …`. Templates: `IJobUserSettings.PauseUntilAsync` |
| S7 user settings | `IJobUserSettings.ChangeAsync(JobRef, JobUserChange{Preset \| Schedule, Enabled, Window, Calendar, CalendarMode}, reason, JobCaller, approval?)`, `ResetAsync(JobRef, JobSettingKinds, …)`. Order: registered → not an instance → `UserConfigurable` set (`jobs.user.not-configurable`) → every requested setting exposed (`jobs.user.setting-not-configurable`) → `IJobActionAuthorizer` `ConfigureSystem` with the job's permission (`Denied`) → preset allowed by the bounds (`jobs.preset.not-allowed`; a raw schedule that is a preset gets the same check, any other raw schedule needs `WriteCron`) → `IJobControl.ChangeAsync` (code bounds → change policy → persisted override at the `JobRef`'s scope → audit with the caller's name). A preset sets its calendar; a schedule reset also resets the calendar unless the job exposes `Calendar` itself. Result `JobActionResult` (`Accepted`, `NotFound`, `Refused`, `NeedsApproval`, `Denied`) with typed violations |
| Seam (04 §5) | `IJobActionAuthorizer.Authorize(in JobActionRequest{Action, JobKey, Permission, Scope, Caller})` → `JobActionDecision`; `JobAction` = the 04 §5 verbs; `JobCaller` (abstract: `Name`; `JobCaller.Named(…)`; the D1 Authorization bridge derives a caller holding the `IAuthorizationContext`). Default `DenyAllJobActions`; `jobs.AddTemplates(t => t.AllowAllActions())` or `t.UseActionAuthorizer(…)` |

Contract changes (engine, additive): attributes `UserConfigurable`, `JobDisplay`, `ScheduleBounds.Presets`; types `SchedulePresets`,
`JobDisplay`, `JobUserConfigurable`; members `ScheduleBounds.Presets`, `JobDescriptor.Display/UserConfigurable`,
`EffectiveJobSettings.Display/UserConfigurable`, `JobSettingsChange.Until`, `JobOverrideRecord.EnabledUntil`,
`JobOverrides.NextExpiry`, `JobSettingCodes.SurfaceOutsideCode/UntilInvalid`; fluent `Display`, `UserConfigurable`, `Presets`;
optional `SchedulerHost` constructor parameter `JobOverrides`. Behaviour changes: none for apps that do not use them, except that
the scheduler loop also wakes for the end of a "pause until".

Decisions made while building (Plan D did not name them; confirm or revise in D1): the plan's `JobSetting` is `JobSettingKinds`;
the caller on the user surface is the abstract `JobCaller` (audit name + whatever the authorizer needs), not a string; "pause until"
is the plan's `Enabled = false` with `Until` (the row is `Disabled` until then, not `Paused`) and is authorized as changing the
Enabled setting (`ConfigureSystem`), not as `jobs.pause`; a preset owns the calendar it compiles to; a raw schedule that is an
allowed preset needs no cron permission.

Tests: 93 → 108 Product A (15 new in `PhaseD0Tests.cs`: the catalog lists the three configurable jobs (not the developer-only one)
with display keys, configurable settings, permission, bounds, presets, value sources and scopes — attribute, configuration at a
store, override at the tenant and at a site — fluent surface equal to the attribute one, and the same in the JSON export; each of
the seven preset shapes compiles to the expected trigger and round-trips; each preset round-trips through the store and the
catalog, and a preview lists business days at 08:00 in the job's zone; a site value overrides the tenant and resets back to it,
then to the code default; a disallowed preset (and a raw schedule that is one) is refused, cron needs its permission, unexposed
settings and non-configurable jobs are refused, code bounds still apply, nothing is written; user actions are denied by default;
pause until disables one store, is audited once and ends by itself; pause until survives a KeyValue restart; display/configurable
are code only and fluent presets may only narrow). AOT smoke adds a generated user-configurable per-scope job, the catalog, all
six presets round-tripping, tenant/site changes + reset, a refused preset, a preview, pause until and the JSON export.

Known gaps: `yfexjobs catalog --out` is not built — the CLI cannot load a host's jobs (its commands are stubs); hosts export with
`IJobCatalog.ExportAsync(path, scope, caller)`. Templates do not appear in the catalog until D1 (`[JobTemplate]`, parameter
manifest). Change origins (⚑J27: `AllowChangesFrom`, `[UserConfigurable(Origins)]`, central lock) are not built. Only the D0
decision rule is in the default authorizer: the real permission checks (`stock.jobs.configure`, `jobs.system.configure`,
`jobs.schedule.cron`) come with `YFex.Jobs.Templates.Authorization` in D1. A job without `[PerScope]` takes user changes only at
its own scope (the engine records them unscoped), so installation-level (DP11) user changes are not possible yet. The value scope
of a configuration or fluent value is derived by walking parent scopes (exact for overrides). The preset's default zone comes
from the resolved settings, not from a schedule override on the row. The catalog reads the store once per job. A pause end whose
re-resolution fails stays recorded and is retried every poll without a log line. EF still has no migration (now also
`EnabledUntil`).

## 2026-11-03 · J-P8b · built

- Built: YFex.Jobs engine prerequisites DP1–DP11 (was phase DP)
- Decisions: followed ⚑J17–J28
- Tests: YFex.Jobs.Tests 93/93; Worker 20/20; AOT smoke 0 warnings
- Next: JT-P0

### Record (Plan D, "Phase DP built (engine prerequisites in `YFex.Jobs`)")

Decisions confirmed by the user before coding: every ⚑ in decisions.md (see the entry above). Built in the YFex.Jobs repo on top of
the uncommitted phase-8 code; nothing in other repositories changed.

| # | Built as |
|---|---|
| DP1 | `JobKeys.Instance(template, id)` / `TryGetTemplate` (Abstractions); `JobRegistry.Register` rejects keys with `#`; `TryGetDescriptor` / `TryResolve` derive an instance descriptor from its template (`JobDescriptor.ForInstance`, `TemplateKey` set), so run slots, coalescing, history and audit are per instance; `JobSettingsCatalog.Get` falls back to the template's settings. Fire-now of an instance uses its own row |
| DP2 | `JobContext.Payload<T>()` reads `PayloadJson` with the `JsonTypeInfo<T>` registered by `jobs.AddPayloadType(Context.Default.T)` (`JobPayloadTypes`); `ctx.Payload(typeInfo)` overload; unregistered type → clear exception. `JobOutcome.Failed(reason, retry: false)` = recorded failure, no retry, next natural fire (used for incompatible templates / lost run-as in D1–D2) |
| DP3 | `ScheduleRow.TemplateKey`, `InstanceJson`, `DefinitionSource`; `JobView.TemplateKey`/`DefinitionSource`; `JobSelector.Template`; in-memory, KeyValue (`StoredSchedule`) and EF (columns + `Calendar` text column, still no migration) |
| DP4 | `IJobControl.ChangeAsync(JobRef, JobSettingsChange{Schedule, Enabled, Window ("" = none), Calendar, CalendarMode})` and `ResetAsync(JobRef, JobSettingKinds)`. Overrides are `JobOverrideRecord`s per (job, scope) in the store (`IJobStore.GetOverridesAsync` / `SaveOverrideAsync`; KeyValue `override/` keys, EF table `yfex_job_overrides`). Enabled/window/calendar become the highest settings layer (`ValueSource.Override`, resolved exact scope > parents > unscoped) through `JobOverrides` + the bootstrapper (re-resolved and validated before saving; an undefined window is refused and nothing changes). Schedules keep the phase-8 row path, and the records let a reset at a store restore the tenant's override, else the resolved setting. Order: bounds (`CanDisable` enforced for system rows) → change policy (`JobChangeKind.Change/Reset`) → persist → audit (`ScheduleOverridden` / `OverrideReset` + `JobAuditAction.Changed/Reset`). Pause/resume now go through the change policy (`JobChangeKind.Pause/Resume`, approval overloads). Calendar is a full setting: fluent `.Calendar(spec, mode)`, configuration `Calendar: { Days, Dates, Holidays, Include, Mode }`, overrides; `PlanRow` copies it to rows |
| DP5 | `IJobStore.DeleteScheduleAsync`; `IJobControl.UpsertRowAsync(JobRowDefinition)` (template's bounds + change policy `Create`/`Edit`; `CanDisable` not enforced for user rows) and `DeleteAsync` (instances only; `Delete` policy; history kept; `ScheduleDeleted` audit; `JobAuditAction.Created/Updated/Deleted`) |
| DP6 | `JobDefinitionSet.Row(JobRowDefinition)` / `Rows`: rows validated with the rest of the set (unknown template, bounds, change policy) and written in the same `UpsertSchedulesAsync`; rows a source created and no longer lists are deleted after the write |
| DP7 | `TimeZone = "scope"` on Fixed/Cron: `JobScopeTimeZones` resolves `IJobScopeTimeZones` services, then `jobs.ScopeTimeZone(...)` / `YFex:Jobs:ScopeTimeZones:{scope}` (most specific wins), then opt-in `SchedulerOptions.UseDeviceTimeZone` for the installation's own scope; unscoped rows use the published installation's scope. Unresolved at start → `JobsConfigurationException` naming the scope |
| DP8 | `IJobControl.PreviewAsync(job, count, schedule?, calendar?, mode?)` → `JobFirePreview` (UTC, local, zone, moved by window); uses the same `JobFireTimes` (jitter) and calendar as the scheduler; windows move a fire to the opening |
| DP9 | `CalendarExclusionMode.Previous`. Also fixed: `Skip` now really skips to the next natural occurrence (before, an excluded day still fired); calendar rules combine with OR (dates, weekdays, holidays); holiday calendars via `IJobHolidayCalendar` / `jobs.DefineHolidays(name, dates)` (the old provider was a TODO that matched nothing) |
| DP10 | `JobPlacements` (`local`, `central`, `site-broker:active`, `terminal`); default `IJobPlacement` is now `InstallationJobPlacement` over `LocalInstallation.Current` (+ optional `IActiveSiteBroker`); no identity published → everything is here, as before; explicit `[RunsOn(JobPlacements.Local)]` runs an unscoped row inside the installation's scope. `JobContext.Occurrence` (job, scope, due UTC without this installation's jitter, `IsScheduled`, `Key`) |
| DP11 | installation-level settings: `jobs.ForInstallation(id, …)` and `YFex:Jobs:Installations:{id}` (reserved key) for `SchedulerOptions.InstallationId`, else the published installation id; precedence overrides > definitions > installation (configuration, fluent) > configuration > fluent > attribute. `ScopeTimeZones` is another reserved key |

Contract changes: `IJobStore` + 3 members; `IJobControl` + `ChangeAsync`, `ResetAsync`, `UpsertRowAsync`, `DeleteAsync`,
`PreviewAsync`, pause/resume approval overloads; `JobChangeKind` + `Pause/Resume/Create/Edit/Delete/Change/Reset`;
`AuditKind.ScheduleDeleted/OverrideReset`; `JobAuditAction` + 5 values; `EffectiveJobSettings.Calendar/CalendarMode`;
`JobOutcome.NoRetry`; new types `JobKeys`, `JobOccurrence`, `JobOverrideRecord`, `JobSettingsChange`, `JobSettingKinds`,
`JobRowDefinition`, `JobFirePreview`, `JobPlacements`, `IActiveSiteBroker`, `IJobScopeTimeZones`, `IJobHolidayCalendar`,
`JobPayloadType(s)`, `JobScopeTimeZones`, `InstallationJobPlacement`.

Behaviour changes: calendar `Skip` skips; calendar rules OR together; with a published installation identity,
`[RunsOn("central")]` / `"terminal"` / `"site-broker:active"` jobs run only on that role (before: everywhere); a code
job key containing `#` fails registration; a row of an unregistered template fails each run with
`jobs.template.missing` (no retry, stays active) instead of being dead-lettered and parked.

Tests: 93 Product A (10 new in `PhaseDPTests.cs`: two instances with their own payloads + bounds + delete, window/enabled/
schedule change and reset across tenant and site, pause refused by policy + `CanDisable`, definition rows all-or-nothing
and removal, scope zones in two stores + missing zone at start, preview equals real fires with jitter/calendar/window,
last business day before a holiday + `Skip`, installation settings + jitter-free occurrence, missing template, KeyValue
restart keeps overrides and instance rows) and 20 Worker, all green. AOT smoke adds an instance row with a typed payload,
change + reset, preview, a scope zone, a configured calendar with holidays: 0 IL/AOT warnings, `AOT smoke OK`.

Known gaps: instance rows are changed only through `UpsertRowAsync` (`ChangeAsync`/`ResetAsync` refuse them; no
per-instance window yet); definition sets cannot carry enabled/window overrides (schedules only, as in phase 8);
KeyValue writes and the definition-row deletions are not one transaction; `InstallationJobPlacement` is not covered by a
test (the installation identity is process-wide); `ctx.Scope` of a `local` job stays empty (only the ambient scope is the
installation's); the generator still emits a `[JsonSerializable]` context the System.Text.Json generator never sees
(`AddPayloadType` is the supported path, ⚑J18); fallback placement (`Fallback`, `FallbackAfter`) is A2 phase 10; EF has
no migration for the phase 6–DP columns and the overrides table; the CLI still does not use `IJobControl`.

## 2026-11-03 · docs · decided

- Decisions: user decided ⚑J5, ⚑J9, ⚑J14, ⚑J17, ⚑J18, ⚑J19, ⚑J20, ⚑J21, ⚑J22, ⚑J23, ⚑J24, ⚑J25, ⚑J26, ⚑J27, ⚑J28

### Record (Plan D, "Decisions taken (docs only)")

The user decided every open question in decisions.md: ⚑J5 separate package; ⚑J9 notifier seam only, concrete kinds later in their
own projects; ⚑J14 presets for everyone, cron gated by `jobs.schedule.cron` through YFex.Authorization; ⚑J17
`{template}#{ULID}`; ⚑J18 author-supplied `JsonSerializerContext` (MemoryPack rejected: parameters must stay readable JSON
for configuration, central, audit and the catalog, and its runtime formatter provider failed the AOT gate in phase 6);
⚑J19 fixed verbs + template permission (A) plus optional per-action `ForMessage<…JobInstance<T>>` policies (C); ⚑J20
instance columns on the row; ⚑J21 the scope's configured zone first for every placement, device zone only for `local`
jobs; ⚑J22 never pause on a lost run-as permission — fail and notify on each run; ⚑J23 separate Cryptography bridge;
⚑J24 command templates in D2; ⚑J25 run-time catalog; ⚑J26 scope vs placement with installation-local jobs and the
fallback chain in A2 phase 10; ⚑J27 configurable change origins, local wins unless central locks; ⚑J28 repeat limit
with count and "recovered". Checked on the way: YFex.Time owns no time zones; YFex.Authorization accepts hand-written
manifests (`PermissionCatalogs.Register`) and merges `ForMessage` rows into one policy per type; YFex core's
`LocalInstallation.Current` gives the installation id, role and scope. Incompatible or missing templates: fail and notify
on each run, like ⚑J22 (user, same day). Blocker for D2 unchanged (run-as authorization context).

## 2026-11-03 · docs · built

- Built: Plan D revised against phase 8; phase DP added; ⚑J17–J25 opened

### Record (Plan D, "Revised against the built phase 8 (docs only)")

Read the phase-8 code (`JobOwner`, `JobRef`, `IJobControl`, `IJobChangePolicy`, `JobRegistry`, `ScheduleRow`,
`JobContext`, `CalendarSpec`, `IJobStore`) and the sibling contracts the plan names (YFex.Authorization.Public
`IAuthorizationContext`, `IPermissionDirectory`, `[PermissionCatalog]`; YFex.Cryptography `ISecretStore`; YFex.Cqrs
`IDispatcher`). Changes: added phase DP (nine engine prerequisites the registry, payload, override, store and
definition code do not yet support); dropped the `.Validation` package (Validation is already in Jobs core); replaced
per-template generated permissions with fixed verbs + the template's permission (generators cannot share a permission
catalog); moved run-as into the template adapter (no core change; conditions stay sync); added template versions,
missing templates, secret naming and cleanup, notification queueing, command templates as a bridge (pulls A2 E4's
adapter forward), and the run-time catalog. Opened ⚑J17–⚑J25. Found that no supported way to build an ambient
authorization context for a stored actor has been confirmed in YFex.Authorization; D2 must not start until it is.

## 2026-11-03 · J-P8a · built

- Built: YFex.Jobs system-job engine (ownership, code bounds on YFex.Validation, change policy, per-scope fan-out, definition sets)
- Decisions: followed ⚑J15, ⚑J16; user decided ⚑J54
- Tests: YFex.Jobs.Tests 83/83; Worker 20/20; AOT smoke 0 warnings
- Next: J-P8b

### Record (Extensions Plan A2, "Phase 8 built (system-job engine)")

Decisions confirmed by the user before coding: `JobOwner` is a struct (kind, creator, scope); per-scope jobs take their
scopes from an `IJobScopeSource` seam with a built-in named list (YFex.Tenancy has no roster); NeedsApproval applies
nothing and is resubmitted with an approval; `IJobDefinitionSource` is pull + change notification, with push through the
same applier, as a new `ValueSource.Definition` layer above configuration. Every new setting exists as an attribute, a
fluent method and a `YFex:Jobs` key, with its source in `EffectiveJobSettings`. Push lives on `IJobDefinitions` in core
(not on `IJobControl`, which is in Abstractions and cannot see the definition types).

| # | Built as |
|---|---|
| D1 | `JobOwner` (`System` / `User(createdBy, scope)`, `JobOwnerKind`) on `ScheduleRow`, `JobView`, `JobStatus`; `JobSelector.Owner` filter; in-memory, KeyValue (`OwnerKind`, `OwnerCreatedBy`, `OwnerScope`) and EF (same columns, still no migration). Code rows are `System`; creating user rows is Plan D |
| D3 code bounds | ⚑J15: `[Validatable] JobSettingsProposal` in core (`Configuration/JobSettingsProposal.cs`) with value rules (`CronText`, `IanaZoneId`, `PositiveDuration`, `NonNegativeDuration`, `TimeOfDay`, `AtLeastOne`) and invariants (schedule usable, bounds, jitter vs gap, signals); codes in `JobSettingCodes` (`jobs.*`), path = setting, args = actual/bound. `ScheduleBoundsChecker` and `JobSettingsResolver.CheckOperations` are gone. `JobSettingViolation` (job key, scope, source, typed `Violation`, readable message — wording kept); `JobsConfigurationException.Violations` (+ `Errors` strings as before); `JobControlResult.Violations` / `Approvals` |
| D3 change policy | ⚑J16: core seam `IJobChangePolicy.Evaluate(in JobChangeContext)` → `JobChangeDecision` (Allowed / Warned / NeedsApproval(`JobApprovalRequest[]`) / Denied(ValidationResult)), default `AllowAllJobChangePolicy`, `jobs.UseChangePolicy(…)`. `IJobControl.OverrideAsync(job, schedule, reason, caller, JobChangeApproval?)`: Validation → `Refused`; policy Denied → `Refused`; NeedsApproval → `JobControlStatus.NeedsApproval` unless the approval grants every requested permission. Audited as `ChangeRefused` / `ChangeNeedsApproval`; an approved override records the approver. Bridge `YFex.Jobs.Rules`: `ScheduleChange` situation (`[RuleTier] Tenant`, `[RuleTier] Site` from the scope's least-specific rungs, `Today`, `JobKey`, `Group`, `Actor`, `[Requested] IntervalMinutes` = shortest gap, `Disable`, `UserOwned`), `RulesJobChangePolicy<T>`, `jobs.UseChangeRules(host)` / `UseChangeRules(host, factory)` |
| D5 | `[PerScope("sites")]` / `.PerScope(name)` / config `PerScope`; scope sets from `IJobScopeSource` (DI, first non-null wins) else `jobs.ScopeSet(name, …)` / `YFex:Jobs:ScopeSets:{name}: ["0=acme/1=s1", …]`. One row per scope (`ScopeAdded` audit); a scope outside the job's `[ScopedTo]` scope is skipped and logged; a scope that leaves the set → row `Disabled` (`ScopeRemoved`), kept; `IJobControl.RefreshScopesAsync(jobKey?)` re-reads. Runs enter the row's scope (`ScopeOverride.Enter`). Per-scope settings: `YFex:Jobs:Scopes:{scope}:{job | Defaults | Groups | Windows}` (new reserved keys `Scopes`, `ScopeSets`) and fluent `jobs.ForScope(scope, s => s.Job(…).Defaults(…).Group(…).DefineWindow(…))`; order = exact scope > parent scopes > unscoped, then job > group > defaults, then definitions > configuration > fluent > attribute. Bounds and `PerScope` stay whole-job. Per-scope windows resolve the same way (`JobWindows.TryGet(name, scope)`, closes the phase-7 gap). Overrides per scope: `JobRef` (key + scope, implicit from string, so existing calls compile) on `IJobControl`; a row records `OverrideScope`, and an override at X updates the rows within X unless their own override is more specific. No overlap, coalescing, jitter offset and late flags are per row (run key = job key + scope) |
| D6 | `IJobDefinitionSource` (`Name`, `LoadAsync`, `Watch(Action)`), `DelegateJobDefinitionSource`, `jobs.AddDefinitionSource(…)`; push `IJobDefinitions.ApplyAsync(set)` / `AppliedVersion(source)`. `JobDefinitionSet(source, version)` with `Job`/`Defaults`/`Group`/`ForScope`/`DefineWindow`/`ScopeSet`/`Override(job, schedule, reason, approval?)` and `FromConfiguration(source, section)` (same shape as `YFex:Jobs`). The whole set is resolved and every override checked (bounds + change policy) first; any violation rejects all of it (`DefinitionsRejected`, nothing written). Otherwise settings are swapped and rows + overrides written in one `IJobStore.UpsertSchedulesAsync` under the schedule lock (`DefinitionsApplied`). A later set from the same source replaces its layer |

Contract changes: `IJobStore.UpsertSchedulesAsync` (in-memory: one lock; EF: one `SaveChanges`; KeyValue: index, then
row by row); `ScheduleRow`/`JobView.Owner` + `OverrideScope`; `JobSelector.Owner`; `IJobControl` takes `JobRef` and gained
the approval overload and `RefreshScopesAsync`; `JobControlStatus.NeedsApproval`; `ValueSource.Definition`;
`EffectiveJobSettings.PerScope` / `Scope`; `JobDescriptor.PerScope`; `JobSummary.Scope`; `JobStatus.Owner`; new
`AuditKind` values `ChangeNeedsApproval`, `ChangeRefused`, `DefinitionsApplied`, `DefinitionsRejected`, `ScopeAdded`,
`ScopeRemoved`. Jobs.Abstractions now references YFex.Validation (YFex core only, no new ecosystem edge); Jobs core
references the YFex.Validation generator as an analyzer; Jobs core never references YFex.Rules.

Behaviour changes: an invalid cron or unknown zone now reads "'…' is not a valid cron expression" / "unknown IANA time
zone id '…'" instead of Cronos' exception text (other messages keep their wording); the EF unique index is
`(JobKey, Scope)` instead of `JobKey`, and the EF upsert of a new row matches on key + scope; overrides store
`OverrideScope`; new rows take the resolved retry policy; `[OnStopping]` on a per-scope job runs once per active row.

Tests: 83 Product A (13 new in `Phase8Tests.cs`: the three acceptance checks, overrides most-specific-wins, per-scope
configuration and windows, scope source refresh, change rules with approval and denial, pulled source with change
notification, definition set from configuration, typed configuration violations, `PerScope` in three layers with
sources, owner round-trip through the in-memory and KeyValue stores, unscoped jobs unchanged) and 20 Worker, all green.
The AOT smoke covers the typed refused violation, per-scope fan-out under each site's scope, per-scope configuration,
change rules NeedsApproval + approved resubmit, and an all-or-nothing definition set: 0 IL/AOT warnings, `AOT smoke OK`.

Known gaps: the KeyValue store writes a batch row by row (a crash mid-batch leaves some rows written; a pulled set is
re-applied at the next start, a pushed set is not persisted); applied definition layers live in memory; the scopes of a
seam are re-read only at start, on reload and on `RefreshScopesAsync`; pause/resume do not go through the change policy;
there is no "reset to inherited" for a scope's override yet (Plan D S7); `ScheduleChange.Actor` is the caller string
(no roles); EF still has no migration; the CLI still does not use `IJobControl`.

## 2026-11-03 · J-P7 · built

- Built: YFex.Jobs operations (signals, lifecycle, missed runs, jitter, windows, trusted time, conditions, meters, audit sink, late flag, summary, history sampling); new `YFex.Jobs.Rules`
- Decisions: user decided ⚑J2, ⚑J8, ⚑J16
- Tests: YFex.Jobs.Tests 70/70; Worker 20/20; AOT smoke 0 warnings
- Next: J-P8a

### Record (Extensions Plan A2, "Phase 7 built (operations)")

Decisions confirmed by the user before coding: ⚑J2 `RunOnce`; ⚑J8 configurable, default keeps everything; ⚑J16 the
`YFex.Jobs.Rules` bridge now; ⚑J15 Validation waits for phase 8. Every new setting exists as an attribute, a fluent
method (`Defaults`/`Group`/`Job`) and a `YFex:Jobs` key, with its source in `EffectiveJobSettings`.

| # | Built as |
|---|---|
| A4 | `[OnSignal("name")]` (repeatable) / `.OnSignal(name, debounce?, throttle?)` / config `OnSignal: [{ Name, Debounce, Throttle }]`; `IJobSignals.Signal(name, reason?)` (Abstractions, `YFex.Jobs.Control`) → `JobSignalRouter` → `IJobControl.FireAsync` (coalescing and audit as A1); any trigger on the same job is the safety interval |
| A5 | `Debounce` restarts a `TimeProvider` timer on each signal; `Throttle` fires at most once per period, plus one trailing fire so the last signal is not lost |
| A6 | pattern only: `FireAsync(key, "spool > 80 %")` + coalescing; the reason reaches `ctx.FireReason` and the `JobFired` audit (`docs/03 §O`perations, test) |
| A7 | `[OnStart]` / `[OnStopping]` (+ fluent, config): start fires after missed-run evaluation; stopping runs inside `SchedulerHost.StopAsync` after the loop has stopped, with the host shutdown token as the job's token |
| A8 | `[MissedRuns(MissedRunPolicy.RunOnce/RunAll/Skip, Max = 10)]`; `JobMissedRuns` runs when the scheduler starts and when the wall clock moves more than `SchedulerOptions.ClockJumpThreshold` (1 min) ahead of the monotonic clock. `RunOnce` leaves the overdue row due (unchanged behaviour), `Skip` re-arms it, `RunAll` re-arms it and queues min(missed, Max) fires; a row waiting on a retry always runs once. Every case writes a `JobMissed` audit entry |
| A9 | `Jitter` on `[Cron]`/`[Interval]`/`[Fixed]` (+ fluent, config); `JobFireTimes` adds a whole-second offset = FNV-1a(installation + key) mod jitter. `SchedulerOptions.InstallationId` (default `InstanceName`). Cron/Fixed: next(after − offset) + offset; Interval: offset on the first fire only. Jitter ≥ the interval (or a day for Fixed) fails start-up |
| C3 | `[Window("name")]` (+ fluent, config); definitions with `jobs.DefineWindow(name, w => w.Between(from, to).On(days).Except(dates).TimeZone(zone))` or `YFex:Jobs:Windows:{name}: { TimeZone, Ranges: ["19:00-07:00"], Days, Except: ["2026-12-25"] }` — `Windows` is a third reserved key (extends ⚑J13); configuration replaces a fluent definition of the same name. A closed window defers to its exact next opening. An undefined window named in fluent code or configuration fails start-up; one named only by an attribute is logged and the job runs without it |
| C5 | `[RequiresTrustedTime]` (+ fluent, config) over YFex core's `YFex.Time.ITrustedClock` (a registered `ITrustedClock`, else the `TimeProvider` when it is one); no trusted clock = grant; unanchored or rollback detected = defer by `ConditionRecheckInterval` |
| C8 | core seam `IJobCondition.Evaluate(in JobConditionContext)` (sync; request, settings, now, job zone, network, clock trusted), registered as `IEnumerable<IJobCondition>` and evaluated after the built-ins. New project `src/YFex.Jobs.Rules` (refs YFex.Jobs + YFex.Rules): `jobs.UseRules(host, static (in JobConditionContext c) => situation, deferFor)` → `RulesJobCondition<TSituation>`: Allowed → grant, Warned → grant + `ConditionWarned` audit, Denied → defer by `deferFor` (codes in the reason), NeedsApproval → deny, evaluation error → defer |
| G2 | BCL only (no YFex.Logging reference): `Meter "YFex.Jobs"` (`yfex.jobs.runs` by outcome, `yfex.jobs.failures`, `yfex.jobs.duration` ms, `yfex.jobs.lag` ms = start − due, `yfex.jobs.late`) and one `ILogger` scope per run (`job.key`, `job.run_id`, `job.scope`, `job.attempt`) |
| G3 | seam `IJobAuditSink.RecordAsync(JobAuditRecord)` (Abstractions, `YFex.Jobs.Observability`), default `NoopJobAuditSink`; receives Fired, Paused, Resumed, Overridden (old/new), RunCancelRequested, Late, MissedRuns. The YFex.Audit bridge is phase 10 |
| G4 | `[ExpectEvery("1.00:00:00")]` (+ fluent, config); stores keep `LastSuccessUtc` (Completed, Partial, NothingToDo); `JobMaintenance` (every `MaintenanceInterval`, 1 min) flags an active job whose last success — or the scheduler start, if none — is older than the period: one `JobLate` audit + sink record + warning + meter per late episode; `JobStatus.IsLate` is computed on read |
| G5 | `IJobControl.GetSummaryAsync(selector?)` → `JobSummary` (state, last status/error, last fire, last success, next fire, expected period, late, running, pending); `JobStatus` gained `LastSuccessUtc`, `IsLate` |
| F3 | `[History(KeepOneIn = n, WhenFasterThan = "01:00:00", Retention = "30.00:00:00")]` / `.History(...)` / config `History: { KeepOneIn, WhenFasterThan, Retention }`. Only `JobCompleted` entries are sampled (first success, the first after any failure, then every n-th); failures, retries, dead-letters, defers, partials and control actions are always kept. Retention: `IJobStore.PruneAuditAsync(jobKey?, olderThan)` every `HistoryPruneInterval` (6 h); one call for all jobs when every job has the same retention. Default: keep everything |

Contract changes: `IJobStore.PruneAuditAsync`; `ScheduleRow`/`JobView`/`JobStateUpdate.LastSuccessUtc` (in-memory,
KeyValue and EF; EF entity gained a `LastSuccessUtc` column, still no migration); `IJobControl.GetSummaryAsync`;
`JobRunTracker.FireRequest` carries the request time (lag); new `AuditKind` values `ConditionWarned`, `JobMissed`,
`JobLate`. Behaviour changes: overdue rows at start now write a `JobMissed` audit entry; `SchedulerHost.StopAsync`
runs `[OnStopping]` jobs before returning; every run opens a log scope and records meters.

Tests: 70 Product A (18 new in `Phase7Tests.cs`: the four acceptance checks, clock jump, signals with debounce and
throttle, threshold reason, lifecycle, windows (fluent and configuration), undefined window, trusted time, rules,
audit sink + meters + summary, retention, generated attributes, layer sources, invalid settings, store prune and last
success) and 20 Worker, all green. The AOT smoke covers the phase-7 attributes, configuration binding of windows,
signal lists and history, signals, a closed window, a YFex.Rules denial and the summary: 0 IL/AOT warnings,
`AOT smoke OK`.

Known gaps: signals, debounce/throttle timers and `RunAll` catch-up fires are in-process (lost if the process dies);
changing only the jitter re-arms a row at its next run, not at once; per-scope windows wait for D5 (phase 8) —
per-site values come from per-site configuration; the late flag and the sampling counters live in memory (a still-late
job is flagged again once after a restart); pruning one job on the KeyValue store scans the whole audit log; rules are
evaluated on every claimed run; the CLI still does not use `IJobControl`.

## 2026-11-03 · docs · built

- Built: 02 §4.1 (who checks what), C8, D3 extended
- Decisions: opened ⚑J15, ⚑J16

### Record (Extensions Plan A2, "Validation and Rules split proposed (docs only)")

After phase 6, the user asked whether Jobs conditions could use YFex.Validation plus YFex.Rules. Read both from source
(`YFex.Validation`): Validation depends only on YFex core; Rules depends on Validation and Authorization.Public.
Added C8 and 02 §4.1 (who checks what, dependency map, sketches), extended D3, and opened ⚑J15 (Validation in core) and
⚑J16 (Rules through a `YFex.Jobs.Rules` bridge). Nothing built; the phase-6 checks still produce strings.

## 2026-11-03 · J-P6 · built

- Built: YFex.Jobs host-ready core and configuration layers S1–S4; new `YFex.Jobs.Persistence.KeyValue`, `tests/YFex.Jobs.AotSmoke`
- Decisions: user decided ⚑J3, ⚑J4, ⚑J6, ⚑J7, ⚑J11, ⚑J12, ⚑J13
- Next: J-P7

### Record (Extensions Plan A2, "Phase 6 built (host-ready core + configuration S1–S4)")

Decisions confirmed by the user before coding: ⚑J3 `Queue1`, ⚑J4 no overlap, ⚑J6 attributes + fluent, ⚑J7 KeyValue
store, ⚑J11 layer order with specificity first (job > group > defaults, then configuration > fluent > attribute),
⚑J12 fluent may replace the attribute trigger, ⚑J13 section shape. `Job<T>` takes a new `IJobHandler`
(`ValueTask<JobOutcome> ExecuteAsync(JobContext, CancellationToken)`), not `IJob`. Fire-now is in-process: a pending
fire is lost if the process dies, and a fired run is not fenced across instances on a clustered store (phase 7/Hub).

| # | Built as |
|---|---|
| A1 | `IJobControl.FireAsync(key, reason, payloadJson?, caller?)` → `Accepted / Queued / Dropped`; audited `JobFired` / `JobCoalesced`; a job with no trigger gets a parked row on first fire |
| A2 | `JobWakeSignal`; `SchedulerHost` waits for min(next due from `IJobStore.GetNextDueUtcAsync`, `PollInterval`) or a wake (fire, schedule change, finished run). Measured fire → body start 0.14 ms with `PollInterval` = 60 s |
| A3 | `JobRunTracker` + `[Coalesce(CoalesceMode.…)]` / fluent `.Coalesce(…)`; a scheduled claim that finds the job busy is coalesced the same way and re-armed (`JobCoalesced`) |
| B1 | per-key run slots, default max 1; `[Concurrency(Max = n)]` / `.Concurrency(n)` |
| B2 | `[Timeout("…")]` / `.Timeout(…)`: `TimeProvider`-based CTS → `JobTimedOut` audit then the retry path (status `TimedOut`); a body that ignores cancellation for `SchedulerOptions.AbandonGracePeriod` (10 s) is recorded `Abandoned` and keeps its slot until it really ends |
| B7 | `JobOutcome` readonly struct (Completed / NothingToDo / Partial / Deferred / Failed); jobs return `Task<JobOutcome>`/`ValueTask<JobOutcome>` (generator binds `ctx.SetOutcome`) or call `ctx.SetOutcome`. NothingToDo writes no `JobCompleted` audit; Deferred re-arms without counting an attempt |
| C1 | `[RequiresNetwork(NetworkRequirement.…)]` evaluated against YFex core's `YFex.Networking.INetworkConditions` when registered (Unknown = grant); unmet → Defer by `ConditionRecheckInterval` (1 min) |
| C2 | `[RunsOn("…")]` + `IJobPlacement` seam, default `LocalJobPlacement` (always here); not placed → Deny + re-arm |
| F1 | `src/YFex.Jobs.Persistence.KeyValue`: `KeyValueJobStore` write-through over the in-memory index, records serialized with System.Text.Json source generation (MemoryPack's runtime formatter provider fails the AOT gate with IL2057/2060/2070/2072/2090/3050), audit capped by `MaxAuditEntries` (10 000); `UseKeyValueStore()` / `AddYFexJobsKeyValueStore()`. Encryption = compose YFex.Persistence's encrypted decorator |
| F4 | `InMemoryJobStore` keeps a `PriorityQueue<long, DateTimeOffset>` with lazy stale-entry removal and compaction; no LINQ; idle claim allocates nothing |
| F5 | `tests/YFex.Jobs.AotSmoke` (`PublishAot`, IL/AOT warnings as errors) |
| G1 | `IJobControl` (Abstractions) / `JobControl`: list, status (with effective settings and sources), history, fire, pause, resume, override within bounds (`Refused` otherwise), cancel run |
| S1/S4 | `AddYFexJobs(jobs => jobs.Scheduler(…).AddGeneratedJobs().Defaults(…).Group(…).Job(key, …).Job<T>(key, …).FromConfiguration(…))`; old `AddYFexJobs(o => …)` + manual `Register`/`RegisterDefaultsAsync` unchanged |
| S2 | generator emits `{Class minus "Jobs"}JobKeys` constants (`BillingJobKeys.RunDunning`) and an internal `AddGeneratedJobs()` per assembly; unknown fluent keys fail start-up listing the known keys |
| S3 | `JobsConfigurationReader` binds `JobConfigEntry` through the configuration-binding generator; re-applied on reload (an invalid reload is logged and ignored); run-time overrides survive reload and restart |
| Sources/bounds | `EffectiveJobSettings` with `Sourced<T>` per value (`Default/Attribute/Fluent/Configuration/Override`); `[ScheduleBounds]` / fluent `.Bounds(…)` (tighten only); configuration bounds, out-of-bounds values and invalid cron/zones fail start-up with `JobsConfigurationException` |

Engine fixes made on the way (behaviour changes): interval jobs first fire at registration + interval (as `[Interval]`
documents) and re-arm from the run time, not the stale last fire; Denied/Blocked/dead-lettered rows re-arm to the next
natural fire instead of re-firing immediately; successful runs reset `Attempt` to 1; `RegisterDefaultsAsync` is
idempotent per key (keeps state, next fire and overrides); the dispatcher resolves jobs from a real DI scope; the
scheduler is registered with `TryAddEnumerable` (another `IHostedService` no longer hides it); EF `UpdateStateAsync`
no longer un-pauses a paused row. `IJobStore` gained `GetScheduleAsync`, `GetNextDueUtcAsync`, `QueryAuditAsync`
(in-memory, KeyValue and EF implement them); EF entity gained `ScheduleSource`, `LastStatus`, `LastError` columns.

Not in phase 6: `Payload<T>()` deserialization is still unwired (pre-existing); `Jitter`, `Window`, `UsesResource` in
the S1 sketch belong to phases 7/9.

## 2026-11-03 · docs · built

- Built: Plan D written (user-defined jobs), split from the first draft

### Record (Plan D, "Plan written (docs only)")

Split from the first draft (01 §18) the same day it was written, so agents working on user jobs load only this file.

## 2026-11-03 · docs · built

- Built: Extensions Plan A2 written (engine phases 6–10), split from the first draft the same day

### Record (Extensions Plan A2, "Plan written (docs only)")

Feature list agreed with the user during the YFex.Hosting design; first written as 01 §18, then split the same day
into this file (engine) and Plan D (user jobs) so agents load only what a task needs. Ecosystem integration is the last
phase (user).

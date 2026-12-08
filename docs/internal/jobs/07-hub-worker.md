# 07 — Hub Worker (Product C)

> The per-host agent. One Worker runs on every machine that hosts controlled
> processes. It is the Hub's local presence on that machine: it launches `.exe`s
> on command, owns the OS child-process handles, detects process death from those
> handles, holds the host's mTLS identity, heartbeats to the Hub, and reads the
> host's local launch-manifest folder.
>
> **Read the Product B plan first.** The Worker's external contract — the
> `HostControl` gRPC service, the manifest schema, the liveness layering, the
> identity tuple — is defined there (06 §3, 06 §4, 06 §5, 06 §8, 06 §9). Product C is the
> implementation of that contract plus the Worker's own internals.
>
> **Terminology:** "Worker" is the per-host launcher. The processes it launches
> (A-based apps that run jobs) are "controlled processes" or "child processes,"
> never "workers."

## 1. Scope

The Worker provides, on a single host:

1. **Launch** — spawn a controlled process from a local manifest on Hub command.
2. **Handle ownership** — retain the OS process handle for every process it spawns.
3. **Liveness sensing** — report process exit immediately (from the handle) and
   report the set of live PIDs on a periodic heartbeat.
4. **Identity** — present a per-host mTLS client certificate to the Hub.
5. **Manifest resolution** — read and validate the local manifest folder.
6. **Kill** — terminate a child process on Hub command (last-resort control path).
7. **Resource limits** — apply optional per-process limits declared in a manifest.

**Out of scope (this plan):**
- Scheduling, job execution, policy evaluation — these live in A (in-process) and
  B (the Hub). The Worker never evaluates whether a job may run; it launches
  processes and reports facts.
- Guaranteeing its own liveness — the Worker runs under OS supervision (07 §10).
- Launching processes not described by a local manifest.
- Any cross-host coordination — a Worker knows only its own host. Cross-host
  decisions are the Hub's.

## 2. Position in the system

```
   Hub  ──HostControl (gRPC/bidi over YFex messaging)──►  Worker (this host)
                                                            │
                                  reads local manifest folder│  spawns + owns handle
                                                            ▼
                                              child process (A-based app)
                                              ── ProcessControl ──► Hub   (separate channel)
```

- The Worker speaks **only** the `HostControl` contract to the Hub (06 §4).
- Child processes speak the **separate** `ProcessControl` contract directly to the
  Hub for their own policy/events — the Worker is not in that path.
- The Worker's two responsibilities (launch, liveness) map to the two halves of
  `HostControl`: Hub→Worker commands (`Launch`, `KillProcess`) and Worker→Hub
  reports (`Register`, `ProcessExited`, `Heartbeat`).

## 3. Process model & lifecycle of the Worker itself

The Worker is a long-lived host service:

```
start
  → load configuration (manifest folder path, Hub endpoint, mTLS cert)
  → validate manifest folder (07 §6)
  → establish HostControl stream to Hub, Register(host identity)   (07 §5)
  → enter steady state:
       • serve Hub commands (Launch / KillProcess)                 (07 §7, 07 §8)
       • monitor child handles, emit ProcessExited on exit         (07 §9)
       • emit Heartbeat(alivePids) on the interval                 (07 §9)
  → on shutdown: see 07 §11 (orphan handling)
```

- **Single instance per host.** A second Worker on the same host is a
  misconfiguration; the Worker detects an existing instance (named mutex / pidfile)
  and refuses to start with a clear error.
- **Stateless across restart, mostly.** The Worker's authority is the live set of
  child-process handles it currently owns. Those handles do not survive a Worker
  restart (see 07 §11 for the orphan problem and its resolution).

## 4. Configuration

Minimal, file- and environment-based; no UI.

| Setting | Source | Notes |
|---------|--------|-------|
| Manifest folder path | config file / env / CLI flag | default OS-appropriate (e.g. `C:\YFex\manifests`, `/etc/yfex/manifests`) |
| Hub endpoint | config file / env | the Hub's YFex-messaging address |
| mTLS client cert + key | secure store / file path | per-host identity (07 §5) |
| Node identity | config file / derived | the `NodeId` component of the identity tuple |
| Heartbeat interval / miss threshold | config | default 10s / 3 (06 §15) |
| Reconnect/backoff policy | config | for Hub stream drops (07 §5.2) |

Configuration is validated at startup; an invalid manifest folder or missing cert
fails fast with a diagnostic, rather than starting in a degraded state.

## 5. Identity & Hub connection

### 5.1 mTLS identity

The Worker holds a per-host client certificate (06 §5.2). It presents this on the
`HostControl` channel. The certificate is the host's identity anchor — the Hub
trusts a Worker by its cert, and the Worker vouches for the child processes it
launches (06 §5.2 token/vouching model).

On `Register`, the Worker sends its host identity: `NodeId`, host name, OS/platform,
the manifest `ApplicationId`s it can launch (from 07 §6), and Worker version.

### 5.2 Connection resilience

The `HostControl` stream is long-lived and bidirectional. The Worker:

- reconnects with bounded exponential backoff on stream drop;
- on reconnect, re-`Register`s and re-reports its current live-PID set so the Hub
  can reconcile (06 §10.1) — the Worker is the authority for what is running on its
  host;
- continues monitoring child handles while disconnected (liveness sensing does not
  depend on the Hub); buffered exit/heartbeat events flush on reconnect.

> While disconnected, the Worker does **not** launch (it receives no commands) and
> does **not** kill children on its own initiative. Children already running
> continue; their own `ProcessControl` channel to the Hub is independent.

## 6. Manifest folder

### 6.1 Schema (defined in 06 §9.1, validated here)

```jsonc
{
  "applicationId": "billing-worker",          // required, unique within the folder
  "executablePath": "C:\\apps\\billing\\Billing.exe",  // required
  "workingDirectory": "C:\\apps\\billing",    // optional, defaults to exe dir
  "arguments": ["--mode", "jobs"],            // optional
  "environment": { "ASPNETCORE_ENVIRONMENT": "Production" },  // optional
  "keepAlive": false,                          // default false: exit after due jobs
  "resourceLimits": { "maxMemoryMB": 1024 }    // optional (07 §7.3)
}
```

### 6.2 Loading & validation

- The Worker scans the folder at startup and builds an in-memory `ApplicationId →
  manifest` map.
- Validation: unique `applicationId`, `executablePath` exists and is executable,
  `workingDirectory` exists if specified, schema well-formed. Invalid manifests are
  logged and skipped (one bad file does not prevent the rest from loading); if the
  *folder* is missing or unreadable, startup fails (07 §4).
- **Reload:** the Worker watches the folder (file-system watcher) and reloads
  changed/added/removed manifests without a restart. The set of launchable
  `ApplicationId`s reported to the Hub is updated on reload (re-`Register` or a
  delta message).

### 6.3 Security of manifests

A manifest names an executable the Worker will run on Hub command — it is a
launch-authorization list. The folder must be writable only by the host
administrator; the Worker treats it as trusted local configuration. The Worker
launches **only** `ApplicationId`s present in this folder; a `Launch` command for
an unknown `ApplicationId` is rejected with a reported error.

## 7. Launch

### 7.1 Launch command flow

```
Hub → Worker: Launch(applicationId, [overrideArgs])
  → resolve manifest by applicationId        (reject if unknown)
  → build ProcessStartInfo: exe, workingDir, args (manifest + overrides), env
  → spawn process, retain the OS handle, record (pid, applicationId, startedAt)
  → apply resource limits if declared        (07 §7.3)
  → report to Hub: Launched(pid) | LaunchFailed(reason)
```

- The Worker reports launch success/failure promptly; "startup OK" means the
  process started, not that it has registered or done work (the child's own
  self-register over `ProcessControl` is reported separately by the child).
- **Argument overrides:** a `Launch` command may pass arguments that extend or
  override the manifest's; the manifest defines the executable and base config,
  the command may parameterize a specific run. (Policy on override precedence is
  fixed: command args append unless a manifest arg key is explicitly overridden.)

### 7.2 Duplicate-launch policy

If a `Launch` arrives for an `ApplicationId` that already has a live child owned by
this Worker, behavior is governed by the manifest's intent:

- `keepAlive: true` (resident): the Worker reports the existing live instance
  rather than spawning a second (one resident instance per app per host by
  default).
- `keepAlive: false` (run-to-exit): a new instance is spawned (concurrent on-demand
  runs are allowed); the Hub's concurrency caps (06 §6.3) govern whether that is
  desirable, not the Worker.

> Rationale recorded so it is not re-litigated: the Worker enforces *local*
> single-instance only for resident apps; all *cross-process* concurrency control
> is the Hub's (B), to keep the Worker free of policy.

### 7.3 Resource limits

When a manifest declares `resourceLimits`, the Worker applies them via the
OS-native mechanism:

- **Windows:** Job Objects (memory cap, CPU rate, kill-on-job-close).
- **Linux:** cgroups v2 (memory.max, cpu limits).

If the platform cannot enforce a declared limit, the Worker reports this at launch
(the limit is advisory, not silently dropped). Limit breach handling (kill vs
report) is a manifest option, defaulting to report.

## 8. Kill (last-resort control)

```
Hub → Worker: KillProcess(pid)
  → verify the pid is a child this Worker owns   (reject foreign pids)
  → request graceful stop first:
       the Hub's cooperative stop goes to the child over ProcessControl;
       KillProcess is the escalation when that did not work or no token exists
  → terminate the process via the OS (handle-based)
  → report Killed(pid, exitCode)
```

- The Worker only kills processes it owns; it never kills arbitrary PIDs.
- This is the escalation path for the "uncancellable job, stop requested" case
  (A's default is let-it-finish; a hard kill is an explicit Hub decision, not a
  Worker initiative).
- A kill produces a normal `ProcessExited` report (07 §9) in addition to the
  `Killed` acknowledgement, so the Hub's liveness/lease bookkeeping closes out the
  same way it does for any exit.

## 9. Liveness sensing (the Worker's core value)

The Worker is the layer that detects **process-level** death, because it owns the
handle (06 §8). Two mechanisms:

### 9.1 Immediate exit detection

For every child it spawns, the Worker retains the OS handle and registers for exit
notification (process-exit callback / `WaitForExit` on a monitor task / `pidfd` on
Linux). On exit it immediately sends `ProcessExited(pid, exitCode, applicationId)`
to the Hub. This is event-driven, not polled.

### 9.2 Periodic alive-PID heartbeat

On the configured interval (default 10s), the Worker sends `Heartbeat(alivePids)`
listing the PIDs it currently owns and believes alive. This covers two cases the
exit event does not:

- a process that is **hung** (alive but not progressing) — still in the alive set,
  so the Hub sees it as live; hang detection above "the process exists" is the
  child's own concern via `ProcessControl`, not the Worker's;
- a process that **exited without the Worker observing the event** (e.g. the
  Worker missed the callback) — absent from the alive set on the next heartbeat,
  giving the Hub a backstop.

### 9.3 What the Worker does NOT detect

- **Job-level failure** (a job threw) — reported by the child over `ProcessControl`,
  not by the Worker. The Worker sees a process that is still running.
- **Worker death** — by construction the Worker cannot report its own death; the
  Hub detects it via the missed `HostControl` heartbeat (06 §8). This is why the
  Hub holds the lease TTL backstop.

## 10. Deployment & self-supervision

The Worker does not supervise itself. It runs under OS supervision so it restarts
after a crash or host reboot:

- **Windows:** installed as a Windows Service with automatic restart on failure.
- **Linux:** a `systemd` unit with `Restart=always`.

This is a required deployment step, not an implemented feature. The Worker ships
with installation instructions and (optionally) a service-install command in its
CLI.

## 11. Worker restart & the orphan problem

When the Worker restarts, the child processes it previously launched may still be
running, but the Worker no longer holds their handles. This must be resolved
deterministically:

### 11.1 The problem

A restarted Worker that simply forgets its old children would:
- lose exit detection for them (handles gone);
- potentially double-launch resident apps it thinks are not running.

### 11.2 Resolution — re-adoption via durable record

- On launch, the Worker writes a small **durable local record** of each child it
  owns: `(pid, applicationId, startedAt, a launch nonce)`. This record is local to
  the host (e.g. a file under the Worker's data dir).
- On restart, the Worker reads the record and attempts to **re-adopt** still-live
  children: verify the PID is alive and matches the recorded process (guard against
  PID reuse using start-time / nonce), then re-attach exit monitoring to it.
- Children that cannot be re-adopted (gone, or PID reused by something else) are
  reported to the Hub as exited/unknown so the Hub reconciles (06 §10.1).
- The Worker reports its post-restart live set on `Register`, and the Hub treats
  the Worker's report as authority for that host.

### 11.3 Configurable orphan policy

For children that are still alive but were launched as `keepAlive: false`
(run-to-exit) and whose owning Worker died: the Worker re-adopts and continues
monitoring. A manifest/config option may instead specify "terminate orphans on
Worker restart" for apps where a Worker-less run should not continue. Default:
re-adopt and continue.

## 12. Observability

- Structured logging of every launch, exit, kill, manifest reload, Hub
  connect/disconnect, and re-adoption event.
- An `ActivitySource` mirroring A's and B's observability seams, so launch/kill
  spans correlate across the process boundary.
- A local status surface (CLI, 07 §13) reporting: connected-to-Hub state, owned
  children (pid/app/uptime), loaded manifests, last heartbeat.

## 13. CLI

A reference CLI for local operation and diagnostics (no logic exclusive to the
CLI; thin over the Worker's internals):

```
yfexworker status                 # connection state, owned children, manifests
yfexworker manifests              # list loaded manifests + validation results
yfexworker validate <folder>      # validate a manifest folder without starting
yfexworker install-service        # register as Windows Service / systemd unit
yfexworker run                    # run in foreground (dev / debugging)
```

The Worker is otherwise driven entirely by the Hub over `HostControl`; the CLI is
for installation, local inspection, and offline validation.

## 14. Build order (phases JW-P0–JW-P6)

> **Prerequisite:** Product B Phase B0 (the `HostControl` proto and identity types)
> must be frozen. The Worker is built against that contract. Worker development can
> proceed in parallel with B's later phases, but integration testing requires the
> Hub's `HostControl` server side (B Phase B3).

**Phase C0 — Skeleton & configuration.**
Host-service skeleton, configuration loading/validation, single-instance guard,
foreground `run`. *Deliverable: the Worker starts, validates config, and stays up.*

**Phase C1 — Manifest folder.**
Schema validation, load, in-memory map, file-watch reload, `validate` CLI command.
*Deliverable: the Worker knows what it can launch and revalidates on change.*

**Phase C2 — Hub connection & identity.**
mTLS identity, `HostControl` stream establishment, `Register`, reconnect/backoff,
re-register on reconnect. *Deliverable: the Worker connects to the Hub and reports
its launchable apps.*

**Phase C3 — Launch & handle ownership.**
`Launch` command handling, process spawn, handle retention, durable child record,
`Launched`/`LaunchFailed` reporting, duplicate-launch policy. *Deliverable: the Hub
can launch processes through the Worker.*

**Phase C4 — Liveness sensing.**
Immediate exit detection, periodic alive-PID heartbeat, disconnected-buffering and
flush. *Deliverable: the Hub reliably learns of process exits and live sets.*

**Phase C5 — Kill & resource limits.**
`KillProcess` (owned-pid only), graceful-then-forced escalation, Job Objects /
cgroups resource limits, limit-breach handling. *Deliverable: full control surface
over child processes.*

**Phase C6 — Restart re-adoption & service install.**
Orphan re-adoption from the durable record (with PID-reuse guards), orphan policy,
`install-service`. *Deliverable: the Worker survives its own restart without losing
or double-launching children; installable as an OS service.*

## 15. Default decisions

Set unless overridden; each is a `taken` row: ⚑J41 (duplicate launch), ⚑J42 (orphan policy), ⚑J43 (resource-limit breach), ⚑J44 (argument precedence and manifest folder); heartbeat as ⚑J35.

## 16. Risks & pitfalls specific to C

1. **PID reuse.** A re-adopting Worker (or any PID-based logic) must guard against
   the OS reusing a PID for an unrelated process. Match on process start-time and
   the recorded launch nonce, never on PID alone.
2. **Orphan children on Worker restart.** Without 07 §11 re-adoption, a Worker restart
   silently loses exit detection and can double-launch resident apps. Re-adoption
   is not optional for a correct Worker.
3. **Handle leaks.** Every spawned process handle and its exit-monitor must be
   released on exit; a leak accumulates over a long-lived Worker. Tie handle
   lifetime to the child record.
4. **Manifest folder as an attack surface.** The folder authorizes executable
   launches. If writable by a non-admin, it is a privilege-escalation vector.
   Permissions on the folder are a deployment requirement, enforced/checked at
   startup where possible.
5. **Resource-limit portability.** Job Objects and cgroups differ in capability;
   a limit enforceable on one platform may not be on another. Report unenforceable
   limits at launch rather than dropping them silently.
6. **Disconnected behavior.** While the Hub is unreachable the Worker must keep
   monitoring children and must not launch or kill on its own initiative. Buffered
   events flush on reconnect; the Worker re-reports its authoritative live set.
7. **Clock for `startedAt` / PID-reuse guard.** Use a monotonic/OS-reported process
   start time, not wall-clock, to avoid false re-adoption matches across host clock
   changes.
8. **Single-instance enforcement.** Two Workers on one host would double-own and
   double-report. The startup guard (named mutex / pidfile) must be reliable across
   crashes (stale-lock detection).

## 17. Launcher as a `yfex-host` module (⚑J10)

[Extensions Plan A2](02-extensions.md) H3 proposes running C's "launch other executables" as a module of
the generic service host `yfex-host` ([`YFex/docs/internal/hosting`](../hosting/README.md)) instead of
a separate service, so a machine runs one YFex service. C's `ServiceInstaller` code is the starting point for Hosting's
install verb. Planned for J-P10 (ecosystem integration, last).

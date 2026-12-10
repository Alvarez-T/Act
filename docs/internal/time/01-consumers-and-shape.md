# 01 — Consumers and shape

## 1. Who needs "what time is it, really?"

| Consumer | Question | What goes wrong with the device clock |
|---|---|---|
| Authorization ([Z-P3b](../authorization-consolidation/README.md)) | is the persisted permission snapshot still valid? (default 72 h) | clock set back → an expired or revoked snapshot works again |
| Authorization approvals ([Z-P4a–Z-P4c](../authorization-consolidation/README.md)) | was the approval token valid **at the operation time**? | backdated operations; F7 of the offline design |
| Offline envelopes / outbox | in which order did things happen, and when? | F5: wall-clock ordering; reordering by clock change |
| YFex.Cryptography | key rotation, certificate and token validity | keys rotate early or late; expired certificates accepted |
| YFex.Logging / YFex.Audit | timestamps comparable across machines ([logging 05 §5](../logging/05-correlation-and-distribution.md) warns at skew > 2 s) | POS with a dead CMOS battery logs in 2001 |
| YFex.Fiscal (NF-e / NFC-e) | emission time (`dhEmi`) close to the tax authority's clock | SEFAZ rejects an emission time ahead of its receipt time (beyond its tolerance); a slow clock produces late-looking documents |
| Temporary grants, Jobs, TTLs | when does it start or expire? | grants that never expire on a terminal whose clock is behind |

Every one of them already takes a BCL `TimeProvider` (the ecosystem convention; `FakeTimeProvider` in tests). **The plan keeps
that:** the library registers a `TimeProvider`, so consumers that only need "a better now" change nothing. Consumers that make
security decisions ask for the extra information (source, uncertainty, rollback) through `time.GetTrustedNow()` (⚑T8).

### 1.1 What a clock rollback is

The **device clock** (Windows/Linux date and time) can be changed by anyone with access, and by hardware faults (dead CMOS battery,
BIOS reset after repair, VM snapshot restore, a bad sync). A **rollback** is that clock moving **backward** compared with real time.
Every validity check is `now <= ValidUntil`, so a clock that can go back revives expired snapshots, approvals, promotions, keys and
certificates, and lets offline sales look older than they are. **Rule:** our clock never goes backward. The device clock may do
anything; we notice it (`RollbackDetected`), and keep counting from where we were.

## 2. Shape

```
            sources (pluggable, each a small class)                       library (YFex.Time)                      consumers
 ┌───────────────────────────────────────────────────┐   samples   ┌─────────────────────────────────┐  TimeProvider  ┌──────────────┐
 │ CentralAnchor (Messaging.Rpc, our server)          │───────────►│ offset estimation (NTP-style)    │──────────────►│ everything    │
 │ SiteAnchor (YFex.Offline: the site broker, 03)     │            │ source selection + outlier check │               │ (unchanged)   │
 │ Ntp (SNTP v4, UDP 123: a.ntp.br, time.google.com…) │            │ anchor + monotonic clock         │ TrustedInstant │              │
 │ HttpsDate (Date header over TLS)                   │            │ high-water mark (never backward) │──────────────►│ snapshot,     │
 │ Sefaz (YFex.Fiscal: NFeStatusServico dhRecbto)     │            │ rollback detection + events      │               │ approvals,    │
 │ Gnss (YFex.Devices: GPS NMEA)                      │            │ uncertainty that grows with drift│               │ fiscal, audit │
 │ Peer (YFex.Offline: other installations, 03 §4)    │            └─────────────────────────────────┘               └──────────────┘
 │ later, after crypto: Roughtime, NTS, RFC 3161 TSA, │
 │ signed central anchor                              │
 └───────────────────────────────────────────────────┘
```

## 3. Core types (YFex core, namespace `YFex.Time`, types only like ⚑K2)

```csharp
public enum TimeSourceKind : byte { System = 0, CentralAnchor = 1, SiteAnchor = 2, NetworkTime = 3, HttpsDate = 4, Authority = 5,
                                    Satellite = 6, Peer = 7 }

[Flags] public enum TimeFlags : byte
{
    None = 0,
    Unanchored = 1,            // no source has answered since this process started
    RollbackDetected = 2,      // the device clock went back behind trusted time (or behind the stored high-water at start)
    SourcesDisagree = 4,       // a source was dropped by the vote or refused (e.g. NTP trying to pull time back)
    Unauthenticated = 8,       // no authenticated source backs the value (NTP, HTTPS Date, GNSS, peers, or no anchor at all)
    ClockAdjusted = 16,        // the device clock jumped forward, or the monotonic clock paused (sleep on Linux/macOS)
    AuthenticatedFloor = 32,   // the value is bounded below by a high-water mark written while an authenticated anchor existed (⚑T11)
}

public readonly record struct TrustedInstant(DateTimeOffset Value, TimeSpan Uncertainty, TimeSourceKind Source,
    TimeSpan SinceLastAnchor, TimeFlags Flags);

public interface ITrustedClock { TrustedInstant GetTrustedNow(); }          // ⚑T8: implemented by TrustedTimeProvider

public static class TrustedClockExtensions                                  // ⚑T8: the one tiny piece of logic in core
{
    // TrustedTimeProvider → its answer; any other TimeProvider (System, FakeTimeProvider) → its time, flagged Unanchored|Unauthenticated
    public static TrustedInstant GetTrustedNow(this TimeProvider time);
}

// What a time server answers (central health reply, site broker, a peer): wire-neutral, carried by Rpc and Offline contracts
public readonly record struct TimeReply(DateTimeOffset Received, DateTimeOffset Sent, TimeSpan Uncertainty, TimeSourceKind Source,
    TimeFlags Flags, byte Stratum);

// One exchange measured by the client: device monotonic timestamps around the reply
public readonly record struct TimeSample(long LocalSent, long LocalReceived, TimeReply Reply, TimeSpan Resolution);

public interface ITimeSource
{
    string Name { get; }
    TimeSourceKind Kind { get; }
    bool IsAuthenticated { get; }               // the answer cannot be forged by the network (TLS/mTLS to our server, signed reply)
    ValueTask<TimeSample?> SampleAsync(TimeProvider device, CancellationToken cancellationToken);   // device = timestamps for t1/t4
}
```

This replaces `TrustedInstant` / `TimeSource` that [offline 05 §4](../offline/05-protecting-offline-data.md) placed in the core
`YFex.Offline` namespace (⚑T2). `Stratum` follows NTP: 1 = a reference (central, a public NTP server's stratum), each hop adds 1,
16 = unsynchronized. A client never anchors to a reply whose stratum is ≥ its own when it already has an anchor (no loops between
broker and terminals).

## 4. Library (sibling repo `C:\Dev\YFex\YFex.Time`, AOT)

```csharp
// ✍ composition root (POS terminal)
services.AddYFexTime(time => time
    .UseCentralAnchor()                          // T-P2: extension from Messaging.Rpc
    .UseSiteAnchor()                             // 03 §2: extension from YFex.Offline
    .UseNetworkTime("a.ntp.br", "b.ntp.br", "c.ntp.br")
    .UseHttpsDate("https://www.google.com", "https://www.cloudflare.com")
    .PersistHighWater()                          // YFex.Time.Persistence: over the registered IKeyValueStore
    .WaitAtStartup(TimeSpan.FromSeconds(2))      // ⚑T9
    .Refresh(TimeSpan.FromMinutes(15)));

// ✍ a security decision (Authorization Z-P3b, sketch)
TrustedInstant now = time.GetTrustedNow();      // ⚑T8: any TimeProvider
if (!now.IsUsableForSecurity(maximumUncertainty: TimeSpan.FromMinutes(10))) return SnapshotUse.Refused;   // ⚑T11 policy
```

| Project | Contents |
|---|---|
| `YFex.Time` | `TrustedTimeProvider` (sync read path), `TimeSynchronizer` (async sampling + vote), `TimeSynchronizationService` (refresh loop, network trigger, device-clock check, high-water saves), `IHighWaterStore`, `NetworkTimeSource` (SNTP v4), `HttpsDateTimeSource`, `TimeChange` events, `YFex.Time` meter, `AddYFexTime` |
| `YFex.Time.Persistence` | `KeyValueHighWaterStore` over `IKeyValueStore` (kept out of the main project so YFex.Time does not pull MemoryPack/FusionCache) |
| `YFex.Time.Testing` | `FakeDeviceClock` (FakeTimeProvider + `ChangeSystemClock`), `FakeTimeSource`, `FakeHardwareClock`, `FakeDeviceClockMonitor` |
| `YFex.Time.Windows` | T-P3 Windows time check (`WindowsTimeServiceMonitor`, `UseWindowsTimeService()`), T-P4 TPM clock (`TpmClock`, `UseTpmClock()`) |
| `YFex.Time.Cryptography` | T-P4: keyed tag on the stored high-water mark (`HighWaterAuthentication`, `AuthenticateHighWater()`), RFC 3161 timestamp authorities (`TimestampAuthorityTimeSource`, `UseTimestampAuthority(...)`); YFex.Cryptography + `System.Security.Cryptography.Pkcs` |
| tests, AotSmoke, Benchmarks | 02 §4 |

Dependencies: YFex core, `Microsoft.Extensions.DependencyInjection.Abstractions`, `Microsoft.Extensions.Hosting.Abstractions`
(same family as Cryptography). Tests: `Microsoft.Extensions.TimeProvider.Testing`.

## 5. What .NET gives us (checked 2026-10-05 against the .NET 11 preview ref packs)

- `TimeProvider` has had **no new members from .NET 8 to .NET 11**. In .NET 11 the change is adoption (ASP.NET Core Identity uses it for
  all its time logic). We subclass it; nothing newer replaces it.
- **.NET 11 breaking change:** on Windows `Environment.TickCount64` now uses `QueryUnbiasedInterruptTime` (excludes sleep).
  `Stopwatch`/`TimeProvider.GetTimestamp()` (QPC) **include** sleep on Windows and **exclude** it on Linux/macOS (CLOCK_MONOTONIC).
  So "elapsed since the anchor" may pause during sleep → the device-clock check (01 §6) handles it.
- Reused as-is: `TimeProvider` (base), `GetTimestamp`/`GetElapsedTime` (monotonic clock), `PeriodicTimer(TimeSpan, TimeProvider)`,
  `ITimer`, `CancellationTokenSource(TimeSpan, TimeProvider)`, `BackgroundService`, `HttpResponseHeaders.Date`,
  `NetworkChange.NetworkAvailabilityChanged`, `System.Diagnostics.Metrics`, `FakeTimeProvider`.
- Not in .NET: an NTP client, trusted time, a cross-platform clock-change event (`SystemEvents.TimeChanged` is Windows-only and a
  package), a high-water mark. Ours.
- `FakeTimeProvider.AdjustTime` **also moves `GetTimestamp`** (measured: elapsed −1 day). It cannot simulate "the operator changed the
  Windows clock", so `.Testing` has `FakeDeviceClock` that offsets only the wall clock.
- Measured on net11 (this PC): system `GetUtcNow` 47 ns, `GetTimestamp` 25 ns, `TickCount64` 3 ns, anchor + elapsed 45 ns.
- Registration: Jobs, Cryptography and Payment `TryAddSingleton(TimeProvider.System)`, so `AddYFexTime` **replaces** the registration
  (order does not matter).

## 6. How "now" is computed (the cached anchor)

Fetch real time **once** (async, background), keep it as an **anchor** `(Utc, Timestamp)`, and compute every "now" synchronously:

```
sample      RTT = (t4 − t1) − (t3 − t2) ; server time at t4 = t3 + RTT/2 ; uncertainty = RTT/2 + resolution + reply.Uncertainty
selection   authenticated samples first; with ≥ 3 answers intersect [time ± uncertainty] (Marzullo) and drop the ones outside the
            majority → SourcesDisagree; differences < 1 s are ignored (leap smearing, ⚑T3)
anchor      (Utc, Timestamp = t4, Uncertainty, Source, Stratum, Flags)
now         = anchor.Utc + monotonic elapsed since anchor.Timestamp (+ slew of a pending small correction)   ← ~45 ns, no I/O, no lock
uncertainty = anchor.Uncertainty + elapsed × 50 ppm (≈ 4.3 s/day)
```

Rules when a new anchor arrives (`Publish`):

| New anchor vs current value | Authenticated source | Unauthenticated source |
|---|---|---|
| ahead (any amount) | continue from the current value; the difference is slewed in (max 500 ppm) when < 2 s, stepped otherwise | same |
| behind by < 2 s (normal drift) | slewed out (max 500 ppm): the value never goes backward | same |
| behind by ≥ 2 s | **step back** + `TimeChange.Stepped` (e.g. fixing an accidental "2030"); high-water corrected | **refused** + `SourcesDisagree` (NTP/peers cannot pull time back, ⚑T4) |

Device-clock check (an `ITimer` every 10 s; `GetUtcNow` stays pure). The device clock's own offset ("skew") is measured once, at
the first anchor (or at start-up from the high-water mark): a POS whose CMOS clock is 4 min slow is **skew, not a rollback**. Only a
**movement** of the device clock away from that baseline counts:

| Device clock movement since the baseline | Meaning | Action |
|---|---|---|
| within ±2 min | normal (incl. Windows Time nudges) | — |
| back by > 2 min | someone set it back (or Windows Time stepped a fast clock back — indistinguishable, reported the same) | `RollbackDetected` + event + resync now; the flag stays until an anchor sees the device back within the tolerance |
| ahead by > 2 min | set forward, or we slept with a paused monotonic clock | `ClockAdjusted` + resync now; when `Unanchored`, adopt the forward value (forward only makes things expire sooner) and drop `AuthenticatedFloor` |

After a rollback seen at start-up (device behind the high-water), the first anchor expects the device to match real time (baseline 0),
so a device still years behind keeps the flag.

Start-up anchor (before any source answers), with the stored high-water mark `H` (saved every 60 s and at shutdown, with "was an
authenticated anchor active" as a bit):

| Situation | Starting value | Flags |
|---|---|---|
| no `H` (first run) | device clock | `Unanchored, Unauthenticated` |
| device ≥ `H` − 2 min | max(device, `H`) | `Unanchored, Unauthenticated` (+ `AuthenticatedFloor` when `H` was written under an authenticated anchor) |
| device < `H` − 2 min | `H` (keeps counting from there) | `Unanchored, Unauthenticated, RollbackDetected` |

The high-water mark limits the **device** clock only. An authenticated anchor may correct it (a stored "2030" would otherwise freeze
the shop forever). `GetUtcNow()` respects it too (⚑T10), so every `TimeProvider` consumer is protected.

**T-P4 — the hardware clock and the keyed tag.** With `UseTpmClock()` the mark also stores the TPM's `Clock` (milliseconds the TPM was
powered; it only moves forward and survives restarts; `TPM2_ReadClock` needs no authorization). At start-up `H` becomes
`H + 0.85 × (TPM now − TPM at save)`: powered time while the app was not running counts, and a **restored older copy** of the mark
lands near the newest one — it gains only the powered-off time between the two saves (the residual of scenario 10, 02 §3). 0.85
because a TPM owner may slow the clock by ~15 %. A TPM clock behind the stored reading by more than 1 h (TPM cleared or replaced) is
ignored and reported (`HardwareClockReset`); a few minutes behind (an unorderly shutdown loses the unsaved part) counts as zero. With
`AuthenticateHighWater()` the stored mark carries an HMAC from a YFex.Cryptography ring (`time/high-water`), so it cannot be lowered,
given a smaller TPM reading or marked "authenticated" by hand; an edited, foreign or untagged mark reads as "no mark" (fail closed: no
floor, no `AuthenticatedFloor`).

Timers, `Task.Delay(x, time)`, `GetTimestamp`, `LocalTimeZone` pass through to the device clock: durations are real seconds and must
not follow corrections.

## 7. Using it — six patterns

| # | Need | Call | Who |
|---|---|---|---|
| A | a better "now" | `time.GetUtcNow()` (unchanged code) | Jobs, key rotation, certificates, token issuing, logging |
| B | a security decision | `time.GetTrustedNow()` + `IsUsableForSecurity(...)` | snapshot validity, approval as-of, offline budgets |
| C | must have real time first | `await clock.WaitForAnchorAsync(timeout, ct)` | first NFC-e of the shift, offline sign-in |
| D | keep evidence | store the whole `TrustedInstant` | offline envelopes, audit records |
| E | react | `trusted.Changed += …` (on `TrustedTimeProvider`) | Audit (rollback finding), Logging (skew), UI banner |
| F | durations | `Task.Delay(x, time)`, `PeriodicTimer(x, time)` (unchanged) | everything |

⚑T11 — `IsUsableForSecurity(maximumUncertainty)`: true when an authenticated anchor backs the value within the maximum
uncertainty (a rollback of the device clock does not matter then — the value does not come from the device clock; the flag stays as
evidence), **or** the value carries `AuthenticatedFloor` (the stored high-water came from authenticated time) without
`RollbackDetected`. Consumers that want deterrence (refuse while the device clock is set back) check the flag themselves. The
residual (powered-off time is not counted when the clock was set back while off) is accepted; offline budgets are the hard bound.
A standalone PC that boots without internet can therefore use its offline snapshot.

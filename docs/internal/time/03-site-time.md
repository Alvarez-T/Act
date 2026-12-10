# 03 — Site time: instructions for YFex.Offline (⚑T12)

## 1. Site time follows the installation tree

The offline design has three kinds of installation: **central**, the shop's **site broker** (the manager's PC) and **terminals**
([offline 02](../offline/02-topologies-and-configuration.md)). Time follows the same tree. The broker **serves** time to the shop and
**compares** the shop's clocks; it never changes anyone's Windows clock (that is a privileged OS setting, and our clock does not
depend on the OS clock anyway).

```
                           NIC.br / public NTP (unauthenticated, stratum 1–2)
                                        │ votes / disagreement
                 ┌──────────────────────▼──────────────────────┐
                 │ CENTRAL  stratum 1–2: OS-synced, YFex.Time    │◄──── skew reports, findings (envelopes, health)
                 └──────────────────────┬──────────────────────┘
                     TimeReply over Fusion RPC (TLS/mTLS)  = CentralAnchor
                 ┌──────────────────────▼──────────────────────┐
                 │ SITE BROKER  stratum central + 1              │  serves TimeReply on the LAN (mTLS) = SiteAnchor
                 │ keeps the SITE TIME TABLE (every installation)│  compares every terminal's clock (03 §3)
                 └───────┬───────────────┬───────────────┬─────┘
                  mTLS   │               │               │   beacons (every 5 s, trusted time inside) = Peer
                 ┌───────▼─────┐  ┌──────▼──────┐  ┌──────▼──────┐
                 │ POS-01       │  │ POS-02       │  │ POS-03       │  stratum broker + 1; compare with peers when the broker is down
                 └─────────────┘  └─────────────┘  └─────────────┘
```

> **As built ([I-P4](../installations/README.md), [log](log.md) 2026-10-14 ⚑T13):** `UseSiteAnchor()` and `UsePeerTime()` live in **YFex.Installations** (⚑I19) and ride the
> mesh `time` channel (mutual TLS), not the `Sites.Queries.Health` probe; peers follow ⚑T13 ([decisions](decisions.md)), not
> "evidence only" below. The site time table (03 §3) stays Offline's.

## 2. The broker as the shop's time server

- **Broker side.** The broker runs YFex.Time like any installation (`UseCentralAnchor()` + NTP, `PersistHighWater()`). It answers
  time requests with `TrustedTimeProvider.CreateReply(receivedTimestamp)` → `TimeReply` (received/sent from its trusted clock, its own
  uncertainty, source, flags, stratum + 1). The reply rides on the existing probe `Sites.Queries.Health`
  ([offline 04 §4](../offline/04-connectivity-and-failover.md): "one round trip gives time anchor, reachability and staleness") — no
  new port, no new protocol.
- **Terminal side.** `UseSiteAnchor()` (YFex.Offline) is an `ITimeSource` with `Kind = SiteAnchor`, `IsAuthenticated = true` (mTLS
  with the tenant CA, [offline 03](../offline/03-trust-enrollment-pairing.md)). It measures t1/t4 with the device clock around the
  health call. The library then:
  - adds the broker's own `Uncertainty` to the RTT/2 (a broker that last saw central 3 h ago passes on its ±0.5 s);
  - **inherits the broker's flags**: a broker backed only by NTP passes on `Unauthenticated`; a broker that is `Unanchored` (never
    reached central since it started; stratum 16) is **evidence only** — it cannot anchor a terminal, it only counts for disagreement;
  - prefers central when both answer and agree; uses the broker when the internet is down; never lets the broker anchor to a terminal
    (stratum rule).
- **Order of preference on a terminal:** central (authenticated) → broker (authenticated, inherits quality) → NTP / HTTPS Date
  (unauthenticated, fill-in) → device clock (start-up only).
- **Optional (not in this plan's phases, ask before building):** the broker's `.Windows` host could also answer plain SNTP on UDP 123
  so Windows Time on the terminals can point at it (cosmetic: the taskbar clock matches). It changes nothing for security (SNTP is
  unauthenticated) and opens a UDP port on the manager's PC.

```csharp
// ✍ terminal composition root (offline design, O-P4a–O-P4f)
services.AddYFexOffline(o => o.Terminal());
services.AddYFexTime(time => time
    .UseCentralAnchor()            // Messaging.Rpc
    .UseSiteAnchor()               // YFex.Offline: the broker over the health probe
    .UseNetworkTime("a.ntp.br", "b.ntp.br", "c.ntp.br")
    .PersistHighWater());

// ✍ broker composition root
services.AddYFexOfflineBroker(...);
services.AddYFexTime(time => time.UseCentralAnchor().UseNetworkTime("a.ntp.br", "b.ntp.br").PersistHighWater());
// Sites.Queries.Health handler (sketch):  reply.Time = trusted.CreateReply(receivedTimestamp);
```

## 3. The site time table (the broker compares the shop's clocks)

Every terminal's health probe also **reports** its own clock, so the broker sees all machines of the shop:

```csharp
// core YFex.Offline (sketch, offline O-P4f) — sent by each terminal in its health probe
public readonly record struct InstallationTimeReport(TrustedInstant Trusted, DateTimeOffset DeviceClock, TimeSpan LastRoundTrip);

// broker (sketch) — one row per installation, refreshed by every probe
public sealed record SiteTimeEntry(InstallationId Installation, TimeSpan TrustedOffset, TimeSpan DeviceOffset, TimeFlags Flags,
    DateTimeOffset LastSeen);
```

| Check on the broker | Rule (configurable) | Result |
|---|---|---|
| a terminal's **device** clock is off | `|DeviceOffset|` > 2 min | site finding `time.device-skew` (manager screen: "PDV-02: relógio do Windows 1 dia atrasado"); relayed to central |
| a terminal reports `RollbackDetected` | flag set | site finding `time.rollback` (high severity), relayed to central audit |
| a terminal's **trusted** clock disagrees with the broker | `|TrustedOffset|` > its uncertainty + the broker's | terminal is told to resync now; a repeat is a finding (`time.disagreement`) |
| a terminal is `Unanchored` for long | > 30 min while the broker is anchored | the terminal is told to resync (its probe is failing or it ignores the broker) |

Findings use the offline review queue and the audit relay (offline 08, 07); the time library only produces the numbers.

## 4. Comparing with peers when the broker is down

- The broker's LAN beacon already carries trusted time ([offline 04 §2](../offline/04-connectivity-and-failover.md)). Terminals will
  also emit a beacon in Standalone mode (offline O-P4a–O-P4f) with `TimeReply` fields, so terminals can compare with each other when no
  broker answers.
- A peer is an `ITimeSource` with `Kind = Peer`, **unauthenticated for time decisions** even over mTLS: a peer is just another shop
  device whose clock the same person can change. Peers therefore:
  - count for **disagreement only** (⚑T4): `SourcesDisagree` when this terminal differs from the peers' majority by more than the
    combined uncertainty;
  - may raise `RollbackDetected` on this terminal when ≥ 2 peers that are themselves `AuthenticatedFloor` or anchored agree that this
    device's clock is behind by > 2 min (detection only, never moves the clock);
  - never move this terminal's time and never become an anchor.
- Beacons are one-way: the uncertainty is the beacon age + LAN delay bound (default 50 ms). Signed beacons come with crypto (T-P4).

## 5. Central

- Central reads `InstallationTimeReport` from health probes and the `TrustedInstant` + device clock in every envelope
  ([offline 05 §4](../offline/05-protecting-offline-data.md)), keeps a per-installation skew history (the `yfex.time.offset` metric)
  and raises the same findings for direct terminals (no broker).
- Reconciliation recomputes corrected operation times from `DecidedAt` (a `TrustedInstant`) and flags envelopes with
  `RollbackDetected`/`Unauthenticated` ([offline 08 §5](../offline/08-sync-reconciliation-conflicts.md)).

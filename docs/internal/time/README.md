# YFex.Time — Design

> Status: building 2026-10-05 · prefix ⚑T1–T19 · open 0 · next T-P5
> Kind: infrastructure library · Repos: YFex, YFex.Time, YFex.Messaging, YFex.Fiscal, YFex.Devices, YFex.Web · Origin: 2026-10-04, authorization-consolidation Phase 3 (Q7) asked for one reusable trusted-time service instead of a clock inside YFex.Offline

## Now

- next: T-P5 — site time server, UseSiteAnchor(), site time table, peer comparison (03), built by YFex.Offline in O-P4f (anchor and pe…
- incoming: ⚑T17, ⚑T18 ← ⚑FL26

## Goal

YFex.Time is one reusable service for real time with pluggable sources (central anchor, site broker, NTP, HTTPS Date, SEFAZ, GNSS,
signed central anchor, RFC 3161). It keeps an anchor plus the monotonic clock behind a BCL `TimeProvider` whose value never goes
backward, so the persisted permission snapshot, approval tokens, offline envelopes and fiscal emission times stop trusting the device
clock. Consumers that only need "a better now" change nothing; security decisions ask `GetTrustedNow()` for source, uncertainty and
rollback flags (01 §1).
Not: a time-zone library (trusted time is UTC; the calendars of places, with their zones, are 04, ⚑T18); it never sets the OS clock; the site time table and its findings are
YFex.Offline's, the site and peer sources YFex.Installations' (03).

## Files

| File | Answers |
|---|---|
| [01-consumers-and-shape.md](01-consumers-and-shape.md) | who needs trusted time, what a rollback is, core types, packages, what .NET gives, how "now" is computed, usage patterns |
| [02-providers-and-acceptance.md](02-providers-and-acceptance.md) | every time source and its trust, pitfalls to test, user-visible scenarios, T-P1 acceptance |
| [03-site-time.md](03-site-time.md) | the site broker as time server, the site time table, peers, central (instructions for YFex.Offline) |
| [04-calendars.md](04-calendars.md) | who needs a calendar (survey), how much logic, proposed `CalendarContext` and `YFex.Time.Calendars` |
| [decisions.md](decisions.md) | every ⚑T decision |
| [log.md](log.md) | what was built, when, tests, deviations |

## Phases

| Phase | State | Needs | Builds | Done when |
|---|---|---|---|---|
| T-P0 | built 2026-10-05 | ⚑T1, ⚑T2, ⚑T6, ⚑T8 | core types (01 §3) + tests in YFex.Tests | value semantics; `GetTrustedNow()` on System/Fake providers flags `Unanchored` |
| T-P1 | built 2026-10-05 | T-P0 | repo `YFex.Time` (01 §4): provider, synchronizer, selection, slew, drift, device-clock check, high-water (`IHighWaterStore` + `.Persistence` over `IKeyValueStore`), events, SNTP, HTTPS Date, server-side `CreateReply` (used by central and the broker), `AddYFexTime`, `.Testing`, AOT smoke, benchmarks (`GetUtcNow` ≤ 50 ns, no allocation) | 02 §4 |
| T-P2 | built 2026-10-05 | T-P1 | `UseCentralAnchor()` in Messaging.Rpc (`TimeReply` in a health call); YFex.Offline adopts the library; logging uses the offset for skew reports | anchor over a real RPC round trip in `Messaging.Rpc.Tests`; the [offline 05 §4](../offline/05-protecting-offline-data.md) example passes |
| T-P3 | built 2026-10-14 | T-P1 | domain providers: `SefazTimeSource` (Fiscal), `GnssTimeSource` (Devices), W32Time quality (Windows) | each with a recorded-response test |
| T-P4 | built 2026-10-14 | [K-P2a](../cryptography/README.md), [K-P2b](../cryptography/README.md) | authenticated sources: signed central anchor, RFC 3161 TSA (Roughtime, NTS: ⚑T15); high-water: keyed tag + TPM clock binding (instead of a monotonic counter, ⚑T16); signed beacons: covered by YFex.Installations (signed `yfex.installation` beacons ⚑I12, mutual-TLS `time` channel) | signed-reply verification; tampered reply rejected |
| T-P5 | planned | T-P1, [O-P4e](../offline/README.md) | site time server, `UseSiteAnchor()`, site time table, peer comparison (03), built by YFex.Offline in O-P4f (anchor and peer sources went to YFex.Installations, 03 §1) | [offline 11](../offline/11-phases-and-acceptance.md) |
| T-P6 | built 2026-12-08 | [⚑FL102](../filters/decisions.md) | core, namespace `YFex.Time` (04 §3): `CalendarContext`, `IHolidayCalendar` (contract), the business-day members of 04 §2, local time to instant (filters ⚑FL102, ⚑FL103) | DST and zone tests (São Paulo, Lisbon, a 30-minute zone), week start Sunday and Monday, fiscal year start, business days around a holiday |
| T-P7 | planned | T-P6 | package `YFex.Time.Calendars` (04 §3): holiday rules and year cache, Brazilian sources, a scope's `CalendarContext` from Tenancy settings with the flagged fallback | holiday lists per year match published calendars; the fallback is flagged |

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex core | used | namespace `YFex.Time`: trusted-time types and contracts | ⚑T2, ⚑T8 |
| YFex.Messaging | used | Messaging.Rpc hosts the central anchor and the signed central anchor; its call identity reads the machine clock (atlas F45) | — |
| YFex.Cryptography | used | keyed high-water tag and RFC 3161 verification in `YFex.Time.Cryptography` | ⚑T16 |
| YFex.Persistence | used | high-water mark over `IKeyValueStore` (`YFex.Time.Persistence`); its caches and TTLs read the machine clock (atlas F45) | ⚑T5 |
| YFex.Fiscal | used | SEFAZ status service as an authenticated authority source | — |
| YFex.Devices | used | GNSS receiver as an unauthenticated source | ⚑T4 |
| YFex.Web | used | mutual TLS for the SEFAZ call | — |
| YFex.Networking | used | `INetworkConditions` triggers a resync; its TLS endpoint check measures skew and certificate days on `GetTrustedNow()` | — |
| YFex.Installations | used | site anchor and peer sources over the mesh `time` channel; signed beacons | ⚑T13 |
| YFex.Offline | fits | site time table, findings; envelopes carry `TrustedInstant` | ⚑T12 |
| YFex.Authorization | fits | snapshot validity through `IsUsableForSecurity` ([Z-P3b](../authorization-consolidation/README.md)) | ⚑T11 |
| YFex.Logging | fits | skew reports from the offset; log timestamps keep its own fast clock | — |
| YFex.Audit | fits | rollback findings; `TrustedInstant` as evidence; "per business day" in the local day (04 §1) | ⚑T18 |
| YFex.Jobs | fits | job windows check `ITrustedClock` when one is registered; `TryAddSingleton(TimeProvider.System)` is replaced by `AddYFexTime`; `IJobHolidayCalendar` gives way to core `IHolidayCalendar` (04 §3); its hub worker reads the machine clock (atlas F45) | ⚑T18 |
| YFex.Data | not used | database access; its schema snapshot and DataMining timestamps are records, not time decisions | — |
| YFex.Backup | fits | runner, sources and verification take `TimeProvider`, hosts pass the trusted clock; `YFex.Time.Testing` in its harness ([⚑DB31](../databases-and-backups/decisions.md)) | — |
| YFex.Tenancy | fits later | scope calendar settings (zone, week start, fiscal start; Tenancy's request from ⚑FL26) build a scope's `CalendarContext` | ⚑T18 |
| YFex.CustomLogic | not used | selects an implementation per scope; no time | — |
| YFex.Validation | not used | shape checks; no clock | — |
| YFex.Rules | not used | verdicts evaluate the situation the caller gathers, its "now" included | — |
| YFex.Expressions | fits later | `isHoliday`, `isBusinessDay`, `addBusinessDays` through a bridge to the scope calendar (04 §3) | ⚑T18 |
| YFex.Localization | not used | message texts; no time | — |
| YFex.Studio | fits | `EffectiveFrom` on trusted time; Reactions' schedules and quiet hours in the scope's zone (04 §1) | ⚑T18 |
| YFex.Xml | not used | serializes the instants it is given | — |
| YFex.Documents | fits | PDF/A creation date and "printed at" on fiscal outputs from trusted time ([⚑DO28](../documents/decisions.md)) | — |
| YFex.Reports | fits | schedules in the scope's zone; totals per local business day (04 §1) | ⚑T18 |
| YFex.Barcodes | not used | encoders; no time | — |
| YFex.Interchange | not used | reads and writes the dates in records; no clock | — |
| YFex.Datasets | fits later | relative filters ("today", "last 30 days") through the filters' `CalendarContext` | ⚑T17, ⚑T18 |
| YFex.Filters | fits | `CalendarContext` for relative filters and a trusted "now" for filters that guard (← [⚑FL26](../filters/decisions.md)) | ⚑T17, ⚑T18 |
| YFex.Cqrs | not used | dispatch; deadlines are Resilience's | — |
| YFex.State | fits | `StateTimer` and timed reactions on DI's `TimeProvider` (YFex.Time's when `AddYFexTime` is used), never `ITrustedClock`: no security decision | — |
| YFex.Mvvm | fits | the base `ViewModel` reads the clock from `ClockLocator` (`YFex.UI.Public`) | — |
| YFex.NavigatR | not used | navigation; no time | — |
| YFex.UI | fits | `ClockLocator` in `YFex.UI.Public`, set by the platform from DI's `TimeProvider` | — |
| YFex.Authentication | fits | accounts, codes, sessions and tokens expire on the injected `TimeProvider`, which the high-water mark protects once `AddYFexTime` is used; `YFex.Time.Testing` in its harness | ⚑T10 |
| YFex.Capabilities | not used | describes actions; no time | — |
| YFex.Search | fits | frecency decay on `TimeProvider` | — |
| YFex.Hierarchies | not used | temporal trees deferred ([⚑HR22](../hierarchies/decisions.md)) | — |
| YFex.Geography | fits | trusted time on GPS readings when a decision depends on them ([⚑GEO16](../geography/decisions.md)) | ⚑T4 |
| Change feeds (core `YFex.Changes`) | not used | positions are commit order, not time ([⚑CF4](../change-feeds/decisions.md)) | — |
| Unions (core + generator) | not used | generated unions; no time | — |
| YFex.Files | fits | trusted time for "older than" decisions and exchange timestamps | — |
| YFex.Privacy | not used | classification and masking; no time | — |
| YFex.Actors | fits | `ActorStamp.Now(TimeProvider)` stamps records with the injected clock | — |
| YFex.Resilience | fits | quota windows count on `GetTrustedNow()` per scope | — |
| YFex.Orchestration | lacks injected `TimeProvider` | the delay scheduler behind durable waits reads the machine clock (atlas F45) | — |
| YFex.EventSourcing | lacks injected `TimeProvider` | sessions and ingest stamp events with the machine clock (atlas F45) | — |
| YFex.Cluster | fits | heartbeat compares trusted now with the database clock; readiness can wait for an anchor ([⚑CL22](../cluster/decisions.md)) | — |
| YFex.Provisioning | fits | plan and temporary-bound expiry: platform time on the control plane, trusted time where the decision is security-relevant; `YFex.Time.Testing` | — |
| YFex.Hosting | fits | `AddYFexTime` in the base modules; trusted-time state and `time.*` findings in status, tray and CLI | — |
| YFex.Notifications | fits | signed-link expiry, budget days and outbox expiry on `ITrustedClock`; quiet hours in the scope's zone | ⚑T18 |
| YFex.Licensing | fits | expiry and grace evaluated with `GetTrustedNow()` and `IsUsableForSecurity` | ⚑T11 |
| YFex.Installer | not used | installs and updates products; no time decision | — |
| YFex.Automation | not used | desktop steps time themselves with the machine clock; no security decision | — |
| YFex.Profiling | not used | telemetry batches carry device timestamps; skew is Logging's report | — |
| YFex.System | not used | system snapshots; the Windows clock check is `YFex.Time.Windows` (⚑T14) | ⚑T14 |
| YFex.Security | fits later | rollback anomalies from `ClockRollbackDetected` where its service runs (Requests) | ⚑T19 |

## Requests

| ⚑ | Owner | Owner ⚑ | Change | Breaking | Needed by |
|---|---|---|---|---|---|
| ⚑T19 | YFex.Security | — | subscribe to `TrustedTimeProvider.Changed` and turn `ClockRollbackDetected` into an event of its stream and an anomaly | no | — |

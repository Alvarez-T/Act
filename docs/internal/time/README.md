# YFex.Time — Design

> Status: building 2026-10-05 · prefix ⚑T1–T18 · open 2 · next user
> Kind: infrastructure library · Repos: YFex, YFex.Time, YFex.Messaging, YFex.Fiscal, YFex.Devices, YFex.Web · Origin: 2026-10-04, authorization-consolidation Phase 3 (Q7) asked for one reusable trusted-time service instead of a clock inside YFex.Offline

## Now

- incoming: ⚑T17, ⚑T18 ← ⚑FL26
- blocked: T-P6 by ⚑FL102 (filters)
- todo: ecosystem fit rows for the libraries the design does not name yet

## Goal

YFex.Time is one reusable service for real time with pluggable sources (central anchor, site broker, NTP, HTTPS Date, SEFAZ, GNSS,
signed central anchor, RFC 3161). It keeps an anchor plus the monotonic clock behind a BCL `TimeProvider` whose value never goes
backward, so the persisted permission snapshot, approval tokens, offline envelopes and fiscal emission times stop trusting the device
clock. Consumers that only need "a better now" change nothing; security decisions ask `GetTrustedNow()` for source, uncertainty and
rollback flags (01 §1).
Not: a time-zone or calendar library (everything is UTC); it never sets the OS clock; the site time table and its findings are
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
| T-P4 | built 2026-10-14 | — | authenticated sources: signed central anchor (built), RFC 3161 TSA (built) (Roughtime, NTS: ⚑T15); high-water: keyed tag (built) + TPM clock binding (built) (instead of a monotonic counter, ⚑T16); signed beacons: covered by YFex.Installations (signed `yfex.installation` beacons ⚑I12, mutual-TLS `time` channel); after **YFex.Cryptography Phase 2** (user rule: crypto waits, log 2026-10-04) | signed-reply verification; tampered reply rejected |
| T-P5 | planned | T-P1 | site time server, `UseSiteAnchor()`, site time table, peer comparison (03), built by YFex.Offline (anchor and peer sources went to YFex.Installations, 03 §1); after offline Phases 1–4 | [offline 11](../offline/11-phases-and-acceptance.md) |
| T-P6 | blocked 2026-12-07 by ⚑FL102 | [⚑FL102](../filters/decisions.md) | core, namespace `YFex.Time` (04 §3): `CalendarContext`, `IHolidayCalendar` (contract), the business-day members of 04 §2, local time to instant (filters ⚑FL102, ⚑FL103) | DST and zone tests (São Paulo, Lisbon, a 30-minute zone), week start Sunday and Monday, fiscal year start, business days around a holiday |
| T-P7 | planned | T-P6 | package `YFex.Time.Calendars` (04 §3): holiday rules and year cache, Brazilian sources, a scope's `CalendarContext` from Tenancy settings with the flagged fallback | holiday lists per year match published calendars; the fallback is flagged |

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex core | used | namespace `YFex.Time`: trusted-time types and contracts | ⚑T2, ⚑T8 |
| YFex.Messaging | used | Messaging.Rpc hosts the central anchor and the signed central anchor | — |
| YFex.Cryptography | used | keyed high-water tag and RFC 3161 verification in `YFex.Time.Cryptography` | ⚑T16 |
| YFex.Persistence | used | high-water mark over `IKeyValueStore` (`YFex.Time.Persistence`) | ⚑T5 |
| YFex.Fiscal | used | SEFAZ status service as an authenticated authority source | — |
| YFex.Devices | used | GNSS receiver as an unauthenticated source | ⚑T4 |
| YFex.Web | used | mutual TLS for the SEFAZ call | — |
| YFex.Networking | used | `INetworkConditions` triggers a resync | — |
| YFex.Installations | used | site anchor and peer sources over the mesh `time` channel; signed beacons | ⚑T13 |
| YFex.Offline | fits | site time table, findings; envelopes carry `TrustedInstant` | ⚑T12 |
| YFex.Authorization | fits | snapshot validity through `IsUsableForSecurity` (Authorization 3b) | ⚑T11 |
| YFex.Logging | fits | skew reports from the offset | — |
| YFex.Audit | fits | rollback findings; `TrustedInstant` as evidence | — |
| YFex.Jobs | fits | its `TryAddSingleton(TimeProvider.System)` is replaced by `AddYFexTime` | — |

## Requests

None.

# 02 — Providers, pitfalls, scenarios and acceptance

## 1. Providers — where real time comes from

| Provider | Transport / where | Authenticated? | Accuracy | Works when | Implemented in | Phase |
|---|---|---|---|---|---|---|
| Device clock | the wrapped `TimeProvider` (System) | no | whatever the OS has | always | library (start-up anchor and fallback; **not** a voting source — the planned `SystemTimeSource` was dropped: it would pull the vote toward the device clock) | T-P1 |
| **Central anchor** | our server's clock over the existing Fusion RPC connection (`TimeReply` in a health call) | yes — TLS (mTLS from offline [O-P2](../offline/README.md)) to our own server | RTT/2 (≈ 10–50 ms) | online | Messaging.Rpc (`UseCentralAnchor()`) | T-P2 |
| **Site anchor** | the shop's site broker (03) | yes — mTLS on the LAN | ≈ 1 ms + the broker's own uncertainty | LAN up, internet down | YFex.Installations (`UseSiteAnchor()`, ⚑I19, 03 §1) | [I-P4](../installations/README.md) |
| Peers | other installations of the same site (03 §4) | channel yes, but peers are equally untrusted devices | ms | LAN | YFex.Installations (`UsePeerTime()`, ⚑I19, 03 §1) | [I-P4](../installations/README.md) (unauthenticated vote, ⚑T13) |
| **NTP (SNTP v4)** | UDP 123 to public servers: NIC.br `a/b/c.ntp.br` (Brazil's official time, ONRJ-traceable), `time.google.com`, `time.windows.com`, `time.cloudflare.com`; AWS `169.254.169.123` on servers | no (spoofable on the LAN) | ms | internet, UDP 123 not blocked | library | T-P1 |
| HTTPS Date header | `Date:` of HEAD requests to a few large HTTPS sites (port 443 passes most firewalls/proxies) | no for voting — TLS proves the host, but certificate validation itself assumes a roughly right clock | ±1 s | internet | library | T-P1 |
| SEFAZ | NF-e/NFC-e status service (`NfeStatusServico`) answers with `dhRecbto` | yes — mTLS with the company's A1 certificate | ±1 s + RTT | internet, certificate installed | YFex.Fiscal (`YFex.NFe.Sefaz`: `UseSefazTime()`) | T-P3 (built) |
| GNSS receiver | serial/USB NMEA (`$GPRMC`/`$GNZDA`) | no | < 1 s | no internet at all | YFex.Devices (`GnssTimeSource`: `UseGnssTime()`) | T-P3 (built) |
| Windows time service | W32Time status — a **quality signal**, not a source (off / periodic / continuous, source, Secure Time Seeding, rate) | — | — | Windows | `YFex.Time.Windows` (`UseWindowsTimeService()`) | T-P3 (built) |
| **Signed central anchor** | `ICentralTime.GetSignedTimeAsync(nonce)` → `SignedTimeReply` (ECDSA P-256 over nonce + reply) | yes — signature, whatever the transport; kept as evidence | RTT/2 | online | Messaging.Rpc (`AddCentralTimeSigning()` on central, `UseSignedCentralAnchor(keys)` on clients) | T-P4 (built) |
| RFC 3161 TSA | HTTP `application/timestamp-query`; signed CMS token over a random hash + nonce | yes — signature + chain to the configured (or OS) roots **at the token's time** | ±1 s + RTT | internet | YFex.Time.Cryptography (`UseTimestampAuthority(...)`) | T-P4 (built) |
| Roughtime | UDP, Ed25519-signed reply over a nonce | yes | ±1 s | internet | — | deferred (⚑T15: no Ed25519 in .NET 11) |
| NTS (RFC 8915) | TLS 1.3 key establishment + authenticated NTP | yes | ms | internet | — | dropped (⚑T15: .NET has no TLS exporter and no AES-SIV) |

## 2. Pitfalls to test

- Use the device `GetTimestamp()` for t1/t4 and for elapsed time; never subtract wall-clock values (they jump).
- Sleep/hibernate: Windows QPC counts sleep, Linux/macOS do not → the device-clock check detects it (`ClockAdjusted`) and resyncs.
- `Environment.TickCount64` changed meaning on Windows in .NET 11 (no sleep) — never use it for wall-time elapsed.
- HTTPS Date when the device clock is years off: TLS validation fails before the Date is read. The source reports "no sample".
- Leap seconds and smearing (⚑T3). DST and time-zone changes never matter: everything is UTC.
- Timeouts: one source must never block the others (sample all in parallel with a 2 s budget).
- Loops: broker ↔ terminal must not anchor to each other (stratum rule, 01 §3).

## 3. Scenarios (what the user sees)

| # | Scenario | Device clock | Our clock | Flags | Consumers |
|---|---|---|---|---|---|
| 1 | online all day | drifts 30 ppm | central anchor every 15 min, drift slewed | — | normal |
| 2 | Windows Time nudges +3 s | +3 s | unchanged (< 2 min) | — | — |
| 3 | time-zone change | local display changes | UTC unchanged | — | receipts show the new zone |
| 4 | start with internet | ok | anchored within the 2 s start budget | — | normal |
| 5 | start without internet | ok | max(device, high-water) | `Unanchored, Unauthenticated, AuthenticatedFloor` | sales ok; Fiscal warns; snapshot allowed (⚑T11) |
| 6 | start without internet, CMOS dead (2001) | 2001 | high-water | + `RollbackDetected` | Fiscal blocks emission; audit finding; snapshot refused |
| 7 | first install, offline, wrong clock | wrong | device | `Unanchored, Unauthenticated` | undetectable — enrollment requires being online |
| 8 | set back while online | Sun 09:00 | Mon 13:30 (continues) | `RollbackDetected` within 10 s | time stays right (anchored); sales flagged; audit finding; a deterrence policy may refuse |
| 9 | set back while offline | back | continues | `RollbackDetected` | floor case refused (⚑T11) until a source answers |
| 10 | set back while powered off | back | high-water (off-time not counted) | `RollbackDetected` | residual; budgets are the hard bound |
| 11 | set forward / accidental 2030 | ahead | anchored: ignored; unanchored: adopted | `ClockAdjusted` | central later steps it back (`Stepped`) |
| 12 | Windows sleep | — | QPC counted sleep: right | — | — |
| 13 | Linux/macOS suspend | right | lags until the check (≤ 10 s) | `ClockAdjusted` then resync | Fiscal waits for an anchor |
| 14 | internet down, LAN up | — | site anchor (03) | `Source = SiteAnchor` | normal |
| 15 | everything down 3 days | — | anchor + monotonic | uncertainty ±13 s | snapshot ok until its own validity |
| 16 | fake NTP on the LAN | — | NTP cannot pull back | `SourcesDisagree` | security still needs authenticated time |
| 17 | one public server wrong | — | vote drops it | `SourcesDisagree` | log only |
| 18 | leap second smear | — | difference < 1 s ignored | — | — |

## 4. T-P1 acceptance

Golden SNTP packets (request bytes; reply parsing incl. stratum 0 "kiss-o'-death" and leap "unsynchronized"); vote with a liar →
`SourcesDisagree`; device clock set back → `RollbackDetected` and the value never decreases; small backward correction is slewed
(monotonic values); authenticated large correction steps back with `Stepped`; unauthenticated cannot pull back; restart keeps the
high-water (`RollbackDetected` at start when the device is behind it, `AuthenticatedFloor` bit round-trips); no anchor → `Unanchored`;
paused monotonic clock (Linux-style sleep) → `ClockAdjusted` + resync; a slow source never blocks the others; `WaitForAnchorAsync`
returns on the first anchor or at the timeout; `AddYFexTime` replaces an earlier `TryAddSingleton(TimeProvider.System)`;
`CreateReply` → `TimeSample` round trip between two providers gives the broker's time ± RTT/2 with inherited flags and stratum + 1;
AOT smoke 0 warnings; `GetUtcNow` ≤ 50 ns, `GetTrustedNow` 0 allocations.

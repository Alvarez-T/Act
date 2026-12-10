# YFex.Time — Log

## 2026-12-08 · T-P6 · built

- Built: core `Time/CalendarContext.cs` (sealed record: zone, week start, fiscal year start, work week as filters' `WeekdaySet`, holidays, `IsFallback`; day, week, fiscal and business-day members; `Map`, `StartOfDay`, `DayInstants`), `LocalTimeMapping.cs` (`LocalTimeKind` Exact, Skipped, Repeated), `IHolidayCalendar.cs` (`IsHoliday`, `None`), `CalendarNow.cs` (`ForDisplay`, `TryForGuard`, ⚑T17); tests `YFex.Tests/Time/CalendarContextTests.cs`; 04 §3.1; built as filters FL-P2 step 2
- Commits: YFex aa13515 (filters FL-P2 step 2)
- Decisions: user 2026-12-08 (filters FL-P2 step 2 list): `CalendarContext` a sealed record from a `TimeZoneInfo`; `NextBusinessDay` keeps a business day; `Map` returns `LocalTimeMapping`; `WeekdaySet` built now and types the work week; `IHolidayCalendar` without a name; `CalendarNow` with a guard that fails closed
- Deviations: the first instant after a jump is rounded up to a whole second: Windows' zone data puts São Paulo's 2018 jump at 23:59:59.999
- Tests: YFex.Tests 945/945 (CalendarContextTests: São Paulo 2018 skipped midnight and 2019 repeated hour, Lisbon 2026 both, Lord Howe's 30-minute shift both ways, Kolkata's day at 18:30 UTC, week start Sunday and Monday, fiscal year from April, business days around a holiday, the guard refusing the plain and an uncertain clock); Filters and Unions AOT smokes ok; core Release build 0 warnings
- Not verified: zone data on Linux (tzdata) and macOS: run on Windows only; `CalendarContext` under Native AOT (FL-P2 step 8)
- Next: T-P7 `YFex.Time.Calendars`; filters FL-P2 step 3 (`RangeSet<T>`)

## 2026-12-07 · docs · decided

- Decisions: user decided ⚑T17, ⚑T18; changed ⚑T19 (YFex.Security turns `ClockRollbackDetected` from `TrustedTimeProvider.Changed` …)

## 2026-12-07 · docs · built

- Built: finished the format conversion: dependencies moved from Builds to Needs (T-P4 "after YFex.Cryptography Phase 2" →
  K-P2a, K-P2b; T-P5 "after offline Phases 1–4" → O-P4e, since O-P4f itself builds the site time table); old phase names of
  other designs replaced by their ids in 01, 02, 03 and Ecosystem fit (Authorization 3b → Z-P3b, approvals Phase 4 →
  Z-P4a–Z-P4c, offline Phase 2 → O-P2, offline Phase 4 → O-P4a–O-P4f, installations I4 → I-P4); 02 §1 site-anchor and peer
  rows name YFex.Installations and I-P4 as built (03 §1, ⚑I19, ⚑T13). Ecosystem fit covers every library of the infrastructure map (was 14 rows, now 56). Outcomes come from project
  references and `GetTrustedNow`/`ITrustedClock`/`TimeProvider` uses in each repository and from the other designs' own
  YFex.Time rows. Machine-clock reads in Orchestration, EventSourcing, Persistence, Messaging.Rpc and the Jobs hub worker cite
  atlas F45 (⚑EG18 of the 2026-11-12 fit review) instead of a new row; Jobs, Audit, Studio, Reports, Notifications, Tenancy and
  Expressions join ⚑T18.
- Decisions: added ⚑T19 (open): clock rollback as a signal for YFex.Security, the one fit no design named. Its
  recommendation turned to "no integration" once YFex.Security's scope was read (optional host network and process
  inspection, `docs/public/security.md`).

## 2026-12-04 · docs · built

- Built: `LocalCalendar` named back to `CalendarContext` at the user's request (04, ⚑T17, ⚑T18).

## 2026-12-04 · ⚑T18 · built

- Built: ⚑T18 proposed from the filters design (⚑FL26): calendars of places in YFex.Time, with the survey of consumers in
  04 §1; `CalendarContext` in ⚑T17 renamed `LocalCalendar` there.

## 2026-12-03 · docs · built

- Built: converted to the yfex-doc-format layout. The old README's sections 1–3 (consumers, shape, providers) and 6–9 (pitfalls,
  scenarios, site time, T1 acceptance) moved to 01–03; its decision table became decisions.md; its Status paragraph and
  "Implementation log" became this file. Phases renamed T0–T4 → T-P0–T-P4 (was T0, T1, T2, T3, T4); the unnamed "(offline)" phase
  row became T-P5. The pending request from filters (⚑FL26, 2026-12-02, "Requests from other designs") became ⚑T17. Ecosystem fit
  rows written from the libraries the old text names.
- Deviations: phase states are `built` with the dates of the old Status paragraph; the old text recorded no commit hashes, so
  committed or pushed states were not checked.

## 2026-10-14 · T-P4 · built

- Built: authenticated sources and the protected high-water mark: high-water mark v2 + hardware clock (YFex.Time, YFex.Time.Windows),
  `IHighWaterProtector` + new package YFex.Time.Cryptography, RFC 3161 time source, signed central anchor (Messaging.Rpc). Parts below.
  Backup before the change: `C:\Temp\time-backup\T4-*`.
- Decisions: user decided ⚑T15, ⚑T16 in this session: RFC 3161 approved, in `YFex.Time.Cryptography`; restore protection = "TPM
  clock + MAC"; signed central anchor built; Roughtime deferred on my recommendation (the user asked whether NSec or an own Ed25519 —
  survey: nothing else needs either).
- Deviations: Pkcs **10.0.13**, not the 11.0 preview the repo's other packages use: NuGet flagged 11.0.0-preview.5 with
  CVE-2026-84008 (high, `SignedCms.CheckSignature` quadratic CPU) and CVE-2026-70162 (moderate, Windows `EnvelopedCms.Decode`); fixed
  in 10.0.13 and 11.0.0-rc.2. A TSA reply is attacker-reachable input. The net10.0 asset runs on the 11.0 preview 4 runtime.
  Signed beacons (T-P4 list): not built here — YFex.Installations already signs its beacons (⚑I12) and runs peers over the mutual-TLS
  `time` channel. No change to the read path (`ValueTicks`, `GetUtcNow`, `GetTrustedNow`).
- Gotchas: the RoselYn MCP server locks generator DLLs in the YFex repo's default `bin` folders — build/test Messaging with
  `--artifacts-path C:/Temp/rpc-artifacts`.
- Tests: YFex.Time.Tests 65 → **100** (HardwareClockTests 11, WindowsTimeTests 14, TimeCryptographyTests 10).
  Messaging.Rpc.Tests → **76** green (SignedCentralTimeTests 6; proxy golden 3/3). AOT smoke (`YFex.Time.AotSmoke`, win-x64): **0
  IL warnings, exit 0** — new checks: high-water v2 + hardware floor, Windows status + TPM read, HMAC tag + tamper, the recorded
  DigiCert token verified by Pkcs under native AOT + tamper. Benchmarks (ShortRun, in-process; the machine was slower this run — the
  system baseline went 21.4 → 30.7 ns): `GetUtcNow` 33.4 ns (1.09× system, was 1.05×), `GetTrustedNow` 40.1 ns (1.30×), extension
  46.8 ns (1.52×); all 0 B.
- Next: not built / open: Roughtime, NTS (⚑T15); a Linux TPM clock (same command over `/dev/tpmrm0`, needs the `tss` group); the last
  W32Time sync time; a `HighWaterRejected` event (a refused tag reads as "no mark" silently); publishing central's time-signing keys
  to clients (Installations); the site broker relaying central's signed reply. Adoption: Authorization 3b, Logging skew; apps
  register `UseTpmClock()`, `AuthenticateHighWater()`, `UseWindowsTimeService()` and, once central publishes its time keys,
  `UseSignedCentralAnchor()`.

### High-water mark v2 + hardware clock (YFex.Time)

`HighWaterMark(Value, Authenticated, HardwareClock?)`; stored form version 2 = version 1's 10 bytes + hardware ticks (18 bytes);
version 1 is still written without a hardware reading and still read. `IHardwareClock`, `TimeBuilder.UseHardwareClock(...)`,
`TimeOptions.HardwareClockMinimumRate` (0.85), `CaptureHighWater(hardware)`, `RestoreHighWater(mark, hardware)` (01 §6, "T-P4"),
`HardwareClockReset` change.
**`TpmClock`** (YFex.Time.Windows): `TPM2_ReadClock` through TBS (`Tbsi_Context_Create` / `Tbsip_Submit_Command`), context per read,
"no TPM" remembered. Probe on this PC as a standard user: works (clock ≈ 271.4 days powered, resetCount 119, safe). For the record,
`Tbsi_Get_OwnerAuth` returned the 20-byte **endorsement** auth to a standard user but not the storage (owner) auth — nothing uses it.

### Protector and YFex.Time.Cryptography

**`IHighWaterProtector`** (YFex.Time) + `TimeBuilder.ProtectHighWater(...)`; `KeyValueHighWaterStore` / `PersistHighWater()` use the
registered protector. **YFex.Time.Cryptography** (new): `HighWaterAuthentication` (version 1 · key id · HMAC-SHA256 tag over the
stored form, domain `yfex.time.high-water.v1`, ring `time/high-water` MAC yearly rotation) + `AuthenticateHighWater()`.

### RFC 3161

`TimestampAuthorityTimeSource` (Kind `Authority`, authenticated, stratum 1): random SHA-256 imprint + 16-byte nonce,
`certReq`; `Rfc3161TimestampRequest.ProcessResponse` (status, imprint, nonce) + `VerifySignatureForHash` + an `X509Chain` with the
time-stamping EKU at **genTime** (custom roots or the OS store, no downloads, no revocation). Uncertainty = token accuracy, else 1 s.
`UseTimestampAuthority(roots?, addresses)`. **Recorded response:** DigiCert (`http://timestamp.digicert.com`, 6 007 B, 551 ms) for
SHA-256("yfex.time.tsa-golden") with nonce "YFexTme1", genTime 2026-10-15 01:18:59 UTC, chain to DigiCert Assured ID Root CA (in
`tests/YFex.Time.Tests/Golden/`).

### Signed central anchor (Messaging.Rpc)

`ICentralTime.GetSignedTimeAsync(byte[] nonce)` (proxy regenerated with ActualLab 13.0.12 through `ProxyGoldenTests`);
`SignedTimeReply` (canonical: tag 2 · nonce · 27-byte reply · detached signature; domain `yfex.time.central-reply.v1`; verified as
of `Reply.Sent`; carries its nonce so it is evidence); `CentralTimeSigner` (ring `time/central-signing`, P-256, yearly, propagate
10 min) + `AddCentralTimeSigning()`; `CentralTimeService` answers an empty array without a signer.
`CentralTimeSource(central, SignatureVerifier)` / `UseSignedCentralAnchor(sp => directory)`: fresh 32-byte nonce per round,
fixed-time nonce compare, `LastSignedReply`. How clients get central's public keys is the app's (YFex.Installations' tenant key
directory is the natural home — not wired here).

## 2026-10-14 · T-P3 · built

- Built: SEFAZ time source (YFex.Web mutual TLS, YFex.Fiscal `YFex.NFe.Sefaz`), GNSS time source (YFex.Devices), Windows time check
  (YFex.Time, new YFex.Time.Windows). Parts below.
- Decisions: ⚑T14 issued (the shape of the Windows time check was designed in this session, part below).
- Tests: Refit.Tests 14 → 22; new `YFex.NFe.Sefaz.Tests` 14; Devices.Tests 159 → 175 (174/175 green, the failure unrelated); Windows
  time check with recorded values (T-P3 acceptance). Details in the parts.
- Not verified: the SEFAZ answers in `Samples\` are built from MOC Tabela 5-18, not captured from a live authorizer (no certificate
  available here); `YFex.Devices.AotSmoke` never prints `ALL PASSED` on this machine (pre-existing hang, GNSS part below).
- Next: open (T-P3): real SEFAZ captures (homologação) to replace the MOC-built samples, the ICP-Brasil root set for
  `ServerCertificateValidation` ([crypto 13 §6](../cryptography/13-document-signatures-and-certificates.md)
  `YFex.Cryptography.IcpBrasil`, a proposal awaiting the user). The user asked to continue with the Windows time check, then T-P4.

### SEFAZ time source

The user asked to build T-P3 with the SEFAZ call on YFex.Web (the outbound-HTTP library). The SEFAZ client was a stub
(`ISefazClient`, "Phase E deferral"), and SEFAZ needs mutual TLS with the company's ICP-Brasil certificate
([crypto 13 §5](../cryptography/13-document-signatures-and-certificates.md)), which YFex.Web did not have. Ownership follows
[crypto 13 §6](../cryptography/13-document-signatures-and-certificates.md): the certificate is Cryptography's (`CertificateFiles`),
attaching it to HTTP calls is YFex.Web's, which certificate a company uses is Fiscal's.

**YFex.Web** (mutual TLS, usable by any API client):
- `ClientCertificateCredential(byte[] Pkcs12, string? Password)`: a credential variant like the others (data, protected at rest by the
  store); `ToString` hides the key file and the password.
- `.UseClientCertificates(o => …)` on `AddApi`: required when an endpoint carries the credential (like `AddOAuth`). Installs a primary
  handler with **one `SocketsHttpHandler` per certificate** (keyed by SHA-256 of the PKCS#12), because a pooled TLS connection keeps the
  identity it was opened with: a shared pool would send tenant B's request as tenant A. Plus one plain pool for endpoints without a
  certificate. Cookies off. Pools idle for 10 min are retired and disposed on a later sweep once nothing uses them.
  `ServerCertificateValidation` validates servers the OS does not trust (SEFAZ: ICP-Brasil roots).
- PKCS#12 is loaded with `CertificateFiles.LoadPkcs12` and **`DefaultKeySet` on Windows**: Schannel refuses ephemeral keys in TLS
  (crypto 12, 2026-10-07 probe). `YFex.Web.Refit` now references `YFex.Cryptography`.
- Tests (Refit.Tests 14 → 22): a loopback mutual-TLS server echoes the certificate it received; tenants A/B alternate on one host and each
  gets its own certificate and connection; plain pool; untrusted server refused; wrong password leaves no pool; idle retire + reopen.
  YFex.Web solution: Web.Tests 32, Data.Tests 51, Generator.Tests 1, Refit.Tests 22 — green.

**YFex.Fiscal** — new project `src/YFex.NFe.Sefaz` (transport kept out of `YFex.NFe`, which stays free of HTTP/Refit/tenancy):
- `StatusServicoClient.ConsultarAsync(UF, AmbienteFiscal)` → `RetornoStatusServico` (MOC 7.0 section 5.5: `consStatServ` 4.00 in a
  SOAP 1.2 envelope, `retConsStatServ` reader; SOAP fault or unusable body → `SefazException`; a `dhRecbto` without a time zone is
  refused).
- `AddSefazStatusServico(...)`: per-tenant endpoint from the store, or a fixed address + certificate (a checkout). The service URL is
  endpoint data; no URL table per authorizer was added.
- `SefazTimeSource` (`Kind = Authority`, authenticated, stratum 2) + `UseSefazTime(UF, AmbienteFiscal)`: sample = `dhRecbto + 0.5 s`,
  resolution 0.5 s (whole seconds), reply uncertainty 0.5 s (the authority's own clock) → about ±1 s + RTT/2, as 02 §1 planned. Any
  answer counts (also 108/109 and rejections: they carry the authority's clock); HTTP failure or unusable answer → no sample.
- New `tests/YFex.NFe.Sefaz.Tests` (the Fiscal solution had no test project): 14 tests. The answers in `Samples\` are **built from MOC
  Tabela 5-18, not captured** from a live authorizer (no certificate available here). Includes an end-to-end anchor: a POS 3 min slow is
  anchored by SEFAZ as authenticated authority time, ±1 s, stratum 3.

**Deviations / notes**
- Synchronization runs outside any request: `UseSefazTime` needs an endpoint that resolves without a request tenant (the static
  registration, or a store answering for the installation's company).
- `YFex.Fiscal.Public` did not build: Fiscal still had `using YFex.Entity;` while YFex.Domain's value objects are in
  `YFex.Entity.Public`. Fixed the same day across the ecosystem (user request): all 26 Fiscal files, `ChaveNFe.Cnpj` moved to the new
  `TryParse(span, provider, out)` API, and YFex.Brain now references YFex.Entity.Public (its TODO). `fiscal.slnx` builds whole again;
  Audit tests and Farma already used the right namespace.
- Crypto `ArchitectureTests` green (no banned API; SHA-256 is unkeyed hashing).

### GNSS time source

Built in YFex.Devices next to the NMEA parsers it reads (`Protocols.Nmea`). `YFex.Devices` now references `YFex.Time` (for
`TimeBuilder`; `ITimeSource` is core). This adds no new package: Devices already gets the DI and Hosting abstractions through
YFex.Networking.

- `GnssTimeSource : ITimeSource` (`Kind = Satellite`, **unauthenticated**: ⚑T4, reply flagged `Unauthenticated`, stratum 1, so the
  clock reports 2). It reads UTC from `RMC` and `ZDA` (`RmcData`/`ZdaData`) and stamps each line with the device clock when it arrives.
  The parse path does not allocate (`AllocationTests`).
- **Only valid fixes count:** `RMC` status `A` with a mode that is not `N` (no fix), `E` (dead reckoning), `M` (manual input) or `S`
  (simulator). `ZDA` has no status field: a receiver without a fix sends its battery clock. So a `ZDA` counts only while the last `RMC`,
  at most `MaximumAge` (2 s) earlier, was a valid fix. A void `RMC` drops the last reading.
- **One-way, like the beacons in 03 §4:** t1 = t4 = when the line arrived. The time field names the epoch. A field with n decimals
  covers 10⁻ⁿ s, and the line arrives up to `MaximumLatency` after the epoch (output delay + serial transfer; default 1 s, because NMEA
  0183 does not bound it). So the sample is `epoch + (resolution + latency) / 2`, with `Resolution` = resolution / 2 and reply
  uncertainty = latency / 2: `hhmmss` → ± 1 s, `hhmmss.ss` → ± 0.505 s. The first sentence of an epoch is kept, because later ones only
  add delay.
- Feeding it: `Process(line)` / `Process(line, receivedTimestamp)` from an existing NMEA loop, or `RunAsync(port, receiver?)`, which
  also passes every line to an `NmeaGnssReceiver`, so one COM port serves position and time. When the last reading is older than
  `MaximumAge`, a sample waits up to `WaitForReading` (1.5 s, inside the 2 s `SampleTimeout`) for the next reading. Otherwise there is
  no sample.
- `TimeBuilder.UseGnssTime(maximumLatency?, name)` registers the `GnssTimeSource` singleton. It is stamped with
  `TrustedTimeProvider`, whose timestamps are the device's. The app feeds it from its port. Calling it twice throws (one receiver per
  clock).
- Tests (Devices.Tests 159 → 175, +16): recorded u-blox M8–style sentences (`GN` talker, NMEA 4.1, real checksums). They cover: a valid
  whole-second RMC (a one-way sample, ± 0.5 s resolution + ± 0.5 s latency); centiseconds and a tighter latency bound; void, mode-`N`,
  simulator and dead-reckoning RMC give no sample; losing the fix drops the reading; ZDA only behind a recent valid RMC; the first
  sentence of an epoch wins; GGA and bad checksums are ignored; a stale reading waits for the next one or times out; **the
  TimeSynchronizer fills in a POS 3 min slow as unauthenticated Satellite time (± 0.505 s, stratum 2,
  `IsUsableForSecurity` false)**; GNSS never pulls a fast clock back, and an authenticated central anchor wins over it; `UseGnssTime`
  registration; `RunAsync` over a virtual serial pair shared with `NmeaGnssReceiver`; no allocation. 174/175 green: the failure is the
  live `WindowsSerialTests.Reserved_ports_are_readable_without_elevation` (this machine's COM7/COM8 are not reserved in the arbiter), which
  is unrelated to this change.
- AOT: `YFex.Devices.AotSmoke` publish → 0 IL2xxx/IL3xxx warnings. The new check "GNSS time source (unauthenticated fill-in)" passes
  under NativeAOT: `AddYFexTime` + `UseGnssTime`, then an RMC fills in as `Satellite` time that is not usable for security. The smoke run
  then hangs at the existing "overlapped transport round-trip (named pipe)" step, after "serial port watcher", so it never prints
  `ALL PASSED` on this machine. The GNSS check was moved ahead of that step so it runs. The hang is in pre-existing code that this
  change does not touch.

**Not built / notes:** no PPS input (a PPS-disciplined receiver could claim ms, but that is a serial-line-signal API that does not exist
yet). There is no guard against GPS week-number rollover (an old receiver can report a date 1024 weeks back). Such a date can never pull
time back, but with no other source it would be the only answer when the device clock is even further behind. No hosted runner: the app
owns the port (`RunAsync`), because position and time usually share it.

### Windows time check

The plan only said "W32Time status — a quality signal, not a source", so the shape was designed here (⚑T14).

- **Probe (this PC, standard user):** W32Time is `DEMAND_START` with a domain-join trigger, **stopped**; `Type = NTP`,
  `NtpServer = time.windows.com,0x9`; the "SynchronizeTime" task ran today (result 0) — outside a domain Windows starts the service
  about weekly, sets the clock and stops it. `UtilizeSslTimeData = 1` (Secure Time Seeding on). `GetSystemTimeAdjustmentPrecise` →
  adjustment disabled. `W32TimeQueryNTPProviderStatus` exists in w32time.dll but has no public header and no confirmed layout, so the
  last-sync time is not read.
- **YFex.Time** (cross-platform contract): `DeviceClockSynchronization` (Unknown / Off / Periodic / Continuous), `DeviceClockStatus`
  (synchronization, source, Secure Time Seeding, frequency adjustment), `IDeviceClockMonitor`; `TimeBuilder.UseDeviceClockMonitor(...)`;
  `TrustedTimeProvider.DeviceClockStatus`; new `TimeChange` case `DeviceClockStatusChanged`; gauge `yfex.time.device_synchronization`.
  The synchronization service reads the monitor at start and every `HighWaterInterval` (60 s); a throwing monitor reads as Unknown.
- **YFex.Time.Windows** (new, `[SupportedOSPlatform("windows")]`, LibraryImport, `DisableRuntimeMarshalling`):
  `WindowsTimeServiceMonitor` = registry (`Services\W32Time\Start`, `Parameters\Type`/`NtpServer`, `TimeProviders\NtpClient\Enabled`,
  `Config\UtilizeSslTimeData`) + SCM `QueryServiceStatus` + `GetSystemTimeAdjustmentPrecise` (api-set
  `api-ms-win-core-sysinfo-l1-2-4.dll` — **not exported by kernel32**; falls back to `GetSystemTimeAdjustment`). The classification is a
  pure `WindowsTimeSettings.ToStatus()`: Off = disabled / `NoSync` / NTP client off (unless something still adjusts the clock);
  Continuous = the kernel applies an adjustment or the service runs; Periodic otherwise; "domain" for `NT5DS`, the server list without
  `,0x…` flags for NTP. `UseWindowsTimeService()` does nothing outside Windows.
- Tests (recorded values, T-P3 acceptance): this PC → Periodic / `time.windows.com` / STS on; a disciplined domain member → Continuous /
  "domain" / +12.8 ppm; three ways to be Off; nothing readable → Unknown; server-list parsing; a live read on Windows.

## 2026-10-14 · ⚑T13 · built

- Built: built by the installations I4 session: no Time session was running; the decision was approved on 2026-10-07
  (installations README ⚑T13), so the rule was built with installations I4. `TimeSelection.ToCandidate`: `EvidenceOnly` = the reply is
  `Unanchored` or stratum ≥ 16 (any kind); a `Peer` candidate is never `Authenticated`. Nothing else changed: the vote, ⚑T4/⚑T10 (no
  pull back by unauthenticated sources) and ⚑T11 apply as before. Core `TimeSourceKind.Peer` doc updated. The sources
  (`SiteAnchorTimeSource`, `PeerTimeSource`, `UseSiteAnchor()`, `UsePeerTime()`) are in YFex.Installations
  ([installations 08 §5](../installations/08-phases-and-acceptance.md)).
- Deviations: not built: "peers strictly after NTP" (per-kind priority) and peer-raised `RollbackDetected`.
- Tests: 62 → 65: an anchored peer fills in (`Unauthenticated`, not usable for security, stratum + 1); an unanchored peer stays
  evidence; peers vote with NTP (a liar is outvoted and reported) and a peer behind never pulls time back.
  `Peers_count_only_as_evidence` (next to an authenticated central) still holds.

## 2026-10-05 · T-P2 · built

- Built: central anchor (was T2). **Where:** Messaging.Rpc, not YFex.Offline — the anchor rides the client↔central RPC connection
  that Messaging.Rpc owns, and online-only apps (no offline library) need it too. YFex.Offline adds the site/peer layer on top (03).
  - `YFex.Messaging.Rpc/Time/CentralTime.cs`: `ICentralTime : IRpcService` (plain RPC, never a compute method),
    `CentralTimeService` (answers with the registered `TimeProvider` via `CreateTimeReply`), `CentralTimeWire` (version byte 1 + the
    27-byte `TimeReply` form). Checked-in proxy `Time/ActualLabProxies/ICentralTimeProxy.cs` (ActualLab.Generators 13.0.12), covered
    by `ProxyGoldenTests` (source file is now a test parameter).
  - `CentralTimeSource` + `TimeBuilder.UseCentralAnchor(bool? authenticated = null)`: authenticated when the RPC endpoint is
    `wss`/`https`; no answer while `INetworkStatus` says disconnected (the RPC client would wait for a reconnect).
  - Registration: `AddYFexMessagingRpcClient` adds the `ICentralTime` client; `UseYFexMessagingRpcServer` adds the server.
    Central must register `AddYFexTime(time => time.TrustDeviceClock())`; without it the reply is "unsynchronized" (stratum 16) and
    no client anchors to it (tested).
  - YFex.Time: `TimeProvider.CreateTimeReply(receivedTimestamp)` (any provider; unsynchronized reply when not the trusted clock).
  - Messaging.Rpc references `YFex.Time` (sibling repo, like YFex.Cryptography).
- Deviations: the RPC result is `byte[]`, not `TimeReply`. MemoryPack copies unmanaged structs as raw memory (it never calls a
  registered formatter for them), and that layout depends on `DateTimeOffset` internals — not a contract between a client and a
  server on different runtimes. The explicit wire form is versioned and validated (`CentralTimeWire.Read`).
- Tests: Messaging.Rpc.Tests 60 → 69 (real two-hub round trip: central reference reply; client trusted clock anchored over RPC with
  stratum 3; unsynchronized central never anchors; disconnected = no call; TLS inference; wire form). Messaging.Tests 173 + 2
  skipped, Rules.Admin.Tests 27, YFex.Time.Tests 56 — unchanged and green. `YFex.Messaging.Rpc.AotSample` publish with AOT: 158
  warnings, all in ActualLab/MessagePack/Newtonsoft (none in YFex code; pre-existing third-party state).

### Rename (2026-10-07, networking ⚑N4)

`CentralTimeSource` now takes `IServerConnection? server` (was `INetworkStatus? network`; the old constructor was removed with
`INetworkStatus` on 2026-10-07) and `UseCentralAnchor()` resolves `IServerConnection`. Behaviour unchanged: no sample unless the
connection is `Connected` (also not while `Reconnecting`); no registered connection = always try. Messaging.Rpc.Tests 69 green after
the rename.

### Network trigger (2026-10-07, networking D5)

`TimeSynchronizationService` takes the optional core `INetworkConditions` (registered by YFex.Networking) and resynchronizes when the
internet returns or its medium changes (cable → Wi-Fi/4G); without it, it also listens to `NetworkAddressChanged` (before:
availability only, which never fires on a cable → Wi-Fi switch). YFex.Time.Tests 56 → 62.

## 2026-10-05 · T-P1 · built

- Built: repo `C:\Dev\YFex\YFex.Time` (`time.slnx`): `YFex.Time`, `YFex.Time.Persistence`, `YFex.Time.Testing`, `.Tests`,
  `.AotSmoke`, `.Benchmarks` (README in the repo). Built together with T-P0 (was "T0 + T1").
- Deviations: nine, one per line:
  - `ITimeSource.SampleAsync` takes the device `TimeProvider` (t1/t4 must come from the same monotonic clock the provider uses; tests
    drive it with `FakeDeviceClock`). `TimeSample` = (t1, t4, `TimeReply`, resolution), so central, the broker and peers share one
    reply type.
  - No `SystemTimeSource`: the device clock is the start-up anchor and fallback, not a voter.
  - High-water storage behind `IHighWaterStore`; the `IKeyValueStore` adapter is `YFex.Time.Persistence`, so YFex.Time does not pull
    YFex.Persistence (MemoryPack, FusionCache). Stored form: version 1 + ticks + "authenticated" byte.
  - Rollback is measured against the device clock's offset at the first anchor (01 §6): a slow CMOS clock is skew, not a rollback.
    Without this, an anchored POS with a 4-min-slow Windows clock would have been flagged forever.
  - `IsUsableForSecurity` follows ⚑T11 literally: an authenticated anchor is usable even when the device clock was set back (the flag
    stays as evidence); the rollback check applies to the floor case.
  - Reference mode (`TrustDeviceClock()`) for central servers whose OS clock is managed: replies as an anchored server of the
    configured stratum; sources only report disagreement. Without it, central (no sources) would answer "unsynchronized" and no
    terminal could anchor.
  - Evidence-only answers (peers, unanchored servers) are compared with the clock's own value when nothing else anchors in a round.
  - `FakeTimeProvider` derives `GetTimestamp()` from the virtual `GetUtcNow()`, so `FakeDeviceClock` overrides both (wall vs monotonic).
  - Events are a native `union TimeChange` (not a hot path).
- Tests: YFex.Time.Tests 56 (5 repeated runs green). AOT smoke: 0 IL warnings, exit 0. Benchmarks (in-process, ShortRun): system
  `GetUtcNow` 21.4 ns, `TrustedTimeProvider.GetUtcNow` 22.5 ns, `GetTrustedNow` 28.5 ns, `TimeProvider.GetTrustedNow()` extension
  33.8 ns; all 0 B.
- Next: T-P2; open items below.

### Open items

- T-P2: `UseCentralAnchor()` (Messaging.Rpc health call returning `TimeReply` via `CreateReply`). Coordinate with the sessions working
  in Messaging.Rpc (authorization, crypto EventChannel).
- Offline Phase 1 uses the core types in envelopes; Phase 4 builds `UseSiteAnchor()`, the site time table and peers (03).
- Authorization 3b: `time.GetTrustedNow().IsUsableForSecurity(...)` for snapshot validity.
- Not registered anywhere yet: apps opt in with `AddYFexTime`. Jobs/Cryptography/Payment keep `TryAddSingleton(TimeProvider.System)`,
  which `AddYFexTime` replaces.
- `KeyRingProvider` (Cryptography) has a fast path only for `TimeProvider.System`; with the trusted clock it reads `GetUtcNow` per
  call (22 ns). No change needed.
- T-P4 (crypto): signed anchors, sealed/monotonic high-water against restoring an older stored copy.

## 2026-10-05 · T-P0 · built

- Built: **core** (`YFex/src/YFex/Time/`, namespace `YFex.Time`): `TimeSourceKind` (+ `Peer`), `TimeFlags` (+ `ClockAdjusted`,
  `AuthenticatedFloor`), `TrustedInstant` (`IsAnchored`, `IsAuthenticated`, `IsUsableForSecurity`, `FromUntrustedClock`, 26-byte
  canonical form, `ICanonicalValue`, `ILogValue`, text form), `TimeReply` (27-byte form, `Unsynchronized = 16`), `TimeSample`,
  `ITimeSource` (`SampleAsync(TimeProvider device, …)`), `ITrustedClock` (`GetTrustedNow`, `WaitForAnchorAsync`) +
  `TrustedClockExtensions` on any `TimeProvider` (⚑T8). Built together with T-P1 (was "T0 + T1").
- Tests: `YFex.Tests/Time/TrustedInstantTests.cs`; YFex.Tests 158 → 173.

## 2026-10-05 · docs · decided

- Decisions: user decided ⚑T8, ⚑T9, ⚑T10, ⚑T11, ⚑T12 and the site-time instructions for YFex.Offline (now 03); the design stayed
  approved.

## 2026-10-04 · docs · decided

- Decisions: user decided ⚑T1–T7; the design was approved.
- Next: T-P0.

### Origin

Authorization-consolidation Phase 3 (Q7). The persisted permission snapshot, approval tokens and offline envelopes must not trust the
device clock. The offline design ([offline 05 §4](../offline/05-protecting-offline-data.md), ⚑O10) planned a `TrustedTimeProvider`
inside YFex.Offline. The user asked for **one reusable service for real time** that every project can use, with different providers.

**Rule from the user (2026-10-04):** questions about signatures, cryptography or hashing wait until YFex.Cryptography is done
(another session). Authenticated (signed) time sources are therefore listed here but scheduled after crypto Phase 2.

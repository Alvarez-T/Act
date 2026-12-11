# Primitive values — generated single-value types for the whole ecosystem — Log

## 2026-12-10 · VO-P8 · pushed

- Commits: YFex d89b4aa; YFex.Cryptography a29bc9f; YFex.Validation ae602e1; YFex.Rules 4a64544; YFex.Notifications a78dc32; YFex.Data a36f211; YFex.Authentication db9c295; YFex.Authorization 6f6da9a; YFex.EventSourcing e793251; YFex.Licensing 87792f0; YFex.Audit ab587c4; YFex.Installations 415cbf8 (installations/i5-i6a); YFex.Offline 0445c8e; YFex.UI a43dc94; YFex.Orchestration cd65094; YFex.Search c1cb3da; YFex.Capabilities 7f86e37; YFex.Backup 4665ddb; YFex.Jobs 9a9b04b; YFex.Messaging 30f0d67; YFex.Persistence ccef479; YFex.Time 8319da1
- Next: the user answers ⚑VO28–VO31; the requests and leftovers of the VO-P8 committed entry

## 2026-12-10 · VO-P8 · committed

- Built: the ⚑VO17 sweep in 12 parallel sessions, one per repository or small group; each type moved to `readonly partial struct X : IPrimitiveValue<X, T>`, implemented the marker by hand (⚑VO22) or stayed with a reason; `new X(v)` became `X.From(v)` at every caller found
  - moved (63): core `Length`, `Mass`, `Quantity`, `Temperature`, `MacAddress`, `OperationId`, `BundleKind`; Authentication `AccountId`, `SessionId`, `ChallengeId`, `AccountRealm`, `ChallengePurpose`, `IdentityProviderName`, `OperatorCode`; Authorization `Role`, `PolicyName`, `ClaimType`; Data `SqlIdentifier`, `SchemaModuleName`, `SchemaVersionNumber`, `ProviderId`; EventSourcing `AggregateId`, `StreamId`, `EventId`, `GlobalPosition`, `StreamVersion`; Licensing `ProductId`, `ModuleId`, `LimitId`, `MeterId`, `LicenseId`; Notifications `DeliveryChannel`, `ProviderName`, `NotificationKey`, `NotificationId`; Audit `AuditEntryId`, `AuditCategory`; Installations `EnrollmentCode`, `PairingCode`, `PeerChannel`, `RelayItemKind`; Offline `AllowanceKey`, `FindingKind`; UI `BindingPath`, `NodeId`, `CatalogKey`, `FigureId`, `FieldPreset`; Validation `RuleCode`, `FieldId`, `ProfileId`; Rules `ApprovalMessageName`, `RuleSetRef`; Orchestration `SagaId`, `CorrelationKey`, `StepIndex`; Search `SuggestionKey`; Capabilities `MemberName`, `ResourceKey`; Cryptography `KeyRingName`, `KeyDerivationLabel`; Backup `BackupSetId`; Jobs `SecretRef`
  - marker by hand (2): core `Currency` (`default` means BRL, a generated string reads `""`); Authorization `Permission` (stores a `PermissionKey`; public constructor kept for the authorization generator)
  - stayed (11): core `OperationKind` (process-local id; the name leaves the process); Authentication `AuthenticationMethod` (interned ordinal, identity is the name), `Password`, `RefreshToken`, `SessionHandle`, `SignInFlowToken` (generated implicit string and `TryFormat` would expose the clear text: ⚑VO28); Data `SqlQuery` (statement text, ~40 public constructor calls, implicit from string), `Confidence` and Search `MatchScore` (double, ⚑VO3); UI `PageCommandKey` (YFex.State generator writes `new("X")`: ⚑VO31); Automation `RunId` (Automation references no YFex core by design)
  - blocked (1): Resilience `QuotaKey`, in the uncommitted Quotas work of 2026-11-27 (notifications ⚑N9)
- Commits: YFex c396d6d; YFex.Authentication db9c295; YFex.Authorization e94b6ae, 8a9fb51, e0c7e63, 6f6da9a; YFex.Data a36f211; YFex.EventSourcing e793251; YFex.Licensing 4f06ad2, 87792f0; YFex.Notifications a78dc32; YFex.Audit 1286137, ab587c4; YFex.Installations 6e140e6, 415cbf8 (branch installations/i5-i6a); YFex.Offline 97fdce5, 0445c8e; YFex.UI de1f174, a43dc94; YFex.Validation ae602e1; YFex.Rules 4a64544; YFex.Orchestration cd65094; YFex.Search c1cb3da; YFex.Capabilities 7f86e37; YFex.Cryptography a29bc9f; YFex.Backup 4665ddb; YFex.Jobs 9a9b04b; callers YFex.Messaging 6fbac1b, 30f0d67; YFex.Persistence 744a7a9, ccef479; YFex.Time 8319da1 (none pushed)
- Decisions: user 2026-12-10: ⚑VO17 changed to one sweep; Resilience `QuotaKey` skipped while the user decides whether the Quotas work is committed; sessions kept wire text, canonical and stored bytes, captured before the move as golden tests where bytes are hashed, signed or stored (Licensing, Audit, Cryptography derived keys, EventSourcing MemoryPack, Data checksums and MemoryPack, Authentication canonical bytes)
- Deviations: JSON of former record structs with no converter changes from the object shape to the plain value (`Quantity`, `OperationId`, `BundleKind`, EventSourcing ids, Validation and Rules codes); no source-generated context or stored JSON in the ecosystem lists them; Marten (opt-in EventSourcing provider) would store `AggregateId` as text. `EventId`, `FigureId` `New()` give Guid version 7 instead of 4. Exceptions from `From` are `ArgumentException` (was `ArgumentOutOfRangeException` for `SchemaVersionNumber`, `MacAddress`). A `default` string value's `Value` is `""` (was null)
- Gotchas: generated storage is invisible to MemoryPack (and other generators): `[MemoryPackable]` types need a hand-written formatter (Data `ProviderIdMemoryPack`, EventSourcing `Primitives/PrimitiveMemoryPack.cs`): ⚑VO30; removed public constructors break callers in other repositories, also target-typed `new("…")` and fully qualified `new YFex.Cryptography.KeyRingName(…)` that a search on `new X(` misses; restore needs `-p:WarningsNotAsErrors=NU1510` (SDK 11.0.100) and some repositories `NU1902` (MessagePack advisory)
- Tests: (per session, warnings as errors) YFex.Tests 1690/1694 (the 4 known Filters allocation failures), Values.AotSmoke ok; Authentication 271/271, AOT ok; Authorization 119 + 12 + 12; Data 400 (26 skipped) + EF 41 + Hierarchies 30 + Tenancy 13 + Localization 7 + DataMining 2, AOT ok; EventSourcing 42/42, AOT ok; Licensing 65/65, AOT ok; Notifications and Audit 31 + 6, AOT ok; Installations 177 + 131 + 9 + 16, AOT ok; Offline 146/146, AOT ok; UI Avalonia.Tests 1697 (3 flaky, pass alone) + Drawing 75; Validation 111 + 19, Rules 154 + 30 + 32 + 19 + 35, both AOT ok; Orchestration 47/47; Capabilities 39/39; Cryptography golden derived keys; Messaging.Tests 200 (2 skipped), Rpc.Tests 104/104, Rules.Admin.Tests 33/33; Persistence.Encryption.Tests 18/18
- Not verified: unowned repositories built only, no tests: Cqrs, State, AgentTelemetry, Tenancy, Moments, NavigatR, Mvvm, Filters, Expressions, Localization, Logging, Privacy, Profiling, Security, System, Networking, Web, Time build; YFex.Payment (domain) not built: its solution names 5 projects that do not exist, and `PaymentRequestFingerprints.cs:52` and its test line 14 still use target-typed `new(…)` for `KeyRingName`; Authentication Android device tests (not in the solution); UI SourceGenerator view-map tests (5, artifacts path); Orchestration and EventSourcing tests ran with `--no-dependencies` while Messaging.Rpc was broken (fixed since by 6fbac1b); YFex.Capabilities `EventPayloadTests.cs:159` fixed only in the untracked ⚑C34 work; 17 YFex.UI worktrees (other branches) still call `new NodeId`, `new Quantity`, `new CatalogKey` and break when rebased on main
- Next: the user answers ⚑VO28–VO31; requests: YFex.State `CommandEmitter.cs:104` emits `PageCommandKey.From` (⚑VO31), YFex.Localization `LiteralAnalyzer` checks `X.From("…")` literals, YFex.UI `YDataGrid.RowMenu.ConvertPasted` tries `IParsable` before a TypeConverter; Resilience `QuotaKey` when the Quotas work is committed; push when the user asks

## 2026-12-10 · VO-P7 · pushed

- Commits: YFex 537f8fe

## 2026-12-10 · docs · built

- Built: Linux run of the primitive-value suites (VO-P1–VO-P7, data-schema DS-P11) on WSL yfex-linux: Ubuntu 26.04.1, OpenSSL 3.5.5, SDK 11.0.100 (installed side by side: the distro's 11.0.100-preview.4 cannot parse `closed record`); then the Debian 13 and Alpine 3.22 (musl) containers; working trees as of 2026-12-10, with other sessions' uncommitted edits
- Gotchas: `YFex.Devices/Directory.Build.props:14` tests `Contains('\src\')`, never true on Linux, so the Devices.Generators analyzer is not added and Devices fails to build (CS1061/CS1501): fixed only in the Linux copies for these runs, then in YFex.Devices 77e3c85; the Alpine container times out downloading the musl NativeAOT packages from nuget.org (restored from the WSL distro into the shared cache first); NU1510 from `YFex.Networking.csproj:20-21` breaks the Devices.Tests build on SDK 11.0.100 (passed with -p:WarningsNotAsErrors=NU1510)
- Tests: YFex.Values.Generator.Tests 78/78; YFex.Tests 1678/1682, its 93 Values tests all pass, the 4 failures are Filters allocation tests (WeekdaySetTests, RangeSetTests, ValueRangeTests, DesignExampleTests) that fail the same way on Windows; YFex.Values.AotSmoke Native AOT linux-x64 0 IL warnings, prints ok; YFex.Data.EntityFramework.Tests 41/41; YFex.Devices.Tests ValueObjectTests and PrimitiveValueMoveTests 150/150 after the Linux copy's Directory.Build.props fix above. Debian 13: generator 78/78, YFex.Tests 1679/1683 (the same 4 Filters failures), EF 41/41, Devices 150/150, AOT linux-x64 0 IL warnings, ok. Alpine 3.22: generator 78/78, EF 41/41, Devices 150/150, AOT linux-musl-x64 0 IL warnings, ok; YFex.Tests 1578/1683: the 4 Filters failures, 96 TimeZoneNotFoundException (America/Sao_Paulo, Australia/Adelaide: no tzdata in the image) and 5 pt-BR culture tests (icu-data-en only)
- Not verified: Alpine YFex.Tests with tzdata and icu-data-full installed (the 101 image failures are not confirmed as image gaps)

## 2026-12-10 · VO-P7 · committed

- Commits: YFex 9173124 (YFex.Devices not touched)
- Next: push YFex when the user asks; then the design returns to done

## 2026-12-10 · VO-P7 · built

- Built: YFex.Values.Generator: a string-backed declaration that writes TryParse(ReadOnlySpan<char>, IFormatProvider?, out X) gets a generated TryParse(string?, IFormatProvider?, out X) that calls it (⚑VO27), so Parse(string), the ⚑VO25 overloads, JSON text (HasTextFormat) and JSON property names read string text as span and UTF-8 do; 01 §4, §5.1 updated
- Decisions: user OK 2026-12-10: the generated string TryParse fully delegates (null is false, otherwise the span of s), leaving empty text and prefix to the hand-written parse as span and UTF-8 already do; JSON of a string type without [PrimitiveFormat] keeps reading through From (⚑VO8: the JSON string is the value); the 0 B test stays on non-string types, the new type has a runtime equivalence test instead
- Tests: YFex.Values.Generator.Tests 78/78 (+StringHandWrittenParse snapshot; the 18 existing snapshots unchanged); YFex.Tests Release 1682/1682 (TicketCode: string, span, UTF-8, provider-less, Parse, JSON by reflection and source generation and as a key read the same text, 5 cases), no new warnings; YFex.Values.AotSmoke Native AOT win-x64 0 IL warnings, exe 2026-12-10 10:56:11, ok (VO27 check added)
- Not verified: Release build of YFex.Tests keeps the two warnings VO-P6 recorded (CS8600 GeneratedPrimitiveValueTests.cs:299, xUnit2000 FilterGoldenTests.cs:192); Devices not rebuilt (none of its string types writes a span TryParse); Linux not run
- Next: commit VO-P7 in YFex

## 2026-12-10 · docs · decided

- Decisions: user decided ⚑VO27

## 2026-12-10 · VO-P6 · pushed

- Commits: YFex 186d19f, YFex.Devices 0bfc07e

## 2026-12-10 · VO-P6 · committed

- Commits: YFex 6e4f883, YFex.Devices 0bfc07e

## 2026-12-09 · VO-P6 · built

- Built: YFex.Values.Generator: the generated UTF-8 TryParse transcodes and calls a hand-written TryParse(ReadOnlySpan<char>, IFormatProvider?, out X) (⚑VO24); TryParse(string?, out X), TryParse(ReadOnlySpan<char>, out X) and, with IUtf8SpanParsable, TryParse(ReadOnlySpan<byte>, out X), each skipped when the declaration writes it (⚑VO25); YFPV0007 warning with its AnalyzerReleases.Unshipped.md row (⚑VO26); 01 §4, §5.1, §6 updated. YFex.Devices: the hand-written UTF-8 TryParse of UsbId, DriverVersion, SerialSettings, PnpVendorCode and the internal Utf8Text helper removed; the 30 null providers the ⚑VO19 move added removed (4 older ones kept); docs/02 updated
- Decisions: user OK 2026-12-10: the transcoding buffer is 256 chars on the stack, rented from ArrayPool past that (Devices' stopgap did the same); YFPV0007 also covers internal statics and other return types, matching on the name and one parameter of type T; the overloads without a provider pass null, so they read the invariant text
- Gotchas: an allocation test of a test type whose TryFormat used an interpolated TryWrite counted 48 B per round (the handler boxes the parts until tier-up): the test type formats its parts directly
- Tests: YFex.Values.Generator.Tests 77/77 (snapshots regenerated: 17 gain only the new overloads, +FormatHandWrittenUtf8; YFPV0007 4 cases and 4 non-cases; written overloads not duplicated); YFex.Tests 1673/1673 (PackedVersion over UTF-8 incl. 303-byte pooled text and ill-formed UTF-8, TryParse without provider on 6 types, both in the 0 B test); YFex.Unions.Generator.Tests 84/84; YFex.Values.AotSmoke Native AOT win-x64 0 warnings, exe 2026-12-09 18:41:37, ok; YFex.Devices.Tests 273/276 (the same 3 environmental failures as after ⚑VO19); Devices capture of 1,102 facts identical to after the move; Devices AOT smoke 0 IL warnings, exe 2026-12-09 18:44:10, the same 28 checks, hangs at the named pipe as before
- Not verified: Release build of YFex.Tests keeps two warnings in lines not touched here (CS8600 GeneratedPrimitiveValueTests.cs:299, xUnit2000 FilterGoldenTests.cs:192); a string-backed type with its own span TryParse: its generated TryParse(string, provider) still goes straight to From (not covered by ⚑VO24); Devices app still fails on CS0118 (fix on the unmerged branch Agent/modest-meninsky-210fd2); Linux not run
- Next: commit VO-P6 in YFex and Devices when the user asks

## 2026-12-09 · docs · decided

- Decisions: user decided ⚑VO24–VO26

## 2026-12-09 · ⚑VO19 · committed

- Commits: YFex.Devices 5ccf66f

## 2026-12-09 · ⚑VO19 · built

- Built: YFex.Devices' 13 device values implement IPrimitiveValue through YFex.Values.Generator (analyzer reference in src/YFex.Devices/YFex.Devices.csproj): ComPortNumber [PrimitiveFormat(Prefix = "COM")]; UsbVendorId, UsbProductId (VID_/PID_, Hex, 4 digits); BaudRate [PrimitiveFormat]; UsbId, DriverVersion, SerialSettings, PnpVendorCode [PrimitiveFormat] over hand-written TryFormat/TryParse; DeviceClassId, DeviceInterfaceClassId (Guid); DeviceInstanceId, HardwareId, SerialPortIdentity ([PrimitiveFormat(IgnoreCase = true)], IValueObject). Removed: DeviceValueGenerator, DeviceValueEmitter, IDeviceValue, DeviceValueJsonConverter, DeviceValueAttribute, DeviceValueFormat, YFDEV001–004; YFex.Devices.Generators stays for [FastEnum] and the device profiles, whose generator now emits UsbId.From. Callers moved from new X(v) to X.From(v) (about 90 sites) and from TryParse(s, out x) to TryParse(s, null, out x) (29 sites); Devices docs/02 and AGENTS.md rewritten; open rows ⚑VO24–VO26 added
- Decisions: user OK 2026-12-09 (proposal D1–D10): IComparable and both UTF-8 interfaces on all 13; IValueObject on the 3 string types, so empty text parses to the empty value; hand-written text types use [PrimitiveFormat] without options and parse through TryFrom; IsValid as explicit marker implementations, SerialSettings' public constructor still checks (ArgumentException); BaudRate keeps JSON text; Equals(ReadOnlySpan<char>) and MaxFormattedLength dropped; the 4 hand-written text types log their text; only the DeviceValue parts of YFex.Devices.Generators removed; old output pinned by PrimitiveValueMoveTests. Stopgaps until the rows are answered: a hand-written UTF-8 TryParse on UsbId, DriverVersion, SerialSettings, PnpVendorCode through an internal Utf8Text helper (⚑VO24), callers pass a null provider (⚑VO25)
- Deviations: a leading '+' now parses ("COM+3", "+9600"); "" parses to the empty value on the 3 string types; From throws ArgumentException instead of ArgumentOutOfRangeException; FormatException no longer quotes the text (⚑VO4); a non-empty format formats a [PrimitiveFormat] number alone; Guid text over 64 characters (the X format) is refused in UTF-8 and JSON. No text, UTF-8 or JSON output changed
- Gotchas: a member named like a type in scope hides X.From (VirtualComPortManager has a string property HardwareId: written Devices.HardwareId.From); the solution build needs -p:WarningsNotAsErrors=NU1510 because YFex.Networking fails package pruning (NU1510) on this SDK; the Bash tool turned \\ into \ in a Python heredoc again (scripts written with the Write tool)
- Tests: capture of the old generator (1,102 facts: text, UTF-8, JSON, JSON keys, parse of 13 types) diffed after the move: only the deviations above differ; YFex.Devices.Tests 273/276 (before 172/175; +105 golden rows and 3 facts in PrimitiveValueMoveTests, −7 YFDEV001–004 cases), the same 3 failures before and after (ArchitectureTests cannot find devices.slnx from the artifacts folder and passes from the default output; 2 live serial tests see a duplicate COM7 on this machine); Release build: no new warnings or errors; YFex.Devices.AotSmoke Native AOT win-x64 0 IL warnings, exe 2026-12-09 17:55:30, 28 checks PASS, then hangs at the named-pipe round trip exactly as the pre-move commit 320d4ba does; ValueObjectBenchmarks and InventoryBenchmarks 0 B per operation
- Not verified: app/YFex.Devices.Manager does not compile before or after the move (CS0118 'Text' at LiveCommands.cs:190, 339), so its one changed line (VirtualComSteps.cs) is not compiled; benchmark timings have no pre-move run to compare; the AOT smoke never prints ALL PASSED (the named-pipe hang); Linux not run
- Next: the user answers ⚑VO24–VO26; then the stopgaps in Devices go; commit Devices and these docs when the user asks

## 2026-12-09 · VO-P5 · committed

- Commits: YFex c207dc8

## 2026-12-09 · VO-P5 · built

- Built: core PrimitiveFormatAttribute (Prefix, Style, Digits, IgnoreCase) and PrimitiveTextStyle (Default, Hex) in src/YFex/Values; IPrimitiveValue static virtual HasTextFormat (default false); PrimitiveValueJsonConverter writes and reads the text as a JSON string when HasTextFormat (stack buffer of 128 chars, longer text through a string); YFex.Values.Generator reads the attribute for format, parse (UTF-16 and UTF-8), string equality, hash and order, the log, and writes HasTextFormat; YFPV0006 (AnalyzerReleases.Unshipped.md); YFPV0003 for ICanonicalValue with IgnoreCase; 01 §5.1 and §6 written; YFex.Values.AotSmoke extended
- Decisions: user OK 2026-12-09 (proposal D1-D15): Prefix on every backing type but bool, Hex and Digits on integers (signed hex as two's complement), IgnoreCase on strings, the attribute on bool is YFPV0006; JSON learns the format from the static virtual HasTextFormat on the marker (no reflection, no metadata read); with it JSON reads only a JSON string, a number is refused, keys are the same text; the attribute without options gives text JSON over the type's own text; an empty format writes the declared text, another format the value alone; parse trims white space (not strings), removes the prefix when present ignoring ASCII case, then 0x for hex, any digit count, through Normalize and IsValid; a prefix is printable ASCII whose last character the value's text cannot start with (digit, sign, '.' for decimal, hex digit for Hex and Guid), text that is only the prefix is refused; a string's Value and MaxLength exclude the prefix; IgnoreCase uses OrdinalIgnoreCase for Equals, GetHashCode and CompareTo and keeps Value's case; ICanonicalValue with IgnoreCase is YFPV0003, IRawValue allowed; an empty value formats as an empty text (also a string-backed default without IValueObject); stored forms hold the value without prefix; the log writes the text when a prefix, hex or digits shape it (no options: the typed value); provider invariant when null; YFPV0006 also for the attribute on a hand-written implementer; hand-written members still replace the generated ones
- Gotchas: dotnet publish -p:PublishAot=true reaches the netstandard2.0 generators (NETSDK1207); the smoke project sets PublishAot itself, so publish without it; the Bash tool turned backslashes in a Python heredoc into newlines and lone backslashes (fixed with the Edit tool)
- Tests: YFex.Tests 1671/1671 (GeneratedFormatTests 34: each style's text, empty value, another format, hex and decimal parse with and without prefix in any case, refused text, UTF-16 and UTF-8 round trips, short destinations, string prefix outside Value and MaxLength, ignore-case equality hash and order, JSON by reflection and source generation with keys, numbers refused, long text, log text, 0 B per format and parse); YFex.Values.Generator.Tests 67/67 (6 snapshots: decimal prefix, hex digits UTF-8, string ignore-case, string prefix, Guid prefix, no options over hand-written text; YFPV0006 19 cases and the hand-written implementer twice; YFPV0003 canonical with IgnoreCase; every backing type but bool compiles with a prefix and an escaped hex prefix); YFex.Unions.Generator.Tests 84/84; Release build of core and the generator 0 warnings; YFex.Values.AotSmoke Native AOT win-x64 0 IL warnings, exe 2026-12-09 16:32:39, ok
- Not verified: the Devices move itself (⚑VO19, a separate follow-up; Devices' Equals(ReadOnlySpan<char>) on string values is not taken over); a hand-written implementer that writes HasTextFormat itself is not tested; Linux not run
- Next: commit VO-P5 when the user asks; then the ⚑VO19 Devices move as a request in the Devices plan

## 2026-12-09 · VO-P4 · committed

- Commits: YFex 9a180eb

## 2026-12-09 · VO-P4 · built

- Built: core INewId<TSelf> (src/YFex/Values/INewId.cs, namespace YFex: static abstract New(TimeProvider? time = null)); core RawValue.Typed(RawType, DateOnly), Typed(RawType, bool), TryRead(RawType, out DateOnly), TryRead(RawType, out bool) (⚑VO23); YFex.Values.Generator writes New (Guid types), MaxCanonicalLength and TryWriteCanonical, ToRaw and TryFromRaw, each skipped when the declaration writes it; YFPV0005 (AnalyzerReleases.Unshipped.md); YFPV0003 message generalized; 01 §5 and §6 updated; YFex.Values.AotSmoke extended
- Decisions: user OK 2026-12-09 (proposal D1-D13): New(TimeProvider? time = null) with null as TimeProvider.System, through From; a non-Guid type listing INewId writes New itself, CS0535 when missing (⚑VO9 changed); canonical integers fixed width big endian two's complement; decimal as CanonicalWriter.WriteDecimal (normalized sign, scale, LEB128 magnitude, at most 16 B); bool 1 B 0 or 1; DateOnly day number int32 big endian; string UTF-8 of Value with no NFC step (ordinal equality; ill-formed UTF-16 writes nothing and returns false); a string without const int MaxLength is YFPV0003, MaxCanonicalLength = MaxLength * 3; raw storage: byte to long and uint as Int64, ulong and decimal as Decimal, Guid, string as Text, DateOnly as Date, bool as Bool; YFPV0005 also when the ValueKind written in RawType.Define differs; TryFromRaw reads plain values of the storage kind and goes through Normalize and IsValid; YFPV0003 message reads 'lists X, which its backing type T cannot support: reason'
- Gotchas: core already has YFex.Rate: a smoke type named Rate is CS0104 under 'using YFex'; the first AOT publish failed and left no exe, caught by the timestamp check
- Tests: YFex.Tests 1637/1637 (GeneratedOptInTests 11: golden canonical bytes for all 13 backing types, raw round trip through RawValue and its wire parts, plain values through the checks, New with a fake TimeProvider and ordering, generic New); YFex.Values.Generator.Tests 38/38 (4 new snapshots, YFPV0003 string without MaxLength, YFPV0005 missing and wrong kind, non-Guid INewId, hand-written members replace the opt-ins, every backing type compiles with canonical and raw); YFex.Unions.Generator.Tests 84/84; Release build of core and the generator 0 warnings; YFex.Values.AotSmoke Native AOT win-x64 0 IL warnings, exe 2026-12-09 14:33:41, ok
- Not verified: decimal canonical bytes are not compared with YFex.Cryptography's CanonicalWriter.WriteDecimal in one test (core tests cannot reference the sibling; the golden rows follow its algorithm); YFex.Data's SchemaVersionNumber writes canonical bytes little endian and must keep its own TryWriteCanonical if it moves onto the generator (⚑VO17); YFex.Data has no sequence feature yet for the integer ids ⚑VO9 leaves to it
- Next: VO-P5 ([PrimitiveFormat]); commit VO-P4 when the user asks

## 2026-12-09 · docs · decided

- Decisions: changed ⚑VO9 (other backing types may list INewId and write New themselves); user decided ⚑VO23

## 2026-12-09 · VO-P2 · committed

- Commits: YFex 6587238

## 2026-12-09 · VO-P3 · committed

- Commits: YFex 6587238

## 2026-12-09 · VO-P1 · committed

- Commits: YFex 6587238

## 2026-12-09 · docs · decided

- Decisions: user decided ⚑VO22

## 2026-12-09 · VO-P2 · built

- Built: src/YFex.Values.Generator (netstandard2.0, analyzer-only package; parser, emitter, YFPV0001-YFPV0004) and its tests project; core PrimitiveValueJsonConverter<TSelf, T> (src/YFex/Values); core, YFex.Tests and YFex.Values.AotSmoke reference the generator as an analyzer; yfex.slnx /Values/ folder
- Decisions: user OK 2026-12-09: text invariant when provider is null; Parse throws FormatException, From ArgumentException naming only the type; JSON integers and decimal as numbers, bool as true/false, Guid, string, DateOnly as strings, keys as text, null refused. Also user OK 2026-12-09: DateOnly text is ISO yyyy-MM-dd (format O); with IValueObject empty text parses to the empty value, JSON reads 0 or empty string back as the empty value without IsValid, and a string IsEmpty also when it holds an empty string; generic declarations (Tagged<TTag>) are written too; Parse and TryFormat take optional provider and format parameters; operators go through generic helpers over the BCL operator interfaces, so byte and ulong need no casts; hand-written implementers follow ⚑VO22 (decided 2026-12-09)
- Gotchas: generated code must not rely on the consumer's implicit usings: string.AsSpan is written as global::System.MemoryExtensions.AsSpan (caught by the Roslyn harness, which has none)
- Tests: YFex.Tests 1621/1621 (GeneratedPrimitiveValueTests 28: twins, JSON by reflection and source generation, log, 0 B for From, format, parse and log); YFex.Values.Generator.Tests 25/25 (7 snapshots, diagnostics); YFex.Unions.Generator.Tests 84/84; Native AOT win-x64 0 IL warnings and ok: YFex.Values.AotSmoke (generated values, source-generated JSON), Unions, Filters, Hierarchies smokes
- Not verified: a [Sensitive] declaration with the real YFex.Privacy generator: core tests cannot reference it (repository cycle), so IClassifiedData is written by hand in the tests; the requests of ⚑VO13 (YFex.Data EF converter) and ⚑VO19 (Devices move) are not written: neither owner design is in the ydoc format
- Next: VO-P4 (INewId, ICanonicalValue, IRawValue opt-ins) or VO-P5 ([PrimitiveFormat])

## 2026-12-09 · docs · decided

- Decisions: user decided ⚑VO21

## 2026-12-09 · VO-P3 · built

- Built: KeyId, InstallationId (From(Guid)) and Percentual (From(decimal) keeps the scale) implement IPrimitiveValue; Vogen reference removed from src/YFex/YFex.csproj (only Farma uses Vogen, with its own reference); new src/YFex.Values.AotSmoke in yfex.slnx
- Decisions: user OK 2026-12-09: Percentual implements Value explicitly (no new public member), padded to DecimalPlaces so From(Value) reads back equal: Math.Round never raises the scale, FromPercentage(47.5m, 2) holds 47.5; KeyId and InstallationId keep their own log writers (Guid text, Guid)
- Tests: YFex.Tests 1593/1593 (CorePrimitiveValueTests 7 new); YFex.Values.AotSmoke Native AOT win-x64 0 IL warnings, ok
- Next: VO-P2: YFex.Values.Generator and PrimitiveValueJsonConverter

## 2026-12-09 · VO-P1 · built

- Built: core marker IPrimitiveValue<TSelf, T> (src/YFex/Values/IPrimitiveValue.cs) with the default ILogValue writer: [Sensitive] types write omitted (read once per type), others WriteSpanFormattable
- Tests: YFex.Tests PrimitiveValueMarkerTests 6/6; YFex.Tests 1586/1586 (Release)
- Not verified: AOT smoke: core has no primitive value yet; it runs in VO-P3

## 2026-12-09 · docs · decided

- Decisions: user decided ⚑VO1–VO20

## 2026-12-09 · docs · built

- Built: design skeleton (ydoc new), prefix VO registered; 01-primitive-values.md (exploration: Vogen, StronglyTypedId, Devices `[DeviceValue<T>]`; marker; opt-ins), ⚑VO1–VO20 open, VO-P1–VO-P4, Ecosystem fit
  - inventory of single-value types (tests and samples left out), about 96 in 24 repositories:
    - core: `KeyId`, `InstallationId` (Guid); `Currency` (string); `OperationKind` (ushort); `OperationId` (ulong); `Length`, `Mass`, `Quantity`, `Temperature` (decimal); `MacAddress` (ulong); `BundleKind` (string)
    - Authentication.Public: `AccountId`, `SessionId`, `ChallengeId` (Guid, 35 lines each, canonical + log + JSON); `AccountRealm`, `ChallengePurpose`, `IdentityProviderName`, `OperatorCode` (string); `Password`, `RefreshToken`, `SessionHandle`, `SignInFlowToken` (string, sensitive); `AuthenticationMethod` (byte)
    - Authorization.Public: `Role`, `PolicyName`, `ClaimType` (string, JSON and TypeConverter)
    - EventSourcing: `AggregateId`, `StreamId` (string), `EventId` (Guid), `GlobalPosition`, `StreamVersion` (long)
    - Data: `SqlIdentifier`, `SchemaModuleName` (string), `SchemaVersionNumber` (int), `ProviderId` (string), `SqlQuery` (string), `Confidence` (double)
    - Licensing `ProductId`, `ModuleId`, `LimitId`, `MeterId` (string), `LicenseId` (Guid); Notifications `DeliveryChannel`, `ProviderName`, `NotificationKey` (string), `NotificationId` (Guid); Orchestration `CorrelationKey`, `SagaId` (string), `StepIndex` (byte); Installations `EnrollmentCode`, `PeerChannel`, `RelayItemKind` (string), `PairingCode` (int)
    - Audit `AuditEntryId`, `AuditCategory`; Automation `RunId`; Backup `BackupSetId`; Capabilities `MemberName`, `ResourceKey`; Cryptography `KeyDerivationLabel`, `KeyRingName`; Jobs `SecretRef`; Offline `AllowanceKey`, `FindingKind`; Resilience `QuotaKey`; Rules `ApprovalMessageName`, `RuleSetRef`; Search `MatchScore`, `SuggestionKey`; UI `FieldPreset`, `PageCommandKey`, `BindingPath`, `FigureId`, `NodeId`, `CatalogKey`; Validation `RuleCode`, `ProfileId`, `FieldId`
    - domain: Fiscal `Cest`, `Cfop`, `Cnae`, `Csosn`, `Cst`, `Ncm`, `ChaveNFe`, `Aliquota`; Domain `CompanyName`, `InscricaoEstadual`, `Cep`, `City`, `CodigoMunicipioIbge`; Payment `PaymentId`; Farma `CustomerId` (the only Vogen type; Farma references Vogen itself)
    - generated already: YFex.Devices `[DeviceValue<T>]` (13 types)
    - about 30 JSON converters and 15 TypeConverters that only parse and write `.Value`; one EF `ValueConverter` set (YFex.Brain `ValueObjectConverters.cs`); no Dapper handlers; no StronglyTypedId or similar package
- Tests: spike 2026-12-09 (.NET 11 preview, warnings as errors, project referencing core): a marker interface can implement
  `ILogValue<TSelf>.Write` for its implementers; `static virtual IsValid`/`Normalize` implemented explicitly are reached
  through `TS.IsValid(raw)` in generic code
- Next: the user answers ⚑VO1–VO20 (⚑VO2 first: DS-P10 waits for the marker)

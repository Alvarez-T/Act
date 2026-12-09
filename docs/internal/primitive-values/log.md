# Primitive values — generated single-value types for the whole ecosystem — Log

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

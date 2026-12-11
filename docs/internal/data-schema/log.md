# YFex.Data schema model, DDL dialects and migrations — Log

Build records of pushed phases: [log-archive](log-archive.md).

## 2026-12-11 · docs · decided

- Decisions: user decided ⚑DS63

## 2026-12-10 · docs · decided

- Decisions: user decided ⚑DS51, ⚑DS45, ⚑DS52–DS56, ⚑DS57, ⚑DS59, ⚑DS60–DS62; deferred ⚑DS58

## 2026-12-10 · DS-P11 · pushed

- Commits: YFex.Data 16d9c95

## 2026-12-10 · DS-P11 · committed

- Commits: YFex.Data 16d9c95

## 2026-12-10 · DS-P11 · built

- Built: YFex.Data.EntityFramework PrimitiveValueConverters.cs: PrimitiveValueConverter<TSelf, T> (Value out, From in, MaxLength as column size, also for per-type HaveConversion), EmptyAsNullConverter<TSelf, T> and EmptyAsNullTextConverter<TSelf> for TSelf? value objects, PrimitiveValueConverter.For and HasEmptyValue, PrimitiveValueConverterSelector, PrimitiveValueConvention, UseYFexPrimitiveValues (options extension: selector replaced, convention plugin); 05 §8, 07 §2 and §3.11 written
- Decisions: user OK 2026-12-10: registration is an options extension that replaces IValueConverterSelector and adds a model-finalizing convention (EF's property discovery skips a struct type it has no mapping for, so a convention alone sees no property); ⚑DS49 read for EF: a non-nullable struct property is required in EF, so it is NOT NULL and an empty write throws InvalidOperationException naming Entity.Property, with YFex.Data's wording; keys and foreign keys refuse empty even as TSelf?; a stored 0 or empty string reads back empty without IsValid, as core's JSON converter
- Gotchas: EF unwraps Nullable<T> before IValueConverterSelector.Select, so the selector cannot tell TSelf from TSelf?: the convention picks per property; EF refuses IsRequired(false) on a non-nullable struct and never reads NULL into one, even with convertsNulls; an expression tree cannot call a static abstract member, so the converter lambdas call static helpers
- Tests: YFex.Data.EntityFramework.Tests 41/41 (EntityFrameworkPrimitiveValueTests 12: discovery, converters, nullability, sizes, SQL Server column types from the model, SQLite round trip and LINQ, value-object key and Find, empty TSelf? as NULL, empty required refused for Category, Sku and a key, a YFex.Data table read through TSelf?, per-type HaveConversion); Release build of data.slnx 0 errors, no new warnings (NU1507 and the Pkcs NU1902/NU1903 were there before)
- Not verified: only SQLite live and SQL Server's model: the PostgreSQL and Oracle EF providers are not run; the AOT smoke does not include the EF bridge (not AOT safe, 09 §4.1), so it was not run; complex-type members are not visited by the convention; Linux not run

## 2026-12-10 · docs · decided

- Decisions: user decided ⚑DS50

## 2026-12-10 · DS-P10 · committed

- Built: public guide: YFex.Data docs/SCHEMA.md §4 Value objects (rules, length, empty = NULL, ValueColumn<T>, Oracle caveat, YFSCH112)
- Commits: YFex.Data 6dad849 (code, tests), c7702bf (guide); YFex 6456401 (design)

## 2026-12-09 · DS-P10 · built

- Built: value-object columns (02 §7, ⚑DS35, ⚑DS48, ⚑DS49): ValueObjectMapping classifies rule 1 (IPrimitiveValue<TSelf, T>) and rule 2 (ISpanFormattable + ISpanParsable<TSelf>) in YFex.Data.Generator; [DataTable] schema and bulk mapper, generated row readers, MergeAsync shapes; public ValueColumn<T> (YFex.Data) registered by each generated file's module initializer, read by DatabaseValues (ParameterWriter, QueryParameterBuilder through the dialect), ScalarConverter (ExecuteScalar, SqlQuery/QueryFirst of a value type, the reflection fallback); YFSCH112; YFSCH103 names value objects
- Decisions: build details the user approved 2026-12-09: only ValueColumn<T> is new public API (plus its untyped base ValueColumn, constructor private protected); generated code reaches From, Value, Parse and IsEmpty through file-local constrained helpers (DataValueObjects), so explicit implementations work and RowMapping gains nothing; YFSCH112 for a text value with no length; [Ascii] on text values, [Precision] on decimal-backed values; HierarchyPath maps to String(900) until HR-P2's OrdinalText; text written through one string per row. Taken while building: System-namespace structs are never value objects (02 §7); a type used in several generated files is registered once per file, same behaviour; primitives skip the boxed lookup (one flag read per parameter)
- Gotchas: Oracle reads '' as NULL: a rule-2 type whose default text is empty (HierarchyPath.Root, TenancyPath.None) cannot go in a NOT NULL column on Oracle; HR-P2 has to decide root storage. BulkWriter wraps a mapper exception in BulkWriteException (the empty-value error is its inner exception). The WSL distro idles out and stops containers: keep it alive with a wsl.exe sleep while tests run
- Tests: YFex.Data.Tests 379/379 + 26 skipped on SQLite; ValueObjectColumnTests 11/11 on SQLite, PostgreSQL 17.12, SQL Server 2022 CU27 (16.0.4315.2), Oracle Free 23 (gvenzl/oracle-free:23-slim); full suite on four engines 436/438, the 2 failures pre-existing (same on the code before DS-P10); AOT smoke win-x64 all checks ok, 0 IL warnings from YFex assemblies (MemoryPack, Oracle.ManagedDataAccess only)
- Not verified: SQL Server index on a String(900) HierarchyPath (over the 1700-byte key limit; SchemaValidator should report it, not run); enum-backed primitive values are not mapped (YFSCH103)
- Next: commit on the user's OK; FL-P3 step 5 can build on the same generator files; HR-P2 waits only on ⚑DS45. Pre-existing failures to fix separately: BulkWriterContractTests on Oracle (test column uid is reserved) and PostgreSQL atomic failure (FailedBatch 3, expected 1)

## 2026-12-09 · docs · decided

- Decisions: user decided ⚑DS39–DS44, ⚑DS48, ⚑DS49

## 2026-12-09 · docs · built

- Built: converted to the yfex-doc-format layout: README (Status, Now, Goal, Files, Phases, Ecosystem fit, Requests),
  decisions.md (⚑DS1–DS44 from the README tables and 10 §6), log.md and log-archive.md (the build records and the old
  Status paragraph); the old README's sentence, principles, scope and the request texts moved to 12; 07 keeps scope,
  acceptance and risks. ⚑DS45–DS47 issued for the three pending requests from hierarchies (⚑HR37), geography (⚑GEO40)
  and change-feeds (⚑CF11), so each requester's Requests row names an owner row.
- Deviations: the recommendations of ⚑DS45–DS47 ("take it, additive") were written while converting; the old README listed
  the requests as pending with no recommendation

## 2026-12-09 · DS-P8 · pushed

- Commits: YFex.Data 7138cb1
- Deviations: committed with DS-P0–DS-P6 in one work-in-progress commit on 2026-11-24; the push date was not recorded,
  this entry uses the date it was checked (on origin/main). The call site in YFex.AgentTelemetry is on its origin/main
  (checked)

## 2026-12-09 · DS-P6 · pushed

- Commits: YFex.Data 7138cb1
- Deviations: committed 2026-11-24 in the work-in-progress commit; push date not recorded (checked on origin/main). The
  YFex.Offline and YFex.Authentication store changes are on their origin/main; their commits were not recorded

## 2026-12-09 · DS-P5 · pushed

- Commits: YFex.Data 7138cb1
- Deviations: committed 2026-11-24 in the work-in-progress commit; push date not recorded (checked on origin/main)

## 2026-12-09 · DS-P4 · pushed

- Commits: YFex.Data 7138cb1
- Deviations: committed 2026-11-24 in the work-in-progress commit; push date not recorded (checked on origin/main). The
  pilot `RuleDataRow` is on YFex.Rules origin/main (the repository split from YFex on 2026-11-05)

## 2026-12-09 · DS-P3 · pushed

- Commits: YFex.Data 7138cb1
- Deviations: YFex.Data itself was unchanged by DS-P3; the module declarations are on origin/main of YFex.Offline,
  YFex.Authentication and YFex.Rules (checked); their commits and push dates were not recorded

## 2026-12-09 · DS-P2 · pushed

- Commits: YFex.Data 7138cb1
- Deviations: committed 2026-11-24 in the work-in-progress commit; push date not recorded (checked on origin/main)

## 2026-12-09 · DS-P0 · pushed

- Commits: YFex.Data 7138cb1
- Deviations: committed 2026-11-24 in the work-in-progress commit; push date not recorded (checked on origin/main)

## 2026-12-09 · DS-P1 · pushed

- Commits: YFex.Data 7138cb1
- Deviations: committed 2026-11-24 in the work-in-progress commit; push date not recorded (checked on origin/main)

## 2026-12-09 · DS-P9 · building

- Built: by filters phase FL-P3, steps 1–4 of filters 07 §3: `IFilterDialect`, the ANSI base and the SQLite, PostgreSQL,
  SQL Server and Oracle answers (⚑DS23–DS27, ⚑DS29–DS34), committed, not pushed (YFex.Data main is 4 commits ahead of
  origin); build details in the [filters log](../filters/log.md)
- Commits: YFex.Data c70d18f, YFex.Data cf928b0, YFex.Data 940b15f, YFex.Data 34668c3
- Decisions: user decided ⚑DS29, ⚑DS30, ⚑DS32–DS34; changed ⚑DS31
- Next: DS-P10, then FL-P3 step 5 (11 §7) once ⚑DS39–DS44 are answered

## 2026-12-09 · docs · decided

- Built: DS-P10 added for ⚑DS35 (built by the hierarchies session before HR-P2); ⚑DS39–DS44 asked before FL-P3 step 5
- Decisions: user decided ⚑DS22 (with filters ⚑FL46), ⚑DS23–DS28 as recommended, ⚑DS29, ⚑DS30, ⚑DS32–DS34 as
  recommended, ⚑DS35 after talking it through, ⚑DS36–DS38 with hierarchies ⚑HR45, ⚑HR47, ⚑HR48; changed ⚑DS31
  (an init property `HasOpenJson` instead of no option)

## 2026-11-13 · docs · decided

- Built: 10 written on the user's question: the bulk-write call is too verbose; can it be simplified, maybe with the source
  generator? Answer: yes, and the generator already emitted everything needed
- Decisions: user decided ⚑DS14–DS16, ⚑DS18–DS21; deferred ⚑DS17 (connection-level sugar), as recommended

## 2026-10-22 · docs · decided

- Decisions: user decided ⚑DS1–DS13, every recommendation as written

## 2026-10-22 · docs · built

- Built: the design written. The user asked to review the Entity Framework integration and the schema (table and column)
  creation path. Every library that owns tables wrote its own DDL strings and picked types with a `switch` on an engine
  enum of its own (`SqlEngine` in YFex.Offline.Data **and** YFex.Authentication.Data, `RuleStoreDatabase` in
  YFex.Rules.Data), so each new engine (MySQL, MariaDB, Firebird, DB2, …) would mean editing every library's schema.
  Consumers changed in later phases: YFex.Offline, YFex.Authentication, YFex (Rules.Data), YFex.Security

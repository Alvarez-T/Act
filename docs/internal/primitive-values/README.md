# Primitive values — generated single-value types for the whole ecosystem — Design

> Status: building 2026-12-10 · prefix ⚑VO1–VO27 · open 0 · next VO-P7
> Kind: infrastructure · Repos: YFex, YFex.Devices · Origin: 2026-12-09, data-schema ⚑DS35 chose a core marker IPrimitiveValue<TSelf, T> and a YFex generator in place of Vogen; the user asked what else the generator should offer

## Now

- next: VO-P7 — string TryParse/Parse of a string-backed type over its hand-written span parse
- todo: none; follow-ups ⚑VO17 (types move when touched), ⚑VO18 (Farma, when scheduled); ⚑VO13 built as [DS-P11](../data-schema/README.md)

## Goal

One line declares a single-value type and a generator writes it: `public readonly partial struct CustomerId :
IPrimitiveValue<CustomerId, int>;`. The core marker `IPrimitiveValue<TSelf, T>` is what YFex.Data maps to `T`'s column
(data-schema ⚑DS35) and what the Logging, Privacy, Validation and Filters generators see; the generator writes storage,
`From`, equality, format, parse and a typed log writer, plus what the declaration lists (`IComparable`, `IValueObject`,
operators, canonical bytes, rule values). It replaces Vogen in core and about a dozen hand-written id and code types.
Not: a general value-object generator (types with two values, like `Money`, stay hand-written); a JSON engine (core's
converter plus System.Text.Json); database mapping (YFex.Data reads the marker).

## Files

| File | Answers |
|---|---|
| [01-primitive-values.md](01-primitive-values.md) | why; what Vogen and StronglyTypedId offer; the marker; what you write and what is generated; opt-ins; diagnostics; what other generators see; which types move |
| [decisions.md](decisions.md) | every ⚑VO decision |
| [log.md](log.md) | what was built, when, commits, tests |

## Phases

| Phase | State | Needs | Builds | Done when |
|---|---|---|---|---|
| VO-P1 | committed 2026-12-09 | ⚑VO2 | core marker `IPrimitiveValue<TSelf, T>` with its default log writer | a hand-written implementer round trips `From`/`Value`, is reached generically through the marker, and logs through the default; core builds |
| VO-P2 | committed 2026-12-09 | VO-P1, ⚑VO1, ⚑VO3, ⚑VO4, ⚑VO5, ⚑VO6, ⚑VO7, ⚑VO8, ⚑VO10 | `YFex.Values.Generator` (declaration, generated members, opt-ins of ⚑VO6, ⚑VO7, YFPV0001–YFPV0004), core `PrimitiveValueJsonConverter<TSelf, T>`; core references the generator | snapshot and diagnostic tests; generated and hand-written twins behave the same (equality, format, parse, log, JSON by reflection and source-generated); 0 B per `From` and format; Native AOT 0 IL warnings |
| VO-P3 | committed 2026-12-09 | VO-P1, ⚑VO16 | `KeyId`, `InstallationId`, `Percentual` implement the marker; Vogen removed from `src/YFex/YFex.csproj` | their tests green; `Percentual` keeps its scale through `From`; core AOT smoke 0 IL warnings |
| VO-P4 | committed 2026-12-09 | VO-P2, ⚑VO9, ⚑VO11, ⚑VO12, ⚑VO23 | `INewId<X>`, `ICanonicalValue<X>` and `IRawValue<X>` opt-ins, YFPV0005 | golden canonical bytes per backing type; raw round trip through `RawValue`; `New` with a fake `TimeProvider` |
| VO-P5 | committed 2026-12-09 | VO-P2, ⚑VO20, ⚑VO21 | core `[PrimitiveFormat]` and `PrimitiveTextStyle`; the generator reads them for format, parse, string equality and JSON text | snapshot tests per style; prefix, hex digits and ignore-case round trip through format, parse and JSON; 0 B per format and parse |
| VO-P6 | pushed 2026-12-10 | VO-P5, ⚑VO24, ⚑VO25, ⚑VO26 | UTF-8 parse over a hand-written UTF-16 parse, `TryParse` without a provider, YFPV0007; Devices drops its stopgaps of ⚑VO19 | snapshot and diagnostic tests; hand-written text round trips through UTF-8, also past the stack buffer; 0 B per parse; Devices tests and capture unchanged |
| VO-P7 | committed 2026-12-10 | VO-P6, ⚑VO27 | string `TryParse`/`Parse` of a string-backed type over its hand-written span parse | snapshot and runtime tests: a string-backed type with its own span parse reads the same text through string, span, UTF-8 and JSON; a type without one unchanged |

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex core | used | the marker, the JSON converter, `INewId`; `KeyId`, `InstallationId`, `Percentual` implement it; Vogen leaves | ⚑VO1, ⚑VO16 |
| YFex.Unions (generator) | used | the model for the generator project, analyzer layout and tests; no shared code | ⚑VO1 |
| YFex.Data | used | reads the marker for columns (⚑DS35, DS-P10); EF converter, selector and convention in `YFex.Data.EntityFramework` ([DS-P11](../data-schema/README.md), ⚑DS50) | ⚑VO13 |
| YFex.Logging | used | its generator sees `ILogValue` from the marker and calls the typed writer | ⚑VO2 |
| YFex.Privacy | used | `[Sensitive]` on the declaration; its generator sees `ISpanFormattable` from the marker | ⚑VO10 |
| YFex.Validation | used | `[Required]` reads `IValueObject.IsEmpty`; its generic invalid text until ⚑VO14 | ⚑VO6, ⚑VO14 |
| filters (core types, YFex.Filters) | used | `ValueSet<X>`, `ValueRange<X>` over primitive values through the marker's interfaces | ⚑VO2 |
| YFex.Rules, YFex.Expressions | used | rule values through `IRawValue` opt-in; `ApprovalMessageName` moves | ⚑VO12, ⚑VO17 |
| YFex.Cryptography | used | canonical bytes rules for the opt-in; `KeyId` stays its type | ⚑VO11 |
| YFex.Localization | fits | `MessageKey` is a string identity that can move; reasons as message keys later | ⚑VO14, ⚑VO17 |
| YFex.Authorization, YFex.Actors, YFex.Tenancy, YFex.Installations, YFex.Licensing, YFex.Authentication | fits | their id and code types move when touched (`Permission`, tenant and installation ids…) | ⚑VO17 |
| YFex.Hierarchies (core), YFex.Data.Hierarchies | fits | app tree keys (`CategoryId`) are primitive values; `HierarchyPath`, `TenancyPath` stay text values (⚑DS35 rule 2) | ⚑VO17 |
| YFex.Cluster (design), YFex.Data | better placement | integer id sequences and Snowflake ids, not core | ⚑VO9 |
| YFex.Time | not used | `New` takes `TimeProvider`; ids are ordering, not security decisions | ⚑VO9 |
| YFex.Cqrs, YFex.Messaging, YFex.Persistence, YFex.EventSourcing, YFex.Orchestration, YFex.Jobs, YFex.Offline | fits | message, stream, job and key ids may be declared as primitive values; their JSON through the core converter | ⚑VO17 |
| YFex.Devices | used | its 13 device values implement the marker with `[PrimitiveFormat]`; its `[DeviceValue<T>]` generator is gone; it found ⚑VO24–VO26 | ⚑VO19, ⚑VO20, ⚑VO24, ⚑VO25, ⚑VO26 |
| YFex.Web | not a fit now | no OpenAPI or schema output in the ecosystem | ⚑VO15 |
| YFex.Audit, YFex.Backup, YFex.CustomLogic, YFex.Capabilities, YFex.Search, YFex.Resilience, YFex.Networking, YFex.Notifications, YFex.Profiling, YFex.Security, YFex.System, YFex.Automation, YFex.Xml | not a fit | no single-value types of their own needing it today; may declare one when needed | — |
| YFex.State, YFex.Mvvm, YFex.NavigatR, YFex.UI | not a fit | display through `ToString`/`ISpanFormattable`; no `TypeConverter` generated (UI binding keeps hand-written ones) | — |
| Studio, Revisions, Documents, Reports, Barcodes, Interchange, Datasets, Files, Provisioning, Hosting, Installer, geography (designs) | not a fit | may declare primitive values when built | — |
| YFex.Farma (domain) | follow-up | its Vogen `CustomerId` moves | ⚑VO18 |

## Requests

| ⚑ | Owner | Owner ⚑ | Change | Breaking | Needed by |
|---|---|---|---|---|---|
| ⚑VO13 | YFex.Data | [⚑DS50](../data-schema/decisions.md) | a generic EF Core `PrimitiveValueConverter<TSelf, T>` and a model convention in `YFex.Data.EntityFramework` for every `IPrimitiveValue<TSelf, T>` property; nothing generated per type | no (additive) | — |

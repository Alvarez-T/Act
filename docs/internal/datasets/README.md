# YFex.Datasets — saved recipes for a read — Design

> Status: approved 2026-12-07 · prefix ⚑DT1–DT35 · open 0 · next DT-P0
> Kind: infrastructure library · Repos: none yet (`YFex.Datasets`, ⚑DT1) · Origin: 2026-12-01, the user's documents/reports/Studio review found the same "query, then filter, group and total" read repeated everywhere

## Now

- next: DT-P0 — repo YFex.Datasets: definition model, JSON reader and writer, DatasetChecks
- blocked: DT-P3 by FL-P7 (filters)
- blocked: DT-P7 by RN-P1 (revisions)
- blocked: DT-P1 by FL-P4 (filters)
- blocked: DT-P5 by ⚑CQS2 (cqrs)
- incoming: ⚑DT21 ← ⚑GEO35, ⚑DT22 ← ⚑HR18

## Goal

A dataset is a read saved under a name, as data ("paid sales this month, grouped by store, total summed"), and the runner
that executes it as the caller. It serves the libraries whose reads are made by people or the AI rather than written in C#:
a report a user designs, a Studio screen tile, an AI answer, a scheduled e-mail or alert; each uses the saved definition by
name instead of its own copy of the read, and a user can build one without a developer (01 §1).
Not: something ordinary app code uses (view models and handlers call the query directly, 01 §2), a domain, or a writer;
it never touches the database (01 §5).

## Files

| File | Answers |
|---|---|
| [01-recipe-and-runner.md](01-recipe-and-runner.md) | what a dataset is, who uses it, examples, what runs where, boundaries |
| [02-definition.md](02-definition.md) | what a definition holds, sources, relations, steps, the C# builder, the JSON form, checks |
| [03-runner.md](03-runner.md) | the runner's entry point, the plan, the three modes, grouping and totals, the result, live results, errors |
| [04-catalog-security-and-users.md](04-catalog-security-and-users.md) | the catalog and capabilities, the four security checks, what each using library does, tests |
| [decisions.md](decisions.md) | every ⚑DT decision |
| [questions.md](questions.md) | the user's questions on this design and the answers taken |
| [log.md](log.md) | how the stub came about, the format migration, the detailed design |

## Phases

| Phase | State | Needs | Builds | Done when |
|---|---|---|---|---|
| DT-P0 | planned | ⚑DT24, ⚑DT25, ⚑DT26, ⚑DT35, [FL-P1](../filters/README.md) | repo `YFex.Datasets`: definition model, JSON reader and writer, `DatasetChecks` | a JSON definition round-trips to the same canonical bytes; each check code has a failing and a passing test |
| DT-P1 | blocked 2026-12-07 by FL-P4 | DT-P0, ⚑DT28, ⚑DT29, ⚑DT30, ⚑DT31, [FL-P4](../filters/README.md), [FL-P10](../filters/README.md) | local runner: `Query` and `Rows` sources, plan with filter push-down, `Totals` and `Buffer` modes, aggregates, typed and run-time results | a definition gives equal groups and totals in both modes and against a hand-written LINQ reference; the plan names what went to the query |
| DT-P2 | planned | DT-P0, ⚑DT27 | C# builder and its generator, typed result reader | generator snapshot tests; an unsupported lambda reports YFDS0001; the generated definition equals the hand-written JSON |
| DT-P3 | blocked 2026-12-07 by FL-P7 | DT-P1, [FL-P7](../filters/README.md) | `Stream` mode; group, totals, top N and paging pushed into filtered sources | a 1 000 000-row stream keeps memory flat; pushed and in-memory runs give equal totals |
| DT-P4 | planned | DT-P1 | relations (`Lookup`, `Nest`, batched keys); `View` and `File` sources | 5 000 parents read their children in 10 calls; a leftover over the row limit is refused |
| DT-P5 | blocked 2026-12-09 by ⚑CQS2 | DT-P1, ⚑DT32, ⚑DT33 | `YFex.Datasets.Cqrs`: catalog, capabilities, remote runs, result cache with covering reuse | a thin client gets 12 groups in one call; a manager never receives the owner's cached result; a closed query refuses the dataset |
| DT-P6 | planned | DT-P1, ⚑DT34 | live results | an added sale moves its store's total; "today" refreshes at midnight |
| DT-P7 | blocked 2026-12-07 by RN-P1 | DT-P5, [RN-P1](../revisions/README.md) | user- and AI-made definitions as revisions; AI capabilities (list, describe, run, draft) | an AI draft enacted by a person runs; a draft using a query closed to Ai is rejected |

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex core | fits, lacks `GroupSummary` | referenced directly; group results as core `GroupSummary` (UI ⚑DG60, request ⚑DG136); closed unions for sources and steps | ⚑DT1, ⚑DT24, ⚑DT29 |
| YFex.Expressions | fits | computed fields and the JSON expression format; alert conditions over totals; later SQL translation | ⚑DT1, ⚑DT7, ⚑DT8 |
| YFex.Validation | fits | record shape; generated `[Readable]` field access | ⚑DT1, ⚑DT18 |
| YFex.Filters and filter value types ([filters](../filters/README.md)) | fits | typed parameters decide what the query runs; `RowView` runs the in-memory steps (⚑FL65); facets, cost guards, audit | ⚑DT4, ⚑DT9, ⚑DT11, ⚑DT13, ⚑DT20 |
| YFex.Cqrs | fits, lacks remote caller on nested dispatch | sources are queries invoked as the caller; the internal remote-run query in `YFex.Datasets.Cqrs`; nested dispatch must keep the remote caller (request) | ⚑DT1, ⚑DT6, ⚑DT33 |
| YFex.Capabilities | fits | each dataset is the capability `datasets.<key>.run` (uses UserBuilt, Ai); AI list, describe, run, draft | ⚑DT1, ⚑DT32 |
| YFex.Data | fits later | Expressions → SQL through its dialects | ⚑DT8 |
| YFex.Interchange | fits | CSV export and the `File` source, through a bridge package | ⚑DT1, ⚑DT23 |
| YFex.Files | fits later | the `File` source reads stored files by key | ⚑DT23 |
| [YFex.Revisions](../revisions/README.md) (design) | fits | stores definitions users or the AI create; scope copies override app entries | ⚑DT7, ⚑DT32 |
| YFex.Persistence | fits | offline snapshots of results | ⚑DT12 |
| YFex.Actors | fits | scheduled runs use the job's actor | ⚑DT17 |
| YFex.Jobs | fits | scheduled runs and alerts call the runner | ⚑DT17 |
| YFex.Time, YFex.Tenancy | fits | the run's `FilterContext` takes the scope's calendar (core `CalendarContext`, [⚑T18](../time/decisions.md)) and a trusted "now" for guarding filters ([⚑T17](../time/decisions.md)) | ⚑DT17 |
| YFex.Audit | fits | export and AI-run entries | ⚑DT13, ⚑DT19 |
| YFex.Privacy | fits | `[Sensitive]` fields left out or masked on export | ⚑DT19 |
| YFex.Cryptography | fits | definition hash for the result cache key, through core `ICanonicalValue<T>` | ⚑DT15 |
| core YFex.Geography | fits later | group by geohash cell, region or IBGE city | ⚑DT21 |
| core YFex.Hierarchies | fits later | group by level, subtree totals | ⚑DT22 |
| YFex.Reports | fits | its data part becomes a dataset definition run in `Stream` mode; keeps layout, page totals, `Sql` | ⚑DT2, ⚑DT14, ⚑DT23, ⚑DT25, ⚑DT30 |
| YFex.Studio | fits | `DataSourceSet` entries become dataset references or inline definitions; live tiles | ⚑DT2, ⚑DT34 |
| YFex.UI | fits | `YDataView` shows a `LiveDataset` through the `RowView` adapter | ⚑DT20, ⚑DT34 |
| YFex.Authorization, YFex.Authentication | not used | permissions and masking apply because sources run through Cqrs as the caller (01 §1) | — |
| YFex.Search, YFex.Messaging, YFex.Web, YFex.Offline | not used | a search query is one more source; remote runs go through Cqrs (⚑DT6); offline snapshots through Persistence (⚑DT12) | — |
| YFex.Changes (change feeds) | not used | live lists take events through the Filters engine (⚑DT10, ⚑DT20) | — |
| YFex.Documents, YFex.Barcodes, YFex.Xml, YFex.Notifications | not used | outputs of a result belong to Reports and the job that runs it | — |
| YFex.State, YFex.Mvvm, YFex.NavigatR | not used | a live result is a `RowView` state object (Filters' State adapter); no state or navigation of its own | — |
| YFex.Localization | fits | texts of the `dataset.*` codes through the message catalog | ⚑DT35 |
| YFex.Rules, YFex.CustomLogic | not used | no business rules or scoped implementations in a recipe (01 §5) | — |
| YFex.Logging, YFex.Profiling, YFex.System, YFex.Security, YFex.Licensing | not used | diagnostics probes only, as every library | — |
| YFex.Backup, YFex.Resilience, YFex.Orchestration, YFex.EventSourcing, YFex.Networking, YFex.Installations, YFex.Devices, YFex.Automation, YFex.Cluster, YFex.Provisioning, YFex.Hosting, YFex.Installer | not used | no storage, workflow, device or deployment concern in a read recipe | — |

## Requests

| ⚑ | Owner | Owner ⚑ | Change | Breaking | Needed by |
|---|---|---|---|---|---|
| ⚑DT29 | YFex core (UI data-and-logic plan) | [⚑DG136](../../../../YFex.UI/docs/plans/data-and-logic/decisions.md) | core `GroupSummary` (⚑DG60) built ahead of DG-P4b: key, count, aggregates by total key, child groups | no (new type) | DT-P1 |
| ⚑DT23 | YFex.Interchange (stub) | — | a rows reader for the `File` source (CSV, JSON) over a YFex.Files key | no | DT-P4 |
| ⚑DT33 | YFex.Cqrs | ⚑CQS2 | a query dispatched inside a handler serving a remote call keeps the caller's identity and remote flag; in [cqrs 02 §2](../cqrs/02-requests.md) | no | DT-P5 |
| ⚑DT7 | YFex.Revisions (design) | [⚑RN6](../revisions/decisions.md) | dataset definitions as a revision kind; Datasets implements `IRevisionKind` with `DatasetChecks` | no | DT-P7 |
| ⚑DT2 | YFex.Reports (design) | [⚑RP24](../documents/decisions.md) | the data part becomes a Datasets definition run in `Stream` mode; Reports keeps layout, page and carried totals, `Sql` and `Sample` kinds | design change | — |
| ⚑DT2 | YFex.Studio | [⚑C57](../studio/decisions.md) | `DataSourceSet` entries are dataset references or inline definitions; live tiles use `OpenAsync` | design change | — |

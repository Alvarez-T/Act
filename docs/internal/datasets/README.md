# YFex.Datasets — saved recipes for a read — Design

> Status: proposed 2026-12-02 · prefix ⚑DT1–DT18 · open 18 · next user
> Kind: infrastructure library · Repos: none yet (`YFex.Datasets`, ⚑DT1) · Origin: 2026-12-01, the user's documents/reports/Studio review found the same "query, then filter, group and total" read repeated everywhere

## Now

- waiting on user: ⚑DT1, ⚑DT2, ⚑DT3, ⚑DT4, ⚑DT5, ⚑DT6, ⚑DT7, ⚑DT8, ⚑DT9, ⚑DT10, ⚑DT11, ⚑DT12, ⚑DT13, ⚑DT14, ⚑DT15, ⚑DT16, ⚑DT17, ⚑DT18
- todo: the parts listed in 01 §6 (definition model, runner, result shape, requests, phases); ecosystem fit for libraries the text does not name

## Goal

A dataset is a recipe for a read: which Cqrs queries to call (as the caller), how their rows relate, which computed fields to
add, how to filter, sort, group and total. A runner executes it and returns rows, groups and totals, sending the database every
step the query's typed parameters accept and doing the rest in memory. Defined once (C# builder or JSON), the same recipe feeds a
dashboard, a report, a scheduled job, an alert, an AI answer and an export (01 §1).
Not: a view model, a layer every call goes through, or a domain; it never touches the database and never writes (01 §5).

## Files

| File | Answers |
|---|---|
| [01-recipe-and-runner.md](01-recipe-and-runner.md) | what a dataset is, where it sits, examples, what runs where, boundaries, what is not designed yet |
| [decisions.md](decisions.md) | every ⚑DT decision |
| [log.md](log.md) | how the stub came about, the format migration |

## Phases

None.

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex core | fits | referenced directly; `GroupSummary` relation to the totals engine not designed (⚑DG20) | ⚑DT1 |
| YFex.Expressions | fits | computed fields and the JSON expression format; later SQL translation | ⚑DT1, ⚑DT7, ⚑DT8 |
| YFex.Validation | fits | record shape; generated `[Readable]` field access | ⚑DT1, ⚑DT18 |
| filter value types ([filters](../filters/README.md)) | fits | typed parameters decide what the query runs; in-memory steps, facets, cost guards, audit | ⚑DT4, ⚑DT9, ⚑DT11, ⚑DT13 |
| YFex.Cqrs | fits | sources are queries invoked as the caller; `RunDataset` in `YFex.Datasets.Cqrs` | ⚑DT1, ⚑DT6 |
| YFex.Capabilities | fits | AI capability per dataset, through a bridge package | ⚑DT1 |
| YFex.Data | fits later | Expressions → SQL through its dialects | ⚑DT8 |
| YFex.Interchange | fits | CSV export, through a bridge package | ⚑DT1 |
| YFex.Revisions | fits | stores definitions users or the AI create | ⚑DT7 |
| YFex.Persistence | fits | offline snapshots of results | ⚑DT12 |
| YFex.Actors | fits | scheduled runs use the job's actor | ⚑DT17 |
| YFex.Reports | fits | `DataPart` (⚑RP2) becomes a dataset definition; first second consumer | ⚑DT2, ⚑DT14 |
| YFex.Studio | fits | `DataSourceSet` becomes a dataset definition | ⚑DT2 |
| YFex.UI | fits | `DataViewSource` becomes the Avalonia adapter of the client pipeline | ⚑DT3 |

## Requests

None.

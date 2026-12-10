# CQRS — commands, queries and the dispatch pipeline — Log

## 2026-12-09 · docs · built

- Built: `cqrs-internals.md` moved to this folder in the design format: the reference text into 01 (sections numbered, links re-pointed, nothing dropped), the requests table into 02 and rows ⚑CQS1–CQS3; prefix CQS registered; `Owner ⚑` of the change-feeds, datasets and filters Requests rows set to those rows
- Decisions: ⚑CQS1 open (was a pending request of change-feeds ⚑CF9, 2026-12-06); ⚑CQS2 open (pending request of datasets ⚑DT6, ⚑DT33, 2026-12-07); ⚑CQS3 decided (filters ⚑FL36, ⚑FL43, ⚑FL52, ⚑FL93, accepted by the user 2026-12-09)
- Next: put ⚑CQS1, ⚑CQS2 to the user

## 2026-12-09 · docs · decided

- Built: the filters request accepted in `cqrs-internals.md`, with the filters phase that builds each part (now 02 §3)
- Commits: YFex e3ba958
- Decisions: user decided ⚑CQS3

## 2026-12-07 · docs · built

- Built: the datasets request for caller identity in nested dispatch added to `cqrs-internals.md` pending requests (now ⚑CQS2)

## 2026-12-06 · docs · committed

- Built: the change-feeds request for `IChangesQuery<T>` and `Follow` added to `cqrs-internals.md` pending requests (now ⚑CQS1)
- Commits: YFex 60f8a34 (2026-12-07)

## 2026-11-12 · docs · committed

- Built: `cqrs-internals.md` documents the default `CqrsDispatcher` that Messaging's `LocalDispatcher` derives from (01 §3)
- Commits: YFex e5cdae6

## 2026-11-05 · docs · committed

- Built: every retry uses YFex.Resilience (atlas F04): Cqrs's own `RetryPolicy`, `BackoffStrategy`, `RetryConfigurationBuilder` and the dead `CommandPolicy.Retry` field removed (01 §3); `YFex.Cqrs` split from the core repository (atlas F01)
- Commits: YFex 81ccf19, YFex.Cqrs c2f625a, YFex.Cqrs 548802b

## 2026-06-03 · docs · committed

- Built: `cqrs-internals.md` written with the library: registry build, policy records, metadata, generator pipelines, analyzers
- Commits: YFex fde8379

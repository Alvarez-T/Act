# CQRS — commands, queries and the dispatch pipeline — Decisions

| ⚑ | State | Topic | Decision | Alternatives | Where |
|---|---|---|---|---|---|
| ⚑CQS1 | open 2026-12-06 | Changes queries and `Follow` | add `IChangesQuery<T> : IQuery<ChangePage<T>>` (`After`, `Maximum`, core `YFex.Changes`) and a dispatcher extension `Follow` that reads pages until `HasMore` is false; authorization, validation, RPC and the cache unchanged | — | ← ⚑CF9 (change-feeds); 02 §1 |
| ⚑CQS2 | open 2026-12-07 | Caller identity in nested dispatch | a query dispatched inside a handler serving a remote call keeps that call's caller identity and remote flag (not `InProcess`); an explicit opt-in for handlers that must run as the server | — | ← ⚑DT33 (datasets); 02 §2 |
| ⚑CQS3 | decided 2026-12-09 | Filter support in Cqrs | the six parts of 02 §3 (catalog filter parameters, `.FilterByAccess`/`.SettableBy`, filter cache keys, `IFilteredSource<TQuery, TRow>`, facet and bucket queries, the `FilterJsonException` boundary), built in filters FL-P4 to FL-P7 | — | ← ⚑FL36 (filters); 02 §3 |

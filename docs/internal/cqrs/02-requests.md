# 02 — Requests from other designs

What other designs asked `YFex.Cqrs` to add. Each section is the full request; its state is the ⚑CQS row named in the
heading.

## 1. Changes queries and Follow (⚑CQS1)

From [change-feeds](../change-feeds/README.md) ⚑CF9, 2026-12-06; needed by change-feeds CF-P3.

- **`IChangesQuery<T> : IQuery<ChangePage<T>>`** with `ChangeCursor After` and `int Maximum` (core `YFex.Changes`).
- A dispatcher extension **`Follow`** that reads pages until `HasMore` is false.
- Authorization, validation, RPC and the query cache need nothing new; a changes query is cacheable only when one `After`
  always gives the same answer ([change-feeds 03 §6](../change-feeds/03-model.md)).
- Breaking: no (new types).

## 2. Caller identity in nested dispatch (⚑CQS2)

From [datasets](../datasets/README.md) ⚑DT6, ⚑DT33, 2026-12-07; needed by datasets DT-P5.

- A query dispatched from inside a handler that serves a remote call keeps that call's **caller identity and remote flag**
  (not `InProcess`), so a handler that runs other queries for a client (the Datasets runner behind its internal remote-run
  query) cannot set parameters the client may not set (`.SettableBy`, filters ⚑FL74).
- An explicit opt-in for handlers that must run as the server.
- Breaking: no (the default for nested dispatch changes only for calls that came over RPC).

## 3. Filter parameters, access filters, cache keys and filtered sources (⚑CQS3)

From [filters](../filters/README.md) ⚑FL36, ⚑FL43, ⚑FL52, 2026-12-02; ⚑FL93, 2026-12-07. Approved by the user 2026-12-09.

1. The query catalog entry lists the query's **typed filter parameters** (parameter, result field, filter type) from the
   generated `FilterShape`, for Datasets, Studio and the AI.
2. A configuration verb `.FilterByAccess(q => q.Place, a => …)` (per query, and `b.Rows<TRow>().FilterByAccess(…)` per row
   type) and `.SettableBy(q => q.X, a => …)` (who may set a parameter, ⚑FL74): the pipeline intersects the user's filter
   with the permission filter before the handler and returns an empty result without calling it when the intersection
   allows nothing.
3. Cache keys of filtered queries from the filter record's canonical stable hash, with absolute expiry at the earliest
   `ValidUntil` of resolved relative periods.
4. An optional handler shape `IFilteredSource<TQuery, TRow>` (filters written once; paging, facets, buckets, totals and top N
   generic over it).
5. Facet and bucket queries over that source.
6. The boundary that deserializes a query or command catches core `FilterJsonException` and reports its `Problem` at its
   `Path` as a violation, never the message (filters ⚑FL85).

Where each part is built ([filters 07 §4](../filters/07-phases-and-acceptance.md)): filters FL-P4 step 7 builds (6) and (4)
with the LINQ and in-memory row sources, if ⚑FL129 is answered as proposed; FL-P5b builds (1); FL-P6 builds (2); FL-P7 builds
(3), (5) and the raw-SQL row source. The Cqrs names and gaps of these parts are ⚑CQS rows here (filters ⚑FL130).

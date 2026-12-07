# Change feeds — positions, catch-up and where I stopped — Log

## 2026-12-06 · docs · built

- Built: design from a survey of every change position in YFex (01): 23 mechanisms read, classified (feed positions vs ordering, integrity and invalidation numbers), defects D1–D6; verdict core types plus owner pieces, no new library (02 §3); ⚑CF1–CF26 open; prefix CF registered. Requests written to filters ⚑FL31 (its recommendation and its time-filters part now cite this design), studio ⚑C56, data-and-logic ⚑DG134, databases-and-backups ⚑DB34; request rows in the data-schema README, the YFex.Persistence README, cqrs-internals, messaging-internals (new section) and the event-sourcing projections file; atlas finding F55; infrastructure-map row
- Decisions: ⚑CF1–CF26 open. Origin: filters ⚑FL31 proposed a `ChangedSince` cursor and a survey; the user asked whether change feeds should become one library, what it would bring, and how it fits their earlier versioning plan (found: `YFex.Revisions`, studio ⚑C4; 01 §4)
- Not verified: the safe-horizon reads per engine (spike CF-P0), Oracle `ora_rowscn` precision
- Next: CF-P0 after the user answers ⚑CF1–CF26

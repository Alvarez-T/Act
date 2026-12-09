# Hierarchies — storing, loading and querying trees across the ecosystem — Questions

## HR-Q1 · 2026-12-07 · ⚑HR7

Kind: question
Asked: HR7: ok can you show me some examples and explain me
Question: What does the path encoding look like on real rows, and why node keys instead of names or a compact encoding?
Answer: a sample category table with path and depth columns; keys so a rename touches one row; readable text over base-36; codes that are the position are their own path (01 §4)
Outcome: ⚑HR7 decided
Tags: docs-gap

## HR-Q2 · 2026-12-07 · ⚑HR8

Kind: question
Asked: HR8: i dont understand it, give me more context and examples; ok if its also already considering indexes
Question: What is the ordinal range predicate, why not LIKE, and does it use the indexes?
Answer: a sorted list showing why [p/, p0) holds exactly the descendants; LIKE wildcards (the AgentTelemetry bug, 06 §2 D3) and PostgreSQL collation index use; the (scope?, path) index with binary collation per engine (02 §2), plans checked in HR-P0
Outcome: ⚑HR8 decided; doc fixed 01 §5 (index note)
Tags: docs-gap, verification

## HR-Q3 · 2026-12-07 · ⚑HR9

Kind: question
Asked: HR9: What are DAGs? how it works? need more context and examples
Question: What is a DAG and how does a closure table store and query one?
Answer: several parents without cycles (bill of materials, a category under two parents, nested groups); one row per ancestor-descendant pair; descendants and per-level rollups by one join; opt-in only (02 §7)
Outcome: ⚑HR9 decided
Tags: docs-gap

## HR-Q4 · 2026-12-07 · ⚑HR10

Kind: question
Asked: HR10: need more context and examples what are those?; leave for later but with a contract that allows to extend it, so in future i might use it specific by database.
Question: What are ltree and hierarchyid, and can a database-specific native type be added later without changing callers?
Answer: native hierarchy types of PostgreSQL and SQL Server; not used now; every path SQL goes through IHierarchyPathStorage with the text storage first (02 §8)
Turned on: the proposal only said a dialect may store ltree later; the user wanted the extension point to exist from the start
Outcome: ⚑HR10 changed; doc fixed 02 §8
Tags: docs-gap, api-shape

## HR-Q5 · 2026-12-08 · ⚑HR28

Kind: question
Asked: HR28: filter with IN is better choice for it? what about perfomance of this. What about using features that database might provide, like oracle has its own types of objects there, i dont know if others follow same principle so what do you suggest, check something that could be used for all and specifics extendable too. I got confused in your answer, it might already answer my question, just explain me again
Question: Is IN the right SQL for Below(node), how does it perform, and can database-specific hierarchy features be used while keeping one portable way?
Answer: the semi-join (database looks up the subtree) beats an app-sent id list: one round trip, no parameter limit, never stale; the expanded list only for trees outside the database; measured in HR-P0 (a2); SQL from the path storage of 02 §8, text range by default, ltree/hierarchyid/CONNECT BY per engine later
Turned on: the first answer showed both forms with IN, so the list and the subquery read as the same thing; a side-by-side table settled it, and the user asked for per-database extension as in ⚑HR10
Outcome: ⚑HR28 changed; doc fixed 05 §4, filters 04 §4; HR-P0 spike a2 added
Tags: docs-gap, cost, api-shape

## HR-Q6 · 2026-12-08 · ⚑HR35

Kind: question
Asked: H35 i dont get it too
Question: What is the request ⚑HR35 and what does accepting it change?
Answer: a request from hierarchies to filters: resolve HierarchyFilter in ⚑HR28's order, take IHierarchyKey/IHierarchySource from core instead of its own copy, TenancyFilter SQL by the range instead of LIKE; the same row as filters ⚑FL71, one answer for both
Turned on: the first answer described it as a request row without saying it was the same decision seen from two designs
Outcome: ⚑HR35 decided, ⚑FL71 decided; doc fixed filters 04 §2, §4
Tags: docs-gap, process

## HR-Q7 · 2026-12-08 · ⚑HR15

Kind: question
Asked: hr15: OK but a questions: this is configurable? like if the key is like 002.111.244 or this isnt considered as the key
Question: Is the way keys are assigned before insert configurable, and does a code like 002.111.244 count as the key?
Answer: per table, three key kinds chosen by the mapping: app-assigned id, identity column, or a code that is its own path (no path column, parent from the code, only for codes that never change)
Outcome: ⚑HR15 changed; doc fixed 02 §1 (code as key), 02 §4.1
Tags: docs-gap, api-shape

## HR-Q8 · 2026-12-08 · ⚑HR16

Kind: question
Asked: HR16: i dont get it its just a security metter?
Question: Is the move decision about security, or about something else?
Answer: not permissions (the app's check): a correct and fast subtree move: cycle guard, one path-rewrite statement, parents locked in key order against deadlocks, large moves refused for a YFex.Jobs job, TreeChange.Moved for caches and grids
Turned on: the row's words guarded, locked, refused read as access control
Outcome: ⚑HR16 decided
Tags: docs-gap, premise

## HR-Q9 · 2026-12-08 · ⚑HR17

Kind: question
Asked: H17: i dont understand it, can you explain me
Question: What are sibling order and depth-first order, and how are they kept?
Answer: sort_order numbers with gaps of 1 024, a drop takes the midpoint, one parent renumbered when full; depth-first display order built in memory by HierarchyIndex; a sort-path column only if a report needs it
Outcome: ⚑HR17 decided
Tags: docs-gap

## HR-Q10 · 2026-12-09 · ⚑HR19

Kind: question
Asked: hr19: (pasted the node-per-key needs from 03 §1) THIS request was already made?
Question: Was the request to Persistence for ordered scan, batch write and batch get already made?
Answer: yes: ⚑HR38 in hierarchies and a pending row in the YFex.Persistence README since 2026-12-05, nothing built; answering ⚑HR38 is what sends it
Turned on: the 03 §1 text says 'request in the README' without naming ⚑HR38, so the request and the layout decision read as unrelated
Outcome: ⚑HR19 decided, ⚑HR38 decided; Persistence README row moved to accepted
Tags: docs-gap, process

## HR-Q11 · 2026-12-09 · ⚑HR25

Kind: question
Asked: HR23 - HR26 ok I just need to confirm that the live update/observable its not always needed so it will be separated for only when needed?
Question: Are live updates and the observable tree used only where needed, not always?
Answer: yes: a write returns TreeChange as a value; publishing events is opt-in per hierarchy; plain reads are never live; ObservableTree is live only when connected to the stream; caches fall back to the version (04 §6)
Turned on: the design did not say publishing was optional
Outcome: ⚑HR25 changed; doc fixed 04 §6
Tags: docs-gap, cost, scope

## HR-Q12 · 2026-12-09 · ⚑HR27

Kind: question
Asked: HR27 i need examples and more context so I can understand it, use real scenarios; what about something like the PageList? I dont get it how the handlers would be like
Question: Why should tree screens load through Cqrs, and what do the query and handler look like compared to a PagedList query?
Answer: same four pieces as PagedList: TreeRequest/TreePage like PageRequest/PagedList, a one-line handler over the generated source (or a hand-written parent_id handler), ObservableTree like ObservablePagedCollection; Cqrs gives access filters, remote terminals, cache and AI (store manager, POS terminal, 200 terminals, assistant scenarios)
Turned on: the scenarios explained why, but the user needed the code shape next to the PagedList pattern they already know
Outcome: ⚑HR27 decided; doc fixed 07 §2
Tags: docs-gap, api-shape, consistency

# Filter value types — typed query filters for the whole ecosystem — Questions

## FL-Q1 · 2026-12-07 · ⚑FL24

Kind: question
Asked: FL24: why this is a struct with fieldpath rather then generic? Its because it uses as rows? I need more context about this, how it would looks like in the usage and when I would use it. … F24: but how it would know which field it is? … FL24 but it will be with Typed? what is better the generic or the field path?
Question: Should TopN be generic over the row (TopN<TRow>) or a struct holding a plain FieldPath, and how does it know which field it ranks by?
Answer: Generic TopN<TRow> holding a typed FieldPath<TRow> from the row's generated Fields symbols, so a field of another row does not compile; the generator writes a switch from the field name to the typed sort key (no Linq.Expressions); JSON and text keep the name ("by": "Total"), checked against the row's field list at the boundary. It is a query parameter (keep the first N by a field, with ties), not a consequence of returning rows.
Turned on: the first answer kept the non-generic struct and left a field of another row to a generator diagnostic; the user's "why not generic?" made the compile-time check the recommendation
Outcome: ⚑FL24 changed to TopN<TRow>
Tags: api-shape, premise

## FL-Q2 · 2026-12-07 · ⚑FL73

Kind: question
Asked: FL24 the generator should live in validation? for the fieldpaths? maybe in localization? because other libraries might use it too the same behavior to avoid Linq.Expressions. What do you say? or even in YFex.Expressions.
Question: Which library should own the generator that writes typed field symbols (Fields, FieldPath<TOwner>), so every library reads fields without Linq.Expressions?
Answer: Core: a core shape generator writes typed Fields, field ids, TypeShape and readers; FieldId, TypeShape and [Readable] move from Validation to core, and Validation, Filters, Expressions, Studio, Data and UI build on it. Validation would make every library reference it, Localization is about texts and cultures, Expressions is an engine that consumes field access.
Turned on: the proposal had Validation's generator write the symbols for filter rows too; the user's point that other libraries need the same behaviour moved it to core
Outcome: ⚑FL73 decided (core shape generator)
Tags: placement, dependency, duplication

## FL-Q3 · 2026-12-07 · ⚑FL25

Kind: question
Asked: FL25: I need more context and examples of this too … F25: still need more context on how this would work. Sample of what? like why we would need a sample? what is the seed parameter? i dont get it. Just help me understand
Question: What is the Sample filter for, and what does its seed do?
Answer: It returns a fair, reproducible subset of the filtered rows (an auditor checking 5% of a year's sales, an AI preview of 200 customers, a nightly data-quality job): each row's key is hashed with the seed into 0–99 and rows under the threshold are in, so the same seed gives the same rows on every run, unlike SQL TABLESAMPLE. Niche: a later phase, and it may move to Datasets.
Outcome: ⚑FL25 decided
Tags: docs-gap, scope

## FL-Q4 · 2026-12-07 · ⚑FL26

Kind: observation
Asked: FL26: ok but check if the detail of calendarcontext should be in the Time plan and adapt this plan from Filter as pending/blocked by it
Question: Should the CalendarContext detail live in the Time plan, with Filters only citing it and waiting on it?
Answer: Yes: the time plan already held the full design (time 04 §3, ⚑T18); filters 03 §1 points there and keeps only what filters use, and FL-P2 waits on ⚑T17 and ⚑T18.
Outcome: doc fixed 03 §1; FL-P2 needs ⚑T17, ⚑T18
Tags: placement, duplication

## FL-Q5 · 2026-12-07 · ⚑FL31

Kind: question
Asked: FL31: so basically this is a "filter" where we can get data only for those who has changed? but what if they were added? and rpc already includes then in live list? how this would work? it depends on field? its a type? i dont get it … F31: Ok but this needs to check about the Rpc, State, messaging and others related that communicate with fusion too. … FL31 ok its going to be handled in the other plan, so its pending to it.
Question: What is ChangedSince (a filter or a sync cursor), how does it relate to RPC live lists, and should one cursor serve RPC, State, Messaging, Offline and the FusionCache invalidation?
Answer: A sync cursor over the row's change tracking, not a business field: inserted, updated and deleted rows (tombstones) since the cursor, for reconnects, offline sync and scheduled alerts, where live events cannot help. The survey of every "where I stopped" cursor became its own design, change-feeds: a core ChangeCursor that ChangedSince holds and change queries as a Cqrs IChangesQuery<T>; Revisions (studio ⚑C4) uses it without merging.
Turned on: the first answer proposed one core cursor adopted by Messaging and Offline only; the user asked to check RPC, State, Messaging and the FusionCache users first, which led to the change-feeds design
Outcome: ⚑FL31 deferred until change-feeds; change-feeds design written (⚑CF1–CF26)
Tags: dependency, docs-gap, scope

## FL-Q6 · 2026-12-07 · ⚑FL32

Kind: question
Asked: FL32: ok but check if its better to create a YFex.Time.Public or if its fine referencing the base.
Question: Should time filters reference the YFex.Time package, or should a YFex.Time.Public package exist?
Answer: Neither: the YFex.Time package is an engine (a hosted service talking SNTP and HTTPS to time servers); core already holds the YFex.Time namespace types, so CalendarContext and the time filters go in core, which is the role a .Public package would play.
Outcome: ⚑FL32 decided
Tags: placement, dependency

## FL-Q7 · 2026-12-07 · ⚑FL33

Kind: observation
Asked: FL33 and FL34: ok but things related to the Actor like IActorTeams should be in the actor design plan with those blocking phase
Question: Should ActorFilter and IActorTeams be designed in the Actors plan, with the Filters phase waiting on it?
Answer: Yes: the Actors plan owns them (⚑AC19 ActorFilter, ⚑AC20 IActorTeams, phase AC5); filters 04 §1 points there and FL-P6 waits on them.
Outcome: ⚑AC19 and ⚑AC20 added in actors; doc fixed 04 §1
Tags: placement, dependency

## FL-Q8 · 2026-12-07 · ⚑FL35

Kind: correction
Asked: FL35: Ok but needs a better naming. Scope can be confused with the Scope term of c# scopes. ScopeFilter and ResolvedScope needs a better naming … FL35: ok its better
Question: What should ScopeFilter and ResolvedScope be named so they are not confused with C# scopes?
Answer: TenancyFilter and TenancyPathSet, following Actors' rename of its scope type to TenancyPath (⚑AC13); PlaceFilter stays free for apps.
Outcome: ⚑FL35 changed
Tags: naming, consistency

## FL-Q9 · 2026-12-07 · ⚑FL36

Kind: question
Asked: FL36: I need more context and examples here in chat. How it would work, what would be generated and how AI or user without permission could check what filters its allowed to see? … FL36: need more example explaining it, what is the q and access parameter from Mandatory?
Question: How do access filters work, what is generated, and how does a user or an AI without permission learn which filters it may use?
Answer: A parameter is bound, per query or once per row type, to a function of the caller's access (built per request by Authorization and Tenancy); the generated pipeline step intersects the sent value with that limit before the handler runs and returns empty with no database call when nothing is left. In .X(q => q.Place, a => …), q picks the parameter (like RuleFor) and a is the caller's access. A generated limits call feeds locked chips in the UI and a per-caller JSON Schema for AI; the rule text stays private and row-level security stays the floor.
Outcome: ⚑FL36 decided; doc fixed 04 §3
Tags: security, api-shape, docs-gap

## FL-Q10 · 2026-12-07 · ⚑FL36

Kind: correction
Asked: FL36: limit can conflict with other tems that already uses limit. I like the 2 and 3
Question: Is .Limit a good name for the access-filter configuration?
Answer: No: Limit clashes with Limits<T> and Restrict already means foreign keys in EF; the verb is FilterByAccess, also declarable once per row type (b.Rows<SaleRow>().FilterByAccess(…)) so a new query cannot forget it.
Turned on: the agent proposed renaming .Mandatory to .Limit without checking which names were already taken
Outcome: ⚑FL36 decided with FilterByAccess
Tags: naming, consistency

## FL-Q11 · 2026-12-07 · ⚑FL37

Kind: observation
Asked: FL37: OK and thinking about this give me an idea of how we could store hierarchical data, this could be a task for a new session, think in generic terms, that could be used/reused across different boundaries and different domains and use cases. We can create a pattern that could live in YFex.Data that always when handling those kind of hierarchical we will have a common structure for those kind of data. Also must think for NoSql and Eventsourcing if they could have too since storage might be different. Check if this hierarchical could be a different separated library since we could use in tree like datagrid and since its common have perfomance issues for getting those data, we might need to check best ways to load them, store them, indexing them in databases and on demand loading. This could be not only for data but any kind of hierachical data, check if its really needs a new library or live in core or other already existing library, I want to create a pattern for using those kind of hierarchical since we can use and reuse for other libraries like here in filtering / query builder from data and other scenarios and could improve syntax for other cases.
Question: Should hierarchical data (storage, indexing, on-demand loading, tree grids, NoSQL and event sourcing) get one reusable pattern, and where should it live?
Answer: It became its own design, hierarchies (⚑HR1–HR39): a core YFex.Hierarchies with IHierarchyKey and IHierarchySource, resolved by the cheapest method first (a stored path, a parent table, the app's own list, recursive SQL); Filters takes it through ⚑FL71, and TenancyFilter SQL uses a range instead of LIKE.
Outcome: hierarchies design written; ⚑FL37 decided; ⚑FL71 deferred until the hierarchies review
Tags: placement, scope

## FL-Q12 · 2026-12-07 · ⚑FL38

Kind: question
Asked: FL38: hmm I need more examples of that too, the child "row" would need a filter for it too wouldnt they? I need to understand better this
Question: Does Related<TFilter> need a filter for the child rows, and what does it return?
Answer: Yes, a plain filter record over the child row (no query, handler or endpoint); it filters the parent rows by whether their children match (Any, None, All, Count: EXISTS in SQL, Any in EF, Matches in memory) and never trims the children. A detail query can reuse the same child filter to show only the matching lines.
Outcome: ⚑FL38 decided
Tags: api-shape, docs-gap

## FL-Q13 · 2026-12-07 · ⚑FL40

Kind: observation
Asked: FL40: Give a task for a new session to analyze everything related to Geography/maps to be its own package library, this have to check useful usability, different use cases/scenarios where it could be its own. Like map handling, gps position, algorithm to discovering paths "trajetória" / suggesting paths for the map, cartography and so on. New task with Opus 5.5 Extra
Question: Should geography and maps (positions, map handling, routing, cartography) be a library of their own before Filters picks a GeoArea type?
Answer: A separate session wrote the geography design (⚑GEO1–GEO40): GeoArea (circle, box or polygon) comes from a new core YFex.Geography and is used directly as the filter parameter type (⚑FL72).
Outcome: geography design written; ⚑FL40 and ⚑FL72 deferred until the geography review
Tags: placement, scope

## FL-Q14 · 2026-12-07 · ⚑FL43

Kind: question
Asked: FL43: i need more context and examples. can you explain me … FL43 can you show me more examples … FL43 i need a complete example … FL43 your example is using the EntityFramework? what about rawsql ? other question with testing/validating like for AI. it can test the filter like configuration of permissions(filterbyaccess method). Make sure that IFilteredSource is extendable too for working like other handlers if necessary, for example if I want to put an event in the end for when a query is called. or other use case, not only tight to Filtering. maybe with wrappers if possible ok
Question: How does IFilteredSource work end to end: is it tied to EF, can it be wrapped and extended like any handler, and how are access filters tested?
Answer: The handler writes only the filtering and returns a RowSource<TRow> of three kinds (LINQ, raw SQL through YFex.Data, in memory); Cqrs adds paging, count, facets, buckets, totals and export. It is registered through a generic adapter, so every dispatcher stage and IHandlerInvoker decorator wraps it like any handler, and a handler may also implement IQueryHandler for its own last step. FilterPreview runs authorization, access filters, validation and resolution for a caller without a database, for unit tests, the configuration screen and an AI tool.
Turned on: the first examples were EF-only and too short; the user asked about raw SQL, wrapping and testing, which added RowSource, the handler adapter and FilterPreview
Outcome: ⚑FL43 decided; doc fixed 04 §10
Tags: api-shape, verification, docs-gap

## FL-Q15 · 2026-12-07 · ⚑FL43

Kind: observation
Asked: FL43: great ensure in the design plan that write about when running without filter it still handles the authorization and actor and other possible scenarios that is configured by default.
Question: When a query runs with no filters, are authorization, the actor and the other defaults still applied?
Answer: Yes: new SalesSearch() sends no filters, but every call still applies the access filters (row type and query), the record's defaults, the call's tenancy and effective actor, and row-level security; code that needs every row runs under a system actor and never skips the pipeline.
Outcome: doc fixed 04 §10.1
Tags: security

## FL-Q16 · 2026-12-07 · ⚑FL74

Kind: question
Asked: And how we can handle those scenarios with filters that clients must not set? The FL74 is how it might be? so it still only one contract? but i think might be like a configuration too like mandatory or parameterized like we do in other configuration where we choose what can see it? or maybe extending the query? or it would be better for those scenario have a specific query different from others?
Question: How are filter parameters that clients must not set handled: an attribute, configuration, an extended query or a separate query?
Answer: One contract, configured next to the access filters: .SettableBy(q => q.IncludeDeleted, a => a.InProcess || a.Has(Support.ViewDeleted)); a caller who may not set it never sees it in the UI shape, AI schema or grid translator and gets filter.not-allowed if it sends it. Extending the record breaks the generated equality; a separate query stays right when purpose or result differ (a sync feed, a batch export), sharing one filtered source.
Turned on: the agent proposed a [ServerOnly] attribute; the user's idea of configuration let the rule depend on a permission
Outcome: ⚑FL74 decided with SettableBy
Tags: security, api-shape

## FL-Q17 · 2026-12-07 · ⚑FL44

Kind: question
Asked: FL44 and FL45: What those differ from YFex.Expressions
Question: How do the ViewSpec translator and the new FilterSpec operators differ from YFex.Expressions?
Answer: Three languages for three users: FilterSpec and ViewSpec are the grid's flat column chips, typed filter records are query parameters for developers, the API and AI, and the Expressions filter dialect is the power users' formula language (AND/OR, functions, field against field). FL44 translates chips into the typed query and returns leftovers, never filtering a single server page silently.
Outcome: no change (⚑FL44 decided as proposed)
Tags: duplication, docs-gap

## FL-Q18 · 2026-12-07 · ⚑FL45

Kind: question
Asked: FL45 ok but what about filters that other libraries create? like the Actors? this Spec are extendable? … FL45 there is anyother recommendation? i got confused in this approach inside the new FilterSpec? … FL45: ok but how would we configurate it?
Question: Can filter types of other libraries (ActorFilter, TenancyFilter) travel through the grid's FilterSpec and saved views, and how is that configured?
Answer: One new operator, FilterOperator.Rule, whose Value is the filter's compact text ("me", "this-month", "mine+below"), parsed by the parameter's own type (ISpanParsable). A library's filter type needs only what every filter has, the query needs nothing, and the grid takes each column's filter type from the query's FilterShape; saved views keep the text unresolved, so "this-month" and "team" re-resolve when opened.
Turned on: the first answer proposed an operator carrying the typed value, which confused the user; laid out as options A, B and C from what the grid sends today, option B (Rule with compact text) was chosen
Outcome: ⚑FL45 changed to the Rule operator
Tags: api-shape, dependency

## FL-Q19 · 2026-12-07 · ⚑FL50

Kind: correction
Asked: FL47 "ExprJson" what library its from? i dont like name abbreviated but the functionality i like it … FL50 ok but dont use "Expr" but "Expression"
Question: Should names abbreviate Expression as Expr (ExprJson, ToExpr)?
Answer: No abbreviations in names: FL50's methods are ToExpression and TryFromExpression. ExprJson is YFex.Expressions' JSON form of an expression (Model/ExprText.cs); renaming it to ExpressionJson is a change to Expressions, not to Filters, and FL47 only borrows its operator keys.
Outcome: ⚑FL50 changed; the ExprJson rename is not yet asked of Expressions
Tags: naming

## FL-Q20 · 2026-12-07 · ⚑FL51

Kind: question
Asked: FL51 ok but this combines with the FL47 or are different things? need more examples
Question: Is the filter JSON Schema (FL51) the same thing as the filter JSON (FL47)?
Answer: Different but paired: FL47 is the filter value ({ "Total": { ">=": 100 } }); FL51 is the JSON Schema each filter type writes, so an AI tool or Studio knows which operators a parameter accepts before it writes FL47 JSON.
Outcome: ⚑FL51 decided
Tags: docs-gap

## FL-Q21 · 2026-12-07 · ⚑FL52

Kind: question
Asked: FL52 i dont get it, i need more context and examples … FL52 ok but we need to think this in perfomance, since it cannot let screen more heavy, maybe loading this by demand? like not awaiting for the real query and have to show at the same time. What do you say?
Question: What are facets, and how do they avoid making a screen heavier?
Answer: Counts per value of a field (a Status checklist with counts), each computed with every other filter but its own. A facet is a GROUP BY costing about as much as the main query, so rows show first and a facet query runs only when its editor or panel opens, shows a placeholder, is cancelled when the filter changes, is cached by the query's hash, and is computed in memory when the whole result is loaded.
Turned on: the proposal loaded facets with the query; the user's performance concern made them on demand
Outcome: ⚑FL52 changed
Tags: cost, ux, docs-gap

## FL-Q22 · 2026-12-07 · ⚑FL54

Kind: question
Asked: FL54: how this would work since we have live from rpc/messaging/state, this would query again the database? also with handled local caching with persistence/offline
Question: With live updates from RPC, messaging and State, does a filtered live list query the database again, and how does it work with the local cache?
Answer: No: an event carries the row and the generated Matches decides in memory whether it enters, leaves or updates. The database is read again only when the filter widens beyond what is loaded (narrowing uses Covers), a relative period expires and the loaded rows cannot answer, or a paged list gets rows outside its pages ("N new rows"); over a persisted offline cache the in-memory view filters the cached rows the same way.
Outcome: ⚑FL54 decided
Tags: cost, dependency

## FL-Q23 · 2026-12-07 · ⚑FL55

Kind: question
Asked: FL55 need more examples of usage, for AI i get it, but for the user where this would be … for the "Search by key" … can you show me flow how it would bee for database lookup? … FL55: this flow its hard to understand in this way, give other figure.
Question: Where does a user see the "why isn't this row shown" report, and what is the lookup behind it?
Answer: After saving a row the current filter hides, on search by key in a filtered list, and in support. The lookup is a ladder where each step runs only when the one above cannot answer: the loaded rows, the filtered search, a key lookup without the user's filters but with the access filters (the same message whether the row is missing or not allowed), then Explain in memory on that row.
Turned on: the flow first came as ASCII text, which the user found hard to read; drawn as a ladder of steps it was accepted
Outcome: ⚑FL55 decided
Tags: ux, security, docs-gap

## FL-Q24 · 2026-12-07 · ⚑FL75

Kind: observation
Asked: Complementing in general it always filtering will try to find the "easiest" path like first check if already loaded, cached and only when needed to run in database calls right
Question: Should every filtered read try the cheapest source first?
Answer: Yes, as a general rule (06 §12): rows already loaded when they are the complete result of a covering filter, then the local cache (persisted, offline) by query hash and ValidUntil, then the server's result cache, then the database; each answer says where it came from ("as of 10:42").
Outcome: ⚑FL75 added and decided; doc fixed 06 §12
Tags: cost

## FL-Q25 · 2026-12-07 · ⚑FL58

Kind: question
Asked: FL58: its possible to configure what is not allowed to export too? maybe this isnt related to filter but the object itself in dataset, just to confirm … FL58: ok but leave a note in dataset so we can remember it.
Question: Can fields be marked as not exportable, and is that a filter concern?
Answer: Not a filter concern: it belongs to the row or field (a Privacy classification such as [Sensitive], access rules), applied by the exporter in Datasets and Reports; FL58 only records which filters an export used.
Outcome: ⚑FL58 decided; ⚑DT19 added in datasets
Tags: placement, security

## FL-Q26 · 2026-12-07 · ⚑FL59

Kind: correction
Asked: FL59 ok but configurable by default enable for any sensitive.
Question: Should refusing filters on masked fields be fixed or configurable?
Answer: Configurable per field or query, enabled by default for every [Sensitive] field.
Outcome: ⚑FL59 changed
Tags: security

## FL-Q27 · 2026-12-07 · ⚑FL66

Kind: question
Asked: FL66 since we are moving the Change behavior this wont affect this? also give me more context and examples so i can understand it better … FL66 needs more example
Question: Does moving the Change notifications (to change-feeds) affect the State integration of live filtered views?
Answer: Only the adapter's input: YFex.Filters.State reads added, removed, replaced, property X changed and batch ended; if those come from a shared Change<TKey, T>, the adapter translates them and the view logic stays the same (one row retested per relevant change, a batch in one pass, narrowing by Covers, re-resolution when a period expires).
Outcome: ⚑FL66 decided
Tags: dependency

## FL-Q28 · 2026-12-07 · ⚑FL76

Kind: correction
Asked: FL66 ok, based on that i have a idea that I want you to add to the plan of who is responsbible for. The UI, for when happen some changed through live it has an effect in datagrid. The effect that I think is small "blink" of the field, i dont know how to explain exacly but check what is common effects for live updates so you can describe better than me … FL76 THIS should not live here, its not the concern of filtering
Question: Where do live-update cues in the data grid (a changed cell's "blink") belong?
Answer: To the data grid plan (⚑DG135, data-and-logic 11 §4): cell flashing that fades, up and down tints with an arrow, rows fading in and out, sliding moves, an off-screen "N new · M changed" marker; no cue for the user's own edits or the first load, bursts throttled, reduced motion respected. Filters only decides whether a row stays, enters or leaves (06 §4).
Turned on: the agent recorded the idea as a Filters decision (⚑FL76) pointing at the grid; the user corrected that it is not filtering's concern
Outcome: ⚑FL76 rejected; ⚑DG135 added in data-and-logic
Tags: placement, ux

## FL-Q29 · 2026-12-07 · ⚑FL82

Kind: question
Asked: I dont understand the FL82 problem, explain to me
Question: Why can't ValueSet<T> write and read its values as text the way ValueRange does?
Answer: ValueRange constrains T to ISpanParsable/ISpanFormattable, which enums and string do not meet, and an enum's stable text is its [EnumCode], reachable only through a constrained helper; so the route is picked once per T (BCL types, [EnumCode], IRawValue<T>), with IL2090 suppressed for the enum attribute read (02 §2)
Outcome: ⚑FL82 decided
Tags: docs-gap, api-shape

## FL-Q30 · 2026-12-07 · ⚑FL83

Kind: question
Asked: FL83 i dont get it
Question: Does ! on a filter also flip whether empty fields pass?
Answer: Yes: ! is the full complement and flips the empties bit too, as EmptyMatch does, so a | !a is no filter and De Morgan holds; !ValueSet.In(x) differs from ValueSet.NotIn(x) only on empty fields, and the 'not canceled' examples use NotIn (02 §2, 05 §5.2)
Outcome: ⚑FL83 decided; doc fixed 02 §2, 05 §5.2
Tags: docs-gap, consistency

## FL-Q31 · 2026-12-07 · ⚑FL16

Kind: question
Asked: What is the attribute CollectionBuilder
Question: What does [CollectionBuilder] on ValueSet<T> do?
Answer: It is the C# attribute that lets a collection expression ([a, b]) build the type through a named static method (ValueSet.Create); it requires the type to be enumerable, hence IReadOnlyCollection<T>; [] gives no filter (02 §2)
Outcome: no change
Tags: docs-gap

## FL-Q32 · 2026-12-07 · ⚑FL85

Kind: question
Asked: OK if better a validation to the json if possible instead of exception? what do you say
Question: Can a filter JSON reader report a validation result instead of throwing?
Answer: No channel in System.Text.Json but throwing: the reader throws FilterJsonException, the boundary turns it into a validation error at Path; one problem per request (reading stops at the first); invalid filter states that Check() reports later were rejected (every way in validates)
Outcome: ⚑FL85 decided as recommended
Tags: api-shape

## FL-Q33 · 2026-12-07 · ⚑FL90

Kind: observation
Asked: i dont get it
Question: What problem would `T? & T?` operators solve, and why are they not built?
Answer: With nullable filter parameters the lifted & turns "no filter" & a permission into null, a security hole; ⚑FL3 made parameters non-nullable with default as no filter, so default & allowed == allowed and the operators are not needed (01 §5)
Outcome: ⚑FL90 decided as recommended
Tags: docs-gap, security

## FL-Q34 · 2026-12-07 · ⚑FL87

Kind: question
Asked: Ok but will be possible to use without the currency too right?
Question: Can a money filter still be written without a currency?
Answer: Yes: no currency means the field currency (amounts only, each row in its own currency); Total=100.. keeps working; Money.TryParse still reads a bare amount as BRL (⚑FL79)
Outcome: no change
Tags: ux

## FL-Q35 · 2026-12-07 · ⚑FL88

Kind: question
Asked: FL88: ok, its auto generated? / give me an example / still dont get it, the dev will write the filterspec per query?
Question: Who writes the FilterSpec mapping: does the developer write it per query?
Answer: No: core maps each filter type to and from FilterSpec once (step 6), the grid already builds FilterSpecs, the FL-P4 generator writes FromView/ToView per query record; the developer writes only the typed record and the handler's Where lines (05 §6.2)
Turned on: examples of ToFilterSpec/TryFromFilterSpec calls read as code the developer writes; a who-writes-what table and the path from grid to handler answered it
Outcome: no change
Tags: docs-gap, api-shape

## FL-Q36 · 2026-12-07 · ⚑FL91

Kind: observation
Asked: OK it should support multiple decimal places for money
Question: Must money keep decimal places beyond its currency's in the wire text, filters and logs?
Answer: Yes: Money's wire text W and filter amounts keep every decimal place (BRL 5.899, KWD 1.500); the log text writes the amount as stored; a bare Money.Parse still rounds to cents (02 §1)
Outcome: doc fixed 02 §1; ⚑FL91 decided
Tags: api-shape, docs-gap

## FL-Q37 · 2026-12-09 · ⚑FL121

Kind: question
Asked: FL121 ok, but if I have a datefilter like month with less date, it will shift the month + dates or it depends how the filter is, if its filtered by date yes, if its filtered by month it will get only dates from that month. This is handled? … since we already have the period thaat does that i think we should keep as A right? just having a conversion between those type of filters already solve this scenarios, its already have it?
Question: Does DateFilter.Shift move a month-like filter by calendar months (months of different lengths) or by days, and should a fixed range covering whole months shift by months?
Answer: It depends on the case: a Period shifts by whole periods and each month resolves to its own days (⚑FL109); a fixed range shifts by its own length in days, also when it covers a whole month (option a). No conversion from a fixed range to a Period exists or should: a Period is relative to today, a fixed range is not; only Period → dates exists (Resolve). Comparing with the previous month is done by picking a month as a Period (the picker's presets, FL-P8).
Outcome: ⚑FL121 decided as recommended
Tags: api-shape, ux

## FL-Q38 · 2026-12-09 · ⚑FL123

Kind: question
Asked: FL123 i dont understand it ,give more context and examples
Question: What goes wrong when an instant range reads loose text, and what changes if it reads only strict ISO 8601?
Answer: The loose parser fills a missing date with today and a missing offset with the server's: 22:00.. reads as today 22:00 on this machine, 2026-01-05.. as midnight in the server's zone, so a link or saved view means something else on another machine or day, and unions had to try the window before the range. Strict ISO (date, time and offset) refuses those as Malformed; every written text still reads; loose dates belong to DateFilter or Period, times to TimeWindow. Shown with a real run on this PC.
Turned on: the first statement was abstract and its example listed 2026-01-05 as accepted, contradicting itself; a real run gave concrete cases and the row was corrected
Outcome: ⚑FL123 decided
Tags: docs-gap, consistency

## FL-Q39 · 2026-12-09 · ⚑FL135

Kind: question
Asked: FL135 i dont get it
Question: What does 'which row members a parameter names' mean?
Answer: A filter parameter filters the row member with the same name: public properties and fields, inherited included, exact case, top level only; a nested field (Customer.City) is flattened into the row (CustomerCity); prefix guessing and case-insensitive names rejected
Outcome: no change
Tags: docs-gap

## FL-Q40 · 2026-12-09 · ⚑FL150

Kind: question
Asked: FL153 i need a better explanation for this View (and other naming because i might confuse with view from viewmodel concept) or this is the view from viewmodel
Question: Is the View of FromView/ToView the MVVM view, and should the translator be named so it cannot be confused with it?
Answer: It is core ViewSpec (YFex.Primitives.Collections): sort, column filters and quick search of a list or grid (YDataGrid.CurrentView, DataViewSource), not the MVVM view; the generated methods are named after the type: FromViewSpec, WithViewSpec, ToViewSpec; renaming ViewSpec itself would break core and YFex.UI
Outcome: ⚑FL150 changed: FromViewSpec, WithViewSpec, ToViewSpec; ⚑FL44, ⚑FL153, ⚑FL154, 00, 04 §6, 05 §6.2, 07 renamed
Tags: naming

## FL-Q41 · 2026-12-09 · ⚑FL149

Kind: question
Asked: This View isnt the same as the Dataset we are planned in other design plan which grid will use it? or are different things (FL149 and 150). FL149 How FIlterShape differ from dataset, viewspec AND what exacly it is, give examples
Question: How do FilterShape, ViewSpec and a Dataset differ, and which one does the grid use?
Answer: FilterShape describes a query type (field to filter type, no values, fixed; read by forms, AI schema, catalog and the translator); ViewSpec is one person's current list state (untyped text, changes on every click; the grid builds it); a Dataset is a saved recipe over a typed query (grouping, totals; Datasets design); the grid's ViewSpec becomes a typed query through FromViewSpec, and Dataset.FromView uses the same translator (⚑DT5)
Outcome: no change
Tags: docs-gap, scope

## FL-Q42 · 2026-12-09 · ⚑FL151

Kind: question
Asked: FL151 how it will work the lefovers
Question: What happens to a grid filter the query cannot take?
Answer: FromViewSpec returns it in leftovers unchanged (an unknown or computed column, a refused operator, a second filter that cannot intersect, always the sort); the caller loads the complete result and filters the leftovers in memory when the source is small enough, otherwise refuses with filter.not-supported naming the field; a leftover is never applied to one server page (05 §6.2)
Outcome: no change
Tags: docs-gap

## FL-Q43 · 2026-12-09 · ⚑FL152

Kind: question
Asked: FL152 it can search locally and server right? how the search will work for multiple fields?
Question: Does quick search work both on loaded rows and on the server, and how does it search several fields?
Answer: Both, with one rule: each word must be found in at least one searched field, case and accents ignored, as DataViewSource already searches loaded rows; the record's Search is TextMatch.Words; the server searches the row's searchable members (Data [Searchable], ISearchableText) with one folded LIKE per word and column, OR across columns, AND across words (step 7)
Turned on: the first proposal (TextMatch.Contains over one field) did not match how the grid searches loaded rows; reading DataViewSource showed words across fields
Outcome: ⚑FL152 changed before the answer: Words instead of Contains; ⚑FL156 added
Tags: consistency, ux

## FL-Q44 · 2026-12-10 · ⚑FL162

Kind: question
Asked: FL162: i dont get it
Question: Which filter parameters does 'Why isn't this row shown?' list, and why does Search appear as Unknown?
Answer: Only the parameters the user set, in declaration order; Search appears as Unknown when set, because the handler picks its columns and the record cannot check it (07 §5.2)
Outcome: no change
Tags: docs-gap, ux

## FL-Q45 · 2026-12-10 · ⚑FL163

Kind: observation
Asked: FL163 if this going to be made in FL-P5 we can do it now without having to refactor later. Its preferable doing before rather than later refactor since those libraries are not being used yet and are under developement. Maybe readjust the phase. This orientation can be in the ecosystem level but when this happen instruct to ask me
Question: Should work a later phase would rework be built now, while the libraries have no consumers?
Answer: Yes: FL-P5 split, FL-P5a (FilterText and localized Explain) before FL-P4 step 6; the rule for every design is in 00-start-here §3, always asked as a ⚑ row
Outcome: ⚑FL176 added, ⚑FL163 superseded; became rule in 00-start-here §3
Tags: scope, process

## FL-Q46 · 2026-12-10 · ⚑FL167

Kind: question
Asked: fl167 i dont understand, explain me more
Question: Why does a Release build of filters.slnx test against a Debug core?
Answer: MSBuild builds a project outside the solution in its default configuration, so the 0 B allocation test fails on an unoptimized core; one Directory.Build.props setting fixes it
Outcome: no change
Tags: docs-gap, verification

## FL-Q47 · 2026-12-10 · ⚑FL168

Kind: question
Asked: FL168 I want you to explain when this might happen, which scenarios FilterSql.Condition may not be supperted. / but in the case of Sqlite that not accept time zones how we would handle it? it would just throw? I mean It could throw i just want to know if we can handle it later for specific use case for sqlite. The TryCondition is good, so we can log in the future
Question: When is a filter not pushable, and can SQLite's missing time zones be handled later?
Answer: Not pushable: time windows and folded text on SQLite (PostgreSQL without unaccent), a currency on a column without a unit column, lists past the parameter limit without a list parameter, a dialect without IFilterDialect; throw by default, TryCondition to log or filter in memory; SQLite later through .NET functions registered per connection
Outcome: ⚑DS58 added (deferred)
Tags: docs-gap, scope

## FL-Q48 · 2026-12-10 · ⚑FL169

Kind: question
Asked: FL169 ok but what possibility to auto rename it without throwing it if duplicated?
Question: Can a condition's parameter names be chosen automatically instead of throwing on a duplicate?
Answer: Yes: the caller passes the query's QueryParameterBuilder and the condition takes the next free f<n>; renaming after the SQL text exists is unsafe (@f1 also matches @f10)
Outcome: ⚑FL169 changed
Tags: api-shape

## FL-Q49 · 2026-12-10 · ⚑FL170

Kind: question
Asked: FL170 I need more examples of what its this Column of hand-written condition / one thing is the 'c' and 't' which turns out to the alias like t.total_unit, this can be option available but not required, I often like the alias as full name table so when no alias is provided it can use the full name of the table. I dont get in examples what is 'p' parameter.
Question: What column does a hand-written condition take, and how is it qualified when no alias is given?
Answer: The generated SqlColumn (type, folded copy, unit column); the alias is optional and without it names are qualified by the table (sales.total_net), which needs SqlColumn.Table from YFex.Data; p was the query's QueryParameterBuilder
Turned on: the user wants the full table name, not bare names, when no alias is given
Outcome: ⚑FL170 changed, ⚑FL177 added
Tags: api-shape, docs-gap

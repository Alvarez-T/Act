# YFex.Datasets — saved recipes for a read — Questions

## DT-Q1 · 2026-12-07 · ⚑DT3

Kind: question
Asked: DT3: i need more context, what is the data views plan, data and logic related to this
Question: What is the UI data views plan and how does ⚑DT3 relate to it now?
Answer: The data views plan is data-and-logic 08 (⚑DV2 moved the grid pipeline into DataViewSource); filters ⚑FL65 already put the neutral engine in YFex.Filters and rejected ⚑DT3, so ⚑DT3 is superseded by ⚑DT20
Turned on: the row was stale: another design had decided against it on 2026-12-04
Outcome: ⚑DT3 superseded → ⚑DT20; ⚑DT20 decided
Tags: docs-gap, consistency

## DT-Q2 · 2026-12-07 · ⚑DT3

Kind: observation
Asked: DT3 ok when this happens it should already have a mark to it.
Question: When a decision in one design rejects a row of another design, should that row be marked at once?
Answer: Yes: the session that records the deciding row marks the contradicted row (superseded or a note) in the same change; today nothing checks it, ⚑FL65 left ⚑DT3 open for three days
Outcome: no change
Tags: process, consistency

## DT-Q3 · 2026-12-07 · ⚑DT5

Kind: question
Asked: DT5: I need more context to understand it, since the ViewSpec was already defined in filters
Question: What does ⚑DT5 add beyond the ViewSpec translator filters already decided?
Answer: Only the Datasets side: Dataset.FromView and what a dataset does with leftovers (load the complete result under a declared row limit, or refuse); the translator and the leftover rule are ⚑FL44, filters 05 §6
Outcome: ⚑DT5 decided
Tags: duplication, docs-gap

## DT-Q4 · 2026-12-07 · ⚑DT7

Kind: question
Asked: DT7: this YFex.Revisions already has a plan? what else plan says about it? it might deserve its own plan. Dont write it yet if dont have it, just tell me. / create a own design in a new session for YFex.Revisions considering what was already requested.
Question: Does YFex.Revisions have a design of its own, and should it?
Answer: No: it exists only as studio 09 §3.1 (⚑C4 decided), with open rows in studio (⚑C25, ⚑C26, ⚑C56), change-feeds (⚑CF16, ⚑CF17), documents (⚑RP23), datasets (⚑DT7) and the UI; it gets its own design, written by a separate session
Outcome: new design for YFex.Revisions started 2026-12-07; ⚑DT7 stays open until it exists
Tags: placement, docs-gap

## DT-Q5 · 2026-12-07 · ⚑DT6

Kind: question
Asked: i STILL Dont understand what is this for? what real usage why do we need it / you get me confused with the suggestions. isnt required anymore? / but why merge into Reports if you said it can be used from other places / IM NOT UNDERSTANDING SHIT! / OK now I get it, and it needs its own CQRS handler for it but not for the dev call, its for libraries integrations right? making this internal is better then
Question: What is Datasets for, if a developer can call a query and group with LINQ?
Answer: A read saved under a name as data, used by libraries whose reads people or the AI make (report designer, Studio tiles, AI, scheduled e-mail, alerts); ordinary app code calls the query directly; own library because several libraries use it (⚑DT1); its Cqrs query is internal, used only by the runner for remote runs (⚑DT6)
Turned on: the examples showed a view model calling the runner, so it looked like a C# layer every developer must use; then a suggestion to merge it into Reports contradicted ⚑DT1; a plain store-owner example settled it
Outcome: doc fixed README#goal, 01 §1, 01 §2, 01 §3; ⚑DT6 reworded (internal query)
Tags: docs-gap, premise, scope

## DT-Q6 · 2026-12-07 · ⚑DT14

Kind: question
Asked: DT14: you mean when to start building the project? i think when the filters is already done? i dont get it / D14 ok with your recommendation
Question: When should YFex.Datasets be built?
Answer: After filters FL-P4 and FL-P10 (it cannot work without them) and together with Reports RP-P0, whose data part would otherwise be a second copy
Turned on: the row named only Reports and left out that Filters must come first, which the user saw
Outcome: ⚑DT14 decided (reworded)
Tags: docs-gap, scope

## DT-Q7 · 2026-12-07 · ⚑DT15

Kind: question
Asked: Dt15: i need more context and examples / D15 ok but also checks about the same way in filter does "finding easisest path" if its already loaded everything without filter and same permissions etc it can be used as cached.
Question: How does the result cache work, and can a loaded result answer a narrower request?
Answer: Key = definition + resolved filters + caller scope; a cached or loaded complete result of the same definition and scope that covers the request is narrowed in memory (Covers, ⚑DT10), the cheapest path as in filters
Turned on: the user added reuse of covering results; the review found the key lacked the caller's scope
Outcome: ⚑DT15 decided (caller scope and covering reuse added); doc fixed 01 §4
Tags: security, cost

## DT-Q8 · 2026-12-07 · ⚑DT16

Kind: question
Asked: DT16: need more context and examples / DT16 ok with the filtering option but allow both even if the query doesnt support it
Question: Should grouping and totals go into the query's SQL?
Answer: Both paths: into SQL when the handler is a filtered source (⚑FL43), in memory for a plain handler, same result
Outcome: ⚑DT16 decided (both paths explicit); doc fixed 01 §4
Tags: cost, docs-gap

## DT-Q9 · 2026-12-07 · ⚑DT17

Kind: question
Asked: DT17: this isnt a plan for the filter? why its here, i dont get it
Question: Why is the run context a Datasets decision and not a Filters one?
Answer: Filters defines how a relative filter resolves; Datasets runs the reads of jobs with nobody logged in, so it fills the context: the job's actor and the scope's calendar, never the server clock
Outcome: ⚑DT17 decided
Tags: placement

## DT-Q10 · 2026-12-07 · ⚑DT18

Kind: question
Asked: DT18: i need more example and context / DT18: yes shorten it
Question: What does ⚑DT18 decide that Filters has not already decided?
Answer: Only top N per group as a dataset step and where Sample lives; the row checks are Filters' engine (⚑DT20, ⚑FL39)
Outcome: doc fixed: ⚑DT18 shortened, still open
Tags: duplication

## DT-Q11 · 2026-12-07 · ⚑DT25

Kind: question
Asked: DT25 why cant touch SQL Text but File is allowed? what they differ? just questioning to understand / DT25: ok but what if a file also have permissions? this should be considered, can be allowed depending on the file access
Question: Why is a file a source and SQL text not, and who may use a file source?
Answer: SQL text runs on the database past authorization, tenancy, row security and masking; a file holds only its own rows; a File source is open to anyone who may read that file in YFex.Files, checked as the caller at every run
Turned on: the proposal limited files to developers and admins; the user pointed out that the file's own permission should decide
Outcome: ⚑DT25 changed; doc fixed 02 §2, 04 §2
Tags: security

## DT-Q12 · 2026-12-07 · ⚑DT28

Kind: question
Asked: DT28: I need more details on how this going to work / in the example of totals it keeps only 24 totals in memory if I want it again it will go to database again? it doesnt cache it? or its reponsibility of other layer/library? Since offline or persistence can cache it
Question: How do the three ways to run work, and who caches a totals result?
Answer: Totals keeps only accumulators, Stream one group at a time, Buffer all rows in a RowView; Datasets' result cache keeps Totals and Buffer results per definition, filters and caller scope; Persistence keeps snapshots only when asked; Stream is not cached
Outcome: ⚑DT28 decided; doc fixed 03 §8
Tags: cost, placement, docs-gap

## DT-Q13 · 2026-12-07 · ⚑DT26

Kind: question
Asked: DT26 this isnt where it should use the hierarchy library implementation? / DT26 i need more examples of that / how it would know which is the right key to make the relation? how it would know? there is some special markup?
Question: How does a relation know which fields link two sources, and is it the Hierarchies library's job?
Answer: A relation links two different sources (sale and store); trees inside one source are Hierarchies (⚑DT22, HierarchyFilter); the keys are stored in the definition, suggested by typed id (StoreId field to a ValueSet<StoreId> parameter), no markup
Turned on: the first proposal did not say how keys are chosen; the user asked, and typed ids made suggestions possible
Outcome: ⚑DT26 decided with typed-id suggestions; doc fixed 02 §3
Tags: docs-gap, api-shape

## DT-Q14 · 2026-12-07 · ⚑DT34

Kind: question
Asked: DT34 ok but it doesnt control invalidation of cahcing right? it integrates with persistence/rpc and others that already have invalidation?
Question: Does Datasets own cache invalidation?
Answer: No: it follows the source queries' Cqrs invalidation (also over RPC), the modules' change events and Filters' ValidUntil, and only drops or refreshes its own results
Outcome: ⚑DT34 decided (no invalidation rules of its own); doc fixed 03 §6
Tags: placement, duplication

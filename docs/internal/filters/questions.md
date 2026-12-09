# Filter value types — typed query filters for the whole ecosystem — Questions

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

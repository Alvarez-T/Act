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

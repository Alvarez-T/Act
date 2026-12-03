# YFex.Expressions — designs and requests

> Index created 2026-11-27 so requests from other designs have one place. Designs: [phase-x-extraction](phase-x-extraction.md) (extraction from Rules.Dynamic, ⚑XD), [filter-dialect](filter-dialect.md) (⚑XS).

## Requests from other designs (all pending)

| Request | From | Breaking | Blocks |
|---|---|---|---|
| Completion API at a caret (what may follow) | YFex.UI ⚑LB18 | no | UI LB-P3b expression editor |
| Scope prefixes `trigger.`, `step.`, `item.` in the readable form and the binder | YFex.UI ⚑LB34 | no | flows with step outputs |
| **Template dialect `ExprTemplate`**: text with `{{ expr }}` holes and an optional `:format`, `{{#each}}`, `{{#if}}…{{else}}…{{/if}}`; parse, bind, render with a culture, diagnostics with spans; functions `format`, `concat`/`&`, `padLeft`, `padRight`, `join`, `text` | YFex.Documents/Reports ⚑DO25, RP3 (2026-11-29, [documents](../documents/README.md)) | no (additive) | Reports RP-P1 (templates), labels LP-P2 (raw templates) |
| Language services (tokens, diagnostics, completion, hover) for the rule, filter and template dialects; `ExprJson` as a schema over the JSON service | YFex.UI ⚑CE7, ⚑DE2 | no | UI DE-P1 / CE-P1 |
| **`ExprSchema.FromShape(TypeShape)`** and an `IFieldReader` over a Validation `IRecordReader<T>`, so a condition such as `trigger.Customer.Code = "ACME" and trigger.Total > 5000` binds to an event payload and is checked when saved | YFex.Studio ⚑C53 (2026-11-27) | no (additive; Expressions already references Validation) | Studio CR1 step R2 |
| **`FilterExpr.ToExpr` / `TryFromExpr`** between typed filter values (core `YFex.Filtering`, through their untyped `FilterTerm`) and `Expr`, so Studio, Rules and Reactions show and evaluate a filter as a condition and a condition such as `Total >= 100 and Total < 500` becomes a pushable query parameter; date functions `startOfWeek`, `startOfMonth`, `startOfQuarter`, `startOfYear`, `addDays`, `addMonths`, `today()` in a zone; field-vs-field conditions stay in the filter dialect (the filters design keeps no `FieldComparison` type) | filter value types ⚑FL39, FL50 (2026-12-02, [filters](../filters/README.md)) | no (additive) | filters FL-P5 |

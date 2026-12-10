# 04 — Catalog, security and the libraries that use it

Where definitions are found, who may run or build them, and what each using library does with Datasets.

## 1. The catalog (⚑DT32)

`DatasetCatalog` answers "which datasets exist for this caller in this scope" and "give me `sales.by-store`".

| Entries from | How | Changes |
|---|---|---|
| the app (`[Dataset]` classes) | the generator lists them per assembly (`YFexDatasets.All`), registered at startup | with a deployment |
| users and the AI (Studio, the report designer) | enacted revisions of kind `datasets/definition`, per scope ([⚑RN6](../revisions/decisions.md)) | at run time, through enact and revert |

- A scope's own definition with the same key overrides the app's (Studio level 2: a copy), resolved by the scope path as
  Tenancy resolves overrides.
- Each entry is one **capability**, `datasets.<key>.run`, in the Capabilities registry: its uses (`UserBuilt` to be picked
  in the designer and Studio, `Ai` to be run by our agent) and its authorization policy are configuration, as for any
  query. A dataset is closed to every use until opened.
- The catalog also describes each entry for a designer or the AI: parameters (JSON Schema from the filter record or the
  `FormShape`), output shape, sources, and the sentence of its filters ([filters 05 §5](../filters/05-algebra-and-projections.md)).

## 2. Security (⚑DT33)

Four checks, all at every run, none replacing another:

1. **May this caller run this dataset?** The capability's policy (`datasets.sales-by-store.run`).
2. **May this definition use these sources?** A definition made by a user may use only queries open to `UserBuilt`; one
   made by the AI only queries open to `Ai`; an app definition any query. Checked when saved or enacted and again at run
   (02 §7), so closing a query closes every dataset over it.
3. **May this caller read these rows?** Each source query runs as the caller, with its own authorization, access filters,
   tenancy, row-level security and masking. A dataset never widens what the caller could read by calling the query directly.
   Over RPC the caller's identity and its remote flag go with the inner calls (filters ⚑FL74), so a dataset cannot set a
   parameter the caller may not set. A `File` source is read only when the caller may read that file in YFex.Files
   (⚑DT25): a dataset over a file shared with the finance team fails with `dataset.source-not-allowed` for anyone else.
4. **May these fields leave the system?** Exports leave out or mask fields marked not exportable (⚑DT19) and write the
   audit entry (⚑DT13).

Computed fields are for analysis: they cannot shadow a source field (01 §5, item 3), so a user cannot make a "Price" that looks
like the business price.

## 3. The libraries that use it

| Library | Uses Datasets for | What it keeps |
|---|---|---|
| Reports | its data part: parameters, sources, relations, computed fields, groups and totals become a dataset definition (⚑DT2); `Stream` mode feeds the bands | layout, bands, page and carried totals, the `Sql` and `Sample` source kinds |
| Studio | `DataSourceSet` of a screen and dashboard tiles are dataset references or inline definitions (⚑DT2); `OpenAsync` for live tiles | screens, levels, the designer |
| AI (Capabilities) | list datasets open to `Ai`, describe one, run it (`Totals` mode for answers); draft a new definition into a Revisions draft for a person to enact | the agent, confirmation rules |
| Jobs, alerts | a scheduled run as the job's actor (⚑DT17); an alert is an `Expr` over the result (`Revenue < 5000` per group) | schedules, delivery (Notifications) |
| Interchange | CSV export of a result (`Stream`); the `File` source (⚑DT23) | formats and readers |
| UI | a `LiveDataset` shown by `YDataView` through the `RowView` adapter | controls |

## 4. Developers and tests

- A developer writes `[Dataset]` classes in the module that owns the queries, so the definition ships with the queries it
  reads. Ordinary screens still call queries directly (01 §2).
- Tests run a definition with `Rows` sources or with Cqrs fakes (`AddInMemorySource`, [filters 08 §2](../filters/08-in-memory-engine.md)); the dataset test kit
  runs each definition in the three modes and compares the groups and totals (03 §4).
- Design mode (report designer, Studio) runs on `Rows` sources recorded from a real run and scrubbed by Privacy.

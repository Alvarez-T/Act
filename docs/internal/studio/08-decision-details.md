# 08 — Decision details

The full text of ⚑C rows that did not fit a 600-character row, as written before the format change (2026-12-04),
including the dates and the user's words. The row in [decisions.md](decisions.md) holds the state.

## 1. ⚑C1 Expression extraction

**Phase X approved:** extract `YFex.Expressions` from `YFex.Rules.Dynamic`. Rules.Dynamic keeps the rule envelope (`RuleSpec`, directives, group policies, caps, tiers, codec) and depends on Expressions; Studio uses Expressions directly. Function catalogs are layered (deterministic shared core → rule layer → screen-only layer such as `today()`, rejected by the binder inside rules). Plan: [`expressions/phase-x-extraction.md`](../expressions/phase-x-extraction.md). **Status:** X.0–X.4 implemented 2026-10-01 (uncommitted); function attributes were hard-renamed to `[ExprFunctions]` with **no alias** (XD2 supersedes the alias wording above).

## 2. ⚑C16 Where the developer says what may change

Proposal as written: **name decided 2026-11-27 (user, forms ⚑FM64, decided): `IViewConfiguration<T>`** (read `IUiConfiguration<T>` below as that name). **revised 2026-11-26 (user prefers one configuration):** one `IUiConfiguration<T>` with one builder, where `T` is a model **or** a page view model. On a model: field rules that apply wherever it is shown (`YForm`, `YDetails`, `YDataGrid`, ⚑DG9); on a page: slots, page events, and page-only changes to the models it shows by path (`ui.Model(x => x.Order).Field(o => o.Discount).Hidden()`). Same layers and data sources as Forms ⚑FM62, which it renames and extends (⚑FM64; cheap while `Agent/forms-part2` is unmerged)

Alternatives as written: two types (`IFormConfiguration` + `IPageConfiguration`); a separate customization profile; attributes; `IViewConfiguration<T>` ("View" already means the visual class)

## 3. ⚑C34 How a developer says who may use a capability

Proposal as written: **decided 2026-11-26 (user):** `.AvailableTo(CapabilityUse.X)`, a **closed flags enum** `CapabilityUse` owned by YFex.Capabilities with `Ai` (AI agents call it directly) and `Search` (the search bar); **no `All` value**, so a consumer added later starts closed for explicit lists. Shortcut **`AvailableToAll()`**: every `CapabilityUse` value, **including values added later** (documented on the method); write the list to keep a fixed set. Replaces the planned `.Composable()`, which said neither *who* nor *for what*

Alternatives as written: `.Composable()`; `.ExposeTo(Exposure.X)`; one method per consumer; a type named `Use` (too generic, clashes with `UseX()` methods); an extensible value object (no app adds consumers today)

## 4. ⚑C36 Compiled tier from Studio pages

Proposal as written: **revised 2026-11-26 with the user:** a Studio page keeps running interpreted; for performance (large grids, many formulas, weak handhelds) or typed members other generators need, the server keeps a **compile draft** (description + generated C# inputs for the existing generators) that a developer, or a future generator, turns into tenant CustomLogic, tested and shipped as a per-tenant update (⚑C39); the compiled page serves only the revision it was built from, the description stays the source of truth. How the draft becomes code is left for later (user)

Alternatives as written: fully unattended generation as the default; generated code as the source of truth; no compiled tier

## 5. ⚑C39 How per-tenant code reaches devices

Proposal as written: **decided 2026-11-26 (user):** build **flavors per tenant** (`1.4.2+acme.3`: base + the tenant's CustomLogic project, chosen by an MSBuild property, base tests run on every flavor, vendor-signed, targeted per scope by the Installer release bundle) for desktop, POS and handhelds; **one combined build on central**; combined build as the fallback where flavors are impractical (public phone stores)

Alternatives as written: one combined build everywhere (every customer carries the others' code); loading assemblies at run time (impossible on AOT)

## 6. ⚑C40 Uses of a capability that declares none

Proposal as written: **proposal (built 2026-11-26 as the interim default):** `Ai` and `Search`, today's behavior; `UserBuilt` stays opt-in (⚑C13), so nothing reaches users' builds unless the developer opens it. Built in YFex.Capabilities (`CapabilityUse`, `.AvailableTo` / `.AvailableToAll()` on the view-model profile and, since 2026-11-26, as CQRS builder verbs `b.Command<T>().AvailableTo(…)` stored in Cqrs `MessageFeatures`) and YFex.Search

Alternatives as written: `None` (every capability must declare its uses; breaks every existing capability until declared); every use including `UserBuilt` (contradicts the opt-in of ⚑C13)

## 7. ⚑C41 Where the per-event payload read table lives

Proposal as written: **proposal (built 2026-11-26 as option A):** **the Capabilities.Cqrs bridge, through Cqrs `MessageFeatures`.** In the aggregate configuration, `b.Event<T>().ReadablePayload()` (a Capabilities.Cqrs verb, `T : IEvent, IReadableRecord<T>`) stores a typed `EventPayload<T>` as the event's feature; its `object` overloads cast once and call the generated `T.TryRead` / `T.Read` (one virtual call, no reflection, no delegate), and `EventPayloads` (DI, built from the messaging registry) finds it by event type or capability key. Costs: one verb per trigger event, next to the `.AvailableTo(UserBuilt)` that opens it, so it is the ⚑C13 opt-in and is checked at compile time; only hosts with the CQRS bridge see the table; no YFex.Validation change. YFex.Cqrs gained (2026-11-26, with the user's go-ahead) `b.Event<T>()` for single events (before, `Events` listed only `GroupAs<TUnion>()` groups) and `Feature(...)` on the query builder and the new event builder

Alternatives as written: (B) **Validation generator:** the module initializer also calls a `RecordReaders.Register<T>()` for every `[Readable]` type, into a type-keyed table next to `ObjectValidation` and `JsonSchemas`. Automatic and visible to every host (Messaging, MCP servers), but it needs a YFex.Validation edit (generator + runtime), adds an entry for every reader type, and turns the opt-in into a run-time check; the bridge API would stay and could switch to it later. (C) **Cqrs generator:** reader thunks per event on `CompiledMessagingRegistry`. Only CQRS, repeats what Validation already knows, and YFex.Cqrs is being edited (invoker table)

## 8. ⚑C42 Where record access is declared

Proposal as written: **decided 2026-11-26 (user): B; generator side built (uncommitted); Cqrs verbs `.Readable()` / `.Buildable()` on the command and query builders and `.Readable()` on the event builder built 2026-11-26 (uncommitted).** Also in the aggregate configuration, next to `.Validation(...)`: `b.Command<T>().Buildable()`, `b.Event<T>().Readable()` (renamed from RecordAccess 2026-11-26, user). The verbs must be named `Readable` / `Buildable` (the cheap syntax filter, like `.Validation`), so `.ReadablePayload()` cannot carry it; it keeps its `IReadableRecord<T>` constraint. The Validation generator reads the verb at compile time through a marker attribute YFex.Validation owns (no string matching) and emits the same `IBuildableRecord<T>` / `IReadableRecord<T>` into the partial type; records nested in a declared message get access too. Same limit as compiled fluent rules: configuration and type in one project, otherwise an error pointing to the attribute. The attribute stays for types without a configuration (query rows). Cqrs verbs by the event-shapes work, generator side in YFex.Validation

Alternatives as written: (A) attribute only (as built); (C) implied by `.AvailableTo(UserBuilt \| Ai)` (the generator would read Capabilities verbs); (D) attribute plus a diagnostic when an exposed message lacks it (would break every message with the default `Ai \| Search` uses, ⚑C40)

## 9. ⚑C45 Outside consumers in CapabilityUse

Proposal as written: **decided 2026-11-26 (user):** add `Mcp` (outside AI clients call it as a tool through an MCP server the app hosts; separate from `Ai`, our own agent inside the user's session with our confirmation and approval steps) and `PublicApi` (other programs, partners and integrations, through the app's public HTTP API; not the app's own clients). `CapabilityUse` widened to `ushort`. Built in YFex.Capabilities; no YFex MCP server or inbound API host reads them yet, and `AvailableToAll()` now also opens them, so sensitive capabilities list their uses

Alternatives as written: `Api` (would also cover the app's own thin clients); one `Ai` value for our agent and outside agents; adding the values only when a host exists

## 10. ⚑C48 Where invoke by capability key lives

Proposal as written: **proposal (built 2026-11-26):** the gate of every use is in core (`CapabilityGate.Check(key, use, caller)`, scope-aware, same answer as the agent's `CanInvoke`), the dispatch in the bridge (`CqrsCapabilityInvoker.InvokeAsync(key, use, caller, ref args, confirmed)` → `CapabilityInvocation` = `MessageOutcome` or the stopping `ActionGate`), so core stays free of Cqrs and Validation. The agent's `Invoke` is that call with `CapabilityUse.Ai`; `ICapabilityAgentApi` keeps `CanInvoke` only

Alternatives as written: a neutral `ICapabilityInvoker` in core with its own outcome and value-source types (duplicates `MessageOutcome` / `IMemberSource`); core referencing Cqrs

## 11. ⚑C49 What the gate stops before dispatch

Proposal as written: **proposal (built 2026-11-26):** a use the capability lacks → unknown key; `Denied` → stopped; Irreversible → stopped unless the caller passes `confirmed: true` (the Studio passes it when the author confirmed at enact time, our agent after asking the person); a declared approval → **dispatched**, stage 2 checks the approval tokens the message carries and answers `NeedsApproval`. Open: an `IApprovalBound` command cannot be `[Buildable]` today (record access cannot build `Approvals`, YFV0041), so approval commands cannot run by key until Validation skips that member or the invoker attaches tokens

Alternatives as written: stop on `NeedsApproval` too (approvals could never be sent through this path); dispatch everything and leave confirmation to each caller

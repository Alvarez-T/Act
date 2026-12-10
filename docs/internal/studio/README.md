# YFex.Studio — Design

> Status: building 2026-11-27 · prefix ⚑C1–C57 · open 28 · next C-P0
> Kind: infrastructure library family · Repos: YFex.Studio · Origin: 2026-11-25, the user: admins change existing pages, copy a page per tenant, and set up "when X happens, do Y"

## Now

- next: C-P0 — record access, invoker table, capability uses, Studio catalog adapter, `YFex.Revisions` extraction
- waiting on user: ⚑C6, ⚑C16, ⚑C19–C31, ⚑C36–C38, ⚑C43, ⚑C44, ⚑C47, ⚑C51–C57
- blocked: C-P1 by ⚑C25
- blocked: C-P2, C-P3 by ⚑C16
- blocked: C-P6 by ⚑C22
- blocked: C-P7 by ⚑C24
- blocked: C-P8 by ⚑C19
- todo: C-P0 work in YFex.Capabilities, YFex.Cqrs, YFex.Validation and the YFex.Studio skeleton is uncommitted (log 2026-11-27 C-P0)

## Goal

A developer ships pages, commands, queries, events and rule sets. Studio lets users change behavior at run time without code
and only inside what the developer exposed: overlays on developer pages, per-tenant copies that can be ejected to C#, new
screens, and reactions ("notify me on WhatsApp when ACME orders more than 5k"). Every change is data, checked against the
catalog, stored as a revision for a scope, enacted by a person, audited and revertible, and reuses one expression language
(YFex.Expressions), one flow model (YFex.UI ⚑LB31) and one catalog (YFex.Capabilities).
Not: developer code per tenant (YFex.CustomLogic); desktop automation (YFex.Automation); business limits that must always
hold (YFex.Rules).

## Files

| File | Answers |
|---|---|
| [01-catalog-and-flows.md](01-catalog-and-flows.md) | what a user may pick (catalog), triggers, steps, the flow model shared with YFex.UI, the two runners, outcomes, test runs |
| [02-new-screens.md](02-new-screens.md) | users compose new screens: verdict, scope, model, architecture, IR, types, catalog and record access (was `composer-design.md`) |
| [03-page-design-mode.md](03-page-design-mode.md) | changing existing developer pages: extension points, design mode, overlays per scope, locks, the shield, personal layouts |
| [04-reactions.md](04-reactions.md) | event → condition → steps on the server: the WhatsApp scenario, recipients, run-as, loop guard, limits |
| [05-copy-and-eject.md](05-copy-and-eject.md) | copying a page into a per-tenant composed screen; ejecting it to C# as a CustomLogic override; compiled tier; flavors |
| [06-cr1-reactions-plan.md](06-cr1-reactions-plan.md) | C-P1 Reactions plan: done-when, what exists, steps, what it is blocked on |
| [07-overview.md](07-overview.md) | the levels (overlay, copy, eject, new screen, reaction), shared pieces, boundaries, scenarios at a glance |
| [08-decision-details.md](08-decision-details.md) | full text of the ⚑C rows too long for a row |
| [09-new-screens-delivery.md](09-new-screens-delivery.md) | new screens: rendering, security, revisions and extension fields, AI, compiled tier, roadmap, gap table, risks |
| [decisions.md](decisions.md) | every ⚑C decision |
| [log.md](log.md) | what was decided and built, when |

## Phases

| Phase | State | Needs | Builds | Done when |
|---|---|---|---|---|
| C-P0 | building 2026-11-27 | — | catalog and access (was CP0): `[Readable]` / `[Buildable]`, invoker table, capability uses incl. events, Studio catalog adapter (⚑LB33), `YFex.Revisions` extraction | a command is built from values and dispatched by key, AOT-clean; revisions enacted per scope |
| C-P1 | blocked 2026-12-05 by ⚑C25 | C-P0, ⚑C25, ⚑C51, ⚑C52, ⚑C53, ⚑C54, ⚑C55 | reactions (was CR1, plan 06): event and schedule triggers, conditions, `notifications.send` / command steps, run-as, loop guard, quotas, test run | "WhatsApp me when ACME orders > 5k" enacted by a user, runs once per order, audited (06 §1) |
| C-P2 | blocked 2026-12-05 by ⚑C16 | C-P0, ⚑C16, ⚑C20, ⚑C21 | design mode, layout (was CD1): extension points, design surface, hide/move/relabel/require, extension fields, personal layer, locks | a tenant hides and requires fields on a developer page; a user personalizes; another tenant is unaffected |
| C-P3 | blocked 2026-12-05 by ⚑C16 | C-P2, C-P4 | design mode, behavior (was CD2): buttons in slots and page events with flows (client runner) | "Send by WhatsApp" in a row menu runs through CQRS |
| C-P4 | planned | C-P0 | new screens, forms MVP (was P1 of 09 §7) | 09 §7 P1 exit criterion |
| C-P5 | planned | C-P4 | new screens, behavior, data, grids (was P2 of 09 §7) | 09 §7 P2 exit criterion |
| C-P6 | blocked 2026-12-05 by ⚑C22 | C-P5, C-P2, ⚑C22, ⚑C23 | copy (was CK1): copy a page to a composed screen, `Rest` node, base tracking, route overlay | ACME opens its own order screen; a new developer field still appears |
| C-P7 | blocked 2026-12-05 by ⚑C24 | C-P6, ⚑C24 | eject (was CE1): C# emitter to a CustomLogic page, when a real case asks | an ejected copy builds and matches the copy (09 §5 differential test) |
| C-P8 | blocked 2026-12-05 by ⚑C19 | ⚑C19 | field access (was "Field access"): Authorization field access, the shield | the shield hides "Cost" from cashiers in queries, grids and the API |

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex core | used | `RawValue`/`RawType`, `FieldPath`, `StableHash64`, `Consent`, `Contacts`, Localization keys | — |
| YFex.Localization | used | admin-written labels and button texts in the dynamic message layer (02 §5) | — |
| YFex.Validation | used | `[Readable]` / `[Buildable]` → `IReadableRecord<T>` / `IBuildableRecord<T>` (⚑C3, built 2026-11-26, uncommitted); event payload shapes for triggers | ⚑C3, ⚑C13 |
| YFex.Expressions | lacks `TypeShape` → `ExprSchema` | conditions, computed columns, defaults; scope prefixes (⚑LB34) | ⚑C53 |
| YFex.Rules / Rules.Dynamic | used | enforced limits; the Rules panel; promote-to-rule | ⚑C2 |
| YFex.State | used | designer view models, undo history, `ValidationBag` | — |
| YFex.Mvvm | lacks page events | page events (`Loaded`, `Saved`) a page can expose to flows | ⚑C16 |
| YFex.NavigatR | lacks a data-driven route target | scoped route overlay is built (code); a data-driven target "composed screen for this scope" is not | ⚑C23 |
| YFex.UI (+ Forms, DataGrid) | lacks override seams | builders (⚑LB31–LB40); runtime override seams in `YForm` and `YDataGrid`; design-mode surface | ⚑C20, ⚑C21 |
| YFex.Cqrs | lacks field access | invoker table by key (⚑C3); `IExtensible` carrier; field-access check at stage 2 | ⚑C13, ⚑C19 |
| YFex.Messaging | used | events as triggers; outbox and inbox duplicate filter for reactions | ⚑C10, ⚑C13 |
| YFex.Capabilities | used | audiences per capability and per-parameter value policies; overlay registry so composed buttons and screens appear in search and AI (09 §8) | ⚑C13, ⚑C14, ⚑C16, ⚑C32 |
| YFex.Search | used | composed screens, buttons and reactions findable through Capabilities; its catalog provider reads `CapabilityUse.Search` | ⚑C32 |
| YFex.Authorization | lacks field access | `*.enact` and `*.customize` permissions; run-as; field access (who sees or changes a value) does not exist | ⚑C11, ⚑C19 |
| YFex.Authentication | not used | identity is consumed through Authorization and Actors | — |
| YFex.Actors | used | author of each revision; real actor `reaction:{key}` with the existing `ActorKind.Job` (no new kind) | ⚑C11 |
| YFex.Tenancy | used | scope chain and layers; scoped lookup (09 §8, atlas F27) | ⚑C18 |
| YFex.CustomLogic | used | level 3 eject target; compiled page swap and slot injection are the code-side twins of overlays | ⚑C24 |
| YFex.Licensing | fits | "customization" and "reactions" as licensed modules or seat-limited features | ⚑C28 |
| YFex.Audit | used | every enact and rejected attempt; reaction runs with outcome | — |
| YFex.Logging | used | probes through core Diagnostics: runs, skips, failures, latency | — |
| YFex.Privacy | used | classified fields in reaction payloads and test-run traces; masking reused by field access | ⚑C19, ⚑C31 |
| YFex.Time | used | `EffectiveFrom` on trusted time; schedules in the scope's time zone | — |
| YFex.Orchestration | used | multi-step reactions as durable processes (resume, waits, compensation) | ⚑C10 |
| YFex.Jobs | used | schedule triggers; `studio.flow.run` template (09 §8) | ⚑C10 |
| YFex.Resilience | used | step retries; run quota per scope (Notifications ⚑N9 quota) | ⚑C30 |
| YFex.Notifications | used | the `notifications.send` step: templates, `Recipient`, quiet hours, opt-out, consent, per-tenant provider | ⚑C14, ⚑C52 |
| YFex.Inference | fits | a judgment as a condition input | ⚑C6 |
| YFex.Automation | fits | a desktop task exposed as a capability can be a reaction step (legacy systems without API) | ⚑C29 |
| YFex.Persistence | used | device cache of revisions | — |
| YFex.Data | used | revision store SQL (`YFex.Revisions.Data`), extension-bag column | — |
| [YFex.Revisions](../revisions/README.md) (design) | used | screens, overlays and reactions as revision kinds; enact, audit, revert and device sync (09 §3.1) | ⚑C4, ⚑C25, ⚑C26, ⚑C56 |
| YFex.Backup | used | overlays, screens and reactions are tenant data in per-tenant backup and restore | — |
| YFex.Offline | fits | overlays must work offline; reactions on a disconnected site | ⚑C26, ⚑C27 |
| YFex.Installations | fits | signed bundles to sites as the delivery road for revisions | ⚑C26 |
| YFex.Hosting (design) | fits | the reaction runner as a host module on central or the site broker | ⚑C27 |
| YFex.Cluster (design) | fits | one worker per (event partition, tenant) when central has several nodes | ⚑C27 |
| YFex.Web | not used | outbound calls go through Notifications (webhooks) or a capability, never a raw HTTP step | — |
| YFex.EventSourcing | not used | aggregate events reach reactions through Messaging, not directly | — |
| YFex.Files (design) | not used | a later "export file" step would be a Files capability | — |
| YFex.Reports (design) | fits | user-built reports as a Studio level over catalog queries opened to `UserBuilt`; one data-source shape with `ScreenDefinition.Sources`; Studio wraps `YFex.Reports.Designer`'s session; [documents 03](../documents/03-reports.md) ⚑RP2, ⚑RP8, ⚑RP10 | — |
| YFex.Cryptography | not used | signing of distributed revisions belongs to Installations | — |
| YFex.Networking, Devices, System, Profiling, Security | not used | no user-authored logic over them; personal layouts are not profile signals | — |
| YFex.Provisioning, Installer, Xml | not used | infrastructure lifecycle or document format, nothing a user composes | — |

## Requests

Each owner decides the shape; Change names where the owner recorded it when it did.

| ⚑ | Owner | Owner ⚑ | Change | Breaking | Needed by |
|---|---|---|---|---|---|
| ⚑C3, ⚑C13 | YFex.Validation | — | `[Readable]` / `[Buildable]` + `IBuildableRecord<T>`; built 2026-11-26 (02 §7.2) | no | C-P0 |
| ⚑C3, ⚑C19 | YFex.Cqrs | — | invoker table built 2026-11-26, keyed by message type (capability key → invoker in YFex.Capabilities.Cqrs, 02 §7.2); `IExtensible` carrier; field-access check at stage 2 | no | C-P0, C-P2 |
| ⚑C13, ⚑C14, ⚑C16, ⚑C32 | YFex.Capabilities | — | audiences per capability replacing `Hidden`; per-parameter value policy; events in the catalog; dynamic overlay registry so tenant admins narrow audiences and policies at run time | yes (`Hidden` replaced, ⚑C32) | C-P0 |
| ⚑C32 | YFex.Search | — | `CapabilityCatalogProvider` reads `CapabilityUse.Search` instead of `CapabilityFlags.Hidden` (+ its test) | yes, with Capabilities | C-P0 |
| ⚑C11, ⚑C19, ⚑C51 | YFex.Authorization | — | field access policies (see, change) evaluated on the server; run-as resolution for reactions (⚑RA2 pattern, real actor `reaction:{key}`), recorded there as ⚑RA12 | no (additive) | C-P1, C-P2 |
| ⚑C52 | YFex.Notifications | — | `SendNotification` command + `notifications.send` capability, recorded there as ⚑N31 | no | C-P1 |
| ⚑C53 | YFex.Expressions | — | `ExprSchema.FromShape(TypeShape)` + a reader over a payload, recorded in [expressions/README](../expressions/README.md) | no | C-P1 |
| ⚑C16, ⚑C20 | YFex.UI.Forms | — | `IFormConfiguration<TModel>` (⚑FM62) becomes `IViewConfiguration<T>` (model or page, ⚑FM64) with customization rights, extension fields, slots and events; `FormLayer.Composer` → `Studio`; data grid and details read it | yes, on the unmerged branch only | C-P2 |
| ⚑C20 | YFex.UI DataGrid | — | runtime column overrides and extra computed columns from the owner | no | C-P2 |
| ⚑C21 | YFex.UI | — | design-mode surface, planned 2026-11-29 in [studio-design-mode](../../../../YFex.UI/docs/plans/studio-design-mode/README.md) (⚑DZ1–DZ44: `YDesignSurface` + `IDesignHost`, `YPalette` looks, inspector on `YForm`, `DesignEdit`/`IDesignSession`; Studio adds `YFex.Studio.Designer` and `YFex.Studio.Avalonia`, ⚑DZ31) | `YPalette` `Layout` → `Look`, `PropertyEditorRegistry` removed (inside YFex.UI) | C-P2 |
| ⚑C16 | YFex.Mvvm | — | page events a view model exposes to flows | no | C-P3 |
| ⚑C23 | YFex.NavigatR | — | data-driven route target per scope (composed screen) | no | C-P6 |
| ⚑C12 | YFex.Messaging | — | event metadata for reactions: origin reaction id and cascade depth on the call context | no | C-P1 |
| ⚑C18 | YFex.Tenancy | — | generic scoped lookup out of `CustomLogicRegistry` (09 §8) | no | C-P2 |
| ⚑C25 | Rules.Admin, [YFex.Revisions](../revisions/README.md) | — | extract `YFex.Revisions` earlier than the old Studio P3 (reactions are the second consumer), recorded in [validation 13](../validation/13-phases-and-acceptance.md) "Requests from YFex.Studio"; proposed in the Revisions design as ⚑RN1 | rename (⚑C5) | C-P1 |
| ⚑C39 | YFex.Installer (orientation) | — | release bundles name a flavor per scope; packages of a tenant flavor are served only to that tenant's installations | no (design not written) | — |

# YFex.Authorization consolidation — Design

> Status: building 2026-10-02 · prefix ⚑Z1–Z21, ⚑ZD1–ZD22, ⚑AP1–AP9, ⚑RA1–RA12 · open 2 · next Z-P7c
> Kind: infrastructure library · Repos: YFex.Authorization, YFex, YFex.Cqrs, YFex.Messaging, YFex.Rules, YFex.Capabilities, YFex.Search, YFex.NavigatR, YFex.State · Origin: 2026-10-02, consolidation of every "who may do/see what" mechanism around YFex.Authorization

## Now

- next: Z-P7c — `Denial.ToWhy` → core `WhyReport` for a "why" control (⚑Z21)
- waiting on user: ⚑RA9, ⚑RA12
- blocked: Z-P7b by ⚑RA9

## Goal

One home (YFex.Authorization) and one question for every "who may do/see what" mechanism: permissions are declared once (catalogs,
message configuration, screens, view-model commands, sensitive data), compiled at startup into one policy table, and asked at run
time through one evaluator by every dispatcher, route, command, search and AI surface, with typed verdicts, signed snapshots,
approvals, impersonation and events through the core probes. It removes the seams of 01 §3 (D1–D19): unenforced message
permissions, a second Cqrs authorizer vocabulary, transport-bound versions and snapshots, private approval tokens. Full text: 11.
Not: offline topology and protection of cached data ([offline](../offline/README.md)), authentication and accounts
([authentication](../authentication/README.md)), the actor types (now [actors](../actors/README.md)), Jobs' execution policy (⚑Z16).

## Files

| File | Answers |
|---|---|
| [01-current-state-and-inventory.md](01-current-state-and-inventory.md) | every seam with paths, defects D1–D19, false positives, test baseline |
| [02-target-model.md](02-target-model.md) | home, layering, ownership table, thin adapters, public surface |
| [03-permissions-and-evaluation.md](03-permissions-and-evaluation.md) | catalogs, interned ordinals + `PermissionSet`, caller context + sources, `Requirement`/`CompiledPolicy`, verdict + `[Union]` `Error`, startup validation, analyzers, budgets |
| [04-gates-messages-routes-capabilities.md](04-gates-messages-routes-capabilities.md) | CQRS single gate (before/after), Rules.Admin, NavigatR, view-model commands, Capabilities/Search/AI, HTTP |
| [05-snapshots-versions-signals.md](05-snapshots-versions-signals.md) | what moves out of Messaging.Rpc, signed `PermissionSnapshot`, client + offline hook, signals |
| [06-approvals-grants-impersonation.md](06-approvals-grants-impersonation.md) | approvals (from Rules), temporary grants + core `ValidityPeriod`, impersonation, `ActorContext`, justification |
| [07-data-access-privacy-audit-logging.md](07-data-access-privacy-audit-logging.md) | reveal = classification × requirement, one reveal family, consent ≠ permission, logging, events through core probes |
| [08-old-to-new-mapping.md](08-old-to-new-mapping.md) | every old type/member → new, with phase |
| [09-phases-and-acceptance.md](09-phases-and-acceptance.md) | working rules, what each phase builds and its acceptance checks, documentation updates |
| [10-run-as-context.md](10-run-as-context.md) | a caller for a stored actor (Jobs, Studio reactions): resolver, sources, recording, ⚑RA |
| [11-why-model-example.md](11-why-model-example.md) | why, the mental model, one example end to end, open questions, scope boundaries |
| [12-decision-details.md](12-decision-details.md) | full wording of the shortened decision rows and the context of each decision group |
| [decisions.md](decisions.md) | every ⚑Z, ⚑ZD, ⚑AP, ⚑RA decision |
| [log.md](log.md) | what was built, when, tests; older entries in [log-archive.md](log-archive.md) |
| [../authorization-design.md](../authorization-design.md) | the original Authorization design, superseded by this one (kept as written) |
| [../authorization-capabilities-overview.md](../authorization-capabilities-overview.md) | the original Authorization + Capabilities overview, superseded by this one (kept as written) |

## Phases

| Phase | State | Needs | Builds | Done when |
|---|---|---|---|---|
| Z-P0 | pushed 2026-12-04 | — | leaf contracts: actor types in `.Public`, core `ValidityPeriod`, leaf guard, Rules → `.Public` reference | 09 §2 acceptance |
| Z-P1 | pushed 2026-12-04 | Z-P0 | catalog syntax, interned ordinals + `PermissionSet`, `[Union]` requirement and verdict, sources, renames, AspNetCore middleware, generator, Testing, Benchmarks | 09 §3 acceptance |
| Z-P2a | pushed 2026-12-04 | Z-P1 | one message gate on every dispatcher, fail-closed startup check, `Denied` events | 09 §4 acceptance |
| Z-P2b | pushed 2026-12-04 | Z-P2a | `[Union]` Cqrs `Error`, RPC wire v4 | 09 §5 acceptance |
| Z-P3a | pushed 2026-12-04 | Z-P2b, ⚑ZD1 | versions, signals, context cache and snapshot moved to Authorization; `UseServerPermissions()` online; actor writers | 09 §6.1 acceptance |
| Z-P3b | pushed 2026-12-04 | Z-P3a, ⚑ZD8 | signed snapshots on YFex.Cryptography and YFex.Installations, offline restore | 09 §6.2 acceptance |
| Z-P4a | pushed 2026-12-04 | Z-P2b, ⚑ZD14 | typed `Permission` in Rules, RuleAdmin catalog, gate requirements | 09 §7.1 acceptance |
| Z-P4b | pushed 2026-12-04 | Z-P4a | approval tokens v2, `.RequireApproval`, the Approve command, `IPermissionDirectory`, policy sources, separation of duties | 09 §7.2 acceptance |
| Z-P4c | pushed 2026-12-04 | Z-P4b | Rules.Admin approval-policy table (`YFex.Rules.Approvals`) | 09 §7.3 acceptance |
| Z-P5 | pushed 2026-12-04 | Z-P2b | Capabilities, Search, NavigatR on compiled policies; view-model command gate | 09 §8 acceptance |
| Z-P6 | pushed 2026-12-04 | Z-P1 | tenant impersonation policy gate, restrictions, RPC parity | 09 §9 acceptance |
| Z-P7a | pushed 2026-12-04 | ⚑Z20 | site presence requirement | 09 §10.1 acceptance |
| Z-P7b | blocked 2026-11-04 by ⚑RA9 | ⚑RA9, ⚑RA12 | run-as resolver for a stored actor (Jobs D2b, Studio CR1 step R6) | 09 §10.2 acceptance |
| Z-P7c | planned | ⚑Z21 | reasons for denials (`Denial.ToWhy`) | 09 §10.3 acceptance |
| Z-P7d | planned | — | temporary grants, justification, Audit emission, `YFex.Authorization.Data`, user impersonation, Privacy reveal: each with its feature | 09 §10.4 |

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex core | used | `ValidityPeriod`, `TenancyPath`, `Hash256`, core probes for events | ⚑Z13, ⚑Z17 |
| YFex.Actors | used | actor types moved out of `.Public` | ⚑RA8 |
| YFex.Cqrs | used | configuration verbs record requirements; `[Union]` `Error`; approval gate | ⚑Z5, ⚑Z11, ⚑AP4 |
| YFex.Cqrs.Approvals | used | the Approve command; approval declarations for 4c | ⚑ZD15, ⚑AP6 |
| YFex.Messaging | used | every dispatcher asks the one gate; RPC snapshot issuer and headers | ⚑Z5, ⚑ZD9 |
| YFex.Rules | used | typed permissions, approval-policy table host (store, row document, diff, signing hooks, sync) | ⚑Z2, ⚑AP1 |
| YFex.Cryptography | used | approval token and snapshot signatures | ⚑ZD8, ⚑ZD19 |
| YFex.Installations | used | signed bundles, evidence keys, publisher endorsement | ⚑ZD8, ⚑ZD19 |
| YFex.Time | used | trusted time for snapshot validity | ⚑ZD10 |
| YFex.Offline | used | signed rule data, offline replay origin, site tokens | ⚑ZD3, ⚑AP8 |
| YFex.Tenancy | used | impersonation switch, `TenancyPath` scopes | ⚑Z14, ⚑AP3 |
| YFex.Capabilities | lacks policy-source lookup for "needs approval" | search/AI gate on compiled policies | ⚑AP7 |
| YFex.Search | used | filter-before-rank on `IsVisible` | ⚑Z8 |
| YFex.NavigatR | used | route gate with verdict text | ⚑Z8 |
| YFex.State | used | `__OnCanExecute_<Command>` hook | ⚑Z19 |
| YFex.Validation | used | violations; generated `ApplyServer` codes | ⚑Z11 |
| YFex.Localization | used | permission titles, `ApprovalPolicyText` | ⚑AP5 |
| YFex.Persistence | used | device cache of the approval-policy table | ⚑AP8 |
| YFex.Audit | used | reads the actor; rule audit sink | ⚑Z3, ⚑RA7 |
| YFex.Privacy | used | reveal = classification × requirement | ⚑Z15 |
| YFex.Logging | used | verbose override stays in Logging | ⚑Z13 |
| YFex.Jobs | used | execution policy untouched; run-as consumer | ⚑Z16, ⚑RA5 |
| YFex.Studio | fits later | reactions run as their author; editor screen for the policy table | ⚑RA12 |
| YFex.UI | fits later | data grid for a policy-table editor | ⚑AP1 |
| other libraries of the map | not used | no role in policy lookup or publishing | — |

## Requests

| ⚑ | Owner | Owner ⚑ | Change | Breaking | Needed by |
|---|---|---|---|---|---|
| ⚑AP7 | YFex.Capabilities | — | `ActionGate.NeedsApproval` resolves the declared approval through the registered `IApprovalPolicySource`s (caller scope, now) instead of only `RulesStage.DeclaredApproval` | no | — |

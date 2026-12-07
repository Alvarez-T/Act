# Ecosystem fit: reuse, integrations and placement

These rules apply to every project kind, whenever you design a library, a phase or a feature, or change what an existing library does. YFex projects are boundaries with their cross-cutting concerns separated. The user decides where each piece lives, so every fit you find becomes a decision for them.

## Why the ecosystem exists

The user's aim (2026-11-13): a complete base for building any system, small or large, quickly. Agents work easier and safer because they reuse what exists instead of inventing it. The ecosystem depends on no third party, **nor on AI itself**: every library has one clear function, so a person can maintain all of it by hand if AI becomes unavailable, expensive or restricted.

- Prefer an existing library over new code, and keep boundaries clean even when a shortcut is cheaper now: boundary erosion is what breaks this aim.
- Never introduce a structure only an AI could maintain: hidden coupling, generated code without a readable contract, code that needs the whole tree in your head.
- This is why the rules below insist on strict boundaries, a ⚑ decision before building, and the atlas.

## 1. Check every library before designing

- Read the [infrastructure map](../infrastructure-map.md) in full, the open findings in the [atlas](../../atlas/README.md) (`atlas.json`, `findings`), and the folders under `docs/internal/` that are still designs.
- Go through each library and design in the map, not only the ones you expect to need. Give each one an outcome:
  - **used**: what it does for this design;
  - **fits, the library lacks a feature**: what that library would have to add;
  - **better placement**: a piece of this design belongs in that library or design (or one of its pieces belongs here);
  - **not a fit**: one line saying why.
- Consider useful outside libraries too. A third-party package is a decision under the dependency rule of [infrastructure](infrastructure.md).

### The same feature may already exist under another name

Before you add a feature or extend one (an option, a builder verb, a hook, an extension point, a registry or lookup table, a carrier for another library's settings), search every YFex library for something with the same meaning. Search by what it does, not by the name you had in mind: the existing one may be called differently (`Features` vs "extension slot", `Policy` vs "options", `Slot` vs "registry").

- Search with the RoslynMcp tools (`get_names`, `find_implementations`, `get_extension_methods_for`) and grep, and read the owning library's `AGENTS.md` and README.
- When you find one, compare it with your proposal: does it already cover the case, how do callers write it, does it follow the layer order, is it AOT-safe, who else uses it.
- **The existing one is as good or better:** use it. If you already built your own, move your code onto the existing one and remove yours. This needs no decision.
- **Yours is better:** don't keep both. Record a ⚑ decision to replace the existing one (§2), with both versions shown in code and the callers that would move.
- **The existing one almost fits:** propose the missing piece to its library (§2, "the library lacks the feature") instead of building a second mechanism.
- Say what you found in your answer, including when you found nothing.

Example: per-message settings of a library above YFex.Cqrs go into Cqrs `MessageFeatures` through an extension verb on the command builder (`builder.Feature(...)` / `GetFeature<T>()`, as YFex.Offline's `.Offline(...)` does). A separate options object on the host was proposed once and is the wrong default.

Example: a per-message option whose effect is generated code (compiled rules, a generated interface on the type) is declarable in the aggregate configuration too, not only as an attribute. The generator reads the builder verb at compile time and writes the code into the `partial` type, as YFex.Validation compiles `b.Command<PublishTable, long>().Validation(v => …)` rules into `PublishTable` (`YFex.Rules.Admin/RuleAdminSetup.cs`). The generator recognizes the verb by a name and a marker type or attribute its own library owns (`.Validation(Action<ValidationBuilder<T>>)`, `.Buildable()` marked `[BuildableVerb]`), never by a method name chosen by a library above it. Only the configuration and the type in different projects needs the attribute (report that case as a diagnostic). "It is compile-time, so it must be an attribute" was wrongly claimed once for what is now `[Readable]` / `[Buildable]` (studio ⚑C42).

### Owners to check before you write it yourself

Building any of these yourself is a decision for the user, never a default. "(design)" marks an owner that is only designed: a fit with it is still a decision, recorded in both designs. Status and documents per owner are in the map.

**Core types and contracts** (`YFex/src/YFex`)

| You are about to write | Owner to check |
|---|---|
| a value type or contract that several libraries name; money, quantities, units, percentages, validity periods | YFex core |
| consent levels or a consent store | core `Consent` (`IConsentStore`); the file store in YFex.Profiling |
| e-mail or phone value types | core `Contacts` |
| user-facing message text, message catalogs, typed message keys, translations | core `Localization` key types and contracts; `YFex.Localization` engine and generator (atlas F12, ⚑LZ) |
| a canonical byte form for signing or hashing | core `ICanonicalValue<T>`; the writer and hashing in YFex.Cryptography |
| field paths for errors | core `Paths` |

**Observability and machine knowledge**

| You are about to write | Owner to check |
|---|---|
| log lines, operation timing, traces, metrics | `YFex.Diagnostics` probes in core; the engine, `Meter` and `Activity` bridges in YFex.Logging |
| alerts, incidents, on-call routing | YFex.Logging alerts (design) with YFex.Notifications (atlas F07) |
| durable, tamper-evident facts of who changed what | YFex.Audit |
| machine, session, hardware or display telemetry; consent-gated batches | YFex.Profiling (pipeline); YFex.System (system snapshots, platform info) |
| user or device profile and behaviour signals | YFex.Profiling |
| security inspection, capture, threat intelligence | YFex.Security |
| classification, masking, scrubbing text, erasure of personal data | YFex.Privacy |
| health, readiness, drain of a service | YFex.Cluster and YFex.Hosting (both design; atlas F22) |
| who acted; actor stamps on records | YFex.Actors |

**Identity, access and trust**

| You are about to write | Owner to check |
|---|---|
| accounts, sign-in, sessions, tokens, one-time codes, passkeys | YFex.Authentication |
| permissions, roles, approval tokens, impersonation | YFex.Authorization |
| allow / deny / needs-approval decisions, tiers, limits, policies an operator changes at run time | YFex.Rules (verdicts, `YFex.Rules.Dynamic`) and a Cqrs `IDecisionBound` command |
| approvals, two-person sign-off | Rules `NeedsApproval`, Cqrs `IDecisionBound`, Authorization approval tokens |
| a feature limited by license, seats, activation | YFex.Licensing |
| identity of an installed copy, enrollment, trusted peers, signed bundles to sites | YFex.Installations |
| tenant or scope identity, per-scope settings and overrides | YFex.Tenancy (atlas F27); tenant registry, home region and residency in YFex.Tenancy.Registry (design) |
| a different implementation for one tenant or scope | YFex.CustomLogic |
| hashing, signatures, keys, certificates, sealed bytes, secrets at rest, key derivation | YFex.Cryptography |
| expiry, or any security decision that depends on time | YFex.Time (contracts in core `Time`) |

**Commands, decisions and data shape**

| You are about to write | Owner to check |
|---|---|
| an admin API, commands and queries, idempotency, caching of query results | YFex.Cqrs |
| field and range checks on specs, settings or input | YFex.Validation (`[Validatable]`) |
| a formula or expression language | YFex.Expressions |
| screens or logic that end users compose | YFex.Studio (design; was YFex.Composer) |
| discoverable actions for search, UI or AI | YFex.Capabilities |
| a search box, search providers, ranking | YFex.Search |

**Workflows, time and failure**

| You are about to write | Owner to check |
|---|---|
| a multi-step run, a step ledger, resume after a crash, waits, timeouts, compensation | YFex.Orchestration (`ProcessManager<TState>`, sagas, durable waits) |
| a periodic pass, a timer loop, a `BackgroundService` with `PeriodicTimer`, a cron time | YFex.Jobs (`[Interval]`, `[Cron]`, `[Retry]`) |
| retries, backoff, per-attempt timeouts, a breaker | YFex.Resilience |
| an event-sourced write model, projections, snapshots | YFex.EventSourcing |
| offline modes, signed offline envelopes, budgets, offline sign-in, a site broker | YFex.Offline |
| leases, one worker per key or tenant, node list | YFex.Cluster (design) |

**Storage, files and communication**

| You are about to write | Owner to check |
|---|---|
| app-state storage, a key-value store, a durable queue, a cache | YFex.Persistence |
| an outbox, inbox, journal, ledger or duplicate filter | the existing ones (atlas F09): YFex.Persistence, YFex.Messaging |
| SQL, row mapping, bulk writes, schema migrations | YFex.Data |
| which database holds a tenant, replicas, failover | YFex.Data.Placement (design) |
| backup, restore, retention of backups | YFex.Backup |
| remote file stores, partner file exchange | YFex.Files (design) |
| XML documents from typed models | YFex.Xml (`YFex/src/XML`) |
| a PDF, DOCX or Markdown reader/writer, page layout, fonts, a document preview | YFex.Documents (design) |
| a report, a printable form, a mail merge, a label layout, a scheduled export | YFex.Reports (design) |
| barcode or QR encoding | YFex.Barcodes (design; today internal to YFex.UI core) |
| label printer commands (ZPL, EPL, DPL, TSPL), receipt printer commands (ESC/POS) | YFex.Devices `Peripherals.Printing` |
| an outbound HTTP API client, per-scope endpoints and credentials, OAuth tokens | YFex.Web |
| events between modules or nodes, RPC, offline command queue | YFex.Messaging |
| a message to a person (e-mail, SMS, WhatsApp, chat, push, in-app) | YFex.Notifications |

**Hosting, operations and devices**

| You are about to write | Owner to check |
|---|---|
| a background service host, module profiles, tray or CLI control | YFex.Hosting (design) |
| creating or scaling servers, databases and regions from the vendor's control plane | YFex.Provisioning (design) |
| installing products, firewall rules, self-update | YFex.Installer (design) |
| network conditions, probes, discovery, DNS, SNMP, Telnet | YFex.Networking |
| serial ports, POS peripherals, scales, GPS, Bluetooth, device drivers | YFex.Devices |
| coordinates, distances, areas, geofences, GPS tracks, geocoding, routes, map tiles or a map control; floor plans, shelf or room locations and their codes | core geography types and the geography library (design, name pending ⚑GEO42) |
| desktop or AI automation, task graphs, AI agent steps | YFex.Automation |

**UI**

| You are about to write | Owner to check |
|---|---|
| reactive state, undo history | YFex.State |
| a ViewModel base, page lifecycle | YFex.Mvvm |
| navigation between screens | YFex.NavigatR |
| UI controls or UI contracts for several frameworks | YFex.UI (atlas F11) |

## 2. Record each fit as an open decision

- Every integration you found goes into the design's decision table as a ⚑ row, pending, with its options and costs. Never skip one silently. "Optional", "not needed yet", YAGNI or "that project is concluded" are reasons you may give in the row; they are not reasons to leave the row out. YAGNI ([all-projects](all-projects.md)) limits new abstractions. It never justifies skipping an existing library.
- **The library lacks the feature:** first explain to the user what is missing and why. Then record the request in the owning library's own plan, as a pending ⚑ row naming the asker next to what it already plans: what it must add, whether the change is breaking, and which of its phases it fits. List it in the design's "requests to other libraries" table and mark the consumer's step blocked on it. No stop-gap and no private substitute in the consumer, and never offer "build it in X first" as the consumer's recommendation: the owner may already have its own design and phases, so each library decides its own order (user, 2026-11-27).
- **A piece fits better elsewhere:** record a decision that names where it would fit, even when that project is already concluded and the move needs an adjustment or a breaking change.
- **An optional library:** when your design keeps a library optional, the fallback is a decision too. A private fallback engine (a runner "for when Orchestration is absent") duplicates that library.
- Until the user answers, the decision stays pending and you design around the recommended option. Don't build the alternative.

## 3. Existing libraries

- The same applies to code you read or change. When a function belongs in another library, or the same functionality exists in two or more libraries and could become one shared library or move to its owner, report it to the user with file:line evidence. Add or update an atlas finding, and record a ⚑ decision in the owning design when one exists. Don't refactor outside the task.
- When a library or design lands, check the earlier designs and atlas findings that wanted it ("library missing", "when X exists"), and report each new fit as a decision.

## 4. Design documents

A design folder's `README.md` holds:

- a status line naming its decision prefix and range. Search `docs/` for `⚑<prefix>` first, so the prefix is unused;
- an **ecosystem fit** table covering every library in the map: library, outcome (§1), role or reason, decision ([hosting 05](../../internal/hosting/05-ecosystem-integration.md) is the model);
- a **requests to other libraries** table: library, change, breaking or not, decision, phase that needs it;
- the decision table: ⚑ id, topic, proposal, rejected alternatives, where it is explained. Each decision is pending until the user answers;
- a **phases** table whose Needs column names, as ids, every decision and phase each phase waits for, with a link to the other design's file when the id is not this design's. No dependency is written as prose.

The exact format, and the `ydoc` commands that record the user's answers (`ydoc ok ⚑…`) and re-derive what they unblock, are in the `yfex-doc-format` skill.

When a design is proposed, the summary to the user lists the pending integration and placement decisions first.

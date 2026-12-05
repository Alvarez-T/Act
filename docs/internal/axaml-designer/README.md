# YFex AXAML designer and IntelliSense — Design

> Status: building 2026-07-27 · prefix ⚑AX1–10 · open 1 · next AX-P6
> Kind: app/tool (Visual Studio extension, personal use) · Repos: YFex.Axamly · Origin: 2026-07-27, the user wanted AXAML completion and a live previewer in VS 2026

## Now

- next: AX-P6 — run the designer and go-to-definition live in VS and fix what fails
- waiting on user: ⚑AX9
- blocked: AX-P10 by ⚑AX9
- todo: the stale `<see cref="MemoryThresholdBytes"/>` in `PreviewerProcess.RecycleRequested` (02 §4)

## Goal

AXAML IntelliSense (completion, squiggles, go-to-definition) and a design-time previewer for Avalonia `.axaml` files in Visual
Studio 2026 (v18 Insiders). An IDE-agnostic completion engine does the work; the VSIX is a thin shell over the VS editor APIs.
The previewer runs Avalonia's own design host in a separate process and paints its frames in a split view next to the editor.
Not: a runtime library (nothing here ships in apps), and not the VSIX build and VS API notes, which are in [axaml-vsix](../axaml-vsix/README.md).

## Files

| File | Answers |
|---|---|
| [01-intellisense.md](01-intellisense.md) | engine/shell split, projects, what completion and validation cover, known gaps |
| [02-designer.md](02-designer.md) | design-host process, wire protocol, editor embedding, surface, tests, editor gotchas |
| [decisions.md](decisions.md) | every ⚑AX decision |
| [log.md](log.md) | what was built, when, commits, tests |

## Phases

| Phase | State | Needs | Builds | Done when |
|---|---|---|---|---|
| AX-P1 | pushed 2026-07-28 | — | Milestones 1–2: engine, dnlib metadata provider, async completion, `axaml` content type, inherited members + filter bar | completion shows in VS on `.axaml` (user confirmed 2026-07-27) |
| AX-P2 | pushed 2026-10-17 | — | Milestone 4: binding paths in `x:DataType` scope, enum values, markup extensions incl. bindings, squiggles, `{`/`}` auto-insert | engine tests green; VSIX builds |
| AX-P3 | pushed 2026-10-17 | — | Milestone 5: attached properties, styles/selectors/setters, go-to-definition (F12, Ctrl+Click), more validation | `YFex.CompletionEngine.Tests` 35/35 |
| AX-P4 | pushed 2026-10-17 | — | Designer: vendored protocol, design-host process, `.axaml` editor factory with split view, error list and squiggles, dockable detach | `YFex.Previewer.Tests` 14/14 incl. a real host frame |
| AX-P5 | pushed 2026-10-17 | — | Designer performance pass: memory watchdog, send gate, deduped updates, 500 ms debounce, Interactive toggle, Refresh, VS-themed toolbar | VSIX builds |
| AX-P6 | planned | — | Live check in VS: frame rendering, run-target resolution, build pause/restart, detach tool window, design-time squiggles, go-to-definition | each item seen working in VS, or fixed |
| AX-P7 | planned | — | Milestone 3: `ProcessAvaloniaResources` (x:Keys from referenced assemblies' `!AvaloniaResources`) and a live-document x:Key scan | `StaticResource`/`DynamicResource` complete keys from references and the open file |
| AX-P8 | planned | — | Binding gaps: `TemplateBinding` path (templated parent's type), named binding arguments (`Mode=`, `Converter=`), type-aware filtering | engine tests for each |
| AX-P9 | planned | — | QuickInfo (hover) for types and properties | hover shows type and member info in VS |
| AX-P10 | blocked 2026-12-04 by ⚑AX9 | ⚑AX9 | YFex design tokens and resource keys through the `TokenProvider` / `ResourceKeyIndex` seams | tokens complete from the source ⚑AX9 picks |

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex.UI | fits later | source of design tokens and resource keys for completion (AX-P10) | ⚑AX9 |
| YFex.Logging | not used | the VSIX uses a self-contained logger | ⚑AX4 |
| every other library in the infrastructure map | not used | a VS extension (net472 / netstandard2.0) with no YFex runtime references | — |

## Requests

| ⚑ | Owner | Owner ⚑ | Change | Breaking | Needed by |
|---|---|---|---|---|---|
| ⚑AX9 | YFex.UI | — | expose its design tokens and resource keys in a form the engine can read at design time | no | AX-P10 |

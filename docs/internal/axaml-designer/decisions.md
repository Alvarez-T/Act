# YFex AXAML designer and IntelliSense — Decisions

| ⚑ | State | Topic | Decision | Alternatives | Where |
|---|---|---|---|---|---|
| ⚑AX1 | decided 2026-07-27 | Engine and shell | IDE-agnostic engine (netstandard2.0, no VS references) plus a thin VSIX shell, as AvaloniaVS does | all logic in the VSIX (not testable headless) | [01 §1](01-intellisense.md) |
| ⚑AX2 | decided 2026-08-17 | Preview model | Avalonia's design-mode host in a separate process, frames painted in VS | screenshot the running app, the WPF/MAUI model (needs the app running; no design mode) | [02 §1](02-designer.md) |
| ⚑AX3 | decided 2026-08-17 | Where the design host comes from | the app's Avalonia NuGet package (`tools/<tfm>/designer`); the user's apps consume Avalonia from NuGet | a host built from Avalonia source (`C:\Dev\Avalonia`) | [02 §2](02-designer.md) |
| ⚑AX4 | taken 2026-08-17 | Logger in the VSIX | self-contained `PreviewerLog` with PID stamps; flagged to the user, revisitable | Serilog (risk packaging it in a net472 VSIX); YFex.Logging (same risk, no gain in an IDE extension) | [02 §3](02-designer.md) |
| ⚑AX5 | taken 2026-08-17 | WPF controls without XAML | code-only WPF controls; flagged to the user, revisitable | `.xaml` files (no XAML compile in the non-SDK VSIX project) | [02 §3](02-designer.md) |
| ⚑AX6 | taken 2026-08-17 | Detach | dockable `ToolWindowPane` that re-parents the same `PreviewControl`; one host process | a floating WPF `Window` owned by VS (first version, replaced the same day) | [02 §3](02-designer.md) |
| ⚑AX7 | taken 2026-08-27 | Input in the preview | static by default: `Interactive` off, clicks do not run commands, as in Avalonia's own previewer; a toolbar toggle opts in | always forward input (clicks fire commands and handlers at design time) | [02 §3](02-designer.md) |
| ⚑AX8 | taken 2026-08-13 | Selector class names | `.foo` class-name completion stays empty | collect class names from styles in the document and references (cost: a scan for little gain) | [01 §5](01-intellisense.md) |
| ⚑AX9 | open | Source of YFex tokens and resource keys | a design-time manifest that YFex.UI writes at build time, read by `TokenProvider` / `ResourceKeyIndex` | a naming convention (no contract, guesses); an attribute on token members (needs reflection over YFex.UI) | [01 §5](01-intellisense.md), README Requests |
| ⚑AX10 | taken 2026-10-17 | Host memory | restart the design host when it grows 3 GB past its baseline or passes 6 GB | a fixed 1.5 GB limit (first version: restart loops for big apps); no limit (the user saw 16 GB) | [02 §4](02-designer.md) |

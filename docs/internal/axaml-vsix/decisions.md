# YFex AXAML VSIX — Decisions

| ⚑ | State | Topic | Decision | Alternatives | Where |
|---|---|---|---|---|---|
| ⚑VX1 | taken 2026-07-27 | Project format | classic non-SDK VSIX project on net472, built with Visual Studio's MSBuild | SDK-style project built with `dotnet` (cannot run the VSSDK packaging targets) | [01 §1](01-build-and-packaging.md) |
| ⚑VX2 | taken 2026-07-27 | SDK package version | VS SDK 17.x packages on VS 18 (the editor API is stable) | 18.x preview packages (Insiders churn) | [01 §2](01-build-and-packaging.md) |
| ⚑VX3 | taken 2026-08-17 | Package load | `RegisterWithCodebase=true`, so the pkgdef carries a `CodeBase` | no `CodeBase` (package fails to load); GAC install (needs admin, breaks side-by-side) | [01 §3](01-build-and-packaging.md) |
| ⚑VX4 | taken 2026-08-17 | Version per build | bump the manifest `Identity Version` by hand on every installed rebuild | keep one version (stale side-by-side installs break assembly resolution) | [01 §4](01-build-and-packaging.md) |
| ⚑VX5 | taken 2026-08-13 | Go-to-definition reference | `Microsoft.VisualStudio.LanguageServices` 4.8.0 with `ExcludeAssets=runtime`; VS supplies the runtime assembly | a newer package matching VS 18 (Insiders churn; MSB3277 warnings are benign) | [01 §2](01-build-and-packaging.md) |
| ⚑VX6 | open | Debug symbols in the VSIX | keep `IncludeDebugSymbolsInVSIXContainer=true` until axaml-designer AX-P6 passes, then drop it for release builds | keep it always (bigger VSIX, no cost for personal use); drop it now (editor-pane exceptions lose line numbers) | [01 §4](01-build-and-packaging.md) |

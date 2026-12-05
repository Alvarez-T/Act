# YFex AXAML VSIX — build and VS API — Design

> Status: building 2026-07-27 · prefix ⚑VX1–6 · open 1 · next VX-P3
> Kind: app/tool (Visual Studio extension packaging) · Repos: YFex.Axamly · Origin: 2026-07-27, the VSIX that ships the [AXAML designer and IntelliSense](../axaml-designer/README.md)

## Now

- next: VX-P3 — a release build without the diagnostic symbols, once ⚑VX6 is answered
- waiting on user: ⚑VX6

## Goal

How `YFex.Vsix` (classic non-SDK project, net472) is built, packaged and loaded by Visual Studio 2026 (v18 Insiders), and the VS
SDK API facts it depends on. **It builds only with Visual Studio's MSBuild**: `dotnet` cannot run the VSSDK packaging targets.
Not: what the extension does, which is in [axaml-designer](../axaml-designer/README.md).

## Files

| File | Answers |
|---|---|
| [01-build-and-packaging.md](01-build-and-packaging.md) | the build command, the non-SDK project setup, what goes into the VSIX, package load and versioning |
| [02-vs-api-notes.md](02-vs-api-notes.md) | async-completion API types, MEF attributes, editor-adapter calls, registration ids |
| [decisions.md](decisions.md) | every ⚑VX decision |
| [log.md](log.md) | what was built, when, commits |

## Phases

| Phase | State | Needs | Builds | Done when |
|---|---|---|---|---|
| VX-P1 | pushed 2026-07-28 | — | headless MEF-only VSIX build with VS's MSBuild; engine and dnlib packed through `ProjectReference` | `MSBuild.exe … -restore` makes `bin\Debug\YFex.Vsix.vsix`; completion loads in VS |
| VX-P2 | pushed 2026-10-17 | — | real VS package (`YFexDesignerPackage`): pkgdef with `CodeBase`, `VSPackage.resx`, `VsPackage` asset, protocol assembly packed | the package loads in VS and opens `.axaml` in the YFex editor |
| VX-P3 | planned | — | release build: symbols in the VSIX per ⚑VX6 | release `.vsix` installs and loads in VS |

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| every library in the infrastructure map | not used | build and packaging of an IDE extension; no YFex runtime references | — |

## Requests

None.

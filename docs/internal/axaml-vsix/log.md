# YFex AXAML VSIX — Log

## 2026-12-03 · docs · decided

- Built: this design folder, from the Axamly project memory "VSIX build and API" and the current `YFex.Vsix.csproj` and manifest.
  The memory was moved out of Claude Code auto memory; where it disagreed with the source, the source won.
- Deviations: the manifest is at 0.5.1 (the memories last said 0.5.0); `YFex.Axamly/AGENTS.md` said only
  `dotnet build YFex.Axaml.Intellisense.slnx`, which fails (335 errors, all in `YFex.Vsix`): fixed there the same day.
- Tests: `dotnet build` of both test projects 0 errors. The VSIX build with VS's MSBuild was not run.
- Next: VX-P3 after ⚑VX6

## 2026-10-17 · VX-P2 · pushed

- Commits: YFex.Axamly 1b9ba6a ("Commit pending work-in-progress changes")

## 2026-08-17 · VX-P2 · built

- Built: VS package `YFexDesignerPackage` with `GeneratePkgDefFile`, `VSPackage.resx`, the `VsPackage` manifest asset, WPF references,
  `YFex.Previewer.Protocol` packed; `IncludeDebugSymbolsInVSIXContainer=true` as a diagnostic build.
- Decisions: taken ⚑VX3, ⚑VX4
- Gotchas: without `CodeBase` the package fails to load while MEF parts still work; two Experimental installs (0.1.0 and 0.3.0) gave
  the same `FileNotFoundException`.

## 2026-07-28 · VX-P1 · pushed

- Built: headless build of the non-SDK VSIX with VS's MSBuild; engine and dnlib packed through `ProjectReference`. VSIX 0.3.0.
- Commits: YFex.Axamly 4f7c16f ("Add project files")
- Decisions: taken ⚑VX1, ⚑VX2
- Gotchas: async-completion API type corrections (02 §1).

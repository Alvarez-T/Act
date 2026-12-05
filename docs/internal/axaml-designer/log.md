# YFex AXAML designer and IntelliSense — Log

## 2026-12-03 · docs · decided

- Built: this design folder, from the Axamly project memories (designer, IntelliSense, VSIX) and the current `YFex.Axamly` source.
  The memories were moved out of Claude Code auto memory; where they disagreed with the source, the source won.
- Deviations: the memories' memory watchdog (one 1.5 GB limit) is now growth 3 GB past baseline or a 6 GB cap (⚑AX10); the
  solution is `YFex.Axaml.Intellisense.slnx`, not `.sln`; the VSIX manifest is at 0.5.1.
- Next: AX-P6

## 2026-10-17 · AX-P5 · pushed

- Built: everything after AX-P1 reached git in one commit: AX-P2, AX-P3, AX-P4, AX-P5 and the memory-watchdog rework (⚑AX10).
- Commits: YFex.Axamly 1b9ba6a ("Commit pending work-in-progress changes")
- Not verified: AX-P6 items in VS.

## 2026-10-17 · AX-P4 · pushed

- Built: nothing new; pushed in the AX-P5 commit (log 2026-10-17 AX-P5).
- Commits: YFex.Axamly 1b9ba6a

## 2026-10-17 · AX-P3 · pushed

- Built: nothing new; pushed in the AX-P5 commit (log 2026-10-17 AX-P5).
- Commits: YFex.Axamly 1b9ba6a

## 2026-10-17 · AX-P2 · pushed

- Built: nothing new; pushed in the AX-P5 commit (log 2026-10-17 AX-P5).
- Commits: YFex.Axamly 1b9ba6a

## 2026-08-27 · AX-P5 · built

- Built: memory watchdog with `RecycleRequested` (first version: fixed 1.5 GB limit), `_sendGate`, deduped `UpdateXamlAsync`,
  debounce 300 → 500 ms, `Interactive` toggle off by default (⚑AX7), Refresh (full host restart), `VsToolbar` themed through
  `EnvironmentColors`. VSIX manifest 0.5.0.
- Gotchas: the BSON connection throws "Previous send operation was not finished" on overlapping sends.
- Tests: VSIX builds clean.

## 2026-08-17 · AX-P4 · built

- Built: `YFex.Previewer.Protocol` (vendored Avalonia remote protocol), `PreviewerProcess`, run-target resolution, `.axaml` editor
  factory and pane, split view, Error List, output pane, design-time squiggles, dockable detach tool window (⚑AX2–AX6).
- Deviations: self-contained logger instead of Serilog (⚑AX4); code-only WPF controls (⚑AX5); the first detach was a floating window,
  replaced the same day by a `ToolWindowPane` (⚑AX6).
- Gotchas: the package did not load without a pkgdef `CodeBase` ([axaml-vsix 01 §3](../axaml-vsix/01-build-and-packaging.md));
  editor host re-parenting and a null `GetWpfTextViewHost` (02 §5). Found live in VS during bring-up; the editor now embeds on a direct open.
- Tests: `YFex.Previewer.Tests` 14/14, 0 skipped (the real design host rendered a frame).
- Not verified: frame rendering in the surface, run-target resolution, build pause/restart, detach tool window, squiggle tagger (AX-P6).

## 2026-08-14 · AX-P3 · built

- Built: `YFex.CompletionEngine.Tests` with a hand-built metadata graph (`TestMetadata.cs`) and a dnlib smoke test over the real
  Avalonia 11 dlls.
- Tests: `YFex.CompletionEngine.Tests` 35/35.

## 2026-08-13 · AX-P3 · built

- Built: Milestone 5: per-ancestor scope stack, attached properties, `SelectorParser`, setter completion, `ResolveTokenAt`,
  go-to-definition (F12 and Ctrl+Click, `Microsoft.VisualStudio.LanguageServices` 4.8.0 with `ExcludeAssets=runtime`), five new
  validation warnings.
- Decisions: taken ⚑AX8.
- Gotchas: MSB3277 version-unification warnings from LanguageServices 4.8.0 against SDK 17.0 are benign on VS 18.
- Not verified: go-to-definition live in VS (AX-P6).

## 2026-07-28 · AX-P2 · built

- Built: Milestone 4: `ResolveReferences` links property types (enum completion had never worked before), bindings as markup
  extensions, `x:DataType` binding paths, `ValidationEngine` and `AxamlErrorTagger`, brace auto-insert.

## 2026-07-28 · AX-P1 · pushed

- Built: Milestones 1–2: engine, dnlib provider, async completion source, `axaml` content type, inherited members with a filter bar.
  VSIX 0.3.0.
- Commits: YFex.Axamly 4f7c16f ("Add project files")
- Gotchas: without the `.axaml` → `axaml` content-type mapping VS never calls the provider.
- Tests: the user confirmed completion working in VS (2026-07-27).

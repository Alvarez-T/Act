# 02 — Designer (previewer)

## 1. Model

The previewer runs Avalonia's own **design-mode host in a separate process** and paints the frames it sends (⚑AX2). It does not
screenshot the running app (the WPF/MAUI model). WPF appears only as the IDE-side canvas, because it is VS's own UI toolkit.

## 2. Design host and protocol

- **Host:** `Avalonia.Designer.HostApp.dll` from the app's Avalonia NuGet package (apps take Avalonia from NuGet, ⚑AX3), under
  `~/.nuget/packages/avalonia/<version>/tools/<tfm>/designer/` (tfm `netstandard2.0` for 11.1+, `netcoreapp2.0` for 11.0).
  `YFex.Previewer.Protocol/HostAppLocator.cs` finds it (prefers `netstandard2.0`); `Preview/RunTargetResolver.cs` (MEF, imports
  `VisualStudioWorkspace`) picks the run target: an executable project that references Avalonia and is or references the XAML's project.
- **Command** (`PreviewerProcess.StartProcess`): `dotnet exec --runtimeconfig <App>.runtimeconfig.json --depsfile <App>.deps.json
  <HostApp.dll> --transport tcp-bson://127.0.0.1:<port>/ --method avalonia-remote <App.dll>`; a .NET Framework app runs the host exe
  directly. **The working directory must be the app's output folder**: the host ships only its own dll and resolves `Avalonia.*` from there.
- **Protocol:** `YFex.Previewer.Protocol` (netstandard2.0, packed into the VSIX) is a verbatim copy of Avalonia's
  `Avalonia.Remote.Protocol` (MIT) plus the `Metsys.Bson` serializer, in folder `Protocol/`. The namespace stays
  `Avalonia.Remote.Protocol` (the wire GUIDs are what matter). It needs `DefineConstants` `AVALONIA_REMOTE_PROTOCOL` (moves `Key` /
  `PhysicalKey` into `.Input`) and the vendored `Key.cs`, `PhysicalKey.cs`, `TrimmingMessages.cs`, `TrimmingAttributes.cs`.
- **Handshake** after connect: `ClientSupportedPixelFormatsMessage { Bgra8888, Rgba8888 }`, then `ClientRenderInfoMessage` with
  `DpiX = DpiY = 96 × scaling`; then `UpdateXamlMessage` per edit.
- **Every `FrameMessage` must be acknowledged with `FrameReceivedMessage { SequenceId }`**, or the stream stalls: the host sends the
  next frame only when its last sent frame was received (`RemoteServerTopLevelImpl`).
- **One send at a time:** all transport writes go through `SemaphoreSlim _sendGate`; overlapping sends (frame ack, XAML, pointer) throw
  "Previous send operation was not finished".

## 3. Editor and surface (`YFex.Vsix`)

| File | Does |
|---|---|
| `YFexDesignerPackage.cs` | `AsyncPackage`; registers the `.axaml` editor factory ("YFex AXAML Designer", name id 110) and the detach tool window |
| `Editor/DesignerEditorFactory.cs`, `DesignerEditorPane.cs`, `GuidList.cs` | custom `.axaml` editor: embeds the real text editor through `IVsEditorAdaptersFactoryService.CreateVsCodeWindowAdapter`, forces the buffer's content type to `axaml`, delegates `IOleCommandTarget` to the code window, hosts `DesignerView` |
| `Surface/DesignerView.cs` | split view and toolbar (target, view, zoom, orientation, swap, detach, Interactive, Refresh, error indicator); owns the host process: 500 ms debounced `UpdateXaml`, pause on `UpdateSolution_Begin`, restart when the build is done, Build button → `Build.BuildSolution` |
| `Surface/PreviewControl.cs` | code-only WPF control (⚑AX5): image in a `ScrollViewer`, zoom (fit all / fit width / %, Ctrl+wheel), pointer forwarding only when `Interactive` (⚑AX7), error and "build required" overlay |
| `Surface/DetachedPreviewToolWindow.cs` | dockable `ToolWindowPane` (multi-instance, transient); re-parents the same `PreviewControl`, one process (⚑AX6) |
| `Surface/VsToolbar.cs` | flat command-bar buttons, toggles and combos themed through `EnvironmentColors` dynamic resources (light, dark, blue live) |
| `Preview/PreviewerProcess.cs` | port, listen, spawn, handshake, frame pump (reused `WriteableBitmap`, painted on the UI thread), errors from `UpdateXamlResultMessage`, memory watchdog (§4) |
| `Diagnostics/PreviewerLog.cs`, `OutputPaneSink.cs`, `DesignerErrorList.cs` | self-contained logger with PID stamps (⚑AX4), "YFex Designer" output pane, design-time errors in the Error List |
| `Validation/DesignerErrorSource.cs`, `DesignTimeErrorTagger*.cs` | design-time errors as editor squiggles (from the error's line to the end of the line) |

## 4. Host memory

The Avalonia design host recompiles XAML on every edit and leaks (the user saw 16 GB). `PreviewerProcess` samples the child's
`PrivateMemorySize64` every 5 s; the first sample is the baseline. It raises `RecycleRequested` once when memory grows **3 GB past the
baseline** or passes **6 GB**; `DesignerView.OnRecycleRequested` restarts the host and re-pushes the current XAML (⚑AX10).
`UpdateXamlAsync(xaml, force: false)` skips text identical to the last push; Refresh forces a full restart.
The XML doc of `RecycleRequested` still names a `MemoryThresholdBytes` that no longer exists (the first version had one 1.5 GB limit).

## 5. Editor embedding gotchas

- **The editor host must be detached from its parent** before the split view hosts it: the code-window adapter parents it in an
  internal container ("already the logical child of another element"). `DesignerView.DetachFromParent` handles Panel, Decorator,
  Border, ContentControl and ContentPresenter.
- **`GetWpfTextViewHost` returns null** unless (1) the code window is initialised with
  `IVsCodeWindowEx.Initialize(CWB_DISABLESPLITTER, 0, null, null, VIF_DEFAULT | VIF_NO_HWND_SUPPORT, new INITVIEW[1])` after
  `SetBuffer` and before `GetPrimaryView`, and (2) on a direct open (no document data in the RDT yet) the buffer comes from
  `CreateVsTextBufferAdapter(oleSp, axamlContentType)` (`DesignerEditorFactory.TryCreateAdapterBuffer`), not from `ILocalRegistry`,
  which is only the fallback. Sign of (2): opening the file first with the Avalonia extension, then with YFex, worked.
- **Package load and versioning** (CodeBase, version bump, debug symbols): [axaml-vsix 01](../axaml-vsix/01-build-and-packaging.md).
- The pane wraps `InitializeCore()` in try/catch and shows the exception (with line numbers) in the pane instead of VS's opaque
  "error initializing the frame's content" dialog.

## 6. Tests

`YFex.Previewer.Tests` (net8.0 xUnit, `SkippableFact`): `ProtocolRoundTripTests` (9, every message over a real `BsonTcpTransport`
loopback), `HostAppLocatorTests` (4, one against the real NuGet cache), `DesignHostSmokeTests` (1: spawns the real host with the same
command line, pushes XAML, asserts a frame of at least 50×50 within 90 s; acks every frame). Fixture `YFex.Previewer.SampleApp`
(Avalonia 11.3.12, net8.0 exe), referenced with `ReferenceOutputAssembly=false` for build order only: the smoke test runs the app's own
`bin` so its runtimeconfig and deps stay intact. Run: `dotnet test YFex.Previewer.Tests/YFex.Previewer.Tests.csproj`.

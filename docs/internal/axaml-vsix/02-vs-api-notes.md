# 02 — VS API notes

Checked against Microsoft Learn and the SDK 17.x assemblies (stable on VS 18), not guessed.

## 1. Async completion types

- Completion item icon: `Microsoft.VisualStudio.Text.Adornments.ImageElement`, not a `Core.Imaging` type.
- Build it as `new ImageElement(new ImageId(moniker.Guid, moniker.Id), name)`; `ImageId` is in `Microsoft.VisualStudio.Core.Imaging`.
- `Microsoft.VisualStudio.Imaging.ImageMoniker` is **internal**. The public one is `Microsoft.VisualStudio.Imaging.Interop.ImageMoniker`;
  alias it (`using ImageMoniker = Microsoft.VisualStudio.Imaging.Interop.ImageMoniker;`). `KnownMonikers` returns the Interop type.
- `KnownMonikers.MarkupExtension` and `KnownMonikers.Style` do not exist in this SDK: `CompletionImages` uses `.Attribute` / `.Property`.

## 2. MEF attributes

- Completion provider: `[Export(typeof(IAsyncCompletionSourceProvider))]`, `[Name]`, `[ContentType("xml")]`, optional
  `[TextViewRole(PredefinedTextViewRoles.Document)]`. The attribute is `TextViewRole`, singular, not `TextViewRoles`.
- `[ContentType("xml")]` also matches the derived `axaml` content type, so providers filter to AXAML in code
  (`AxamlContentType.IsAxaml`). The content-type definition itself is in [axaml-designer 01 §2](../axaml-designer/01-intellisense.md).
- Command handlers: `IChainedCommandHandler<TypeCharCommandArgs>` (brace completion), `ICommandHandler<GoToDefinitionCommandArgs>`
  (F12); Ctrl+Click through `INavigableSymbolSource`.

## 3. Editor adapters

The calls the custom `.axaml` editor depends on, with the traps behind them, are in [axaml-designer 02 §5](../axaml-designer/02-designer.md):
`IVsEditorAdaptersFactoryService.CreateVsCodeWindowAdapter`, `CreateVsTextBufferAdapter(oleSp, contentType)`,
`IVsCodeWindowEx.Initialize(CWB_DISABLESPLITTER, …, VIF_NO_HWND_SUPPORT, …)`.

## 4. Registration ids

| Item | Id |
|---|---|
| VSIX identity | `YFex.Axaml.Intellisense.9f3a1c20-6d2e-4a11-b7e3-000000000001` |
| Package `YFexDesignerPackage` | `B3F0C6E2-1A44-4E2E-9C0B-000000000020` |
| Editor factory `DesignerEditorFactory` (`.axaml`, priority 0x40, name string 110) | `…000000000021` |
| Tool window `DetachedPreviewToolWindow` (multi-instance, transient) | `…000000000022` |

Ids live in `YFex.Vsix/Editor/GuidList.cs`; never change them once installed.

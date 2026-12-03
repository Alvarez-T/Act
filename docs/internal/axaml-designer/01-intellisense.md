# 01 — IntelliSense

## 1. Engine and shell

The split follows AvaloniaVS (⚑AX1). Solution: `YFex.Axamly/YFex.Axaml.Intellisense.slnx`.

| Project | Target | Holds |
|---|---|---|
| `YFex.CompletionEngine` | netstandard2.0, no VS references | `Model/` (metadata, `Completion`, `CompletionKind`, `ResolvedToken`), `Parsing/` (`XmlParser` state machine, `MarkupExtensionParser`, `SelectorParser`), `Metadata/` (`IMetadataProvider`, `MetadataConverter`, `MetadataReader`), `Completion/CompletionEngine.cs`, `Validation/ValidationEngine.cs`, and the two YFex seams `Resources/ResourceKeyIndex.cs` and `Tokens/TokenProvider.cs` |
| `YFex.CompletionEngine.DnlibMetadataProvider` | netstandard2.0 | dnlib 4.4.0 reflection over the project's referenced assemblies |
| `YFex.Vsix` | net472, classic non-SDK VSIX | the VS shell: completion source, taggers, command handlers, navigation; build rules in [axaml-vsix](../axaml-vsix/README.md) |
| `YFex.CompletionEngine.Tests` | net8.0 xUnit | engine tests; `SmokeTests` runs dnlib over the Avalonia 11 dlls in the NuGet cache |

- The engine namespace is `YFex.CompletionEngine`, not `…Completion`, to avoid a type/namespace clash. In tests, alias `Model.Metadata`
  and `DnlibMetadataProvider`: sibling namespaces under `YFex.CompletionEngine.*` shadow them.
- netstandard2.0 needs the `Compat/IsExternalInit.cs` polyfill for records and `init`.
- The VSIX adapter layer needs the VS host, so it is not tested headless; the engine logic it calls is.

## 2. Content type

`IntelliSense/AxamlContentTypeDefinition.cs` defines content type `axaml` (base `xml`) and maps `.axaml` and `.paml` to it. Without
this mapping VS never calls the completion provider: it was the fix that made completion appear at all. Providers are declared on
`xml` (which also matches derived types) and filter to AXAML in code through `AxamlContentType.IsAxaml`.

## 3. What completion covers

- Elements and attributes, with the base-type chain: each member is tagged with its declaring type (most-derived wins). The element's
  own members sort first; inherited ones show the declaring type as a suffix. A native filter bar toggles Declared / Inherited
  (access keys d / i, `CompletionImages.DeclaredFilters` / `InheritedFilters`).
- Enum values: `MetadataConverter.ResolveReferences` links property types, which is what made enum completion work.
- Markup extensions, including types that implement `Avalonia.Data.IBinding` (`Binding`, `CompiledBinding`, `TemplateBinding`,
  `MultiBinding`; `MetadataType.IsBinding`).
- Binding paths: `XmlParser` keeps a scope stack per ancestor (`x:DataType`, `Selector`, `TargetType`); `CurrentDataType` drives
  `CompleteBindingPath` (view-model properties and commands, nested `Foo.Bar`). `using:` namespaces normalise to `clr-namespace:`.
- Attached properties: dotted `Owner.` prefix for any owner, and the parent's attached properties offered on a child (`Grid.Row`).
- Styles: `Style Selector` values (type names, pseudo-classes) and `Setter Property` / `Value` by the target property.
- `CompletionEngine.GetApplicableSpanStart(text, caret)` is the single source of the replaced span (selector-aware; a binding path
  replaces only its last segment).
- Auto-insert: `{` → `{}` and re-trigger, `}` types through; a markup-extension name inserts a trailing space and re-triggers.
- Go-to-definition: `CompletionEngine.ResolveTokenAt` → `AxamlNavigationService` maps the token to a Roslyn symbol through
  `VisualStudioWorkspace` and opens its source. Entry points: F12 / Ctrl+F12 (`GoToDefinitionCommandHandler`) and Ctrl+Click
  (`AxamlNavigableSymbolSource`). Not yet seen working live (AX-P6).

## 4. Validation

`ValidationEngine` reports structural errors always. Semantic warnings run only once metadata is loaded
(`MetadataCache.TryGetCompletedMetadata`): unknown type or property, unknown binding path, invalid enum value, unknown markup
extension, duplicate `x:Name`, `Setter` without `Property`. They are best-effort: a control or property added but not yet compiled can
warn. The VSIX shows them through `Validation/AxamlErrorTagger`.

## 5. Gaps

Each gap has a planned phase in the README: `ProcessAvaloniaResources` is a stub (AX-P7); `TemplateBinding` paths and named binding
arguments return nothing (AX-P8); no QuickInfo (AX-P9); `TokenProvider` and `ResourceKeyIndex` are seams with no YFex source yet
(AX-P10, ⚑AX9). Selector class names (`.foo`) are empty on purpose (⚑AX8).

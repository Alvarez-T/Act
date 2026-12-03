# 01 — Build and packaging

## 1. Build command

`YFex.Vsix` builds only with Visual Studio's MSBuild (⚑VX1). From Git Bash, in `C:\Dev\YFex\YFex.Axamly`:

```bash
"/c/Program Files/Microsoft Visual Studio/18/Insiders/MSBuild/Current/Bin/MSBuild.exe" \
  YFex.Vsix/YFex.Vsix.csproj -restore -p:Configuration=Debug -p:VisualStudioVersion=18.0 -v:m
```

- Output: `YFex.Vsix/bin/Debug/YFex.Vsix.vsix`.
- `-restore` is required: a non-SDK project does not restore its `PackageReference`s by itself (or run `-t:Restore` first).
- `dotnet build` / `dotnet test` work for the SDK projects (`YFex.CompletionEngine*`, `YFex.Previewer.*`); build them through the
  test projects. `dotnet build YFex.Axaml.Intellisense.slnx` fails with hundreds of CS0246 errors, because the slnx includes
  `YFex.Vsix` and the VS SDK references do not resolve under `dotnet` (checked 2026-12-03).

## 2. Non-SDK project setup (`YFex.Vsix.csproj`)

- First `PropertyGroup`: `VisualStudioVersion` (default 18.0) and `VSToolsPath` =
  `$(MSBuildExtensionsPath)\Microsoft\VisualStudio\v$(VisualStudioVersion)`.
- Imports, in this order: `$(MSBuildToolsPath)\Microsoft.CSharp.targets`, then `$(VSToolsPath)\VSSDK\Microsoft.VsSDK.targets` (the
  VSSDK targets sit on top of the C# ones).
- Explicit `Debug|AnyCPU` and `Release|AnyCPU` property groups with `OutputPath`.
- **No globbing:** every new `.cs` file must be added to a `<Compile>` item, or it is silently left out.
- WPF references (`PresentationCore`, `PresentationFramework`, `WindowsBase`, `System.Xaml`) for the designer surface; WPF controls are
  code-only because this project does not compile XAML.
- Packages (⚑VX2): `Microsoft.VSSDK.BuildTools` 17.11, `Microsoft.VisualStudio.SDK` 17.0, `Microsoft.VisualStudio.LanguageServices`
  4.8.0 with `ExcludeAssets=runtime` (go-to-definition). Its MSB3277 version-unification warnings are benign on VS 18.

## 3. What goes into the VSIX

- `YFex.CompletionEngine`, `YFex.CompletionEngine.DnlibMetadataProvider` (with dnlib) and `YFex.Previewer.Protocol` come in through
  `ProjectReference` with `IncludeOutputGroupsInVSIX` = `BuiltProjectOutputGroup;GetCopyToOutputDirectoryItems`.
- `source.extension.vsixmanifest`: install target VS `[17.0,19.0)`, .NET Framework 4.7.2+, two assets: `MefComponent` (completion,
  taggers, command handlers) and `VsPackage` (`PkgdefProjectOutputGroup`, the package and editor factory).
- `GeneratePkgDefFile=true`; `VSPackage.resx` embedded with `ManifestResourceName=VSPackage` (the editor's display name is string id 110).
- **`RegisterWithCodebase=true` is required for the package** (⚑VX3). Without it the pkgdef registers `"Assembly"="YFex.Vsix, …"` with no
  `CodeBase`, VS binds the assembly by simple name (GAC / devenv probe path, which never includes the extension folder), and the
  package fails with `CreateInstance failed … Could not load file or assembly 'YFex.Vsix, Version=0.0.0.0'` plus
  `String load failed … ID:110`. MEF parts still load, which hides the cause. The property drives `UseCodebase` on the VSSDK
  `CreatePkgDef` task; the pkgdef then has `"CodeBase"="$PackageFolder$\YFex.Vsix.dll"`.

## 4. Versioning and installs

- **Bump `Identity Version` in `source.extension.vsixmanifest` on every rebuild you install** (⚑VX4). Otherwise the installer keeps
  stale per-version installs side by side and assembly resolution breaks (two Experimental installs, 0.1.0 and 0.3.0, gave the same
  `FileNotFoundException` as a missing `CodeBase`).
- `IncludeDebugSymbolsInVSIXContainer=true` ships the pdb inside the VSIX, so exceptions shown by the editor pane carry line numbers
  (⚑VX6 decides whether a release build keeps it).

# 03 — Key authoring tool (`yfex-texts add`)

> Status: **APPROVED 2026-11-29** (user went through each ⚑ and took the recommendations, except ⚑LZ65, which is still
> pending: the generator must not reference Roslyn Workspaces, RS1038, so the quick fixes need their own assembly). **LZ-T1, LZ-T2 and LZ-T4 (docs, install) BUILT 2026-11-29** (§7); left: LZ-T3 (waits for ⚑LZ65) and the MCP tool (⚑LZ67, later).
> Origin: the user asked whether the generator could create the `[Messages]` class from the language files (JSON-first,
> rejected in ⚑LZ2: JSON has no argument types, one language file would own the keys, Validation / Rules / Authorization
> keys are declared in C# anyway). Instead, the user picked **tooling that writes both sides for the developer**: one
> command adds the C# declaration and the entry in every language file, so a new text costs one command and the design
> of ⚑LZ2–LZ4 stays as it is.

## 1. Problem

A new text today is three hand edits in three places that must agree:

```csharp
// ViewModels/OrdersText.cs
[Message("orders.count")] public static partial MessageKey<int> Count { get; }
```

```json
// Messages/Pages/Orders/texts.json
"orders.count": "{0, plural, one {# order} other {# orders}}"
// Messages/Pages/Orders/texts.pt.json
"orders.count": "{0, plural, one {# pedido} other {# pedidos}}"
```

The generator reports mistakes (YFL0006, YFL0007, YFL0008) but only after the fact. The key prefix, the property name and
the argument types are typed twice, and the developer has to find the right class and the right folder.

## 2. Proposal

### 2.1 The command

```bash
yfex-texts add orders.count --args int --text "{0, plural, one {# order} other {# orders}}" \
                            --text:pt "{0, plural, one {# pedido} other {# pedidos}}"
```

What it does, in the project of the current folder (or `--project`):

1. **Finds the class.** The `[Messages]` class that already holds keys with the same prefix (`orders.`); `--class
   OrdersText` when none does or more than one does. No match and no `--class` → error listing the candidates.
2. **Finds the folder.** The language files that already hold keys with that prefix (`Messages/Pages/Orders/`);
   `--dir` otherwise.
3. **Names the property** from the key without the class's common prefix: `orders.saved-times` → `SavedTimes`
   (`--name` overrides). The key is written as given; it never changes later (⚑LZ3).
4. **Picks the type** from `--args`, else infers it from the template (⚑LZ62): `plural` → `int`, `{0:N2}` / `{0:C}` →
   `decimal`, `{0:d}` → `DateTime`, anything else → `string`. No placeholders → `MessageKey`.
5. **Writes the C# line** after the last `[Message]` of the class, in the class's formatting (Roslyn syntax edit, no
   text search).
6. **Writes the entries** in every language file of the folder for the cultures of `YFexCultures` (⚑LZ63).
7. **Checks** what the generator would report (duplicate key YFL0004, bad key YFL0012, placeholder count YFL0008,
   plural without `other` YFL0014) **before** writing anything; nothing is written when a check fails.

Output, so the developer sees both sides:

```
+ ViewModels/OrdersText.cs           [Message("orders.count")] public static partial MessageKey<int> Count { get; }
+ Messages/Pages/Orders/texts.json   "orders.count": "{0, plural, one {# order} other {# orders}}"
+ Messages/Pages/Orders/texts.pt.json "orders.count": "{0, plural, one {# pedido} other {# pedidos}}"
```

### 2.2 Companion commands

| Command | Does | Phase |
|---|---|---|
| `add <key>` | §2.1 | LZ-T1 |
| `missing` | lists keys without a text per culture (YFL0007) and entries without a declaration (YFL0006), per project | LZ-T1 |
| `remove <key>` | removes the declaration and every entry; refuses when the key is used in code (`--force` to remove anyway) | LZ-T2 |
| `rename-property <key> <Name>` | renames the C# property and its uses; the key stays (⚑LZ3) | LZ-T2 |
| `new-class <Name> --prefix orders --dir …` | creates an empty `[Messages]` class and the language files with the header comment | LZ-T2 |

Renaming a **key** is left out on purpose: keys are stored as codes (⚑LZ3).

### 2.3 In the IDE: code fixes on the existing diagnostics (⚑LZ64)

The same edits as light bulbs, sharing the code with the command (`YFex.Localization.Tools`):

| Diagnostic | Code fix |
|---|---|
| YFL0006 (entry in JSON, no declaration) | **Declare key**: adds the `[Message]` line, type inferred as in §2.1 step 4 |
| YFL0007 (declared, no text for a culture) | **Add text for `pt`**: adds the entry to that culture's file (an additional-document edit) with the invariant text as a placeholder |
| new: a `[Message]` with no text anywhere | **Add texts**: adds the entry to every culture file of the class's folder |

### 2.4 For agents

Agents add most texts today (GR9 moved ~all gallery texts). The command is the documented way for them too: the
`yfex-ui-*` skills and `YFex.UI/docs/agent/localization.md` say "add a text with `yfex-texts add`", and an MCP tool may
expose it later (⚑LZ67).

## 3. Placement

- Logic in **`YFex.Localization.Tools`** (already owns `TextFile`, `Exchange`, `PseudoLocale`): a new `KeyAuthoring` API
  (`Plan(project, request) → edits`, `Apply(edits)`), so the CLI, the code fixes and a future MCP tool share it.
- CLI verbs in **`YFex.Localization.Cli`** (`yfex-texts`).
- Code fixes in a new **`YFex.Localization.CodeFixes`** project (code fixes cannot live in the `netstandard2.0` generator
  assembly together with workspace references without slowing every build; ⚑LZ65).
- C# edits through Roslyn (`Microsoft.CodeAnalysis.CSharp.Workspaces`, already the generator's family); the project is
  opened with `MSBuildWorkspace` only in the CLI.

## 4. Decisions (⚑, decided 2026-11-29 except LZ65)

| ⚑ | Topic | Proposal (recommended first) | Rejected alternatives | § |
|---|---|---|---|---|
| LZ60 ✅ | How keys are authored | tooling writes the C# declaration and the language-file entries; ⚑LZ2 unchanged | JSON-first generator that creates the `[Messages]` class (types missing, one file owns the keys); JSON with an `args` field (harder files for translators) | 1 |
| LZ61 ✅ | Finding the class and folder | by the key prefix already used there; explicit `--class` / `--dir` otherwise | always explicit (verbose); a config file mapping prefixes (one more file to keep) | 2.1 |
| LZ62 ✅ | Argument types | `--args` wins; else inferred from the template (plural → `int`, `N`/`C` → `decimal`, `d` → `DateTime`, else `string`), printed so the developer sees it | always explicit (typing again what the template says); always `string` (loses the plural's number) | 2.1 |
| LZ63 ✅ | Cultures without a given text | write the invariant text in the other cultures' files too, marked for translation by `yfex-texts export` (state `initial` in XLIFF), so the screen never shows a key | leave the entry out (YFL0007 warns, but the screen falls back to the invariant anyway); write `""` (an empty label on screen) | 2.1 |
| LZ64 ✅ | IDE code fixes | yes, for YFL0006 / YFL0007 / no-text, sharing `KeyAuthoring` | CLI only | 2.3 |
| LZ65 | Where code fixes live | new `YFex.Localization.CodeFixes` package referenced with the generator | inside the generator assembly (workspace references in every build) | 3 |
| LZ66 ✅ | Comments in language files | the tool edits the file as text at the entry's position, so `//` comments and key order stay; `TextFile.Write` (drops comments) is not used for `add` / `remove` | rewrite the whole file with `TextFile.Write` (loses the header comment every gallery file has) | 3 |
| LZ67 ✅ | Agents | skills and `localization.md` point to `yfex-texts add`; an MCP tool later, over the same API | agents keep hand-editing three files | 2.4 |
| LZ68 ✅ | Order of the C# line | after the last `[Message]` of the class (newest last, smallest diff) | sorted by name (reorders existing lines); sorted by key | 2.1 |
| LZ69 ✅ | Order of the JSON entry | after the last entry with the same prefix, else at the end of `messages` | sorted (reorders translators' files) | 2.1 |

## 5. Ecosystem fit

| Library / design | Outcome | What |
|---|---|---|
| YFex.Localization.Tools | **used** | `TextFile` reads entries; new `KeyAuthoring` API lives here |
| YFex.Localization.Generator | **used** | its checks (YFL0004/0008/0012/0014) are reused before writing; its diagnostics carry the code fixes |
| YFex.Studio (design) | **fits** | Studio's admin-written labels go to the dynamic layer, not to files; if Studio ever creates developer keys, it calls `KeyAuthoring` — recorded here only, no change to the Studio design now |
| YFex.UI agent docs / `yfex-ui-*` skills | **used** | point agents to the command (⚑LZ67) |
| RoslynMcp / YFexAvaloniaMcp | **fits** | a future MCP tool exposes `KeyAuthoring` (⚑LZ67) |
| YFex.Atlas | not a fit | maps repos, does not edit them |
| Every other library | not a fit | none authors developer texts |

## 6. Phases

| Phase | Content | Done when |
|---|---|---|
| **LZ-T1** ✅ 2026-11-29 | `KeyAuthoring` (plan + apply, text-preserving JSON edit, Roslyn insert, type inference, pre-checks); `yfex-texts add` and `missing` | `add` on the gallery's Actions page produces a build with zero new warnings; tests for class/folder lookup, inference, comments kept, nothing written on a failed check |
| **LZ-T2** ✅ 2026-11-29 | `remove`, `rename-property`, `new-class` | round-trip tests on a sample project |
| **LZ-T3** | code fixes (⚑LZ64–LZ65) | light bulbs work in Rider and Visual Studio on the gallery |
| **LZ-T4** ✅ 2026-11-29 (MCP tool later) | agent docs + skills updated; MCP tool if ⚑LZ67 approves it | an agent adds a gallery text with one command |

## 7. Log

- **2026-11-29 — LZ-T1 built** (repo `YFex.Localization`).
  - `YFex.Localization.Tools/Authoring`: `KeyAuthoring` (`Load`, `Plan`, `Apply`, `Missing`; public records `KeyRequest`,
    `KeyPlan`, `FileChange`, `MissingText`), `MessagesClasses` (finds `[Messages]` classes by syntax with
    Microsoft.CodeAnalysis.CSharp 5.0.0, no workspaces or MSBuild; inserts the line after the last key in the class's own
    style), `LanguageFiles` (in-place JSON edit over `Utf8JsonReader` offsets; keeps comments, order, line endings, BOM).
  - The template and key grammar moved from the generator's `TextFiles` / `Declarations` into a Roslyn-free
    `Templates.cs`, compiled into the Tools assembly too (linked file), so the tool checks texts as the build does;
    `Templates.Uses` gives each argument's use for type inference (⚑LZ62).
  - `TextFile.Untranslated(path)`; `yfex-texts export` drops `// translate` entries from the targets (⚑LZ63);
    `import` rewrites the file, so the markers go away as before with every comment.
  - CLI: `add` (with `--dry-run`, `--text:<culture>`, `--args`, `--class`, `--dir`, `--name`, `--project`) and `missing`.
  - Folder lookup falls back to where the class's existing keys live when no file has the prefix (beyond §2.1 step 2).
  - Verified: 11 new tests (`KeyAuthoringTests`), all 97 tests of both test projects pass, Release build of
    `localization.slnx` with zero warnings, AOT smoke exit 0; `add` dry runs on the gallery's Actions page pick
    `ActionsText` and `Messages/Pages/Actions`; a real `add` on the test project built cleanly with the generator (reverted).
  - Not done: the gallery "done when" (a real `add` + gallery build) was run as dry runs only, to leave YFex.UI untouched.

- **2026-11-29 — LZ-T2 built** (repo `YFex.Localization`).
  - `KeyAuthoring.Remove` (declaration by its full span, every language-file entry with valid commas; refused while used,
    `--force`), `RenameProperty` (declaration + uses), `NewClass` (class beside the other `[Messages]` classes with their
    namespace, language files beside the other text folders with the same cultures and a header
    `// <Class>: keys in …`), `Uses`.
  - Uses are found as text in the project's `.cs` / `.axaml` / `.xaml`: `Class.Prop`, `Class.Keys.Prop`, `Class.Ids.Prop`,
    `{prefix:Class Prop}`. Not found: keys looked up from a string through `Ids` (the gallery's `ValueLabel` enum labels,
    ⚑LZ57) and uses in other projects.
  - `add` now finds an empty class by the prefix of its name (`OrdersText` → `orders.`) and its folder by the header
    `new-class` writes, so the first key needs no `--class` / `--dir`.
  - CLI: `remove`, `rename-property`, `new-class`; flags `--force`, `--public`; several positionals.
  - Verified: 4 new tests (15 in `KeyAuthoringTests`), 101 tests pass, Release build zero warnings; gallery dry runs:
    `remove actions.save-invoice` refused with its two XAML uses, `rename-property` finds 5 uses in `ActionsPage.axaml`,
    `new-class ReportsText` → `ViewModels/ReportsText.cs` + `Messages/Pages/Reports/texts.json` / `texts.pt.json`.

- **2026-11-29 — LZ-T4 (agent docs, install) and the LZ-T1 gallery check.**
  - `tools/Install-Cli.ps1` packs the CLI into `artifacts/packages` (package version `1.yy.MMdd.HHmm`) and installs or
    updates the global tool `yfex-texts`; installed on this machine as 1.26.1129.1419.
  - Agents are pointed at the command: YFex.UI `docs/agent/localization.md` (new "Adding, removing and renaming a text"),
    the `yfex-ui-gallery` skill (step 5: `new-class`, `add` with both languages, `missing` before finishing),
    `component-contract.md` (`UiText` keys), and the ecosystem rule `all-projects.md` § String identities and texts (also
    corrected: every language in language files, no text in C#, ⚑LZ2).
  - LZ-T1 "done when" checked for real: the installed `yfex-texts add` added two keys to the gallery's Actions page (one
    plural with both languages, one English-only copied with `// translate`); the gallery built in Release with 0 errors,
    no YFL diagnostics and the same 62 gallery-project warnings as before (built into a scratch `OutDir`: a running gallery
    held `bin/Release`); `missing` listed the copy; `yfex-texts remove` of both keys restored the three files byte for byte.

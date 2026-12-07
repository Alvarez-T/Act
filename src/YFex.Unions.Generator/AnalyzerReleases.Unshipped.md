; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
YFU0001 | YFex.Unions | Error | A switch over a union whose default has no case lacks a "null" arm (warning on hand-written [Union] structs)
YFU0002 | YFex.Unions | Error | A generated union must be a readonly partial struct without instance fields
YFU0003 | YFex.Unions | Error | A union marker on a C# union declaration, or [Union]/IUnion written on a generated union
YFU0004 | YFex.Unions | Error | Invalid case list: a case listed twice, the union itself as a case, or two markers
YFU0005 | YFex.Unions | Warning | Two cases read the same JSON value kind and no classifier is declared
YFU0006 | YFex.Unions | Warning | A JsonSerializerContext reaches a generated union, but the assembly's GeneratedUnions resolver is never used
YFU0007 | YFex.Unions | Error | Invalid union JSON classifier: [UnionJsonClassifier] on an interface that is no union marker, or a classifier that is not a JsonTypeClassifierFactory with a public parameterless constructor, or two markers naming different classifiers

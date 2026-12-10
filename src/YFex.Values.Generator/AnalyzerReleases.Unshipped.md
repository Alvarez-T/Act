; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
YFPV0001 | YFex.Values | Error | A generated primitive value must be a readonly partial struct without instance fields or a primary constructor
YFPV0002 | YFex.Values | Error | The backing type is not supported
YFPV0003 | YFex.Values | Error | A listed opt-in interface the backing type cannot support
YFPV0004 | YFex.Values | Warning | A public primitive value has no [JsonConverter]
YFPV0005 | YFex.Values | Error | IRawValue<X> listed without a RawType property, or with another storage kind than the backing type needs
YFPV0006 | YFex.Values | Error | A [PrimitiveFormat] option the backing type cannot use, or the attribute on a hand-written implementer
YFPV0007 | YFex.Values | Warning | A static IsValid(T) or Normalize(T) that does not implement the marker's member, so it is never called

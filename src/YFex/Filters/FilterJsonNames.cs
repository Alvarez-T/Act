using System.Text.Json;

namespace YFex.Filters;

// Every JSON name of the core filter types, declared once (filters ⚑FL101, unions ⚑UN19): the converters write the
// JsonEncodedText properties and match the Keys constants, and the types' [UnionCaseJson] shapes name the same constants,
// so the union generator can tell the cases of a filter union apart. The texts are 05 §4's.
[UnionJsonNames]
internal static partial class FilterJsonNames
{
    [UnionJsonName("empty")] public static partial JsonEncodedText Empty { get; }
    [UnionJsonName("nothing")] public static partial JsonEncodedText Nothing { get; }
    [UnionJsonName("only")] public static partial JsonEncodedText Only { get; }

    [UnionJsonName(">=")] public static partial JsonEncodedText AtLeast { get; }
    [UnionJsonName(">")] public static partial JsonEncodedText Above { get; }
    [UnionJsonName("<=")] public static partial JsonEncodedText AtMost { get; }
    [UnionJsonName("<")] public static partial JsonEncodedText Below { get; }
    [UnionJsonName("==")] public static partial JsonEncodedText Exactly { get; }
    [UnionJsonName("between")] public static partial JsonEncodedText Between { get; }
    [UnionJsonName("fieldPartition")] public static partial JsonEncodedText FieldPartition { get; }
    [UnionJsonName("anyOf")] public static partial JsonEncodedText AnyOf { get; }

    [UnionJsonName("in")] public static partial JsonEncodedText In { get; }
    [UnionJsonName("notIn")] public static partial JsonEncodedText NotIn { get; }

    [UnionJsonName("not")] public static partial JsonEncodedText Not { get; }
    [UnionJsonName("fold")] public static partial JsonEncodedText Fold { get; }
    [UnionJsonName("contains")] public static partial JsonEncodedText Contains { get; }
    [UnionJsonName("startsWith")] public static partial JsonEncodedText StartsWith { get; }
    [UnionJsonName("endsWith")] public static partial JsonEncodedText EndsWith { get; }
    [UnionJsonName("equals")] public static partial JsonEncodedText EqualTo { get; }
    [UnionJsonName("words")] public static partial JsonEncodedText Words { get; }
    [UnionJsonName("folded")] public static partial JsonEncodedText Folded { get; }
    [UnionJsonName("ignoreCase")] public static partial JsonEncodedText IgnoreCase { get; }
    [UnionJsonName("exact")] public static partial JsonEncodedText Exact { get; }

    [UnionJsonName("weekdays")] public static partial JsonEncodedText Weekdays { get; }
    [UnionJsonName("mon")] public static partial JsonEncodedText Monday { get; }
    [UnionJsonName("tue")] public static partial JsonEncodedText Tuesday { get; }
    [UnionJsonName("wed")] public static partial JsonEncodedText Wednesday { get; }
    [UnionJsonName("thu")] public static partial JsonEncodedText Thursday { get; }
    [UnionJsonName("fri")] public static partial JsonEncodedText Friday { get; }
    [UnionJsonName("sat")] public static partial JsonEncodedText Saturday { get; }
    [UnionJsonName("sun")] public static partial JsonEncodedText Sunday { get; }
}

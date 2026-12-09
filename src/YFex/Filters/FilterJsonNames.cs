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

    [UnionJsonName("this")] public static partial JsonEncodedText This { get; }
    [UnionJsonName("last")] public static partial JsonEncodedText Last { get; }
    [UnionJsonName("next")] public static partial JsonEncodedText Next { get; }
    [UnionJsonName("previous")] public static partial JsonEncodedText Previous { get; }
    [UnionJsonName("toDate")] public static partial JsonEncodedText ToDate { get; }
    [UnionJsonName("shift")] public static partial JsonEncodedText Shift { get; }
    [UnionJsonName("shiftYears")] public static partial JsonEncodedText ShiftYears { get; }
    [UnionJsonName("today")] public static partial JsonEncodedText Today { get; }
    [UnionJsonName("yesterday")] public static partial JsonEncodedText Yesterday { get; }
    [UnionJsonName("tomorrow")] public static partial JsonEncodedText Tomorrow { get; }
    [UnionJsonName("day")] public static partial JsonEncodedText Day { get; }
    [UnionJsonName("week")] public static partial JsonEncodedText Week { get; }
    [UnionJsonName("month")] public static partial JsonEncodedText Month { get; }
    [UnionJsonName("quarter")] public static partial JsonEncodedText Quarter { get; }
    [UnionJsonName("year")] public static partial JsonEncodedText Year { get; }
    [UnionJsonName("fiscalYear")] public static partial JsonEncodedText FiscalYear { get; }
    [UnionJsonName("businessDay")] public static partial JsonEncodedText BusinessDay { get; }
    [UnionJsonName("days")] public static partial JsonEncodedText Days { get; }
    [UnionJsonName("weeks")] public static partial JsonEncodedText Weeks { get; }
    [UnionJsonName("months")] public static partial JsonEncodedText Months { get; }
    [UnionJsonName("quarters")] public static partial JsonEncodedText Quarters { get; }
    [UnionJsonName("years")] public static partial JsonEncodedText Years { get; }
    [UnionJsonName("fiscalYears")] public static partial JsonEncodedText FiscalYears { get; }
    [UnionJsonName("businessDays")] public static partial JsonEncodedText BusinessDays { get; }

    [UnionJsonName("olderThan")] public static partial JsonEncodedText OlderThan { get; }
    [UnionJsonName("aging")] public static partial JsonEncodedText Aging { get; }
    [UnionJsonName("edges")] public static partial JsonEncodedText Edges { get; }
    [UnionJsonName("bands")] public static partial JsonEncodedText Bands { get; }
    [UnionJsonName("direction")] public static partial JsonEncodedText Direction { get; }
    [UnionJsonName("past")] public static partial JsonEncodedText Past { get; }
    [UnionJsonName("future")] public static partial JsonEncodedText Future { get; }

    [UnionJsonName("timeOfDay")] public static partial JsonEncodedText TimeOfDay { get; }
}

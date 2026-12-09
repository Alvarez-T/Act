namespace YFex;

/// <summary>How <see cref="PrimitiveFormatAttribute"/> writes the value of a generated primitive value (primitive values ⚑VO20).</summary>
public enum PrimitiveTextStyle
{
    /// <summary>The backing type's own invariant text: decimal digits for integers, <c>D</c> for a Guid, <c>yyyy-MM-dd</c> for a date, the string itself.</summary>
    Default = 0,

    /// <summary>Upper-case hexadecimal digits, integers only (a signed value as its two's complement, as .NET's <c>X</c>); parse reads either case and an optional <c>0x</c>.</summary>
    Hex = 1,
}

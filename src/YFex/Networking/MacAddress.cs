using System.Buffers.Binary;
using System.Net.NetworkInformation;
using System.Text.Json.Serialization;
using YFex.Privacy;

namespace YFex.Networking;

/// <summary>
/// A 48-bit IEEE 802 MAC address stored in the low 48 bits of a <c>ulong</c> (networking ⚑N3: moved from YFex.Devices to core).
/// <para>
/// Formats: <c>"C"</c> (default) <c>00:1A:2B:3C:4D:5E</c>, <c>"D"</c> <c>00-1A-2B-3C-4D-5E</c> (Windows), <c>"N"</c>
/// <c>001A2B3C4D5E</c>; the lower-case letters (<c>"c"</c>, <c>"d"</c>, <c>"n"</c>) write lower-case hex. Parsing accepts <c>:</c> or
/// <c>-</c> separated pairs, 12 contiguous hex digits and the Cisco form <c>001a.2b3c.4d5e</c>, in either case, UTF-16 or UTF-8.
/// </para>
/// <para>
/// Personal data (LGPD: a MAC can identify a person's device): masks and logs show only the vendor prefix, <c>00:1A:2B:**:**:**</c>.
/// <see cref="IClassifiedData{TSelf}"/> is written by hand here because YFex core does not run the Privacy generator (⚑N16).
/// </para>
/// <para>
/// A primitive value (⚑VO17): <see cref="IPrimitiveValue{TSelf, T}.Value"/> is the number, <c>From</c> refuses more than 48 bits;
/// <see cref="PrimitiveFormatAttribute"/> without options makes the colon text its JSON (a string, also as a dictionary key).
/// </para>
/// </summary>
[Sensitive(DataSensitivity.Personal, Category = "identification", Mask = MaskPattern)]
[PrimitiveFormat]
[JsonConverter(typeof(PrimitiveValueJsonConverter<MacAddress, ulong>))]
public readonly partial struct MacAddress :
    IPrimitiveValue<MacAddress, ulong>,
    IComparable<MacAddress>,
    IUtf8SpanFormattable,
    IUtf8SpanParsable<MacAddress>,
    IClassifiedData<MacAddress>
{
    /// <summary>Size of the address in bytes.</summary>
    public const int Size = 6;

    /// <summary>Upper bound of characters (and UTF-8 bytes) written by <c>TryFormat</c>.</summary>
    public const int MaxFormattedLength = 17;

    private const string MaskPattern = "##:##:##:**:**:**";
    private const ulong AllBits = 0xFFFF_FFFF_FFFFUL;
    private const ulong MulticastBit = 1UL << 40;
    private const ulong LocallyAdministeredBit = 1UL << 41;
    /// <summary>The low 48 bits only (the first byte in bits 47–40): <c>From</c>, <c>TryFrom</c> and the explicit cast check it.</summary>
    static bool IPrimitiveValue<MacAddress, ulong>.IsValid(ulong value) => value <= AllBits;

    /// <summary><c>FF:FF:FF:FF:FF:FF</c>.</summary>
    public static MacAddress Broadcast => new(AllBits);

    /// <summary>Vendor prefix: the organizationally unique identifier (OUI), the first 24 bits.</summary>
    public uint VendorPrefix => (uint)(_value >> 24);

    /// <summary>Group address bit (multicast and broadcast).</summary>
    public bool IsMulticast => (_value & MulticastBit) != 0;

    /// <summary>True for <c>FF:FF:FF:FF:FF:FF</c>.</summary>
    public bool IsBroadcast => _value == AllBits;

    /// <summary>Locally administered bit: randomized (phones, Windows "random hardware addresses") or virtual adapters.</summary>
    public bool IsLocallyAdministered => (_value & LocallyAdministeredBit) != 0;

    /// <summary>Creates from the 6 bytes in transmission order.</summary>
    /// <exception cref="ArgumentException"><paramref name="bytes"/> is not exactly <see cref="Size"/> bytes.</exception>
    public static MacAddress FromBytes(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length != Size) throw new ArgumentException($"A MAC address has {Size} bytes; got {bytes.Length}.", nameof(bytes));
        return FromValidated(ReadValue(bytes));
    }

    /// <summary>Writes the 6 bytes in transmission order; false when <paramref name="destination"/> is shorter.</summary>
    public bool TryWriteBytes(Span<byte> destination)
    {
        if (destination.Length < Size) return false;
        Span<byte> full = stackalloc byte[sizeof(ulong)];
        BinaryPrimitives.WriteUInt64BigEndian(full, _value);
        full[2..].CopyTo(destination);
        return true;
    }

    /// <summary>From a BCL <see cref="PhysicalAddress"/> (e.g. <c>NetworkInterface.GetPhysicalAddress()</c>); false when it is not 6 bytes
    /// (tunnel adapters report 0 or 8 bytes).</summary>
    public static bool TryFromPhysicalAddress(PhysicalAddress? address, out MacAddress result)
    {
        result = default;
        if (address is null) return false;
        byte[] bytes = address.GetAddressBytes();     // the BCL has no span overload (checked .NET 11 preview 4)
        if (bytes.Length != Size) return false;
        result = FromValidated(ReadValue(bytes));
        return true;
    }

    /// <summary>From a BCL <see cref="PhysicalAddress"/>.</summary>
    /// <exception cref="ArgumentException">The address is not 6 bytes.</exception>
    public static MacAddress FromPhysicalAddress(PhysicalAddress address)
    {
        ArgumentNullException.ThrowIfNull(address);
        return TryFromPhysicalAddress(address, out MacAddress result)
            ? result
            : throw new ArgumentException("The physical address is not a 6-byte MAC address.", nameof(address));
    }

    /// <summary>To a BCL <see cref="PhysicalAddress"/> (allocates).</summary>
    public PhysicalAddress ToPhysicalAddress()
    {
        byte[] bytes = new byte[Size];
        TryWriteBytes(bytes);
        return new PhysicalAddress(bytes);
    }

    // ── casts (equality and order are generated) ─────────────────────────────────────────────────────────────────────────

    public static explicit operator ulong(MacAddress value) => value._value;
    public static explicit operator MacAddress(ulong value) => From(value);

    // ── formatting ───────────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary><c>00:1A:2B:3C:4D:5E</c>.</summary>
    public override string ToString() => ToString(null, null);

    /// <summary>Formats with <c>"C"</c>, <c>"D"</c> or <c>"N"</c> (lower-case letter = lower-case hex).</summary>
    /// <exception cref="FormatException">Unknown format.</exception>
    public string ToString(string? format, IFormatProvider? formatProvider = null)
    {
        Span<char> buffer = stackalloc char[MaxFormattedLength];
        TryFormat(buffer, out int written, format);
        return new string(buffer[..written]);
    }

    /// <inheritdoc cref="ToString(string?, IFormatProvider?)"/>
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default, IFormatProvider? provider = null)
    {
        (char separator, bool lowerCase) = ReadFormat(format);
        int length = separator == '\0' ? 2 * Size : MaxFormattedLength;
        if (destination.Length < length)
        {
            charsWritten = 0;
            return false;
        }

        int step = separator == '\0' ? 2 : 3;
        for (int i = 0; i < Size; i++)
        {
            int octet = (int)(_value >> (40 - 8 * i)) & 0xFF;
            int at = i * step;
            destination[at] = HexDigit(octet >> 4, lowerCase);
            destination[at + 1] = HexDigit(octet & 0xF, lowerCase);
            if (separator != '\0' && i < Size - 1) destination[at + 2] = separator;
        }
        charsWritten = length;
        return true;
    }

    /// <inheritdoc cref="ToString(string?, IFormatProvider?)"/>
    public bool TryFormat(Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format = default, IFormatProvider? provider = null)
    {
        Span<char> chars = stackalloc char[MaxFormattedLength];
        TryFormat(chars, out int length, format);
        if (utf8Destination.Length < length)
        {
            bytesWritten = 0;
            return false;
        }
        for (int i = 0; i < length; i++) utf8Destination[i] = (byte)chars[i];   // ASCII only
        bytesWritten = length;
        return true;
    }

    // ── parsing ──────────────────────────────────────────────────────────────────────────────────────────────────────────

    // Parse, the UTF-8 parse and the TryParse overloads without a provider or over a string are generated and call this one.

    /// <summary>Reads the colon or dash pairs, 12 contiguous hex digits or the Cisco form, in either case; <paramref name="provider"/> is not used.</summary>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out MacAddress result)
    {
        result = default;
        s = s.Trim();
        ulong value = 0;
        switch (s.Length)
        {
            case 12:                                                    // 001A2B3C4D5E
                if (!TryAccumulateHex(s, ref value)) return false;
                break;

            case 14:                                                    // 001a.2b3c.4d5e (Cisco)
                if (s[4] != '.' || s[9] != '.') return false;
                if (!TryAccumulateHex(s[..4], ref value) || !TryAccumulateHex(s.Slice(5, 4), ref value)
                    || !TryAccumulateHex(s.Slice(10, 4), ref value)) return false;
                break;

            case MaxFormattedLength:                                    // 00:1A:2B:3C:4D:5E or 00-1A-2B-3C-4D-5E
                char separator = s[2];
                if (separator is not (':' or '-')) return false;
                for (int i = 0; i < Size; i++)
                {
                    int at = i * 3;
                    if (i < Size - 1 && s[at + 2] != separator) return false;
                    if (!TryAccumulateHex(s.Slice(at, 2), ref value)) return false;
                }
                break;

            default:
                return false;
        }
        result = FromValidated(value);
        return true;
    }

    // ── privacy (hand-written IClassifiedData, ⚑N16) ─────────────────────────────────────────────────────────────────────

    /// <summary>Personal data, category <c>identification</c>.</summary>
    public static DataClassification Classification { get; } = new(DataSensitivity.Personal, DataCategory.Identification);

    public static int MaxMaskedLength => MaxFormattedLength;

    /// <summary>Writes <c>00:1A:2B:**:**:**</c>: the vendor prefix stays visible (useful to support, not identifying).</summary>
    public static bool TryWriteMasked(in MacAddress value, Span<char> destination, out int written)
    {
        Span<char> text = stackalloc char[MaxFormattedLength];
        value.TryFormat(text, out int length);
        return Masks.TryWritePattern(text[..length], MaskPattern, destination, out written);
    }

    // ── helpers ──────────────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>For values already known to fit 48 bits (parsed or read from 6 bytes): skips the range check.</summary>
    private static MacAddress FromValidated(ulong value) => new(value);

    private static ulong ReadValue(ReadOnlySpan<byte> sixBytes)
    {
        Span<byte> padded = stackalloc byte[sizeof(ulong)];
        padded[..2].Clear();
        sixBytes.CopyTo(padded[2..]);
        return BinaryPrimitives.ReadUInt64BigEndian(padded);
    }

    private static (char Separator, bool LowerCase) ReadFormat(ReadOnlySpan<char> format)
    {
        if (format.IsEmpty) return (':', false);
        if (format.Length == 1)
        {
            switch (format[0])
            {
                case 'C': return (':', false);
                case 'c': return (':', true);
                case 'D': return ('-', false);
                case 'd': return ('-', true);
                case 'N': return ('\0', false);
                case 'n': return ('\0', true);
            }
        }
        throw new FormatException($"Unknown MacAddress format '{format.ToString()}'. Use C, D or N (lower case for lower-case hex).");
    }

    private static char HexDigit(int nibble, bool lowerCase)
        => (char)(nibble < 10 ? '0' + nibble : (lowerCase ? 'a' : 'A') + nibble - 10);

    private static bool TryAccumulateHex(ReadOnlySpan<char> digits, ref ulong value)
    {
        foreach (char c in digits)
        {
            int nibble = c switch
            {
                >= '0' and <= '9' => c - '0',
                >= 'A' and <= 'F' => c - 'A' + 10,
                >= 'a' and <= 'f' => c - 'a' + 10,
                _ => -1,
            };
            if (nibble < 0) return false;
            value = (value << 4) | (uint)nibble;
        }
        return true;
    }
}

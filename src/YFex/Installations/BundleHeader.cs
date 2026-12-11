using System.Text.Json.Serialization;
using YFex.Cryptography;

namespace YFex.Installations;

/// <summary>
/// An application-extensible bundle kind (<c>BundleKind.From("licensing.entitlements")</c>). Its owner defines the payload and its
/// meaning. A primitive value (⚑VO17): JSON is the name as a string; <see langword="default"/> is the empty kind.
/// </summary>
[JsonConverter(typeof(PrimitiveValueJsonConverter<BundleKind, string>))]
public readonly partial struct BundleKind : IPrimitiveValue<BundleKind, string>, IValueObject
{
    /// <summary>The kind's name (<see cref="IPrimitiveValue{TSelf, T}.Value"/>); <c>""</c> for <see langword="default"/>.</summary>
    public string Name => Value;
}

/// <summary>The kind of audience addressed by a bundle.</summary>
public enum BundleAudienceKind : byte { Installation = 1, Scope = 2, Tenant = 3 }

/// <summary>Installation id text or canonical scope text, interpreted and validated by the runtime.</summary>
public readonly record struct BundleAudience(BundleAudienceKind Kind, string Value);

/// <summary>
/// Metadata authenticated by a bundle signature. Byte encoding, hashing and verification belong to the runtime.
/// </summary>
public readonly record struct BundleHeader(BundleKind Kind, string Stream, long Version, BundleAudience Audience,
    DateTimeOffset IssuedAt, DateTimeOffset ValidUntil, KeyId KeyId, Hash256 PayloadHash);

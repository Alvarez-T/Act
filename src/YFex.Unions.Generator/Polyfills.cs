// Polyfills required when targeting netstandard2.0 with LangVersion 12.

namespace System.Runtime.CompilerServices
{
    // The compiler resolves this type by name to enable init-only setters and records on netstandard2.0.
    internal static class IsExternalInit { }
}

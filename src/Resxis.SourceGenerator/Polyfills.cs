// Required for C# 9 record types when targeting netstandard2.0.
// The compiler emits init-only setters that reference this type; netstandard2.0 doesn't ship it.
namespace System.Runtime.CompilerServices;

internal static class IsExternalInit { }

// Polyfill for C# 9 init-only properties on .NET Framework 4.8.
// On .NET 5+ the type is built-in; the conditional ensures it is not redefined.
#if !NET5_0_OR_GREATER
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit { }
}
#endif

using System.Runtime.CompilerServices;

namespace Zalo.Bot.Extensions;

internal static class ObjectExtensions
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static T ThrowIfNull<T>([NotNull] this T? value, [CallerArgumentExpression(nameof(value))] string? parameterName = default)
    {
        ArgumentNullException.ThrowIfNull(value, parameterName);
        return value;
    }
}

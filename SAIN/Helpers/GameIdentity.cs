#if SPT5
#nullable enable annotations
using Il2CppInterop.Runtime.InteropTypes;

namespace SAIN;

internal static class GameIdentity
{
    // Native callbacks can return another managed wrapper for the same raid object.
    public static bool Same(object? a, object? b) =>
        ReferenceEquals(a, b)
        || (a is Il2CppObjectBase left && b is Il2CppObjectBase right && left.Pointer != System.IntPtr.Zero && left.Pointer == right.Pointer);

    public static T? Cast<T>(object? value) where T : Il2CppObjectBase =>
        value as T ?? (value as Il2CppObjectBase)?.TryCast<T>();
}
#endif

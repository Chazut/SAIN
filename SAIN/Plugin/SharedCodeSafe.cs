#if SPT5
using System;
using System.Runtime.CompilerServices;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;

namespace SAIN.Plugin;

/// <summary>
/// SPT 5.0: marks a patch as safe on a target whose native code is shared (folded) with at most
/// <see cref="MaxShared"/> other methods. Use only when every folded method either has the same meaning on the same
/// class (an explicit interface method that forwards to the target, two getters with one body), or the handler
/// checks the native class with <see cref="NativeClass.Is{T}"/> before reading anything. More folded methods than
/// <see cref="MaxShared"/> (a later game build) means the patch is skipped again.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
internal sealed class SharedCodeSafeAttribute(int maxShared) : Attribute
{
    public int MaxShared { get; } = maxShared;
}

internal static class NativeClass
{
    /// <summary>
    /// True if the native object really is a T (or a subclass). Reads only the object's class pointer, so it is safe
    /// on a wrapper the interop built over an object of another class (a folded target's other callers).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool Is<T>(Il2CppObjectBase obj)
        where T : Il2CppObjectBase
    {
        if (obj == null || obj.Pointer == IntPtr.Zero)
        {
            return false;
        }
        IntPtr klass = IL2CPP.il2cpp_object_get_class(obj.Pointer);
        IntPtr target = Il2CppClassPointerStore<T>.NativeClassPtr;
        return klass == target || IL2CPP.il2cpp_class_is_subclass_of(klass, target, false);
    }
}
#endif

#nullable disable
// Some game boundaries expose a plain object in the harness in place of a native interface.
internal static class ManagedProjection
{
    internal static T TryCast<T>(this object value) where T : class => value as T;
}

// Test-only projections of the native object and collection boundaries. Compile with
// SAIN/Helpers/GameIdentity.cs when the production source compares native identities.
namespace Il2CppInterop.Runtime
{
    public class Il2CppException : Exception { }
}

namespace Il2CppInterop.Runtime.InteropTypes
{
    public class Il2CppObjectBase
    {
        public IntPtr Pointer { get; set; }
        public T TryCast<T>() where T : class => this as T;
    }
}

namespace Il2CppSystem.Collections.Generic
{
    public partial class List<T> : System.Collections.Generic.List<T>
    {
        public List() { }
        public List(int capacity) : base(capacity) { }
    }
}

namespace Il2CppSystem
{
    public sealed class Nullable<T> where T : struct
    {
        public bool HasValue { get; }
        public T Value { get; }
        public Nullable() { }
        public Nullable(T value) { HasValue = true; Value = value; }
        public static implicit operator Nullable<T>(T value) => new(value);
    }
}

namespace Il2CppInterop.Runtime.InteropTypes.Arrays
{
    // Keep separate buffers and value-returning indexers like the IL2CPP non-alloc APIs.
    // Non-alloc physics calls must receive a native buffer to preserve write-back.
    public sealed class Il2CppReferenceArray<T>(int size) where T : class
    {
        public T[] Buffer { get; } = new T[size];
        public int Length => Buffer.Length;
        public T this[int index] { get => Buffer[index]; set => Buffer[index] = value; }
    }

    public sealed class Il2CppStructArray<T>(int size) where T : struct
    {
        private readonly T[] _buffer = new T[size];
        public static implicit operator Il2CppStructArray<T>(T[] data)
        {
            if (data == null) return null;
            var array = new Il2CppStructArray<T>(data.Length);
            Array.Copy(data, array._buffer, data.Length);
            return array;
        }
        public int Length => _buffer.Length;
        public T this[int index] { get => _buffer[index]; set => _buffer[index] = value; }
    }
}

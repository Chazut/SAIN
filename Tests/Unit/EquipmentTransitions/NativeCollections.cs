#if SPT5
// Keep native calls and managed projections distinct to exercise the production
// scratch list, filtering and enumeration logic against the fixture inventory.
namespace Il2CppSystem
{
    internal interface IDisposable : System.IDisposable { }
}

namespace Il2CppSystem.Collections
{
    internal interface IEnumerator
    {
        bool MoveNext();
    }
}

namespace Il2CppSystem.Collections.Generic
{
    internal interface IList<T> : System.Collections.Generic.IList<T> { }
    internal interface IEnumerable<T>
    {
        Enumerator<T> GetEnumerator();
    }

    internal sealed class Enumerator<T>(System.Collections.Generic.IEnumerator<T> iterator) : IEnumerator, IDisposable
    {
        public T Current => iterator.Current;
        public bool MoveNext() => iterator.MoveNext();
        public void Dispose() => iterator.Dispose();
        public TItem Cast<TItem>() where TItem : class => (TItem)(object)this;
    }

    public partial class List<T> : IList<T>, IEnumerable<T>
    {
        Enumerator<T> IEnumerable<T>.GetEnumerator() => new(base.GetEnumerator());
        public TItem Cast<TItem>() where TItem : class => (TItem)(object)this;
    }
}
#endif

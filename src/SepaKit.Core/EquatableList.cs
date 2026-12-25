using System.Collections;
using System.Runtime.CompilerServices;

namespace SepaKit;

/// <summary>A read-only list that is equal to another list with equal items in the same order.</summary>
/// <typeparam name="T">The type of the items.</typeparam>
/// <remarks>
/// Records compare ordinary lists by reference. With this type, two messages with the same content
/// are equal. It can be created with a collection expression: <c>EquatableList&lt;int&gt; list = [1, 2];</c>
/// </remarks>
[CollectionBuilder(typeof(EquatableList), nameof(EquatableList.Create))]
public sealed class EquatableList<T> : IReadOnlyList<T>, IEquatable<EquatableList<T>>
{
    private readonly T[] _items;

    internal EquatableList(T[] items) => _items = items;

    /// <inheritdoc />
    public int Count => _items.Length;

    /// <inheritdoc />
    public T this[int index] => _items[index];

    /// <inheritdoc />
    public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)_items).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <inheritdoc />
    public bool Equals(EquatableList<T>? other) => other is not null && _items.AsSpan().SequenceEqual(other._items);

    /// <inheritdoc />
    public override bool Equals(object? obj) => Equals(obj as EquatableList<T>);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = default(HashCode);
        foreach (var item in _items)
        {
            hash.Add(item);
        }

        return hash.ToHashCode();
    }
}

/// <summary>Creates <see cref="EquatableList{T}"/> instances.</summary>
public static class EquatableList
{
    /// <summary>Creates a list with a copy of the items.</summary>
    public static EquatableList<T> Create<T>(ReadOnlySpan<T> items) => new(items.ToArray());
}

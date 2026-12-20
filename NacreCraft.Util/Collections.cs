using System.Collections;

namespace NacreCraft.Util;

//double-ended list interface, maps to vanilla net.minecraft.util.ListAndDeque
public interface ListAndDeque<T> : IList<T>
{
    ListAndDeque<T> Reversed();

    T GetFirst();
    T GetLast();
    void AddFirst(T value);
    void AddLast(T value);
    T RemoveFirst();
    T RemoveLast();
    bool OfferFirst(T value);
    bool OfferLast(T value);
    T? PollFirst();
    T? PollLast();
    T? PeekFirst();
    T? PeekLast();
    bool RemoveFirstOccurrence(T value);
    bool RemoveLastOccurrence(T value);
    IEnumerator<T> DescendingIterator();
}

//circular buffer implementation of ListAndDeque, maps to vanilla net.minecraft.util.ArrayListDeque
public sealed class ArrayListDeque<T> : ListAndDeque<T>
{
    private T[] _contents;
    private int _head;
    private int _size;

    public ArrayListDeque() : this(1) { }

    public ArrayListDeque(int capacity)
    {
        _contents = new T[Math.Max(1, capacity)];
        _head = 0;
        _size = 0;
    }

    public int Count => _size;
    public int Size => _size;
    public int Capacity => _contents.Length;
    public bool IsReadOnly => false;
    public bool IsEmpty => _size == 0;

    public T this[int index]
    {
        get => Get(index);
        set => Set(index, value);
    }

    private int GetIndex(int index) => (index + _head) % _contents.Length;

    private void VerifyIndexInRange(int index, int size)
    {
        if (index < 0 || index >= size) throw new ArgumentOutOfRangeException(nameof(index));
    }

    private void VerifyIndexInRange(int index) => VerifyIndexInRange(index, _size);

    public T Get(int index)
    {
        VerifyIndexInRange(index);
        return _contents[GetIndex(index)];
    }

    public T Set(int index, T element)
    {
        VerifyIndexInRange(index);
        var inner = GetIndex(index);
        var current = _contents[inner];
        _contents[inner] = element;
        return current;
    }

    public void Add(T value) => AddLast(value);
    public void Add(int index, T element)
    {
        VerifyIndexInRange(index, _size + 1);
        if (_size == _contents.Length) Grow();
        var internalIndex = GetIndex(index);
        if (index == _size)
        {
            _contents[internalIndex] = element;
        }
        else if (index == 0)
        {
            _head--;
            if (_head < 0) _head += _contents.Length;
            _contents[GetIndex(0)] = element;
        }
        else
        {
            for (var i = _size - 1; i >= index; i--)
                _contents[GetIndex(i + 1)] = _contents[GetIndex(i)];
            _contents[internalIndex] = element;
        }
        _size++;
    }

    private void Grow()
    {
        var newLength = _contents.Length + Math.Max(_contents.Length >> 1, 1);
        var newContents = new T[newLength];
        for (var i = 0; i < _size; i++) newContents[i] = _contents[GetIndex(i)];
        _head = 0;
        _contents = newContents;
    }

    public T RemoveAt(int index)
    {
        VerifyIndexInRange(index);
        var innerIndex = GetIndex(index);
        var value = _contents[innerIndex];
        if (index == 0)
        {
            _contents[innerIndex] = default!;
            _head = (_head + 1) % _contents.Length;
        }
        else if (index == _size - 1)
        {
            _contents[innerIndex] = default!;
        }
        else
        {
            for (var i = index + 1; i < _size; i++)
                _contents[GetIndex(i - 1)] = _contents[GetIndex(i)];
            _contents[GetIndex(_size - 1)] = default!;
        }
        _size--;
        return value;
    }

    public int RemoveIf(Predicate<T> filter)
    {
        var removed = 0;
        for (var i = 0; i < _size; i++)
        {
            var value = Get(i);
            if (filter(value))
            {
                removed++;
            }
            else if (removed != 0)
            {
                _contents[GetIndex(i - removed)] = value;
                _contents[GetIndex(i)] = default!;
            }
        }
        _size -= removed;
        return removed;
    }

    public void ReplaceAll(Func<T, T> @operator)
    {
        for (var i = 0; i < _size; i++)
        {
            var index = GetIndex(i);
            _contents[index] = @operator(_contents[index]);
        }
    }

    public void AddFirst(T value) => Add(0, value);
    public void AddLast(T value) => Add(_size, value);
    public bool OfferFirst(T value) { AddFirst(value); return true; }
    public bool OfferLast(T value) { AddLast(value); return true; }

    public T RemoveFirst()
    {
        if (_size == 0) throw new InvalidOperationException("Deque is empty");
        return RemoveAt(0);
    }

    public T RemoveLast()
    {
        if (_size == 0) throw new InvalidOperationException("Deque is empty");
        return RemoveAt(_size - 1);
    }

    public ListAndDeque<T> Reversed() => new ReversedView(this);

    public T? PollFirst() => _size == 0 ? default : RemoveFirst();
    public T? PollLast() => _size == 0 ? default : RemoveLast();

    public T GetFirst()
    {
        if (_size == 0) throw new InvalidOperationException("Deque is empty");
        return Get(0);
    }

    public T GetLast()
    {
        if (_size == 0) throw new InvalidOperationException("Deque is empty");
        return Get(_size - 1);
    }

    public T? PeekFirst() => _size == 0 ? default : GetFirst();
    public T? PeekLast() => _size == 0 ? default : GetLast();

    public bool RemoveFirstOccurrence(T value)
    {
        for (var i = 0; i < _size; i++)
        {
            if (!EqualityComparer<T>.Default.Equals(value, Get(i))) continue;
            RemoveAt(i);
            return true;
        }
        return false;
    }

    public bool RemoveLastOccurrence(T value)
    {
        for (var i = _size - 1; i >= 0; i--)
        {
            if (!EqualityComparer<T>.Default.Equals(value, Get(i))) continue;
            RemoveAt(i);
            return true;
        }
        return false;
    }

    public IEnumerator<T> DescendingIterator()
    {
        for (var i = _size - 1; i >= 0; i--) yield return Get(i);
    }

    public IEnumerator<T> GetEnumerator()
    {
        for (var i = 0; i < _size; i++) yield return Get(i);
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    int IList<T>.IndexOf(T item) => IndexOf(item);

    public int IndexOf(T item)
    {
        for (var i = 0; i < _size; i++)
            if (EqualityComparer<T>.Default.Equals(Get(i), item)) return i;
        return -1;
    }

    public void Insert(int index, T item) => Add(index, item);

    void IList<T>.RemoveAt(int index) => RemoveAt(index);

    public bool Contains(T item) => IndexOf(item) >= 0;

    void ICollection<T>.Add(T item) => AddLast(item);

    public void Clear() => _size = 0;

    public void CopyTo(T[] array, int arrayIndex)
    {
        for (var i = 0; i < _size; i++) array[arrayIndex + i] = Get(i);
    }

    public bool Remove(T item) => RemoveFirstOccurrence(item);

    private sealed class ReversedView(ArrayListDeque<T> source) : ListAndDeque<T>
    {
        public int Count => source.Count;
        public bool IsReadOnly => source.IsReadOnly;
        public T this[int index] { get => source[ReverseIndex(index)]; set => source[ReverseIndex(index)] = value; }
        private int ReverseIndex(int index) => source.Count - 1 - index;

        public ListAndDeque<T> Reversed() => source;
        public T GetFirst() => source.GetLast();
        public T GetLast() => source.GetFirst();
        public void AddFirst(T value) => source.AddLast(value);
        public void AddLast(T value) => source.AddFirst(value);
        public T RemoveFirst() => source.RemoveLast();
        public T RemoveLast() => source.RemoveFirst();
        public bool OfferFirst(T value) => source.OfferLast(value);
        public bool OfferLast(T value) => source.OfferFirst(value);
        public T? PollFirst() => source.PollLast();
        public T? PollLast() => source.PollFirst();
        public T? PeekFirst() => source.PeekLast();
        public T? PeekLast() => source.PeekFirst();
        public bool RemoveFirstOccurrence(T value) => source.RemoveLastOccurrence(value);
        public bool RemoveLastOccurrence(T value) => source.RemoveFirstOccurrence(value);
        public IEnumerator<T> DescendingIterator() => source.GetEnumerator();
        public IEnumerator<T> GetEnumerator() => source.DescendingIterator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        public int IndexOf(T item)
        {
            var index = source.IndexOf(item);
            return index == -1 ? -1 : ReverseIndex(index);
        }
        public void Insert(int index, T item) => source.Insert(ReverseIndex(index), item);
        public T RemoveAt(int index)
        {
            var mapped = ReverseIndex(index);
            return source.RemoveAt(mapped);
        }

        void IList<T>.RemoveAt(int index) => source.RemoveAt(ReverseIndex(index));
        public void Add(T item) => source.Add(item);
        public void Clear() => source.Clear();
        public bool Contains(T item) => source.Contains(item);
        public void CopyTo(T[] array, int arrayIndex) => source.CopyTo(array, arrayIndex);
        public bool Remove(T item) => source.Remove(item);
    }
}

//sorted set with array binary search, maps to vanilla net.minecraft.util.SortedArraySet
public sealed class SortedArraySet<T> : ICollection<T>
{
    private static readonly Comparer<T> DefaultComparer = Comparer<T>.Default;
    private readonly IComparer<T> _comparator;
    private T[] _contents;
    private int _size;

    private SortedArraySet(int capacity, IComparer<T> comparator)
    {
        if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
        _comparator = comparator;
        _contents = new T[Math.Max(1, capacity)];
    }

    public static SortedArraySet<T> Create(int initialCapacity = 10)
        => new(initialCapacity, DefaultComparer);

    public static SortedArraySet<T> Create(IComparer<T> comparator, int initialCapacity = 10)
        => new(initialCapacity, comparator);

    public int Count => _size;
    public bool IsReadOnly => false;

    private int FindIndex(T value) => Array.BinarySearch(_contents, 0, _size, value, _comparator);

    private static int InsertionPosition(int position) => ~position;

    public bool Add(T value)
    {
        var position = FindIndex(value);
        if (position >= 0) return false;
        AddInternal(value, InsertionPosition(position));
        return true;
    }

    private void Grow(int required)
    {
        if (required <= _contents.Length) return;
        var newLength = required;
        if (_contents.Length > 0) newLength = Math.Max(required, _contents.Length + Math.Max(_contents.Length / 2, 1));
        var next = new T[Math.Max(10, newLength)];
        Array.Copy(_contents, next, _size);
        _contents = next;
    }

    private void AddInternal(T value, int position)
    {
        Grow(_size + 1);
        if (position != _size) Array.Copy(_contents, position, _contents, position + 1, _size - position);
        _contents[position] = value;
        _size++;
    }

    private void RemoveInternal(int position)
    {
        _size--;
        if (position != _size) Array.Copy(_contents, position + 1, _contents, position, _size - position);
        _contents[_size] = default!;
    }

    public T AddOrGet(T value)
    {
        var position = FindIndex(value);
        if (position >= 0) return _contents[position];
        AddInternal(value, InsertionPosition(position));
        return value;
    }

    public T? Get(T value)
    {
        var position = FindIndex(value);
        return position >= 0 ? _contents[position] : default;
    }

    public T First()
    {
        if (_size == 0) throw new InvalidOperationException("Set is empty");
        return _contents[0];
    }

    public T Last()
    {
        if (_size == 0) throw new InvalidOperationException("Set is empty");
        return _contents[_size - 1];
    }

    public bool Contains(T item) => FindIndex(item) >= 0;
    public bool Remove(T item)
    {
        var position = FindIndex(item);
        if (position < 0) return false;
        RemoveInternal(position);
        return true;
    }

    public IEnumerator<T> GetEnumerator()
    {
        for (var i = 0; i < _size; i++) yield return _contents[i];
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public void Clear() => _size = 0;

    public void CopyTo(T[] array, int arrayIndex)
        => Array.Copy(_contents, 0, array, arrayIndex, _size);

    void ICollection<T>.Add(T item) => Add(item);
}

//Map lookup by integer id with sparse/continuous strategies, maps to vanilla net.minecraft.util.ByIdMap
public static class ByIdMap
{
    public enum OutOfBoundsStrategy
    {
        Zero,
        Wrap,
        Clamp,
    }

    private static Dictionary<int, T> CreateMap<T>(Func<T, int> idGetter, T[] values)
    {
        if (values.Length == 0) throw new ArgumentException("Empty value list", nameof(values));
        var map = new Dictionary<int, T>();
        foreach (var value in values)
        {
            var id = idGetter(value);
            if (!map.TryAdd(id, value))
                throw new ArgumentException($"Duplicate entry on id {id}: current={value}, previous={map[id]}");
        }
        return map;
    }

    public static Func<int, T?> Sparse<T>(Func<T, int> idGetter, T[] values, T? defaultValue = default)
    {
        var map = CreateMap(idGetter, values);
        return id => map.TryGetValue(id, out var value) ? value : defaultValue;
    }

    private static T[] CreateSortedArray<T>(Func<T, int> idGetter, T[] values)
    {
        var length = values.Length;
        if (length == 0) throw new ArgumentException("Empty value list", nameof(values));
        var result = new T[length];
        foreach (var value in values)
        {
            var id = idGetter(value);
            if (id < 0 || id >= length)
                throw new ArgumentException($"Values are not continuous, found index {id} for value {value}");
            if (result[id] is not null)
                throw new ArgumentException($"Duplicate entry on id {id}: current={value}, previous={result[id]}");
            result[id] = value;
        }
        for (var i = 0; i < length; i++)
            if (result[i] is null) throw new ArgumentException($"Missing value at index: {i}");
        return result;
    }

    public static Func<int, T> Continuous<T>(Func<T, int> idGetter, T[] values, OutOfBoundsStrategy strategy)
    {
        var array = CreateSortedArray(idGetter, values);
        var length = array.Length;
        return strategy switch
        {
            OutOfBoundsStrategy.Zero => id => id < 0 || id >= length ? array[0] : array[id],
            OutOfBoundsStrategy.Wrap => id => array[Mth.PositiveModulo(id, length)],
            OutOfBoundsStrategy.Clamp => id => array[Mth.Clamp(id, 0, length - 1)],
            _ => throw new ArgumentOutOfRangeException(nameof(strategy)),
        };
    }
}

//assigns unique ids per class hierarchy, maps to vanilla net.minecraft.util.ClassTreeIdRegistry
public sealed class ClassTreeIdRegistry
{
    public const int NoIdValue = -1;
    private readonly Dictionary<Type, int> _classToLastId = new();

    public int GetLastIdFor(Type type)
    {
        if (_classToLastId.TryGetValue(type, out var id)) return id;
        var superclass = type;
        while (true)
        {
            superclass = superclass.BaseType!;
            if (superclass is null || superclass == typeof(object)) return NoIdValue;
            if (_classToLastId.TryGetValue(superclass, out id)) return id;
        }
    }

    public int GetCount(Type type) => GetLastIdFor(type) + 1;

    public int Define(Type type)
    {
        var id = GetLastIdFor(type);
        var nextId = id == NoIdValue ? 0 : id + 1;
        _classToLastId[type] = nextId;
        return nextId;
    }
}

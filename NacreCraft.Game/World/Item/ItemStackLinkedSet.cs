using System.Collections;

namespace NacreCraft.Game.World.Items;

//ItemStackLinkedSet a set of stacks compared by item type and components, maps to vanilla net.minecraft.world.item.ItemStackLinkedSet
public static class ItemStackLinkedSet
{
    //CreateTypeAndComponentsSet a set preserving insertion order, comparing item type and components
    public static ISet<ItemStack> CreateTypeAndComponentsSet()
        => new LinkedHashSet(new TypeAndComponentsComparer());

    //TypeAndComponentsComparer item + component patch equality with a stable hash
    private sealed class TypeAndComponentsComparer : IEqualityComparer<ItemStack>
    {
        public bool Equals(ItemStack? x, ItemStack? y)
        {
            if (ReferenceEquals(x, y)) return true;
            if (x is null || y is null) return false;
            if (x.IsEmpty() || y.IsEmpty()) return x.IsEmpty() && y.IsEmpty();
            return x.IsSameItemAndComponentsAs(y);
        }

        public int GetHashCode(ItemStack stack)
        {
            if (stack.IsEmpty()) return 0;
            return HashCode.Combine(stack.GetItem(), stack.Count > 0 ? stack.GetComponents().AsPatch().AsMap().Count : 0);
        }
    }

    //LinkedHashSet insertion-ordered set with an explicit comparer
    private sealed class LinkedHashSet(IEqualityComparer<ItemStack> comparer) : ISet<ItemStack>
    {
        private readonly Dictionary<ItemStack, LinkedListNode<ItemStack>> _map = new(comparer);
        private readonly LinkedList<ItemStack> _order = new();

        public int Count => _map.Count;
        public bool IsReadOnly => false;

        public bool Add(ItemStack item)
        {
            if (_map.ContainsKey(item)) return false;
            _map[item] = _order.AddLast(item);
            return true;
        }

        public void Clear()
        {
            _map.Clear();
            _order.Clear();
        }

        public bool Contains(ItemStack item) => _map.ContainsKey(item);

        public void CopyTo(ItemStack[] array, int arrayIndex)
        {
            foreach (var item in _order) array[arrayIndex++] = item;
        }

        public bool Remove(ItemStack item)
        {
            if (!_map.TryGetValue(item, out var node)) return false;
            _map.Remove(item);
            _order.Remove(node);
            return true;
        }

        public IEnumerator<ItemStack> GetEnumerator() => _order.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public void ExceptWith(IEnumerable<ItemStack> other)
        {
            foreach (var item in other) Remove(item);
        }

        public void IntersectWith(IEnumerable<ItemStack> other)
        {
            var keep = new HashSet<ItemStack>(other, comparer);
            foreach (var item in _order.ToList())
            {
                if (!keep.Contains(item)) Remove(item);
            }
        }

        public bool IsProperSubsetOf(IEnumerable<ItemStack> other) => new HashSet<ItemStack>(_order, comparer).IsProperSubsetOf(other);
        public bool IsProperSupersetOf(IEnumerable<ItemStack> other) => new HashSet<ItemStack>(_order, comparer).IsProperSupersetOf(other);
        public bool IsSubsetOf(IEnumerable<ItemStack> other) => new HashSet<ItemStack>(_order, comparer).IsSubsetOf(other);
        public bool IsSupersetOf(IEnumerable<ItemStack> other) => new HashSet<ItemStack>(_order, comparer).IsSupersetOf(other);
        public bool Overlaps(IEnumerable<ItemStack> other) => new HashSet<ItemStack>(_order, comparer).Overlaps(other);
        public bool SetEquals(IEnumerable<ItemStack> other) => new HashSet<ItemStack>(_order, comparer).SetEquals(other);

        public void SymmetricExceptWith(IEnumerable<ItemStack> other)
        {
            foreach (var item in other)
            {
                if (!Remove(item)) Add(item);
            }
        }

        public void UnionWith(IEnumerable<ItemStack> other)
        {
            foreach (var item in other) Add(item);
        }

        void ICollection<ItemStack>.Add(ItemStack item) => Add(item);
    }
}

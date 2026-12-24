using System.Buffers.Binary;
using NacreCraft.Game.World.Items;
using NacreCraft.Nbt;

namespace NacreCraft.Game.World.Level.Block;

//TrialChamberNbt shared NBT helpers for trial spawner and vault UUID sets and item lists
internal static class TrialChamberNbt
{
    public static ListTag WriteUuidList(IEnumerable<Guid> uuids)
    {
        var list = new ListTag();
        foreach (var uuid in uuids)
            list.Add(new IntArrayTag(UuidToIntArray(uuid)));
        return list;
    }

    public static void ReadUuidCollection(ListTag? list, ICollection<Guid> output)
    {
        output.Clear();
        if (list is null) return;
        for (var i = 0; i < list.Count; i++)
        {
            var array = list.GetIntArray(i);
            if (array is not null && IntArrayToUuid(array.Value) is { } uuid) output.Add(uuid);
        }
    }

    public static ListTag WriteItemList(IEnumerable<ItemStack> items)
    {
        var list = new ListTag();
        foreach (var item in items)
            if (ItemStack.ToNbt(item) is { } tag)
                list.Add(tag);
        return list;
    }

    public static List<ItemStack> ReadItemList(ListTag? list)
    {
        var result = new List<ItemStack>();
        if (list is null) return result;
        for (var i = 0; i < list.Count; i++)
            result.Add(ItemStack.ReadNbt(list.GetCompound(i)));
        return result;
    }

    public static int[] UuidToIntArray(Guid uuid)
    {
        Span<byte> bytes = stackalloc byte[16];
        uuid.TryWriteBytes(bytes, bigEndian: true, out _);
        var result = new int[4];
        for (var i = 0; i < 4; i++)
            result[i] = BinaryPrimitives.ReadInt32BigEndian(bytes.Slice(i * 4, 4));
        return result;
    }

    public static Guid? IntArrayToUuid(int[] value)
    {
        if (value.Length != 4) return null;
        Span<byte> bytes = stackalloc byte[16];
        for (var i = 0; i < 4; i++)
            BinaryPrimitives.WriteInt32BigEndian(bytes.Slice(i * 4, 4), value[i]);
        return new Guid(bytes, bigEndian: true);
    }
}

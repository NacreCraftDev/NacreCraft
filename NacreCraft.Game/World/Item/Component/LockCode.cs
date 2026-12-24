using NacreCraft.Codec;
using NacreCraft.Game.Advancements.Predicates;
using NacreCraft.Game.Commands.Arguments;
using NacreCraft.Network;
using NacreCraft.Nbt;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Items.Component;

//LockCode the item predicate that unlocks a container, maps to vanilla net.minecraft.world.LockCode
public sealed record LockCode(ItemPredicate Predicate)
{
    public static readonly LockCode NoLock = new(new ItemPredicate(
        Optional<HolderSet<Item>>.Empty(), MinMaxBounds.Ints.Any,
        new DataComponentMatchers(DataComponentExactPredicate.Empty,
            new Dictionary<DataComponentPredicate.Type, DataComponentPredicate>())));

    public static readonly Codec<LockCode> Codec = ItemPredicate.Codec.Xmap(
        predicate => new LockCode(predicate), value => value.Predicate);

    //StreamCodec encodes the predicate through its persistent codec into NBT; vanilla does not network synchronize lock codes
    public static readonly StreamCodec<RegistryFriendlyByteBuf, LockCode> StreamCodec = new LockCodeStreamCodec();

    public bool UnlocksWith(ItemStack itemStack) => Predicate.Test(itemStack);
}

//LockCodeStreamCodec NBT-backed network codec for LockCode
internal sealed class LockCodeStreamCodec : StreamCodec<RegistryFriendlyByteBuf, LockCode>
{
    public LockCode Decode(RegistryFriendlyByteBuf buf)
    {
        var tag = buf.ReadNbt() ?? throw new InvalidOperationException("missing lock code payload");
        var predicate = ItemPredicate.Codec.Parse(NbtOps.Instance, tag).GetOrThrow();
        return new LockCode(predicate);
    }

    public void Encode(RegistryFriendlyByteBuf buf, LockCode value)
    {
        var tag = ItemPredicate.Codec.EncodeStart(NbtOps.Instance, value.Predicate).GetOrThrow();
        buf.WriteNbt(tag);
    }
}

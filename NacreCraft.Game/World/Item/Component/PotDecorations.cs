using NacreCraft.Codec;
using NacreCraft.Network;
using NacreCraft.Registry;
using RegistryItem = NacreCraft.Registry.Item;

namespace NacreCraft.Game.World.Items.Component;

//PotDecorations the four sherd decorations of a decorated pot, maps to vanilla net.minecraft.world.level.block.entity.PotDecorations
public sealed record PotDecorations
{
    public static readonly PotDecorations Empty = new(null, null, null, null);

    public PotDecorations(Item? back, Item? left, Item? right, Item? front)
    {
        Back = Normalize(back);
        Left = Normalize(left);
        Right = Normalize(right);
        Front = Normalize(front);
    }

    public Item? Back { get; }
    public Item? Left { get; }
    public Item? Right { get; }
    public Item? Front { get; }

    private static Item? Normalize(Item? item)
        => item is null || ReferenceEquals(item, Brick) ? null : item;

    private static Item Brick => BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("brick"))
        ?? throw new InvalidOperationException("brick item is not registered");

    public static readonly Codec<PotDecorations> Codec = RegistryItem.CODEC.ListOf().ComapFlatMap(
        holders =>
        {
            if (holders.Count > 4)
                return DataResult<PotDecorations>.Error(() => "pot decorations exceed 4 entries");
            var items = holders.Select(holder => holder.Value).ToList();
            return DataResult<PotDecorations>.Success(new PotDecorations(
                items.ElementAtOrDefault(0), items.ElementAtOrDefault(1),
                items.ElementAtOrDefault(2), items.ElementAtOrDefault(3)));
        },
        value => value.Ordered().Select(item => BuiltInRegistries.ITEM.WrapAsHolder(item)).ToList());

    public static readonly StreamCodec<RegistryFriendlyByteBuf, PotDecorations> StreamCodec =
        new PotDecorationsStreamCodec();

    //Ordered returns the four decoration positions with the brick item standing for an empty slot, maps to vanilla ordered
    public IReadOnlyList<Item> Ordered() => new[] { Back ?? Brick, Left ?? Brick, Right ?? Brick, Front ?? Brick };
}

//PotDecorationsStreamCodec network codec, writes the four ordered item registry ids
internal sealed class PotDecorationsStreamCodec : StreamCodec<RegistryFriendlyByteBuf, PotDecorations>
{
    public PotDecorations Decode(RegistryFriendlyByteBuf buf)
    {
        var itemRegistry = buf.Lookup(Registries.ITEM);
        var items = new Item?[4];
        for (var i = 0; i < 4; i++) items[i] = itemRegistry.ByIdOrThrow(buf.ReadVarInt());
        return new PotDecorations(items[0], items[1], items[2], items[3]);
    }

    public void Encode(RegistryFriendlyByteBuf buf, PotDecorations value)
    {
        var itemRegistry = buf.Lookup(Registries.ITEM);
        foreach (var item in value.Ordered()) buf.WriteVarInt(itemRegistry.GetIdOrThrow(item));
    }
}

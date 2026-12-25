using NacreCraft.Codec;
using NacreCraft.Network;

namespace NacreCraft.Game.World.Items.Enchanting;

//Enchantable enchantability value of an item, maps to vanilla net.minecraft.world.item.enchantment.Enchantable
//Higher values make the enchanting table offer better levels for the item
public sealed record Enchantable(int Value)
{
    //Codec persistence codec, positive integer field value, maps to vanilla CODEC
    public static readonly Codec<Enchantable> Codec = RecordCodecBuilder.Of1<Enchantable, int>(
        Codecs.Int.FieldOf("value").ForGetter<Enchantable, int>(enchantable => enchantable.Value),
        value => value > 0
            ? new Enchantable(value)
            : throw new ArgumentOutOfRangeException(nameof(value),
                $"Enchantment value must be positive, but was {value}"));

    //StreamCodec network codec for the component, maps to vanilla STREAM_CODEC
    public static readonly StreamCodec<RegistryFriendlyByteBuf, Enchantable> StreamCodec =
        new EnchantableStreamCodec();
}

//EnchantableStreamCodec writes the enchantment value as a VarInt
internal sealed class EnchantableStreamCodec : StreamCodec<RegistryFriendlyByteBuf, Enchantable>
{
    public Enchantable Decode(RegistryFriendlyByteBuf buf) => new(buf.ReadVarInt());

    public void Encode(RegistryFriendlyByteBuf buf, Enchantable value) => buf.WriteVarInt(value.Value);
}

using NacreCraft.Codec;
using NacreCraft.Network;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Items.Component;

//BannerPatternLayers the pattern layers of a banner, maps to vanilla net.minecraft.world.level.block.entity.BannerPatternLayers
public sealed record BannerPatternLayers(IReadOnlyList<BannerPatternLayers.Layer> Layers)
{
    public static readonly BannerPatternLayers Empty = new(Array.Empty<Layer>());

    public static readonly Codec<BannerPatternLayers> Codec = Layer.Codec.ListOf()
        .Xmap(layers => new BannerPatternLayers(layers), value => value.Layers);

    public static readonly StreamCodec<RegistryFriendlyByteBuf, BannerPatternLayers> StreamCodec =
        new BannerPatternLayersStreamCodec();

    //WithLayerAdded returns a copy with one more layer, maps to vanilla Builder.add
    public BannerPatternLayers WithLayerAdded(Layer layer)
    {
        var layers = new List<Layer>(Layers) { layer };
        return new BannerPatternLayers(layers);
    }

    //Layer one banner pattern and its dye color, maps to vanilla BannerPatternLayers.Layer
    public sealed record Layer(Identifier Pattern, DyeColor Color)
    {
        public static readonly Codec<Layer> Codec = RecordCodecBuilder.Of2(
            ItemComponentCodecs.IdentifierCodec.FieldOf("pattern").ForGetter((Layer value) => value.Pattern),
            DyeColor.Codec.FieldOf("color").ForGetter((Layer value) => value.Color),
            (pattern, color) => new Layer(pattern, color));
    }
}

//BannerPatternLayersStreamCodec network codec, writes each layer's pattern identifier and dye color id
internal sealed class BannerPatternLayersStreamCodec : StreamCodec<RegistryFriendlyByteBuf, BannerPatternLayers>
{
    public BannerPatternLayers Decode(RegistryFriendlyByteBuf buf)
    {
        var count = buf.ReadVarInt();
        var layers = new List<BannerPatternLayers.Layer>(count);
        for (var i = 0; i < count; i++)
        {
            var pattern = buf.ReadIdentifier();
            var color = DyeColor.ById(buf.ReadVarInt());
            layers.Add(new BannerPatternLayers.Layer(pattern, color));
        }
        return new BannerPatternLayers(layers);
    }

    public void Encode(RegistryFriendlyByteBuf buf, BannerPatternLayers value)
    {
        buf.WriteVarInt(value.Layers.Count);
        foreach (var layer in value.Layers)
        {
            buf.WriteIdentifier(layer.Pattern);
            buf.WriteVarInt(layer.Color.Id);
        }
    }
}

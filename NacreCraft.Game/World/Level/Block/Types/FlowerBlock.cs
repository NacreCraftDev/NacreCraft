using NacreCraft.Codec;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//FlowerBlock flower base, maps to vanilla net.minecraft.world.level.block.FlowerBlock
//A small single-cell plant on a six-pixel column carrying suspicious stew effects
public class FlowerBlock : Blocks.VegetationBlock, SuspiciousEffectHolder
{
    private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(6.0, 0.0, 10.0);

    //CODEC block type codec carrying the suspicious stew effects, maps to vanilla FlowerBlock.CODEC
    public static readonly MapCodec<RegBlock> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<FlowerBlock, SuspiciousStewEffects, BlockPropertiesUnit>(
            SuspiciousStewEffects.Codec.FieldOf("suspicious_stew_effects")
                .ForGetter<FlowerBlock, SuspiciousStewEffects>(b => b.GetSuspiciousEffects()),
            BlockCodecs.PropertiesField<FlowerBlock>(),
            (effects, _) => new FlowerBlock("flower", effects)));

    private readonly string _name;
    private readonly SuspiciousStewEffects? _explicitEffects;
    private SuspiciousStewEffects? _suspiciousEffects;

    public FlowerBlock(string name) : base(name) => _name = name;

    public FlowerBlock(string name, SuspiciousStewEffects effects) : base(name)
    {
        _name = name;
        _explicitEffects = effects;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => Shape;

    //GetSuspiciousEffects builds the vanilla stew effect lazily so constructing blocks does not force the mob effect registry early
    public SuspiciousStewEffects GetSuspiciousEffects() => _suspiciousEffects ??= _explicitEffects ?? BuildVanillaEffects(_name);

    //GetBeeInteractionEffect the effect a bee gets from the flower, null for plain flowers, maps to vanilla FlowerBlock.getBeeInteractionEffect
    public virtual MobEffectInstance? GetBeeInteractionEffect() => null;

    protected static SuspiciousStewEffects MakeEffectList(Holder<NacreCraft.Registry.MobEffect> effect, float seconds)
        => new(new[]
        {
            new SuspiciousStewEffects.Entry(effect, (int)MathF.Floor(seconds * 20.0f)),
        });

    //BuildVanillaEffects the suspicious stew effect each vanilla flower block carries, matching vanilla Blocks.java registrations
    private static SuspiciousStewEffects BuildVanillaEffects(string name)
    {
        Holder<NacreCraft.Registry.MobEffect>? effect = name switch
        {
            "dandelion" or "golden_dandelion" or "blue_orchid" => MobEffects.SATURATION,
            "torchflower" or "poppy" or "cornflower" => MobEffects.NIGHT_VISION,
            "allium" => MobEffects.FIRE_RESISTANCE,
            "azure_bluet" or "lily_of_the_valley" => MobEffects.BLINDNESS,
            "red_tulip" or "orange_tulip" or "white_tulip" or "pink_tulip" => MobEffects.WEAKNESS,
            "oxeye_daisy" => MobEffects.REGENERATION,
            "wither_rose" => MobEffects.WITHER,
            "closed_eyeblossom" or "open_eyeblossom" => MobEffects.BLINDNESS,
            _ => null,
        };
        if (effect is null) return SuspiciousStewEffects.Empty;
        var seconds = name switch
        {
            "dandelion" or "golden_dandelion" or "blue_orchid" => 0.35f,
            "torchflower" or "poppy" => 5.0f,
            "allium" => 3.0f,
            "azure_bluet" or "lily_of_the_valley" => 11.0f,
            "red_tulip" or "orange_tulip" or "white_tulip" or "pink_tulip" => 7.0f,
            "oxeye_daisy" or "wither_rose" => 7.0f,
            "cornflower" => 5.0f,
            "closed_eyeblossom" or "open_eyeblossom" => 0.0f,
            _ => 0.0f,
        };
        return MakeEffectList(effect, seconds);
    }
}

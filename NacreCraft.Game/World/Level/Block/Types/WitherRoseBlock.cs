using NacreCraft.Codec;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Primitives;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//WitherRoseBlock wither rose, maps to vanilla net.minecraft.world.level.block.WitherRoseBlock
//Grows on netherrack, soul sand and soul soil; withers living entities that step into it outside peaceful difficulty
public class WitherRoseBlock : FlowerBlock
{
    //CODEC wither rose codec carrying the suspicious stew effects, maps to vanilla WitherRoseBlock.CODEC
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC =
        BlockCodecs.Wrap(RecordCodecBuilder.Of2<WitherRoseBlock, SuspiciousStewEffects, BlockPropertiesUnit>(
            SuspiciousStewEffects.Codec.FieldOf("suspicious_stew_effects")
                .ForGetter((WitherRoseBlock block) => block.GetSuspiciousEffects()),
            BlockCodecs.PropertiesField<WitherRoseBlock>(),
            (effects, _) => new WitherRoseBlock("wither_rose", effects)));

    private readonly string _name;

    public WitherRoseBlock(string name) : base(name) => _name = name;

    //WitherRoseBlock explicit effects constructor used by codec decoding, preserving arbitrary stew effects
    public WitherRoseBlock(string name, SuspiciousStewEffects effects) : base(name, effects) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    protected override bool MayPlaceOn(IBlockReader level, BlockPos belowPos, BlockState belowState)
        => belowState.Is(BlockTags.SupportsWitherRose);

    //OnEntityInside applies wither to living entities on non-peaceful difficulties, maps to vanilla WitherRoseBlock.entityInside
    public override void OnEntityInside(ServerLevel level, BlockPos pos, BlockState state,
        NacreCraft.Registry.Entity? entity)
    {
        if (entity is not LivingEntity living) return;
        var difficulty = Difficulty.ByName(level.DifficultyName) ?? Difficulty.Normal;
        if (ReferenceEquals(difficulty, Difficulty.Peaceful)) return;
        //Vanilla also checks isInvulnerableTo(wither damage); NC does not expose that query, so AddEffect's own
        //eligibility check is the only gate left
        living.AddEffect(GetBeeInteractionEffect() ?? new MobEffectInstance(MobEffects.WITHER, 40, 0, false, true));
    }

    //GetBeeInteractionEffect wither effect applied on contact, maps to vanilla WitherRoseBlock.getBeeInteractionEffect
    public override MobEffectInstance? GetBeeInteractionEffect()
        => new(MobEffects.WITHER, 40, 0, false, true);
}

using NacreCraft.Codec;
using NacreCraft.Game.Data.WorldGen.Features;
using NacreCraft.Game.World.Level.LevelGen.Features.Impl.Vegetation;
using NacreCraft.Game.World.Level.LevelGen.Features.Impl.Trees;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using RegistryConfiguredFeature = NacreCraft.Registry.ConfiguredFeature;

namespace NacreCraft.Game.World.Level.Block;

//MushroomBlock small brown and red mushroom, maps to vanilla net.minecraft.world.level.block.MushroomBlock
//Grows on solid blocks in dim light, spreads slowly on random ticks, and bone meal grows the matching huge mushroom feature
public class MushroomBlock : Blocks.VegetationBlock, BonemealableBlock
{
    //CODEC mushroom codec carrying the huge mushroom feature, maps to vanilla MushroomBlock.CODEC
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC =
        BlockCodecs.Wrap(RecordCodecBuilder.Of2<MushroomBlock, ResourceKey<RegistryConfiguredFeature>, BlockPropertiesUnit>(
            BlockCodecs.ConfiguredFeatureKeyCodec.FieldOf("feature")
                .ForGetter((MushroomBlock block) => block.FeatureKey),
            BlockCodecs.PropertiesField<MushroomBlock>(),
            (feature, _) => new MushroomBlock("mushroom", feature)));

    //Shape small six pixel column, maps to vanilla SHAPE
    private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(6.0, 0.0, 6.0);

    //OverridesMushroomLightRequirement blocks that let mushrooms ignore the light and placement checks
    //maps to vanilla BlockTags.OVERRIDES_MUSHROOM_LIGHT_REQUIREMENT
    private static readonly TagKey<NacreCraft.Registry.Block> OverridesMushroomLightRequirement =
        TagKey<NacreCraft.Registry.Block>.Create(Registries.BLOCK,
            Identifier.WithDefaultNamespace("overrides_mushroom_light_requirement"));

    private readonly string _name;
    private readonly bool _brown;
    private readonly ResourceKey<RegistryConfiguredFeature>? _feature;

    public MushroomBlock(string name) : base(name)
    {
        _name = name;
        _brown = name == "brown_mushroom";
    }

    //MushroomBlock explicit feature constructor used by codec decoding, preserving arbitrary configured feature values
    public MushroomBlock(string name, ResourceKey<RegistryConfiguredFeature> feature) : base(name)
    {
        _name = name;
        _brown = name == "brown_mushroom" || feature == TreeFeatures.HugeBrownMushroom;
        _feature = feature;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //FeatureKey huge mushroom configured feature grown by bone meal, maps to the vanilla feature passed at registration
    public ResourceKey<RegistryConfiguredFeature> FeatureKey
        => _feature ?? (_brown ? TreeFeatures.HugeBrownMushroom : TreeFeatures.HugeRedMushroom);

    //Mushrooms have no collision, take part in random ticks and are destroyed by pistons, maps to vanilla Properties
    public override bool HasCollision => false;

    public override bool RandomTicks => true;

    public override NacreCraft.Registry.Enums.PushReaction PushReaction =>
        NacreCraft.Registry.Enums.PushReaction.destroy;

    //Brown mushrooms emit light level one in vanilla, red mushrooms emit none
    public override int GetLightEmission(BlockState state) => _brown ? 1 : 0;

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => Shape;

    //MayPlaceOn mushrooms stand on any solid render block, maps to vanilla mayPlaceOn
    protected override bool MayPlaceOn(IBlockReader level, BlockPos belowPos, BlockState belowState)
        => belowState.Owner.SolidRender(belowState);

    //CanSurvive mushrooms need the override tag or dim light below thirteen and a solid block below, maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        var belowPos = pos.Offset(Direction.Down);
        var belowState = level.GetBlockState(belowPos);
        if (belowState is not { } below) return false;
        if (below.Is(OverridesMushroomLightRequirement)) return true;
        return level.GetMaxLocalRawBrightness(pos) < 13 && MayPlaceOn(level, belowPos, below);
    }

    //RandomTick spreads the mushroom to a nearby cell when the local cluster is under five blocks, maps to vanilla randomTick
    public override void RandomTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (random.NextInt(25) != 0) return;
        var max = 5;
        for (var dx = -4; dx <= 4; dx++)
        {
            for (var dy = -1; dy <= 1; dy++)
            {
                for (var dz = -4; dz <= 4; dz++)
                {
                    var scanPos = pos.Offset(dx, dy, dz);
                    if (level.GetBlockState(scanPos) is not { } scanState
                        || !ReferenceEquals(scanState.Owner, this)) continue;
                    max--;
                    if (max <= 0) return;
                }
            }
        }
        var offset = pos.Offset(random.NextInt(3) - 1, random.NextInt(2) - random.NextInt(2),
            random.NextInt(3) - 1);
        for (var i = 0; i < 4; i++)
        {
            if (level.GetBlockState(offset) is { IsAir: true } && CanSurvive(level, offset, state))
                pos = offset;
            offset = pos.Offset(random.NextInt(3) - 1, random.NextInt(2) - random.NextInt(2),
                random.NextInt(3) - 1);
        }
        if (level.GetBlockState(offset) is { IsAir: true } && CanSurvive(level, offset, state))
            level.SetBlock(offset, state, BlockUpdateFlags.Clients);
    }

    //GrowMushroom removes the mushroom and places the huge mushroom feature, restoring the mushroom on failure
    //maps to vanilla growMushroom
    public bool GrowMushroom(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (!BlockFeatureSupport.HasFeature(level, FeatureKey)) return false;
        var fluid = level.GetFluidState(pos);
        var replacement = !fluid.IsEmpty ? fluid.CreateLegacyBlock() : Blocks.AIR.DefaultBlockState;
        level.SetBlock(pos, replacement, BlockUpdateFlags.All);
        if (BlockFeatureSupport.TryPlace(level, FeatureKey, random, pos)) return true;
        level.SetBlock(pos, state, BlockUpdateFlags.All);
        return false;
    }

    //IsValidBonemealTarget the configured feature must be a huge mushroom with room for its trunk and cap above
    //maps to vanilla isValidBonemealTarget
    public bool IsValidBonemealTarget(ServerLevel level, BlockPos pos, BlockState state)
    {
        if (!BlockFeatureSupport.IsHugeMushroomFeature(level, FeatureKey, out var foliageRadius)) return false;
        var y = pos.Y + 4 + foliageRadius;
        return y >= level.MinBuildHeight && y < level.MaxBuildHeight;
    }

    //IsBonemealSuccess bone meal succeeds with a forty percent chance, maps to vanilla isBonemealSuccess
    public bool IsBonemealSuccess(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
        => random.NextFloat() < 0.4f;

    //PerformBonemeal grows the huge mushroom, maps to vanilla performBonemeal
    public void PerformBonemeal(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
        => GrowMushroom(level, pos, state, random);
}

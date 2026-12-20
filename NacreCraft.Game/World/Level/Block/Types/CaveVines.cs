using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//CaveVines behavior contract shared by the cave vines head and body, maps to vanilla net.minecraft.world.level.block.CaveVines
//Carries the berries property, the hanging shape, berry harvesting through use and the berry light emission check
public interface CaveVines
{
    //SHAPE hanging column fourteen pixels wide spanning the full cell, maps to vanilla CaveVines.SHAPE
    public static readonly VoxelShape SHAPE = NacreCraft.Registry.Block.Column(14.0, 0.0, 16.0);

    //BERRIES whether the vine currently carries glow berries, maps to vanilla CaveVines.BERRIES
    public static readonly BooleanProperty BERRIES = new("berries");

    //CaveVinesPickBerriesSound vanilla sound played when berries are picked, maps to SoundEvents.CAVE_VINES_PICK_BERRIES
    public static readonly SoundEvent PickBerriesSound =
        new(Identifier.WithDefaultNamespace("block.cave_vines.pick_berries"));

    //Use harvests glow berries from a berried vine, drops the berry item, clears the property and plays the pick sound
    //maps to vanilla CaveVines.use
    public static bool Use(ServerLevel level, BlockPos pos, BlockState state, NacreCraft.Registry.Entity? sourceEntity)
    {
        if (!state.GetValue(BERRIES)) return false;
        var item = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("glow_berries"));
        if (item is not null)
            BlockBehaviour.PopResource(level, pos,
                new ItemStack(item.BuiltInRegistryHolder, 1, DataComponentPatch.Empty));
        var pitch = 0.8f + (level.Random.NextFloat() * 0.4f);
        level.PlaySound(PickBerriesSound, SoundSource.Blocks, pos, 1.0f, pitch);
        var newState = state.SetValue(BERRIES, false);
        level.SetBlock(pos, newState, BlockUpdateFlags.Clients);
        level.GameEvent(sourceEntity, GameEvent.BlockChange, pos);
        return true;
    }

    //HasGlowBerries whether the state carries berries, maps to vanilla CaveVines.hasGlowBerries
    public static bool HasGlowBerries(BlockState state)
        => state.HasProperty(BERRIES) && state.GetValue(BERRIES);

    //Emission light emitted while the state carries berries, maps to vanilla CaveVines.emission
    public static int Emission(BlockState state, int lightEmission)
        => HasGlowBerries(state) ? lightEmission : 0;
}

//CaveVinesBlock cave vines head, maps to vanilla net.minecraft.world.level.block.CaveVinesBlock
//A downward growing head with age 0-25 and berries; bone meal turns berries on rather than growing a segment
public class CaveVinesBlock : GrowingPlantHeadBlock, CaveVines, BonemealableBlock
{
    //ChanceOfBerriesOnGrowth probability a newly grown head segment carries berries, maps to vanilla CHANCE_OF_BERRIES_ON_GROWTH
    private const float ChanceOfBerriesOnGrowth = 0.11f;

    //BerryLightLevel light emitted while berries are present, maps to vanilla emission(14)
    private const int BerryLightLevel = 14;

    public CaveVinesBlock(string name)
        : base(name, Direction.Down, CaveVines.SHAPE, false, 0.1)
    {
    }

    //Properties states follow age|berries in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["age"] = Age25,
        ["berries"] = CaveVines.BERRIES,
    };

    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(Age25, 0)
            .SetValue(CaveVines.BERRIES, false);

    //GetBlocksToGrowWhenBonemealed the head itself only grows one segment per bone meal, maps to vanilla override
    protected override int GetBlocksToGrowWhenBonemealed(RandomSource random) => 1;

    //CanGrowInto cave vines only grow into air, maps to vanilla canGrowInto
    protected override bool CanGrowInto(BlockState state) => state.IsAir;

    //GetBodyBlock the cave vines plant segment, maps to vanilla getBodyBlock
    protected override NacreCraft.Registry.Block GetBodyBlock() => Blocks.GetBlock("cave_vines_plant");

    //UpdateBodyAfterConvertedFromHead carries the berries property when the head turns into a body segment, maps to vanilla override
    protected override BlockState UpdateBodyAfterConvertedFromHead(BlockState headState, BlockState bodyState)
        => bodyState.SetValue(CaveVines.BERRIES, headState.GetValue(CaveVines.BERRIES));

    //GetGrowIntoState the new segment rolls berries with an 11 percent chance, maps to vanilla override
    protected override BlockState GetGrowIntoState(BlockState growFromState, RandomSource random)
        => base.GetGrowIntoState(growFromState, random)
            .SetValue(CaveVines.BERRIES, random.NextFloat() < ChanceOfBerriesOnGrowth);

    //GetLightEmission berries emit light level 14, maps to vanilla lightLevel(CaveVines.emission(14))
    public override int GetLightEmission(BlockState state)
        => CaveVines.HasGlowBerries(state) ? BerryLightLevel : 0;

    //UseOn harvests berries with a bare hand, maps to vanilla useWithoutItem
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face,
        InteractionHand hand)
    {
        if (!player.GetItemInHand(hand).IsEmpty()) return false;
        return CaveVines.Use(level, pos, state, player);
    }

    //IsValidBonemealTarget bone meal turns berries on, maps to vanilla override
    public new bool IsValidBonemealTarget(ServerLevel level, BlockPos pos, BlockState state)
        => !state.GetValue(CaveVines.BERRIES);

    //IsBonemealSuccess bone meal always succeeds when berries are missing, maps to vanilla override
    public new bool IsBonemealSuccess(ServerLevel level, RandomSource random, BlockPos pos, BlockState state) => true;

    //PerformBonemeal sets berries on, maps to vanilla override
    public new void PerformBonemeal(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
    {
        if (!state.GetValue(CaveVines.BERRIES))
            level.SetBlock(pos, state.SetValue(CaveVines.BERRIES, true), BlockUpdateFlags.Clients);
    }

    //Explicit BonemealableBlock mapping guarantees the berries behavior wins over the base growing head implementation
    bool BonemealableBlock.IsValidBonemealTarget(ServerLevel level, BlockPos pos, BlockState state)
        => IsValidBonemealTarget(level, pos, state);

    bool BonemealableBlock.IsBonemealSuccess(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
        => IsBonemealSuccess(level, random, pos, state);

    void BonemealableBlock.PerformBonemeal(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
        => PerformBonemeal(level, random, pos, state);
}

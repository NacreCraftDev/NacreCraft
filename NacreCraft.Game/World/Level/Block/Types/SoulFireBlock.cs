using NacreCraft.Game.Server;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//SoulFireBlock soul fire, maps to vanilla net.minecraft.world.level.block.SoulFireBlock
//Burns on soul soil and soul sand with doubled fire damage and does not spread or age
public class SoulFireBlock : BlockBehaviour
{
    public static readonly TagKey<RegBlock> SoulFireBaseBlocks =
        TagKey<RegBlock>.Create(Registries.BLOCK, Identifier.WithDefaultNamespace("soul_fire_base_blocks"));

    private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(16.0, 0.0, 1.0);

    private readonly string _name;

    public SoulFireBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    public override bool HasCollision => false;

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => Shape;

    //CanSurviveOnBlock whether the block below supports soul fire, maps to vanilla SoulFireBlock.canSurviveOnBlock
    public static bool CanSurviveOnBlock(BlockState state)
    {
        if (state.Is(SoulFireBaseBlocks)) return true;
        //Keep working before the block tags are bound, the vanilla tag holds exactly these two blocks
        return state.Owner.Id.Path is "soul_sand" or "soul_soil";
    }

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => FireBlock.GetState(level, pos);

    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        var below = pos.Offset(Direction.Down);
        return level.GetBlockState(below) is { } belowState && CanSurviveOnBlock(belowState);
    }

    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (CanSurvive(level, pos, state)) return DefaultBlockState;
        return Blocks.AIR.DefaultBlockState;
    }

    public override void OnPlace(ServerLevel level, BlockPos pos, BlockState state, BlockState oldState,
        bool movedByPiston)
        => FireBlock.OnPlaceCommon(level, pos, state, oldState);

    public override void PlayerWillDestroy(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state)
        => FireBlock.PlayerWillDestroyCommon(level, pos);

    public override void OnEntityInside(ServerLevel level, BlockPos pos, BlockState state,
        NacreCraft.Registry.Entity? entity)
        => FireBlock.ApplyFireInside(level, entity, 2.0f);
}

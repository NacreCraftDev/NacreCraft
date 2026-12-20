using NacreCraft.Game.World.Level.Material;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;

namespace NacreCraft.Game.World.Level.Block;

//CauldronBlock empty cauldron, maps to vanilla net.minecraft.world.level.block.CauldronBlock
//Uses the EMPTY interaction map inherited from AbstractCauldronBlock
public class CauldronBlock : AbstractCauldronBlock
{
    public CauldronBlock(string name) : base(name)
    {
    }

    //IsFull the empty cauldron is never full, maps to vanilla isFull
    public override bool IsFull(BlockState state) => false;

    //CanReceiveStalactiteDrip the empty cauldron accepts both water and lava drips, maps to vanilla canReceiveStalactiteDrip
    public override bool CanReceiveStalactiteDrip(Fluid fluid)
        => fluid.IsSame(Fluids.Water) || fluid.IsSame(Fluids.Lava);

    //ReceiveStalactiteDrip turns the empty cauldron into a water or lava cauldron, maps to vanilla receiveStalactiteDrip
    public override void ReceiveStalactiteDrip(BlockState state, ServerLevel level, BlockPos pos, Fluid fluid)
    {
        if (fluid.IsSame(Fluids.Water))
        {
            var newState = Blocks.WaterCauldron.DefaultBlockState.SetValue(LayeredCauldronBlock.LEVEL, 1);
            level.SetBlock(pos, newState, BlockUpdateFlags.All);
            level.GameEvent(null, GameEvent.BlockChange, new Vec3(pos.X + 0.5, pos.Y + 0.5, pos.Z + 0.5),
                GameEvent.Context.Of(newState));
            level.LevelEvent(LevelEvent.SoundDripWaterIntoCauldron, pos, 0);
        }
        else if (fluid.IsSame(Fluids.Lava))
        {
            var newState = Blocks.LavaCauldron.DefaultBlockState;
            level.SetBlock(pos, newState, BlockUpdateFlags.All);
            level.GameEvent(null, GameEvent.BlockChange, new Vec3(pos.X + 0.5, pos.Y + 0.5, pos.Z + 0.5),
                GameEvent.Context.Of(newState));
            level.LevelEvent(LevelEvent.SoundDripLavaIntoCauldron, pos, 0);
        }
    }
}

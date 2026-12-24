using NacreCraft.Game.Core.Cauldron;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//LavaCauldronBlock lava-filled cauldron, maps to vanilla net.minecraft.world.level.block.LavaCauldronBlock
public class LavaCauldronBlock : AbstractCauldronBlock
{
    private static readonly VoxelShape ShapeInside = NacreCraft.Registry.Block.Column(12.0, 4.0, 15.0);
    private static readonly VoxelShape FilledShape = Shapes.Or(SHAPE, ShapeInside);

    public LavaCauldronBlock(string name) : base(name)
    {
    }

    //GetContentHeight lava fills the cauldron almost to the rim, maps to vanilla getContentHeight
    protected override double GetContentHeight(BlockState state) => 0.9375;

    //IsFull the lava cauldron is always full and never receives a stalactite drip, maps to vanilla isFull
    public override bool IsFull(BlockState state) => true;

    public override CauldronInteraction.Dispatcher InteractionMap() => CauldronInteractions.LAVA;

    //GetEntityInsideCollisionShape lava fills the whole interior, maps to vanilla getEntityInsideCollisionShape
    public override VoxelShape GetEntityInsideCollisionShape(BlockState state, BlockGetter? level, BlockPos pos,
        NacreCraft.Registry.Entity entity) => FilledShape;

    //OnEntityInside lava clears freezing, ignites and burns entities inside, maps to vanilla entityInside
    public override void OnEntityInside(ServerLevel level, BlockPos pos, BlockState state,
        NacreCraft.Registry.Entity? entity)
    {
        if (entity is null) return;
        entity.ClearFreeze();
        entity.LavaIgnite();
        if (entity is LivingEntity living && !living.IsFireImmune)
            living.HurtServer(level, living.DamageSources().Lava(), 4.0f);
    }

    //GetAnalogOutputSignal a lava cauldron outputs a constant comparator signal of 3, maps to vanilla getAnalogOutputSignal
    public override int GetAnalogOutputSignal(ServerLevel level, BlockPos pos, BlockState state,
        NacreCraft.Primitives.Direction direction) => 3;
}

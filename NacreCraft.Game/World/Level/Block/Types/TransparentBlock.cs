using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//TransparentBlock transparent glass-like block base, maps to vanilla net.minecraft.world.level.block.TransparentBlock
//Glass, stained glass and tinted glass extend it; it draws no visual shape, lets sky light through and has full brightness shading
public class TransparentBlock : HalfTransparentBlock
{
    public TransparentBlock(string name) : base(name) { }

    //DestroySpeed glass hardness 0.3, maps to vanilla strength(0.3f)
    public override float DestroySpeed => 0.3f;

    //CanOcclude transparent blocks do not occlude light, maps to vanilla noOcclusion
    public override bool CanOcclude => false;

    //GetVisualShape transparent blocks draw no occlusion candidate from their visual shape, maps to vanilla getVisualShape
    public override VoxelShape GetVisualShape(BlockState state, BlockGetter level, BlockPos pos,
        CollisionContext context)
        => Shapes.Empty();

    //GetShadeBrightness transparent blocks use full brightness shading, maps to vanilla getShadeBrightness
    public override float GetShadeBrightness(BlockState state, BlockGetter level, BlockPos pos) => 1.0f;

    //PropagatesSkylightDown sky light passes straight through glass, maps to vanilla propagatesSkylightDown
    public override bool PropagatesSkylightDown(BlockState state) => true;
}

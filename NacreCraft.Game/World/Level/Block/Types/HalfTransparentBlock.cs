using NacreCraft.Primitives;
using NacreCraft.Registry.State;

namespace NacreCraft.Game.World.Level.Block;

//HalfTransparentBlock half-transparent block base, maps to vanilla net.minecraft.world.level.block.HalfTransparentBlock
//Blocks extending it, such as ice and slime blocks, hide the faces between two adjacent blocks of the same type
public class HalfTransparentBlock : BlockBehaviour
{
    private readonly string _name;

    public HalfTransparentBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //SkipRendering adjacent blocks of the same type skip drawing the shared face, maps to vanilla skipRendering
    public override bool SkipRendering(BlockState state, BlockState neighborState, Direction direction)
        => neighborState.Is(this);
}

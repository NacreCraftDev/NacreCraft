using NacreCraft.Primitives;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//HayBlock hay bale, maps to vanilla net.minecraft.world.level.block.HayBlock
//A rotated pillar whose axis is chosen by the clicked face; falling onto it reduces fall damage
public class HayBlock : RotatedPillarBlock
{
    public HayBlock(string name) : base(name) { }

    //DestroySpeed hay bale hardness 0.5, maps to vanilla strength(0.5f)
    public override float DestroySpeed => 0.5f;

    //FallOn reduces fall damage by the vanilla 0.2 modifier, maps to vanilla fallOn
    public override void FallOn(ServerLevel level, BlockState state, BlockPos pos, NacreCraft.Registry.Entity entity,
        double fallDistance)
        => entity.CauseFallDamage(fallDistance, 0.2f);
}

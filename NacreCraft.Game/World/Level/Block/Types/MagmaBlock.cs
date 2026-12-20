using NacreCraft.Game.World.Entity;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//MagmaBlock magma block, maps to vanilla net.minecraft.world.level.block.MagmaBlock
//Living entities stepping on it take one point of hot floor damage unless they step carefully
public class MagmaBlock : BlockBehaviour
{
    private readonly string _name;

    public MagmaBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //LightEmission magma emits light level 3, maps to vanilla lightLevel(state -> 3)
    public override int LightEmission => 3;

    //DestroySpeed magma hardness 0.5, maps to vanilla strength(0.5f)
    public override float DestroySpeed => 0.5f;

    //RequiresCorrectToolForDrops magma needs a pickaxe to drop, maps to vanilla requiresCorrectToolForDrops
    public override bool RequiresCorrectToolForDrops => true;

    //StepOn hurts a living entity that is not stepping carefully, maps to vanilla stepOn
    public override void StepOn(ServerLevel level, BlockPos pos, BlockState state, NacreCraft.Registry.Entity entity)
    {
        if (entity is LivingEntity living && !entity.IsSteppingCarefully())
            living.HurtServer(level, living.DamageSources().HotFloor(), 1.0f);
    }
}

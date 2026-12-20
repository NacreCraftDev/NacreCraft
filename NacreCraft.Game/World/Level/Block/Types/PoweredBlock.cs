using NacreCraft.Primitives;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//PoweredBlock powered block, maps to vanilla net.minecraft.world.level.block.PoweredBlock
//The vanilla redstone block: an always-on redstone signal source emitting strength 15 in every direction
public class PoweredBlock : BlockBehaviour
{
    private readonly string _name;

    public PoweredBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //DestroySpeed redstone block hardness 5, maps to vanilla strength(5.0f, 6.0f)
    public override float DestroySpeed => 5.0f;

    //RequiresCorrectToolForDrops redstone block needs a pickaxe to drop, maps to vanilla requiresCorrectToolForDrops
    public override bool RequiresCorrectToolForDrops => true;

    //IsSignalSource always emits a redstone signal, maps to vanilla isSignalSource
    public override bool IsSignalSource => true;

    //OwnSignal redstone block emits full strength 15, maps to vanilla ownSignal
    public override int OwnSignal(ServerLevel level, BlockPos pos, BlockState state) => 15;
}

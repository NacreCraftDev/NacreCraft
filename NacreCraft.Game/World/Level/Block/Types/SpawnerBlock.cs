using NacreCraft.Game.Server;
using NacreCraft.Game.World.Items;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Level.Block;

//SpawnerBlock mob spawner, maps to vanilla net.minecraft.world.level.block.SpawnerBlock
//The spawning logic lives in SpawnerBlockEntity; the block drops experience when broken
public class SpawnerBlock : BaseEntityBlock
{
    private readonly string _name;

    public SpawnerBlock(string name) : base(name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //ExplosionResistance spawner blast resistance 5, maps to vanilla strength(5.0f)
    public override float ExplosionResistance => 5.0f;

    //DestroySpeed spawner hardness 5, maps to vanilla strength(5.0f)
    public override float DestroySpeed => 5.0f;

    //RequiresCorrectToolForDrops spawners need a pickaxe to drop, maps to vanilla requiresCorrectToolForDrops
    public override bool RequiresCorrectToolForDrops => true;

    //Spawner does not occlude light, maps to vanilla noOcclusion
    public override bool CanOcclude => false;

    //NewBlockEntity creates the spawner block entity driving BaseSpawner, maps to vanilla newBlockEntity
    public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => new SpawnerBlockEntity(pos);

    //PlayerDestroy awards the magic experience drop when broken in survival, maps to vanilla spawnAfterBreak
    public override void PlayerDestroy(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state)
    {
        base.PlayerDestroy(level, player, pos, state);
        if (player.GameType == NacreCraft.Game.World.Level.GameType.Creative) return;
        var random = level.Random;
        var magicCount = 15 + random.NextInt(15) + random.NextInt(15);
        BlockExperienceDrops.PopExperience(level, pos, magicCount);
    }
}

using NacreCraft.Game.Server;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//TestInstanceBlock test instance block used by the game test framework and map makers, maps to vanilla net.minecraft.world.level.block.TestInstanceBlock
//The block entity is the anchor a game-master opens the test instance configuration from; NC's runtime test metadata lives in the GameTest framework table
public class TestInstanceBlock : BaseEntityBlock, GameMasterBlock
{
    //Local block entity type, vanilla id and raw id 46; BlockEntityTypes does not register the test instance type yet
    private static readonly BlockEntityType TestInstanceEntityType = new TestInstanceType();

    private readonly string _name;

    public TestInstanceBlock(string name) : base(name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //A test instance block is unbreakable-like blast resistant, the table carries the explosion resistance
    public override float DestroySpeed => -1f;

    public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state)
        => new TestInstanceBlockEntityAdapter(pos);

    //UseOn a game master can open the test instance configuration, maps to vanilla useWithoutItem
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state,
        Direction face)
    {
        if (level.GetBlockEntity<TestInstanceBlockEntityAdapter>(pos) is null) return false;
        if (!player.HasPermissions((int)PermissionLevel.Gamemasters)) return false;
        //NC has no client test instance screen; the runtime metadata is created so commands and the test runner can inspect it
        NacreCraft.Game.GameTest.Framework.TestInstanceBlockEntity.GetOrCreate(level, pos);
        return true;
    }

    private sealed class TestInstanceType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("test_instance_block");
        public override int RawId => 46;
        public override BlockEntity Create(BlockPos pos) => new TestInstanceBlockEntityAdapter(pos);
    }

    //TestInstanceBlockEntityAdapter the anchor block entity; the real test metadata sits in the GameTest framework weak table
    private sealed class TestInstanceBlockEntityAdapter : BlockEntity
    {
        public TestInstanceBlockEntityAdapter(BlockPos pos) : base(TestInstanceEntityType, pos) { }
    }
}

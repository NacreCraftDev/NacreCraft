using NacreCraft.Game.Server;
using GameStats = NacreCraft.Game.Stats.Stats;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Network.Chat;
using NacreCraft.Primitives;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//LoomBlock loom, maps to vanilla net.minecraft.world.level.block.LoomBlock
//Faces the player on placement and opens the loom menu on use
public class LoomBlock : HorizontalDirectionalBlock
{
    private readonly string _name;

    public LoomBlock(string name) : base(name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Vanilla loom hardness 2.5
    public override float DestroySpeed => 2.5f;

    //UseOn right-click opens the loom screen, maps to vanilla useWithoutItem
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state,
        Direction face)
    {
        player.OpenMenu(new LoomMenuProvider(level, pos));
        player.AwardStat(GameStats.Custom.Get(GameStats.CustomStat("interact_with_loom")));
        return true;
    }

    //LoomMenuProvider menu provider bound to the loom position
    private sealed class LoomMenuProvider(ServerLevel level, BlockPos pos) : MenuProvider
    {
        public Component DisplayName => Component.Translatable("container.loom");

        public AbstractContainerMenu CreateMenu(int containerId, PlayerInventory inventory, ServerPlayer player)
            => new LoomMenu(containerId, inventory, ContainerLevelAccess.Create(level, pos));
    }
}

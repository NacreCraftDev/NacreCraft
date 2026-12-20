using NacreCraft.Game.Server;
using GameStats = NacreCraft.Game.Stats.Stats;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Network.Chat;
using NacreCraft.Primitives;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//CartographyTableBlock cartography table, maps to vanilla net.minecraft.world.level.block.CartographyTableBlock
//Right-clicking opens the cartography table menu; the block itself has no state properties
public class CartographyTableBlock : BlockBehaviour
{
    private readonly string _name;

    public CartographyTableBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Vanilla cartography table hardness 2.5
    public override float DestroySpeed => 2.5f;

    //UseOn right-click opens the cartography screen, maps to vanilla useWithoutItem
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state,
        Direction face)
    {
        player.OpenMenu(new CartographyTableMenuProvider(level, pos));
        player.AwardStat(GameStats.Custom.Get(GameStats.CustomStat("interact_with_cartography_table")));
        return true;
    }

    //CartographyTableMenuProvider menu provider bound to the table position
    private sealed class CartographyTableMenuProvider(ServerLevel level, BlockPos pos) : MenuProvider
    {
        public Component DisplayName => Component.Translatable("container.cartography_table");

        public AbstractContainerMenu CreateMenu(int containerId, PlayerInventory inventory, ServerPlayer player)
            => new CartographyTableMenu(containerId, inventory, ContainerLevelAccess.Create(level, pos));
    }
}

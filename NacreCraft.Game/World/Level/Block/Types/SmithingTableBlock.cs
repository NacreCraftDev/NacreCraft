using NacreCraft.Game.Server;
using GameStats = NacreCraft.Game.Stats.Stats;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Network.Chat;
using NacreCraft.Primitives;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//SmithingTableBlock smithing table, maps to vanilla net.minecraft.world.level.block.SmithingTableBlock
//Right-clicking opens the smithing menu; no block state properties
public class SmithingTableBlock : BlockBehaviour
{
    private readonly string _name;

    public SmithingTableBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Vanilla smithing table hardness 2.5
    public override float DestroySpeed => 2.5f;

    //UseOn right-click opens the smithing screen, maps to vanilla useWithoutItem
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state,
        Direction face)
    {
        player.OpenMenu(new SmithingTableMenuProvider(level, pos));
        player.AwardStat(GameStats.Custom.Get(GameStats.CustomStat("interact_with_smithing_table")));
        return true;
    }

    //SmithingTableMenuProvider menu provider bound to the table position
    private sealed class SmithingTableMenuProvider(ServerLevel level, BlockPos pos) : MenuProvider
    {
        public Component DisplayName => Component.Translatable("container.upgrade");

        public AbstractContainerMenu CreateMenu(int containerId, PlayerInventory inventory, ServerPlayer player)
            => new SmithingMenu(containerId, player, ContainerLevelAccess.Create(level, pos));
    }
}

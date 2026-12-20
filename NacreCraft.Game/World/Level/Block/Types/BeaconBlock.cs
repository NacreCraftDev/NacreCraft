using NacreCraft.Game.Server;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Items;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using GameStats = NacreCraft.Game.Stats.Stats;

namespace NacreCraft.Game.World.Level.Block;

//BeaconBlock beacon, maps to vanilla net.minecraft.world.level.block.BeaconBlock
//Emits light level 15 and opens the beacon screen; the beam color is white
public class BeaconBlock : BaseEntityBlock, BeaconBeamBlock
{
    private readonly string _name;

    public BeaconBlock(string name) : base(name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //ExplosionResistance beacon blast resistance 3, maps to vanilla strength(3.0f)
    public override float ExplosionResistance => 3.0f;

    //DestroySpeed beacon hardness 3, maps to vanilla strength(3.0f)
    public override float DestroySpeed => 3.0f;

    //LightEmission beacon emits light level 15, maps to vanilla lightLevel(state -> 15)
    public override int LightEmission => 15;

    //Beacon does not occlude light and is not a redstone conductor, maps to vanilla noOcclusion and isRedstoneConductor(never)
    public override bool CanOcclude => false;

    public override bool IsRedstoneConductor(ServerLevel level, BlockPos pos, BlockState state) => false;

    //GetColor beacon beam color is white, maps to vanilla getColor
    public DyeColor GetColor() => DyeColor.White;

    //NewBlockEntity creates the beacon block entity carrying levels/effects/menu data, maps to vanilla newBlockEntity
    public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => new BeaconBlockEntity(pos);

    //UseOn right-click opens the beacon screen when its block entity is a menu provider, maps to vanilla useWithoutItem
    //Vanilla always returns SUCCESS; the menu open and stat only happen for a real beacon block entity
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face)
    {
        if (level.GetBlockEntity<BlockEntity>(pos) is MenuProvider beacon)
        {
            player.OpenMenu(beacon);
            player.AwardStat(GameStats.Custom.Get(GameStats.CustomStat("interact_with_beacon")));
        }
        return true;
    }
}

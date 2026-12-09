using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Entity;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Items;

//BedItem a bed block item, maps to vanilla net.minecraft.world.item.BedItem
//Bed occupancy/explosion logic lives in the block, which is not ported
public sealed class BedItem(string name, NacreCraft.Registry.Block bedBlock) : BlockItem(name, bedBlock);

//BannerItem a banner block item, maps to vanilla net.minecraft.world.item.BannerItem
public sealed class BannerItem(string name, NacreCraft.Registry.Block bannerBlock) : BlockItem(name, bannerBlock);

//EndCrystalItem an end crystal, maps to vanilla net.minecraft.world.item.EndCrystalItem
//Placement on obsidian and the dragon fight are not ported; UseOn currently passes through
public sealed class EndCrystalItem(string name) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public InteractionResult UseOn(ServerLevel level, Player player, BlockPos pos, Direction face,
        InteractionHand hand, ItemStack stack) => InteractionResult.Pass;
}

//MaceItem a mace, maps to vanilla net.minecraft.world.item.MaceItem
//Smash attack and fall-damage scaling wait for the combat layer
public sealed class MaceItem(string name) : Item
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public static float GetAttackDamageBonus(NacreCraft.Registry.Entity target, float fallDistance,
        float baseDamage) => 0f;
}

//WindChargeItem a wind charge, maps to vanilla net.minecraft.world.item.WindChargeItem
//The WindCharge projectile entity is not ported; Use consumes the action without spawning
public sealed class WindChargeItem(string name) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
        => InteractionResult.Consume;
}

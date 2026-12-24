using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items.Context;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util;

namespace NacreCraft.Game.World.Items;

//BedItem a bed block item, maps to vanilla net.minecraft.world.item.BedItem
//BedBlock places the head half in SetPlacedBy; placement uses the vanilla 26 flag set
public sealed class BedItem(string name, NacreCraft.Registry.Block bedBlock) : BlockItem(name, bedBlock)
{
    public override int GetDefaultMaxStackSize() => 1;

    public override bool PlaceBlock(PersistentServerLevel level, PlayerList players, BlockPos pos, BlockState state,
        BlockPlaceContext context) => level.SetBlock(pos, state, 26);
}

//BannerItem a banner block item, maps to vanilla net.minecraft.world.item.BannerItem
//The wall banner variant is selected by the standing and wall placement rules; exposes the banner color
public sealed class BannerItem(string name, NacreCraft.Registry.Block bannerBlock,
    NacreCraft.Registry.Block wallBannerBlock)
    : StandingAndWallBlockItem(name, bannerBlock, wallBannerBlock, Direction.Down)
{
    public override int GetDefaultMaxStackSize() => 16;

    public DyeColor? GetColor()
        => PlacedBlock is AbstractBannerBlock banner ? banner.GetColor() : null;
}

//EndCrystalItem an end crystal, maps to vanilla net.minecraft.world.item.EndCrystalItem
//Places an end crystal on obsidian or bedrock when the cell above is empty and has no entities
public sealed class EndCrystalItem(string name) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public InteractionResult UseOn(ServerLevel level, Player player, BlockPos pos, Direction face,
        InteractionHand hand, ItemStack stack)
    {
        if (level.GetBlockState(pos) is not { } clicked) return InteractionResult.Fail;
        if (clicked.Owner.Id.Path is not ("obsidian" or "bedrock")) return InteractionResult.Fail;
        var above = new BlockPos(pos.X, pos.Y + 1, pos.Z);
        if (level.GetBlockState(above) is not { IsAir: true }) return InteractionResult.Fail;
        var box = new AABB(above.X, above.Y, above.Z, above.X + 1.0, above.Y + 2.0, above.Z + 1.0);
        if (level.EntitiesInBox(box).Any(entity => !entity.IsRemoved)) return InteractionResult.Fail;
        var crystal = new EndCrystal(EntityTypes.END_CRYSTAL, above.X + 0.5, above.Y, above.Z + 0.5);
        crystal.SetShowBottom(false);
        level.AddEntity(crystal);
        level.GameEvent(player, GameEvent.EntityPlace, above);
        if (!player.HasInfiniteMaterials()) stack.Shrink(1);
        return InteractionResult.SuccessServer;
    }
}

//MaceItem a mace, maps to vanilla net.minecraft.world.item.MaceItem
//Falling smash attacks add fall-distance scaled damage, reset fall distance and knock back entities around the victim
public sealed class MaceItem(string name) : Item
{
    public const float SmashAttackFallThreshold = 1.5f;
    public const float SmashAttackHeavyThreshold = 5.0f;
    public const float SmashAttackKnockbackRadius = 3.5f;
    private const float SmashAttackKnockbackPower = 0.7f;

    private DataComponentMap? _components;

    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public override int GetDefaultMaxStackSize() => 1;

    public override DataComponentMap Components
        => _components ??= DataComponentMap.Builder().Set<object>(DataComponents.MAX_DAMAGE, 500).Build();

    //CanSmashAttack whether a falling attacker triggers the smash bonuses, maps to vanilla canSmashAttack
    public static bool CanSmashAttack(LivingEntity attacker)
        => attacker.FallDistance > SmashAttackFallThreshold && !attacker.IsFallFlying;

    //GetAttackDamageBonus bonus damage from the attacker's fall distance, maps to vanilla getAttackDamageBonus
    public static float GetAttackDamageBonus(NacreCraft.Registry.Entity target, float fallDistance,
        float baseDamage)
    {
        if (fallDistance <= SmashAttackFallThreshold) return 0.0f;
        double bonus = fallDistance <= 3.0f
            ? 4.0 * fallDistance
            : fallDistance <= 8.0f
                ? 12.0 + 2.0 * (fallDistance - 3.0)
                : 22.0 + fallDistance - 8.0;
        return (float)bonus;
    }

    //HurtEnemy plays the smash sound and knocks nearby entities on a falling smash hit, maps to vanilla hurtEnemy
    public void HurtEnemy(ItemStack stack, LivingEntity target, LivingEntity attacker)
    {
        if (!CanSmashAttack(attacker)) return;
        if (attacker.Level is not ServerLevel level) return;
        attacker.SetDeltaMovement(new Vec3(attacker.Velocity.X, 0.01, attacker.Velocity.Z));
        var sound = target.OnGround
            ? attacker.FallDistance > SmashAttackHeavyThreshold
                ? SoundEvents.MaceSmashGroundHeavy
                : SoundEvents.MaceSmashGround
            : SoundEvents.MaceSmashAir;
        attacker.PlaySound(sound, attacker.GetSoundSource(), 1.0f, 1.0f);
        Knockback(level, attacker, target);
    }

    //PostHurtEnemy clears the attacker's fall distance after a smash hit, maps to vanilla postHurtEnemy
    public void PostHurtEnemy(ItemStack stack, LivingEntity target, LivingEntity attacker)
    {
        if (CanSmashAttack(attacker)) attacker.ResetFallDistance();
    }

    private static void Knockback(ServerLevel level, LivingEntity attacker, LivingEntity target)
    {
        level.LevelEvent(LevelEvent.ParticlesSmashAttack, target.GetOnPos(), 750);
        var nearby = level.GetEntitiesOfClass<LivingEntity>(
            target.BoundingBox.Inflate(SmashAttackKnockbackRadius, SmashAttackKnockbackRadius, SmashAttackKnockbackRadius));
        foreach (var candidate in nearby)
        {
            if (!CanKnockback(attacker, target, candidate)) continue;
            var direction = candidate.Pos.Subtract(target.Pos);
            var distanceSqr = direction.LengthSqr();
            if (distanceSqr > SmashAttackKnockbackRadius * SmashAttackKnockbackRadius) continue;
            var power = (SmashAttackKnockbackRadius - Math.Sqrt(distanceSqr)) * SmashAttackKnockbackPower
                        * (attacker.FallDistance > SmashAttackHeavyThreshold ? 2.0 : 1.0)
                        * (1.0 - candidate.KnockbackResistance);
            if (power <= 0.0) continue;
            var horizontal = direction.Normalize().Multiply(power);
            candidate.Push(new Vec3(horizontal.X, 0.7, horizontal.Z));
        }
    }

    private static bool CanKnockback(LivingEntity attacker, LivingEntity target, LivingEntity nearby)
    {
        if (nearby.IsSpectator()) return false;
        if (ReferenceEquals(nearby, attacker) || ReferenceEquals(nearby, target)) return false;
        if (attacker.IsAlliedTo(nearby)) return false;
        if (nearby is TamableAnimal tamable && tamable.IsOwnedBy(target)) return false;
        if (nearby is Player player && player.IsFlying)
        {
            var creative = player is ServerPlayer serverPlayer
                ? serverPlayer.GameType == GameType.Creative
                : player.GameMode == GameType.Creative.Id;
            if (creative) return false;
        }
        return true;
    }
}

//WindChargeItem a wind charge, maps to vanilla net.minecraft.world.item.WindChargeItem
//Throws a WindCharge projectile or lets a dispenser fire one along its facing
public sealed class WindChargeItem(string name) : ProjectileItemBase(name)
{
    public const float ProjectileShootPower = 1.5f;

    public override void Use(ServerLevel level, ServerPlayer player, ItemStack stack)
    {
        var projectile = new WindCharge(EntityTypes.WIND_CHARGE, player, level, player.Position.X,
            player.GetEyePosition().Y, player.Position.Z);
        var yawRad = player.Yaw * 0.017453292f;
        var pitchRad = player.Pitch * 0.017453292f;
        var xd = -Mth.Sin(yawRad) * Mth.Cos(pitchRad);
        var yd = -Mth.Sin(pitchRad);
        var zd = Mth.Cos(yawRad) * Mth.Cos(pitchRad);
        projectile.Shoot(xd, yd, zd, ProjectileShootPower, 1.0f);
        level.AddEntity(projectile);
        level.PlaySound(SoundEvents.WindChargeThrow, SoundSource.Neutral, player.BlockPosition(), 0.5f,
            0.4f / (level.Random.NextFloat() * 0.4f + 0.8f));
        player.AwardStat(NacreCraft.Game.Stats.Stats.ItemUsed.Get(this));
    }

    protected override Projectile CreateProjectile() => new WindCharge(EntityTypes.WIND_CHARGE);

    public override DispenseConfig CreateDispenseConfig() => new(
        (source, direction) => Blocks.DispenserBlock.GetDispensePosition(source, 1.0, Vec3.Zero),
        6.6666665f,
        1.0f,
        LevelEvent.SoundWindChargeShoot);
}

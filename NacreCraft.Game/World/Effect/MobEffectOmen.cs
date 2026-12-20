using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Raid;
using NacreCraft.Game.World.Level;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Effect;

//BadOmenMobEffect bad omen effect, maps to vanilla BadOmenMobEffect
//Entering a village converts bad omen into raid omen and records the player's raid omen position
public sealed class BadOmenMobEffect : MobEffect
{
    public BadOmenMobEffect(MobEffectCategory category, int color) : base(category, color) { }

    public override bool ShouldApplyEffectTickThisTick(int remainingDuration, int amplification) => true;

    public override bool ApplyEffectTick(ServerLevel level, LivingEntity mob, int amplification)
    {
        if (mob is not ServerPlayer player || player.IsSpectator()) return true;
        var difficulty = Difficulty.ByName(level.DifficultyName) ?? Difficulty.Normal;
        if (ReferenceEquals(difficulty, Difficulty.Peaceful) || !Raids.IsVillage(level, player.BlockPosition()))
            return true;
        var raid = Raids.GetRaidAt(level, player.BlockPosition());
        if (raid is not null && raid.GetRaidOmenLevel() >= raid.GetMaxRaidOmenLevel()) return true;
        player.AddEffect(new MobEffectInstance(MobEffects.RAID_OMEN, 600, amplification, false, true));
        player.SetRaidOmenPosition(player.BlockPosition());
        return false;
    }
}

//RaidOmenMobEffect raid omen effect, maps to vanilla RaidOmenMobEffect
//On its last tick it starts or extends the raid at the stored position and removes the effect
public sealed class RaidOmenMobEffect : MobEffect
{
    public RaidOmenMobEffect(MobEffectCategory category, int color) : base(category, color) { }

    //Only the final tick matters, maps to vanilla shouldApplyEffectTickThisTick
    public override bool ShouldApplyEffectTickThisTick(int remainingDuration, int amplification)
        => remainingDuration == 1;

    public override bool ApplyEffectTick(ServerLevel level, LivingEntity mob, int amplification)
    {
        if (mob is not ServerPlayer player || player.IsSpectator()) return true;
        if (player.GetRaidOmenPosition() is not { } raidOmenPosition) return true;
        Raids.Get(level).CreateOrExtendRaid(player, raidOmenPosition);
        player.ClearRaidOmenPosition();
        return false;
    }
}

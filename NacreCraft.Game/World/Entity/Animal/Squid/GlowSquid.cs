using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Particle;
using NacreCraft.Nbt;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Animal.Squid;

//GlowSquid a squid that glows except after being hurt, maps to vanilla net.minecraft.world.entity.animal.squid.GlowSquid
//Glow particles are not wired yet; the dark-tick state is kept
public class GlowSquid : Squid
{
    private static readonly EntityDataAccessor<int> DataDarkTicksRemaining = new(18, EntityDataSerializers.IntId);

    public GlowSquid(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataDarkTicksRemaining, 0);
    }

    public int GetDarkTicksRemaining() => SyncedData.Get(DataDarkTicksRemaining);

    public override SoundEvent? GetAmbientSound() => SoundEvents.GlowSquidAmbient;
    public override SoundEvent? GetHurtSound(NacreCraft.Game.World.Damage.DamageSource source) => SoundEvents.GlowSquidHurt;
    public override SoundEvent? GetDeathSound() => SoundEvents.GlowSquidDeath;

    private void SetDarkTicks(int ticks) => SyncedData.Set(DataDarkTicksRemaining, ticks);

    public override AgeableMob? GetBreedOffspring(ServerLevel level, AgeableMob partner)
        => (AgeableMob?)EntityTypes.GLOW_SQUID.Create(level);

    public override void Tick()
    {
        var darkTicks = GetDarkTicksRemaining();
        if (darkTicks > 0) SetDarkTicks(darkTicks - 1);
        if (Level is ServerLevel level)
            level.SendParticles(darkTicks > 0 ? ParticleTypes.GlowSquidInk : ParticleTypes.Glow, Pos, 2);
        base.Tick();
    }

    public override bool Hurt(float amount, DamageSource source)
    {
        var hurt = base.Hurt(amount, source);
        if (hurt) SetDarkTicks(100);
        return hurt;
    }

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutInt("DarkTicksRemaining", GetDarkTicksRemaining());
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        SetDarkTicks(tag.GetIntOr("DarkTicksRemaining", 0));
    }
}

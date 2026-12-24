using NacreCraft.Game.Server;
using NacreCraft.Game.Util;
using NacreCraft.Game.World.Effect;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;
using MemoryStatus = NacreCraft.Game.World.Entity.Ai.Memory.MemoryStatus;

namespace NacreCraft.Game.World.Entity.Monster;

//ShootWhenStuck forces a breeze that cannot leap to shoot anyway, maps to vanilla net.minecraft.world.entity.monster.breeze.ShootWhenStuck
public sealed class ShootWhenStuck : Ai.Behavior.Behavior<Breeze>
{
    public ShootWhenStuck() : base(new Dictionary<MemoryModuleType, MemoryStatus>
    {
        [MemoryModuleType.AttackTarget] = MemoryStatus.ValuePresent,
        [MemoryModuleType.BreezeJumpInhaling] = MemoryStatus.ValueAbsent,
        [MemoryModuleType.BreezeJumpTarget] = MemoryStatus.ValueAbsent,
        [MemoryModuleType.WalkTarget] = MemoryStatus.ValueAbsent,
        [MemoryModuleType.BreezeShoot] = MemoryStatus.ValueAbsent,
    })
    {
    }

    protected override bool CheckExtraStartConditionsTyped(ServerLevel level, Breeze breeze)
        => breeze.IsPassenger || breeze.IsInWater || breeze.GetEffect(MobEffects.LEVITATION) is not null;

    protected override bool CanStillUseTyped(ServerLevel level, Breeze breeze, long timestamp) => false;

    protected override void StartTyped(ServerLevel level, Breeze breeze, long timestamp)
        => breeze.GetBrain().SetMemoryWithExpiry(MemoryModuleType.BreezeShoot, Unit.Instance, 60);
}

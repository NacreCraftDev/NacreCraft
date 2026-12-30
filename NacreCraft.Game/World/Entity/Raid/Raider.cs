using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Monster;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Raid;

//Raider a patrolling monster that can join village raids, maps to vanilla net.minecraft.world.entity.raid.Raider
//Banner pickup goals and the raid pathfinder goals are simplified to the shared raid hooks and celebration state
public abstract class Raider : PatrollingMonster
{
    protected static readonly EntityDataAccessor<bool> DataCelebrating = new(16, EntityDataSerializers.BooleanId);

    protected Raid? Raid;
    private int _wave;
    private bool _canJoinRaid;
    private int _ticksOutsideRaid;

    protected Raider(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataCelebrating, false);
    }

    protected override void RegisterGoals()
    {
        base.RegisterGoals();
        GoalSelector.AddGoal(1, new ObtainRaidLeaderBannerGoal(this));
        GoalSelector.AddGoal(3, new RaiderMoveThroughVillageGoal(this, 1.05, 1));
        GoalSelector.AddGoal(5, new RaiderCelebrationGoal(this));
    }

    public abstract void ApplyRaidBuffs(ServerLevel level, int wave, bool isCaptain);

    public abstract SoundEvent GetCelebrateSound();

    public bool CanJoinRaid() => _canJoinRaid;

    public void SetCanJoinRaid(bool canJoinRaid) => _canJoinRaid = canJoinRaid;

    public override bool CanJoinPatrol() => !HasActiveRaid();

    public void SetCurrentRaid(Raid? raid) => Raid = raid;

    public Raid? GetCurrentRaid() => Raid;

    public bool IsCaptain()
    {
        var banner = GetItemBySlot(EquipmentSlot.HEAD);
        return !banner.IsEmpty() && Raid.IsOminousBanner(banner) && IsPatrolLeader();
    }

    public bool HasRaid()
    {
        if (Level is not ServerLevel level) return false;
        return Raid is not null || Raids.GetRaidAt(level, BlockPosition()) is not null;
    }

    public bool HasActiveRaid() => Raid is not null && Raid.IsActive();

    public void SetWave(int wave) => _wave = wave;

    public int GetWave() => _wave;

    public bool IsCelebrating() => SyncedData.Get(DataCelebrating);

    public void SetCelebrating(bool celebrating) => SyncedData.Set(DataCelebrating, celebrating);

    public int GetTicksOutsideRaid() => _ticksOutsideRaid;

    public void SetTicksOutsideRaid(int ticksOutsideRaid) => _ticksOutsideRaid = ticksOutsideRaid;

    public override void Tick()
    {
        base.Tick();
        if (Level is not ServerLevel level) return;
        if (IsAlive() && CanJoinRaid() && GetCurrentRaid() is null && level.GameTime % 20 == 0)
        {
            var nearbyRaid = Raids.GetNearbyRaid(level, BlockPosition(), Raid.ValidRaidRadiusSqr);
            if (nearbyRaid is not null && Raids.CanJoinRaid(this))
                nearbyRaid.JoinRaid(level, nearbyRaid.GetGroupsSpawned(), this, null, true);
        }
        var raid = GetCurrentRaid();
        if (raid is not null && raid.IsLoss() && GetTarget() is null && IsAlive())
        {
            if (!IsCelebrating()) SetCelebrating(true);
            if (TickCount % 100 == 0) PlaySound(GetCelebrateSound(), 1f, 1f);
            if (!IsPassenger && TickCount % 50 == 0) GetJumpControl().Jump();
        }
        else if (IsCelebrating())
        {
            SetCelebrating(false);
        }
    }

    public override bool HurtServer(ServerLevel level, DamageSource source, float amount)
    {
        if (HasActiveRaid()) GetCurrentRaid()!.UpdateBossbar();
        return base.HurtServer(level, source, amount);
    }

    protected override void Die()
    {
        if (Level is ServerLevel level && Raid is { } raid)
        {
            if (IsPatrolLeader()) raid.RemoveLeader(GetWave());
            if (LastDamageSource?.CausingEntity is Player player) raid.AddHeroOfTheVillage(player);
            raid.RemoveFromRaid(level, this, false);
        }
        if (Level is ServerLevel serverLevel && IsCaptain() && LastDamageSource?.CausingEntity is Player)
            SpawnAtLocation(serverLevel, Raid.CreateOminousBottle(GetRandom().NextInt(5)), 0.5f);
        base.Die();
    }

    public override bool RemoveWhenFarAway(double distSqr)
        => GetCurrentRaid() is null && base.RemoveWhenFarAway(distSqr);

    public override bool RequiresCustomPersistence() => GetCurrentRaid() is not null;

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutInt("Wave", _wave);
        tag.PutBoolean("CanJoinRaid", _canJoinRaid);
        if (Raid is not null && Level is ServerLevel level && Raids.Get(level).GetId(Raid) is { } raidId)
            tag.PutInt("RaidId", raidId);
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        _wave = tag.GetIntOr("Wave", 0);
        _canJoinRaid = tag.GetBooleanOr("CanJoinRaid", false);
        if (Level is ServerLevel level && tag.GetInt("RaidId") is { } raidIdTag)
        {
            var raid = Raids.Get(level).Get(raidIdTag.Value);
            if (raid is not null)
            {
                Raid = raid;
                raid.AddWaveMob(level, _wave, this, false);
                if (IsPatrolLeader()) raid.SetLeader(_wave, this);
            }
        }
    }

    public sealed class ObtainRaidLeaderBannerGoal : Goal
    {
        private readonly Raider _mob;
        private ItemEntity? _banner;
        private long _cooldownUntil;

        public ObtainRaidLeaderBannerGoal(Raider mob)
        {
            _mob = mob;
            SetFlags(Flag.Move);
        }

        public override bool CanUse()
        {
            if (_mob.Level is not ServerLevel level || level.GameTime < _cooldownUntil) return false;
            if (!CanPickUpBanner()) return false;
            var items = level.GetEntitiesOfClass<ItemEntity>(_mob.BoundingBox.Inflate(16.0, 8.0, 16.0),
                item => !item.IsRemoved && !item.HasPickUpDelay && Raid.IsOminousBanner(item.Item));
            foreach (var item in items)
            {
                if (_mob.Pos.DistanceToSqr(item.Pos) < 256.0)
                {
                    _banner = item;
                    return true;
                }
            }
            return false;
        }

        private bool CanPickUpBanner()
        {
            var raid = _mob.GetCurrentRaid();
            if (raid is null || raid.IsOver() || !_mob.CanBeLeader()) return false;
            if (Raid.IsOminousBanner(_mob.GetItemBySlot(EquipmentSlot.HEAD))) return false;
            var leader = raid.GetLeader(_mob.GetWave());
            return leader is null || !leader.IsAlive();
        }

        public override bool CanContinueToUse()
            => _banner is { IsRemoved: false } && CanPickUpBanner();

        public override void Start()
        {
            if (_banner is not null && !_mob.GetNavigation().MoveTo(_banner, 1.15))
                _cooldownUntil = (_mob.Level as ServerLevel)?.GameTime + 200 ?? 0;
        }

        public override void Stop() => _banner = null;

        public override void Tick()
        {
            if (_banner is null || _banner.IsRemoved) return;
            if (_mob.Pos.DistanceToSqr(_banner.Pos) >= 3.0) return;
            var stack = _banner.Item;
            _banner.Discard();
            _mob.SetItemSlot(EquipmentSlot.HEAD, stack);
            _mob.SetPatrolLeader(true);
            _mob.GetCurrentRaid()?.SetLeader(_mob.GetWave(), _mob);
            _banner = null;
        }
    }

    public sealed class RaiderCelebrationGoal : Goal
    {
        private readonly Raider _mob;

        public RaiderCelebrationGoal(Raider mob)
        {
            _mob = mob;
            SetFlags(Flag.Move);
        }

        public override bool CanUse()
            => _mob.IsAlive() && _mob.GetTarget() is null && _mob.GetCurrentRaid() is { } raid && raid.IsLoss();

        public override void Start()
        {
            _mob.SetCelebrating(true);
            base.Start();
        }

        public override void Stop()
        {
            _mob.SetCelebrating(false);
            base.Stop();
        }

        public override void Tick()
        {
            if (_mob.GetRandom().NextInt(100) == 0) _mob.PlaySound(_mob.GetCelebrateSound(), 1f, 1f);
            if (!_mob.IsPassenger && _mob.GetRandom().NextInt(50) == 0) _mob.GetJumpControl().Jump();
        }
    }

    public class HoldGroundAttackGoal : Goal
    {
        private readonly Raider _mob;
        private readonly float _hostileRadiusSqr;

        public HoldGroundAttackGoal(Raider mob, float hostileRadius)
        {
            _mob = mob;
            _hostileRadiusSqr = hostileRadius * hostileRadius;
            SetFlags(Flag.Move | Flag.Look);
        }

        public override bool CanUse()
        {
            var lastHurt = _mob.GetLastHurtByMob();
            return _mob.GetCurrentRaid() is null && _mob.IsPatrolling() && _mob.GetTarget() is not null
                   && !_mob.IsAggressive() && (lastHurt is null || lastHurt is not Player);
        }

        public override void Start()
        {
            base.Start();
            _mob.GetNavigation().Stop();
            AlertNearbyRaiders(_mob.GetTarget());
        }

        public override void Stop()
        {
            base.Stop();
            if (_mob.GetTarget() is { } target)
            {
                AlertNearbyRaiders(target, aggressive: true);
                _mob.SetAggressive(true);
            }
        }

        private void AlertNearbyRaiders(LivingEntity? target, bool aggressive = false)
        {
            if (target is null || _mob.Level is not ServerLevel level) return;
            foreach (var raider in level.GetEntitiesOfClass<Raider>(_mob.BoundingBox.Inflate(8.0, 8.0, 8.0),
                         candidate => !ReferenceEquals(candidate, _mob)))
            {
                raider.SetTarget(target);
                if (aggressive) raider.SetAggressive(true);
            }
        }

        public override bool RequiresUpdateEveryTick() => true;

        public override void Tick()
        {
            var target = _mob.GetTarget();
            if (target is null) return;
            if (_mob.Pos.DistanceToSqr(target.Pos) > _hostileRadiusSqr)
            {
                _mob.LookControl.SetLookAt(target);
                if (_mob.GetRandom().NextInt(50) == 0 && _mob.GetAmbientSound() is { } sound)
                    _mob.PlaySound(sound, 1f, 1f);
            }
            else
            {
                _mob.SetAggressive(true);
            }
        }
    }

    private sealed class RaiderMoveThroughVillageGoal : Goal
    {
        private readonly Raider _mob;
        private readonly double _speedModifier;
        private readonly int _distanceToPoi;
        private readonly List<BlockPos> _visited = new();
        private BlockPos? _poiPos;
        private bool _stuck;

        public RaiderMoveThroughVillageGoal(Raider mob, double speedModifier, int distanceToPoi)
        {
            _mob = mob;
            _speedModifier = speedModifier;
            _distanceToPoi = distanceToPoi;
            SetFlags(Flag.Move);
        }

        private bool IsValidRaid()
            => _mob.GetCurrentRaid() is { } raid && raid.IsActive() && !raid.IsOver();

        public override bool CanUse()
        {
            if (!IsValidRaid() || _mob.GetTarget() is not null) return false;
            if (_mob.Level is not ServerLevel level || level.PoiManagerOrNull is not { } manager) return false;
            var candidates = manager.FindAll(type => type.Id == PoiTypes.HOME.Identifier, _mob.BlockPosition(), 48);
            foreach (var record in candidates)
            {
                if (_visited.Contains(record.Pos)) continue;
                _poiPos = record.Pos;
                return true;
            }
            _poiPos = null;
            return false;
        }

        public override bool CanContinueToUse()
            => _poiPos is not null && !_mob.GetNavigation().IsDone() && _mob.GetTarget() is null && !_stuck;

        public override void Start()
        {
            if (_poiPos is not { } poi) return;
            _mob.GetNavigation().MoveTo(poi.X, poi.Y, poi.Z, _speedModifier);
            _stuck = false;
        }

        public override void Stop()
        {
            if (_poiPos is { } poi && _mob.Pos.DistanceToSqr(new Vec3(poi.X + 0.5, poi.Y, poi.Z + 0.5)) < _distanceToPoi * _distanceToPoi)
                _visited.Add(poi);
            if (_visited.Count > 2) _visited.RemoveAt(0);
        }

        public override void Tick()
        {
            if (_poiPos is not { } poi || !_mob.GetNavigation().IsDone()) return;
            if (_mob.Pos.DistanceToSqr(new Vec3(poi.X + 0.5, poi.Y, poi.Z + 0.5)) < _distanceToPoi * _distanceToPoi)
                _mob.GetNavigation().Stop();
            else
                _stuck = true;
        }
    }
}

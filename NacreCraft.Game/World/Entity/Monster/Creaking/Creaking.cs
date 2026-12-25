using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Monster;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.EntityAttribute;
using NacreCraft.Storage;
using NacreCraft.Util;

namespace NacreCraft.Game.World.Entity.Monster.Creaking;

//Creaking the pale garden protector bound to a creaking heart, maps to vanilla net.minecraft.world.entity.monster.creaking.Creaking
//Invulnerable while its heart is intact, freezes while a player looks at it and attacks players when active
public sealed class Creaking : Monster
{
    public const int AttackInterval = 40;
    public const float SpeedMultiplierWhenIdling = 0.3f;

    private static readonly SoundEvent AmbientSound = new(Identifier.WithDefaultNamespace("entity.creaking.ambient"));
    private static readonly SoundEvent DeathSound = new(Identifier.WithDefaultNamespace("entity.creaking.death"));
    private static readonly SoundEvent FreezeSound = new(Identifier.WithDefaultNamespace("entity.creaking.freeze"));
    private static readonly SoundEvent UnfreezeSound = new(Identifier.WithDefaultNamespace("entity.creaking.unfreeze"));
    private static readonly SoundEvent AttackSound = new(Identifier.WithDefaultNamespace("entity.creaking.attack"));
    private static readonly SoundEvent SwaySound = new(Identifier.WithDefaultNamespace("entity.creaking.sway"));
    private static readonly SoundEvent TwitchSound = new(Identifier.WithDefaultNamespace("entity.creaking.twitch"));
    private static readonly SoundEvent ActivateSound = new(Identifier.WithDefaultNamespace("entity.creaking.activate"));
    private static readonly SoundEvent DeactivateSound = new(Identifier.WithDefaultNamespace("entity.creaking.deactivate"));

    private BlockPos? _homePos;
    private bool _active;
    private bool _tearingDown;
    private bool _canMove = true;
    private bool _eyesGlowing;
    private int _invulnerabilityTicks;
    private int _attackTicks;
    private int _attackCooldown;
    private int _playerStuckCounter;

    public Creaking(EntityType<object> type) : base(type) { }

    public void SetTransient(BlockPos pos) => SetHomePos(pos);

    public bool IsHeartBound() => _homePos is not null;

    public void SetHomePos(BlockPos pos) => _homePos = pos;

    public BlockPos? GetHomePos() => _homePos;

    public bool CanMove() => _canMove;

    public bool IsActive() => _active;

    public void SetIsActive(bool active) => _active = active;

    public bool IsTearingDown() => _tearingDown;

    public void SetTearingDown() => _tearingDown = true;

    public bool HasGlowingEyes() => _eyesGlowing;

    public override SoundEvent? GetAmbientSound() => _active ? null : AmbientSound;

    public override SoundEvent? GetHurtSound(DamageSource source) => IsHeartBound() ? SwaySound : base.GetHurtSound(source);

    public override SoundEvent? GetDeathSound() => DeathSound;

    protected override void RegisterGoals()
    {
        //Movement and combat are driven by the heart-bound activation logic in CustomServerAiStep.
    }

    public override bool DoHurtTarget(ServerLevel level, LivingEntity target)
    {
        _attackTicks = 15;
        level.BroadcastEntityEvent(this, 4);
        return base.DoHurtTarget(level, target);
    }

    public override bool HurtServer(ServerLevel level, DamageSource source, float damage)
    {
        if (_homePos is null) return base.HurtServer(level, source, damage);
        if (_invulnerabilityTicks > 0 || IsDeadOrDying) return false;
        var direct = source.DirectEntity;
        var player = source.CausingEntity as Player;
        if (direct is not LivingEntity && direct is not Projectile && player is null) return false;
        _invulnerabilityTicks = 8;
        level.BroadcastEntityEvent(this, 66);
        RaiseEntityAction();
        if (level.GetBlockEntity<CreakingHeartBlockEntity>(_homePos.Value) is { } heart && heart.IsProtector(this))
        {
            if (player is not null) heart.CreakingHurt();
            PlaySound(SwaySound, GetSoundSource(), GetSoundVolume(), 1.0f);
        }
        return true;
    }

    public Player? BlameSourceForDamage(DamageSource source) => source.CausingEntity as Player;

    public override bool IsPushable => base.IsPushable && _canMove;

    protected override void CustomServerAiStep()
    {
        if (Level is not ServerLevel level) return;
        if (_invulnerabilityTicks > 0) _invulnerabilityTicks--;
        if (_attackTicks > 0) _attackTicks--;
        if (_attackCooldown > 0) _attackCooldown--;
        var canMove = CheckCanMove();
        if (canMove != _canMove)
        {
            _canMove = canMove;
            PlaySound(canMove ? UnfreezeSound : FreezeSound, GetSoundSource(), 1.0f, 1.0f);
            RaiseEntityAction();
        }
        if (!_active || !_canMove || GetTarget() is not { } target) return;
        if (Pos.DistanceToSqr(target.Pos) > 2.25)
        {
            MoveControl.SetWantedPosition(target.Pos.X, target.Pos.Y, target.Pos.Z, 1.0);
            return;
        }
        if (_attackCooldown > 0) return;
        DoHurtTarget(level, target);
        _attackCooldown = AttackInterval;
    }

    public bool CheckCanMove()
    {
        if (Level is not ServerLevel level) return true;
        var box = new AABB(Pos.X - 32.0, Pos.Y - 32.0, Pos.Z - 32.0, Pos.X + 32.0, Pos.Y + 32.0, Pos.Z + 32.0);
        var players = level.GetEntitiesOfClass<Player>(box,
            p => !p.IsSpectator() && !p.IsRemoved && p.Pos.DistanceToSqr(Pos) <= 32.0 * 32.0);
        if (players.Count == 0)
        {
            if (_active) Deactivate();
            return true;
        }
        Player? nearest = null;
        var nearestDistance = double.MaxValue;
        foreach (var player in players)
        {
            if (IsLookingAtMe(player))
            {
                if (_active) Deactivate();
                return false;
            }
            var distance = player.Pos.DistanceToSqr(Pos);
            if (distance >= nearestDistance) continue;
            nearest = player;
            nearestDistance = distance;
        }
        if (nearest is null)
        {
            if (_active) Deactivate();
            return true;
        }
        if (!_active) Activate(nearest);
        else SetTarget(nearest);
        return true;
    }

    public void Activate(Player player)
    {
        SetTarget(player);
        _active = true;
        RaiseEntityAction();
        PlaySound(ActivateSound, GetSoundSource(), 1.0f, 1.0f);
    }

    public void Deactivate()
    {
        SetTarget(null);
        _active = false;
        RaiseEntityAction();
        PlaySound(DeactivateSound, GetSoundSource(), 1.0f, 1.0f);
    }

    private void RaiseEntityAction()
    {
        if (Level is ServerLevel level) level.GameEvent(this, NacreCraft.Registry.GameEvent.EntityAction, BlockPosition());
    }

    private bool IsLookingAtMe(Player player)
    {
        var eyes = player.Pos.Add(0.0, player.EyeHeight, 0.0);
        var center = Pos.Add(0.0, Height * 0.5, 0.0);
        var direction = center.Subtract(eyes);
        var length = Math.Sqrt(direction.X * direction.X + direction.Y * direction.Y + direction.Z * direction.Z);
        if (length < 1.0E-4) return true;
        var yaw = player.YRot * (Math.PI / 180.0);
        var pitch = player.XRot * (Math.PI / 180.0);
        var lookX = -Math.Sin(yaw) * Math.Cos(pitch);
        var lookY = -Math.Sin(pitch);
        var lookZ = Math.Cos(yaw) * Math.Cos(pitch);
        var dot = (direction.X * lookX + direction.Y * lookY + direction.Z * lookZ) / length;
        return dot > 0.5;
    }

    public bool PlayerIsStuckInYou()
    {
        if (Level is not ServerLevel level) return false;
        foreach (var player in level.GetEntitiesOfClass<Player>(BoundingBox))
        {
            if (!BoundingBox.Contains(player.Pos.Add(0.0, player.EyeHeight, 0.0))) continue;
            _playerStuckCounter++;
            return _playerStuckCounter > 4;
        }
        _playerStuckCounter = 0;
        return false;
    }

    public override void Tick()
    {
        if (Level is ServerLevel level && _homePos is { } homePos)
        {
            if (level.GetBlockEntity<CreakingHeartBlockEntity>(homePos) is not { } heart || !heart.IsProtector(this))
            {
                TearDown();
                return;
            }
        }
        base.Tick();
    }

    public void TearDown()
    {
        if (Level is ServerLevel level)
            level.BroadcastEntityEvent(this, 60);
        PlaySound(DeathSound, GetSoundSource(), 1.0f, 1.0f);
        Discard();
    }

    public void CreakingDeathEffects(DamageSource source)
    {
        BlameSourceForDamage(source);
        _tearingDown = true;
        PlaySound(TwitchSound, GetSoundSource(), 1.0f, 1.0f);
        if (Level is ServerLevel level) level.BroadcastEntityEvent(this, 4);
        TearDown();
    }

    public override bool IsFireImmune => IsHeartBound() || base.IsFireImmune;

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        if (_homePos is { } homePos)
        {
            var posTag = new CompoundTag();
            posTag.PutInt("X", homePos.X);
            posTag.PutInt("Y", homePos.Y);
            posTag.PutInt("Z", homePos.Z);
            tag.Put("home_pos", posTag);
        }
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        if (tag.GetCompound("home_pos") is { } posTag)
            SetHomePos(new BlockPos(posTag.GetIntValue("X"), posTag.GetIntValue("Y"), posTag.GetIntValue("Z")));
    }

    public override void HandleEntityEvent(byte id)
    {
        if (id == 66)
        {
            _invulnerabilityTicks = 8;
            PlaySound(SwaySound, GetSoundSource(), GetSoundVolume(), 1.0f);
        }
        else if (id == 4)
        {
            _attackTicks = 15;
            PlaySound(AttackSound, GetSoundSource(), 1.0f, 1.0f);
        }
        else
        {
            base.HandleEntityEvent(id);
        }
    }
}

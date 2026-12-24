using NacreCraft.Codec;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Items.Enchanting;
using NacreCraft.Game.World.Particle;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util;

namespace NacreCraft.Game.World.Entity;

//AreaEffectCloud a lingering potion cloud, maps to vanilla net.minecraft.world.entity.AreaEffectCloud
//Carries the synced radius/waiting/particle state, potion contents and duration scale, per-victim reapplication delay,
//radius and duration changes on use, owner reference and NBT persistence
public sealed class AreaEffectCloud : NacreCraft.Registry.Entity, TraceableEntity
{
    public const int TimeBetweenApplications = 5;
    public const float MaxRadius = 32.0f;
    public const int DefaultAge = 0;
    public const int DefaultDurationOnUse = 0;
    public const float DefaultRadiusOnUse = 0.0f;
    public const float DefaultRadiusPerTick = 0.0f;
    public const float DefaultPotionDurationScale = 1.0f;
    public const float MinimalRadius = 0.5f;
    public const float DefaultRadius = 3.0f;
    public const float DefaultWidth = 6.0f;
    public const float HEIGHT = 0.5f;
    public const int InfiniteDuration = -1;
    public const int DefaultLingeringDuration = 600;
    public const int DefaultWaitTime = 20;
    public const int DefaultReapplicationDelay = 20;

    public static readonly EntityDataAccessor<float> DATA_RADIUS = new(8, EntityDataSerializers.FloatId);
    public static readonly EntityDataAccessor<bool> DATA_WAITING = new(9, EntityDataSerializers.BooleanId);
    public static readonly EntityDataAccessor<ParticleOptions> DATA_PARTICLE =
        new(10, EntityDataSerializers.ParticleId);

    private readonly EntityType<object> _type;
    private readonly Dictionary<LivingEntity, int> _victims = new();
    private readonly ColorParticleOption _defaultParticle;
    private ParticleOptions? _customParticle;
    private PotionContents _potionContents = PotionContents.Empty;
    private float _potionDurationScale = DefaultPotionDurationScale;
    private int _duration = InfiniteDuration;
    private int _waitTime = DefaultWaitTime;
    private int _reapplicationDelay = DefaultReapplicationDelay;
    private int _durationOnUse = DefaultDurationOnUse;
    private float _radiusOnUse = DefaultRadiusOnUse;
    private float _radiusPerTick = DefaultRadiusPerTick;
    private EntityReference<LivingEntity>? _owner;

    public AreaEffectCloud(EntityType<object> type, object? level = null)
    {
        _type = type;
        Level = level;
        NoPhysics = true;
        _defaultParticle = new ColorParticleOption(ParticleTypes.EntityEffect, -1);
        SyncedData.Define(DATA_RADIUS, DefaultRadius);
        SyncedData.Define(DATA_WAITING, false);
        SyncedData.Define(DATA_PARTICLE, _defaultParticle);
    }

    public AreaEffectCloud() : this(EntityTypes.AREA_EFFECT_CLOUD, null)
    {
    }

    public AreaEffectCloud(object? level, double x, double y, double z) : this(EntityTypes.AREA_EFFECT_CLOUD, level)
    {
        SetPos(x, y, z);
    }

    public override Identifier Id => _type.Id;
    public override EntityType<object>? Type => _type;
    public override bool CanBeHitByProjectile => false;
    public override bool IsPickable => false;
    public override bool IsIgnoringBlockTriggers => true;
    public override NacreCraft.Registry.Enums.PushReaction PistonPushReaction
        => NacreCraft.Registry.Enums.PushReaction.ignore;
    public override double Width => GetRadius() * 2.0;
    public override double Height => HEIGHT;

    public float Radius
    {
        get => GetRadius();
        set => SetRadius(value);
    }

    public float RadiusPerTick
    {
        get => _radiusPerTick;
        set => _radiusPerTick = value;
    }

    public int Duration
    {
        get => _duration;
        set => _duration = value;
    }

    public int WaitTime
    {
        get => _waitTime;
        set => _waitTime = value;
    }

    public int ReapplicationDelay
    {
        get => _reapplicationDelay;
        set => _reapplicationDelay = value;
    }

    public int DurationOnUse
    {
        get => _durationOnUse;
        set => _durationOnUse = value;
    }

    public float RadiusOnUse
    {
        get => _radiusOnUse;
        set => _radiusOnUse = value;
    }

    public float PotionDurationScale
    {
        get => _potionDurationScale;
        set => _potionDurationScale = value;
    }

    public int Color { get; set; } = 0xFFFFFF;
    public int Age => TickCount;
    public PotionContents PotionContents => _potionContents;
    public ParticleOptions GetParticle() => SyncedData.Get(DATA_PARTICLE);
    public bool IsWaiting => SyncedData.Get(DATA_WAITING);
    public IReadOnlyList<MobEffectInstance> Effects => _potionContents.GetAllEffects();
    public Player? Owner
    {
        get => GetOwner() as Player;
        set => SetOwner(value);
    }

    public float GetRadius() => SyncedData.Get(DATA_RADIUS);
    public int GetDuration() => _duration;
    public void SetDuration(int duration) => _duration = duration;
    public int GetWaitTime() => _waitTime;
    public void SetWaitTime(int waitTime) => _waitTime = waitTime;
    public int GetReapplicationDelay() => _reapplicationDelay;
    public void SetReapplicationDelay(int delay) => _reapplicationDelay = delay;
    public int GetDurationOnUse() => _durationOnUse;
    public void SetDurationOnUse(int durationOnUse) => _durationOnUse = durationOnUse;
    public float GetRadiusOnUse() => _radiusOnUse;
    public void SetRadiusOnUse(float radiusOnUse) => _radiusOnUse = radiusOnUse;
    public float GetRadiusPerTick() => _radiusPerTick;
    public void SetRadiusPerTick(float radiusPerTick) => _radiusPerTick = radiusPerTick;
    public float GetPotionDurationScale() => _potionDurationScale;

    public void SetRadius(float radius)
    {
        SyncedData.Set(DATA_RADIUS, Math.Clamp(radius, 0f, MaxRadius));
        RefreshDimensions();
    }

    public void RefreshDimensions()
    {
        var pos = Pos;
        SetPos(pos.X, pos.Y, pos.Z);
    }

    public void SetPotionContents(PotionContents contents)
    {
        _potionContents = contents;
        UpdateParticle();
    }

    public void SetCustomParticle(ParticleOptions? customParticle)
    {
        _customParticle = customParticle;
        UpdateParticle();
    }

    public void SetPotionDurationScale(float scale) => _potionDurationScale = scale;

    private void UpdateParticle()
    {
        var particle = _customParticle
            ?? new ColorParticleOption(ParticleTypes.EntityEffect, NacreCraft.Util.ARGB.Opaque(_potionContents.GetColor()));
        SyncedData.Set(DATA_PARTICLE, particle);
    }

    public void AddEffect(MobEffectInstance effect) => SetPotionContents(_potionContents.WithEffectAdded(effect));

    public void SetWaiting(bool waiting) => SyncedData.Set(DATA_WAITING, waiting);

    public void SetOwner(LivingEntity? owner) => _owner = EntityReference<LivingEntity>.Of(owner);

    public LivingEntity? GetOwner()
    {
        if (_owner is null) return null;
        if (Level is ServerLevel level) return EntityReference<LivingEntity>.GetLivingEntity(_owner, level);
        return _owner.GetEntity();
    }

    NacreCraft.Registry.Entity? TraceableEntity.GetOwner() => GetOwner();

    public override void OnSyncedDataUpdated<T>(EntityDataAccessor<T> accessor)
    {
        if (accessor.Index == DATA_RADIUS.Index) RefreshDimensions();
        base.OnSyncedDataUpdated(accessor);
    }

    public override bool Hurt(float amount, Vec3? knockbackSource = null) => false;

    public bool HurtServer(ServerLevel level, DamageSource source, float amount) => false;

    public override void Tick()
    {
        TickBase();
        if (Level is ServerLevel level) ServerTick(level);
        else ClientTick();
    }

    private void ClientTick()
    {
        if (IsWaiting && Random.Shared.Next(2) == 0) return;
        var particle = GetParticle();
        var waiting = IsWaiting;
        var radius = GetRadius();
        var particleCount = waiting ? 2 : (int)MathF.Ceiling(MathF.PI * radius * radius);
        var particleRadius = waiting ? 0.2f : radius;
        var random = Random.Shared;
        var level = Level as ServerLevel;
        for (var i = 0; i < particleCount; i++)
        {
            var angle = random.NextSingle() * MathF.PI * 2f;
            var distance = MathF.Sqrt(random.NextSingle()) * particleRadius;
            var x = Pos.X + MathF.Cos(angle) * distance;
            var y = Pos.Y;
            var z = Pos.Z + MathF.Sin(angle) * distance;
            if (level is null) continue;
            if (particle.Type == ParticleTypes.EntityEffect)
            {
                if (waiting && random.Next(2) == 0)
                    level.SendParticles(_defaultParticle, new Vec3(x, y, z), 1);
                else
                    level.SendParticles(particle, new Vec3(x, y, z), 1);
            }
            else if (waiting)
                level.SendParticles(particle, new Vec3(x, y, z), 1);
            else
                level.SendParticles(particle, new Vec3(x, y, z),
                    new Vec3((0.5 - random.NextDouble()) * 0.15, 0.01, (0.5 - random.NextDouble()) * 0.15), 0.0f, 1);
        }
    }

    private void ServerTick(ServerLevel level)
    {
        if (_duration != InfiniteDuration && TickCount - _waitTime >= _duration)
        {
            Discard();
            return;
        }
        var waiting = IsWaiting;
        var shouldWait = TickCount < _waitTime;
        if (waiting != shouldWait) SetWaiting(shouldWait);
        if (shouldWait) return;
        var radius = GetRadius();
        if (_radiusPerTick != 0.0f)
        {
            radius += _radiusPerTick;
            if (radius < MinimalRadius)
            {
                Discard();
                return;
            }
            SetRadius(radius);
        }
        if (TickCount % TimeBetweenApplications != 0) return;
        foreach (var victim in _victims.Keys.ToList())
            if (TickCount >= _victims[victim]) _victims.Remove(victim);
        if (!_potionContents.HasEffects)
        {
            _victims.Clear();
            return;
        }
        var effects = new List<MobEffectInstance>();
        _potionContents.ForEachEffect(effect => effects.Add(effect), _potionDurationScale);
        var box = BoundingBox;
        foreach (var entity in level.GetEntitiesOfClass<LivingEntity>(box))
        {
            if (_victims.ContainsKey(entity) || !entity.IsAffectedByPotions()) continue;
            if (!effects.Any(entity.CanBeAffected)) continue;
            var xd = entity.Pos.X - Pos.X;
            var zd = entity.Pos.Z - Pos.Z;
            if (xd * xd + zd * zd > radius * radius) continue;
            _victims[entity] = TickCount + _reapplicationDelay;
            foreach (var effect in effects)
            {
                if (effect.Effect.Value is NacreCraft.Game.World.Effect.MobEffect mobEffect && mobEffect.IsInstantaneous)
                    mobEffect.ApplyInstantaneousEffect(level, this, GetOwner(), entity, effect.Amplifier, 0.5);
                else
                    entity.AddEffect(effect);
            }
            if (_radiusOnUse != 0.0f)
            {
                radius += _radiusOnUse;
                if (radius < MinimalRadius)
                {
                    Discard();
                    return;
                }
                SetRadius(radius);
            }
            if (_durationOnUse != 0 && _duration != InfiniteDuration)
            {
                _duration += _durationOnUse;
                if (_duration <= 0)
                {
                    Discard();
                    return;
                }
            }
        }
    }

    public override void ApplyImplicitComponents(DataComponentGetter components)
    {
        base.ApplyImplicitComponents(components);
        if (components.Get<object>(DataComponents.POTION_CONTENTS) is PotionContents contents)
            SetPotionContents(contents);
        if (components.Get<object>(DataComponents.POTION_DURATION_SCALE) is float scale)
            SetPotionDurationScale(scale);
    }

    protected override void AddAdditionalSaveData(NacreCraft.Nbt.CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutInt("Age", TickCount);
        tag.PutInt("Duration", _duration);
        tag.PutInt("WaitTime", _waitTime);
        tag.PutInt("ReapplicationDelay", _reapplicationDelay);
        tag.PutInt("DurationOnUse", _durationOnUse);
        tag.PutFloat("RadiusOnUse", _radiusOnUse);
        tag.PutFloat("RadiusPerTick", _radiusPerTick);
        tag.PutFloat("Radius", GetRadius());
        if (_customParticle is not null)
            tag.Store("custom_particle", Codecs.AsCodec(ParticleOptionsCodec.Instance), _customParticle);
        _owner?.Store(tag, "Owner");
        if (!_potionContents.Equals(PotionContents.Empty))
            tag.Store("potion_contents", PotionContents.Codec, _potionContents);
        if (_potionDurationScale != 1.0f) tag.PutFloat("potion_duration_scale", _potionDurationScale);
    }

    protected override void ReadAdditionalSaveData(NacreCraft.Nbt.CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        SetTickCount(tag.GetIntOr("Age", 0));
        _duration = tag.GetIntOr("Duration", InfiniteDuration);
        _waitTime = tag.GetIntOr("WaitTime", DefaultWaitTime);
        _reapplicationDelay = tag.GetIntOr("ReapplicationDelay", DefaultReapplicationDelay);
        _durationOnUse = tag.GetIntOr("DurationOnUse", DefaultDurationOnUse);
        _radiusOnUse = tag.GetFloat("RadiusOnUse")?.Value ?? DefaultRadiusOnUse;
        _radiusPerTick = tag.GetFloat("RadiusPerTick")?.Value ?? DefaultRadiusPerTick;
        SetRadius(tag.GetFloat("Radius")?.Value ?? DefaultRadius);
        var customParticle = tag.Read("custom_particle", Codecs.AsCodec(ParticleOptionsCodec.Instance));
        SetCustomParticle(customParticle.IsPresent ? customParticle.Get() : null);
        _owner = EntityReference<LivingEntity>.Read(tag, "Owner");
        var contents = tag.Read("potion_contents", PotionContents.Codec);
        SetPotionContents(contents.IsPresent ? contents.Get() : PotionContents.Empty);
        _potionDurationScale = tag.GetFloat("potion_duration_scale")?.Value ?? DefaultPotionDurationScale;
    }
}

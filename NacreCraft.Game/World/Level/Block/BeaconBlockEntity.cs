using NacreCraft.Game.Server;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Items;
using NacreCraft.Nbt;
using NacreCraft.Network.Chat;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//BeaconBlockEntity beacon block entity, maps to vanilla net.minecraft.world.level.block.entity.BeaconBlockEntity
//Tracks the pyramid level, authorised primary/secondary effects, applies the area effect pulse and exposes the menu data slots
public sealed class BeaconBlockEntity : BlockEntity, MenuProvider, ContainerData
{
    public const int MaxLevels = 4;
    public const int LevelsNeededForSecondary = 4;
    public const int DataLevels = 0;
    public const int DataPrimary = 1;
    public const int DataSecondary = 2;
    public const int NumDataValues = 3;

    private static readonly SoundEvent BeaconActivateSound = new(Identifier.WithDefaultNamespace("block.beacon.activate"));
    private static readonly SoundEvent BeaconAmbientSound = new(Identifier.WithDefaultNamespace("block.beacon.ambient"));
    private static readonly SoundEvent BeaconDeactivateSound = new(Identifier.WithDefaultNamespace("block.beacon.deactivate"));
    private static readonly SoundEvent BeaconPowerSelectSound = new(Identifier.WithDefaultNamespace("block.beacon.power_select"));

    //Effect tiers in vanilla order: level 1 offers speed/haste, level 2 resistance/jump boost, level 3 strength, level 4 regeneration
    public static readonly IReadOnlyList<IReadOnlyList<Holder<NacreCraft.Registry.MobEffect>>> BeaconEffects =
        new[]
        {
            new[] { MobEffects.SPEED, MobEffects.HASTE },
            new[] { MobEffects.RESISTANCE, MobEffects.JUMP_BOOST },
            new[] { MobEffects.STRENGTH },
            new[] { MobEffects.REGENERATION },
        };

    private int _levels;
    private Holder<NacreCraft.Registry.MobEffect>? _primaryPower;
    private Holder<NacreCraft.Registry.MobEffect>? _secondaryPower;
    private bool _initialized;

    public BeaconBlockEntity(BlockPos pos) : base(BlockEntityTypes.BEACON, pos) { }

    public Component DisplayName => Component.Translatable("container.beacon");

    public int Levels => _levels;

    public Holder<NacreCraft.Registry.MobEffect>? PrimaryPower => _primaryPower;

    public Holder<NacreCraft.Registry.MobEffect>? SecondaryPower => _secondaryPower;

    public int Count => NumDataValues;

    public int Get(int index) => index switch
    {
        DataLevels => _levels,
        DataPrimary => BeaconMenu.EncodeEffect(_primaryPower),
        DataSecondary => BeaconMenu.EncodeEffect(_secondaryPower),
        _ => 0,
    };

    public void Set(int index, int value)
    {
        switch (index)
        {
            case DataLevels:
                _levels = value;
                break;
            case DataPrimary:
                if (Level is ServerLevel && _levels > 0)
                    PlaySound(Level, Pos, BeaconPowerSelectSound);
                _primaryPower = FilterEffect(BeaconMenu.DecodeEffect(value));
                break;
            case DataSecondary:
                _secondaryPower = FilterEffect(BeaconMenu.DecodeEffect(value));
                break;
        }
    }

    //CreateMenu opens the beacon menu bound to this block entity, maps to vanilla createMenu
    public AbstractContainerMenu? CreateMenu(int containerId, PlayerInventory inventory, ServerPlayer player)
    {
        if (Level is not ServerLevel level) return null;
        if (_levels == 0) RecalculateLevels(level);
        return new BeaconMenu(containerId, inventory, this, ContainerLevelAccess.Create(level, Pos));
    }

    public bool StillValid(ServerPlayer player)
    {
        if (Level is not ServerLevel level) return false;
        if (level.GetBlockEntity<BeaconBlockEntity>(Pos) is not { } current || !ReferenceEquals(current, this))
            return false;
        if (level.GetBlockState(Pos) is not { } state || state.Owner is not BeaconBlock) return false;
        return player.Position.DistanceToSqr(new Vec3(Pos.X + 0.5, Pos.Y + 0.5, Pos.Z + 0.5)) <= 64.0;
    }

    public static bool ValidateEffects(Holder<NacreCraft.Registry.MobEffect>? primary,
        Holder<NacreCraft.Registry.MobEffect>? secondary, int levels)
    {
        if (secondary is not null && levels < LevelsNeededForSecondary) return false;
        var primaryLevel = GetRequiredLevelsFor(primary);
        var secondaryLevel = GetRequiredLevelsFor(secondary);
        if (primaryLevel > levels || secondaryLevel > levels) return false;
        if (primaryLevel >= MaxLevels) return false;
        return secondaryLevel == 0 || secondaryLevel >= MaxLevels || HolderEquals(primary, secondary);
    }

    public static int GetRequiredLevelsFor(Holder<NacreCraft.Registry.MobEffect>? effect)
    {
        if (effect is null) return 0;
        for (var i = 0; i < BeaconEffects.Count; i++)
            foreach (var candidate in BeaconEffects[i])
                if (HolderEquals(candidate, effect))
                    return i + 1;
        return int.MaxValue;
    }

    public static bool HolderEquals(Holder<NacreCraft.Registry.MobEffect>? left,
        Holder<NacreCraft.Registry.MobEffect>? right)
    {
        if (left is null || right is null) return left is null && right is null;
        if (ReferenceEquals(left, right)) return true;
        var leftKey = left.UnwrapKey();
        var rightKey = right.UnwrapKey();
        if (leftKey is not null && rightKey is not null)
            return leftKey.Identifier.Equals(rightKey.Identifier);
        return ReferenceEquals(left.Value, right.Value);
    }

    private static Holder<NacreCraft.Registry.MobEffect>? FilterEffect(Holder<NacreCraft.Registry.MobEffect>? effect)
    {
        if (effect is null) return null;
        foreach (var tier in BeaconEffects)
            foreach (var candidate in tier)
                if (HolderEquals(candidate, effect))
                    return candidate;
        return null;
    }

    //UpdateBase counts the pyramid layers of beacon base blocks below the beacon, maps to vanilla updateBase
    public static int UpdateBase(ServerLevel level, BlockPos pos)
    {
        var levels = 0;
        for (var step = 1; step <= MaxLevels; step++)
        {
            var y = pos.Y - step;
            if (y < level.MinBuildHeight) break;
            var isOk = true;
            for (var x = pos.X - step; x <= pos.X + step && isOk; x++)
                for (var z = pos.Z - step; z <= pos.Z + step; z++)
                {
                    var state = level.GetBlockState(new BlockPos(x, y, z));
                    if (state.HasValue && IsBeaconBase(state.Value)) continue;
                    isOk = false;
                    break;
                }
            if (!isOk) break;
            levels = step;
        }
        return levels;
    }

    //IsBeaconBase whether a block is a beacon pyramid base, with a fallback when the datapack tag is not bound
    private static bool IsBeaconBase(NacreCraft.Registry.State.BlockState state)
    {
        if (state.Is(BlockTags.BeaconBaseBlocks)) return true;
        var path = state.Owner.Id.Path;
        return path is "netherite_block" or "emerald_block" or "diamond_block" or "gold_block" or "iron_block";
    }

    //ApplyEffects grants the beacon effects to players in range, maps to vanilla applyEffects
    public static void ApplyEffects(ServerLevel level, BlockPos pos, int levels,
        Holder<NacreCraft.Registry.MobEffect>? primary, Holder<NacreCraft.Registry.MobEffect>? secondary)
    {
        if (primary is null || levels <= 0) return;
        var range = levels * 10 + 10;
        var amplifier = levels >= LevelsNeededForSecondary && HolderEquals(primary, secondary) ? 1 : 0;
        var duration = (9 + levels * 2) * 20;
        var top = Math.Max(pos.Y, level.MaxBuildHeight);
        var area = new AABB(pos.X - range, pos.Y - range, pos.Z - range,
            pos.X + range, top, pos.Z + range);
        var players = level.GetEntitiesOfClass<Player>(area);
        foreach (var player in players)
            player.AddEffect(new MobEffectInstance(primary, duration, amplifier, true, true));
        if (levels >= LevelsNeededForSecondary && secondary is not null && !HolderEquals(primary, secondary))
            foreach (var player in players)
                player.AddEffect(new MobEffectInstance(secondary, duration, 0, true, true));
    }

    public static void PlaySound(ServerLevel level, BlockPos pos, SoundEvent sound)
        => level.PlaySound(sound, SoundSource.Blocks, pos, 1f, 1f);

    public override void Tick()
    {
        if (Level is not ServerLevel level) return;
        if (!_initialized)
        {
            _initialized = true;
            RecalculateLevels(level);
            ApplyPulse(level);
            return;
        }
        if (level.GameTime % 80L != 0L) return;
        RecalculateLevels(level);
        ApplyPulse(level);
    }

    private void RecalculateLevels(ServerLevel level)
    {
        var oldLevels = _levels;
        _levels = UpdateBase(level, Pos);
        if (oldLevels == _levels) return;
        if (_levels > 0 && oldLevels == 0)
        {
            PlaySound(level, Pos, BeaconActivateSound);
            var area = new AABB(Pos.X - 10, Pos.Y - 5, Pos.Z - 10, Pos.X + 11, Pos.Y + 6, Pos.Z + 11);
            foreach (var player in level.GetEntitiesOfClass<Player>(area))
                if (player is ServerPlayer serverPlayer)
                    NacreCraft.Game.Advancements.Triggers.CriteriaTriggers.ConstructBeacon.Trigger(serverPlayer, _levels);
        }
        else if (_levels == 0 && oldLevels > 0)
            PlaySound(level, Pos, BeaconDeactivateSound);
        level.BlockEntityChanged(Pos);
    }

    private void ApplyPulse(ServerLevel level)
    {
        if (_levels <= 0) return;
        ApplyEffects(level, Pos, _levels, _primaryPower, _secondaryPower);
        PlaySound(level, Pos, BeaconAmbientSound);
    }

    public override void OnRemoved()
    {
        if (Level is ServerLevel level)
            PlaySound(level, Pos, BeaconDeactivateSound);
    }

    public override void SaveAdditional(CompoundTag tag)
    {
        base.SaveAdditional(tag);
        if (_primaryPower is not null && _primaryPower.UnwrapKey() is { } primaryKey)
            tag.PutString("primary_effect", primaryKey.Identifier.ToString());
        if (_secondaryPower is not null && _secondaryPower.UnwrapKey() is { } secondaryKey)
            tag.PutString("secondary_effect", secondaryKey.Identifier.ToString());
        tag.PutInt("Levels", _levels);
    }

    public override void LoadAdditional(CompoundTag tag)
    {
        base.LoadAdditional(tag);
        _primaryPower = LoadEffect(tag.GetString("primary_effect")?.Value);
        _secondaryPower = LoadEffect(tag.GetString("secondary_effect")?.Value);
        _levels = tag.GetIntOr("Levels", 0);
    }

    private static Holder<NacreCraft.Registry.MobEffect>? LoadEffect(string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        return Identifier.TryParse(id) is { } parsed
            ? FilterEffect(BuiltInRegistries.MOB_EFFECT.Get(parsed))
            : null;
    }
}

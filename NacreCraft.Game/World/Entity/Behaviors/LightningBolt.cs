using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Entity;

//LightningBolt a lightning strike entity, maps to vanilla net.minecraft.world.entity.LightningBolt
//On the strike tick it hits every living entity in the vanilla damage box, powers lightning rods, deoxidizes nearby copper
//and ignites fire; a visual-only bolt skips those effects and only plays the vanilla flash lifecycle
public sealed class LightningBolt : NacreCraft.Registry.Entity
{
    private const double DamageRadius = 3.0;
    private const int FirePlacementAttempts = 3;
    private const int CopperCleaningAttempts = 3;
    private const int CopperSamplesPerAttempt = 8;
    private int _life = 2;
    private int _flashes;
    private bool _visualOnly;
    private Player? _cause;
    private readonly HashSet<NacreCraft.Registry.Entity> _hitEntities = new();
    private readonly RandomSource _random = RandomSource.Create();
    private int _blocksSetOnFire;

    public LightningBolt()
    {
        Seed = _random.NextLong();
        _flashes = _random.NextInt(3) + 1;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace("lightning_bolt");
    public override EntityType<object>? Type => EntityTypes.LIGHTNING_BOLT;
    public override bool CanBeHitByProjectile => false;
    public override bool IsPickable => false;

    public long Seed { get; private set; }
    public void SetVisualOnly(bool visualOnly) => _visualOnly = visualOnly;
    public Player? GetCause() => _cause;
    public void SetCause(Player? cause) => _cause = cause;
    public int GetBlocksSetOnFire() => _blocksSetOnFire;

    //GetHitEntities the living entities struck by this bolt, used by the lightning bolt entity predicate
    public IEnumerable<NacreCraft.Registry.Entity> GetHitEntities() => _hitEntities;

    public override void Tick()
    {
        TickBase();
        if (Level is not ServerLevel level)
        {
            if (_life >= 0) _life--;
            if (_life < 0) Discard();
            return;
        }
        if (_life == 2 && !_visualOnly)
        {
            var strikePos = BlockPosition();
            StrikeEntities(level);
            StrikeLightningRods(level, strikePos);
            ClearCopperOnLightningStrike(level, strikePos);
            IgniteFire(level, strikePos);
        }
        _life--;
        if (_life < 0)
        {
            if (_flashes == 0)
            {
                Discard();
                return;
            }
            if (_life < -_random.NextInt(10))
            {
                _flashes--;
                _life = 1;
                Seed = _random.NextLong();
            }
        }
    }

    //StrikeEntities hits every living entity in the vanilla damage box once, skipping dead or already hit entities
    //The fire ignition and lightning damage now live in LivingEntity.ThunderHit, so no separate damage call is made here
    private void StrikeEntities(ServerLevel level)
    {
        var box = new AABB(Pos.X - DamageRadius, Pos.Y - DamageRadius, Pos.Z - DamageRadius,
            Pos.X + DamageRadius, Pos.Y + 6 + DamageRadius, Pos.Z + DamageRadius);
        foreach (var living in level.GetEntitiesOfClass<LivingEntity>(box))
        {
            if (living.IsDeadOrDying || _hitEntities.Contains(living)) continue;
            living.ThunderHit(level, this);
            _hitEntities.Add(living);
        }
    }

    //StrikeLightningRods powers a rod directly struck by the bolt and a rod directly beneath the impact point
    private static void StrikeLightningRods(ServerLevel level, BlockPos pos)
    {
        StrikeLightningRod(level, pos);
        StrikeLightningRod(level, pos.Offset(Direction.Down));
    }

    private static void StrikeLightningRod(ServerLevel level, BlockPos pos)
    {
        if (level.GetBlockState(pos) is not { } state) return;
        if (state.Owner is not LightningRodBlock rod) return;
        rod.OnLightningStrike(state, level, pos);
    }

    //ClearCopperOnLightningStrike deoxidizes copper around the strike, centered on the rod support block when a rod is hit
    //Vanilla samples three groups of eight random blocks in an 11x11x11 cube and also cleans the directly struck block
    private static void ClearCopperOnLightningStrike(ServerLevel level, BlockPos strikePos)
    {
        var basePos = strikePos;
        if (level.GetBlockState(strikePos) is { } struckState && struckState.Owner is LightningRodBlock)
        {
            var facing = struckState.GetValue(LightningRodBlock.FacingProperty).ToPrimitive();
            basePos = strikePos.Offset(facing.Opposite);
        }

        CleanCopper(level, strikePos);
        if (basePos != strikePos) CleanCopper(level, basePos);

        var random = level.Random;
        for (var attempt = 0; attempt < CopperCleaningAttempts; attempt++)
        {
            for (var sample = 0; sample < CopperSamplesPerAttempt; sample++)
            {
                var samplePos = basePos.Offset(
                    random.NextInt(11) - 5,
                    random.NextInt(11) - 5,
                    random.NextInt(11) - 5);
                CleanCopper(level, samplePos);
            }
        }
    }

    //CleanCopper steps a weathering copper block back one oxidation stage and emits the scrape event
    private static void CleanCopper(ServerLevel level, BlockPos pos)
    {
        if (level.GetBlockState(pos) is not { } state) return;
        var previous = WeatheringCopper.GetPrevious(state);
        if (!previous.IsPresent) return;
        level.SetBlock(pos, previous.Get(), BlockUpdateFlags.All);
        level.LevelEvent(LevelEvent.ParticlesScrape, pos, -1);
    }

    //IgniteFire places fire at the impact and up to three random adjacent cells like vanilla, gated by difficulty and fire ticking
    private void IgniteFire(ServerLevel level, BlockPos strikePos)
    {
        var difficulty = Difficulty.ByName(level.DifficultyName) ?? Difficulty.Normal;
        if (ReferenceEquals(difficulty, Difficulty.Peaceful)) return;
        if (level.GameRules is { } rules)
        {
            //Vanilla 26.2 replaced doFireTick with fire_spread_radius_around_player; keep honoring a legacy do_fire_tick override if present
            if (rules.Contains("do_fire_tick") && !rules.Get<bool>("do_fire_tick")) return;
            if (rules.GetInt(GameRules.FireSpreadRadiusAroundPlayer) == 0) return;
        }

        TryPlaceFire(level, strikePos);
        for (var i = 0; i < FirePlacementAttempts; i++)
        {
            var firePos = strikePos.Offset(
                _random.NextInt(3) - 1,
                _random.NextInt(3) - 1,
                _random.NextInt(3) - 1);
            TryPlaceFire(level, firePos);
        }
    }

    //TryPlaceFire lights a fire in an air cell that can support it and counts every fire actually placed
    private void TryPlaceFire(ServerLevel level, BlockPos pos)
    {
        if (level.GetBlockState(pos) is not { } current || !current.IsAir) return;
        if (!FireBlock.CanBePlacedAt(level, pos)) return;
        var fireState = FireBlock.GetState(level, pos);
        if (level.SetBlock(pos, fireState, BlockUpdateFlags.All))
            _blocksSetOnFire++;
    }
}

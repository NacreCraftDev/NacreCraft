using NacreCraft.Codec;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity.Vehicle;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util;
using Direction = NacreCraft.Primitives.Direction;
using GameStats = NacreCraft.Game.Stats.Stats;

namespace NacreCraft.Game.World.Level.Block;

//RespawnAnchorBlock respawn anchor, maps to vanilla net.minecraft.world.level.block.RespawnAnchorBlock
//Charges with glowstone up to four and sets the player's respawn point; using it with no charges or in a dimension where it cannot be charged explodes
public class RespawnAnchorBlock : BlockBehaviour
{
    //ChargesProperty number of charges 0..4, maps to vanilla CHARGE
    public static readonly IntegerProperty ChargesProperty = new("charges", 0, 4);

    //Sound constants are created locally because NC SoundEvents only carries sound type entries
    private static readonly SoundEvent ChargeSound = new(Identifier.WithDefaultNamespace("block.respawn_anchor.charge"));
    private static readonly SoundEvent SetSpawnSound = new(Identifier.WithDefaultNamespace("block.respawn_anchor.set_spawn"));
    private static readonly SoundEvent AmbientSound = new(Identifier.WithDefaultNamespace("block.respawn_anchor.ambient"));

    //Stand-up offsets around the anchor, maps to vanilla RESPAWN_HORIZONTAL_OFFSETS and RESPAWN_OFFSETS
    private static readonly Vec3i[] RespawnOffsets = BuildRespawnOffsets();

    private readonly string _name;

    public RespawnAnchorBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //ExplosionResistance respawn anchor blast resistance 1200, maps to vanilla strength(50.0f, 1200.0f)
    public override float ExplosionResistance => 1200.0f;

    //Properties states follow charges in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["charges"] = ChargesProperty,
    };

    //Default state has zero charges, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState().SetValue(ChargesProperty, 0);

    //DestroySpeed respawn anchor hardness 50, maps to vanilla strength(50.0f, 1200.0f)
    public override float DestroySpeed => 50.0f;

    //RequiresCorrectToolForDrops respawn anchors need a pickaxe to drop, maps to vanilla requiresCorrectToolForDrops
    public override bool RequiresCorrectToolForDrops => true;

    //GetLightEmission light scales with charge level 0..15, maps to vanilla lightLevel
    public override int GetLightEmission(BlockState state) => GetScaledChargeLevel(state, 15);

    //UseOn item interaction charges the anchor with glowstone, maps to vanilla useItemOn
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face,
        InteractionHand hand)
    {
        var held = player.GetItemInHand(hand);
        if (IsRespawnFuel(held) && CanBeCharged(state))
        {
            Charge(player, level, pos, state);
            if (player.GameType != NacreCraft.Game.World.Level.GameType.Creative) held.Shrink(1);
            return true;
        }
        if (held.IsEmpty()) return UseOn(level, player, pos, state, face);
        return false;
    }

    //UseOn empty-hand interaction sets the respawn point or explodes with no charges, maps to vanilla useWithoutItem
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face)
    {
        if (state.GetValue(ChargesProperty) == 0) return false;
        if (CanSetSpawn(level, pos))
        {
            var respawnPos = new Vec3(pos.X + 0.5, pos.Y, pos.Z + 0.5);
            if (player.RespawnPos != respawnPos)
            {
                player.RespawnPos = respawnPos;
                player.RespawnAngle = 0.0f;
                level.PlaySound(SetSpawnSound, SoundSource.Blocks, pos, 1.0f, 1.0f);
            }
            return true;
        }
        Explode(state, level, pos);
        return true;
    }

    private static bool IsRespawnFuel(ItemStack stack)
        => !stack.IsEmpty() && stack.GetItem().Id.Path == "glowstone";

    private static bool CanBeCharged(BlockState state) => state.GetValue(ChargesProperty) < 4;

    private static bool IsWaterThatWouldFlow(BlockPos pos, ServerLevel level)
    {
        var fluid = level.GetFluidState(pos);
        if (!fluid.IsWater) return false;
        if (fluid.IsSource) return true;
        if (fluid.Amount < 2) return false;
        return !level.GetFluidState(pos.Offset(Direction.Down)).IsWater;
    }

    //Explode removes the anchor and detonates it, protecting the block itself when water would flow into it, maps to vanilla explode
    private static void Explode(BlockState state, ServerLevel level, BlockPos pos)
    {
        level.SetBlock(pos, Blocks.AIR.DefaultBlockState, BlockUpdateFlags.All);
        var anyWaterNeighbors = IsWaterThatWouldFlow(pos.Offset(Direction.North), level)
            | IsWaterThatWouldFlow(pos.Offset(Direction.South), level)
            | IsWaterThatWouldFlow(pos.Offset(Direction.West), level)
            | IsWaterThatWouldFlow(pos.Offset(Direction.East), level);
        var inWater = anyWaterNeighbors || level.GetFluidState(pos.Offset(Direction.Up)).IsWater;
        var center = Vec3.AtCenterOf(pos);
        var source = CreateBadRespawnPointSource(center);
        var calculator = new WaterResistantAnchorCalculator(pos, inWater);
        new ServerExplosion(level, null, source, calculator, center, 5.0f, true, BlockInteraction.Destroy).Explode();
    }

    //WaterResistantAnchorCalculator raises the anchor's resistance when water surrounds it so the blast does not dig the water cell
    private sealed class WaterResistantAnchorCalculator(BlockPos anchorPos, bool inWater) : ExplosionDamageCalculator
    {
        public override float? GetBlockExplosionResistance(Explosion explosion, ILevelReader level, BlockPos pos,
            BlockState block, FluidState? fluid)
        {
            if (pos == anchorPos && inWater) return Blocks.WATER.ExplosionResistance;
            return base.GetBlockExplosionResistance(explosion, level, pos, block, fluid);
        }
    }

    private static DamageSource CreateBadRespawnPointSource(Vec3 center)
    {
        var type = BuiltInRegistries.DAMAGE_TYPE.GetValue(DamageTypes.BAD_RESPAWN_POINT)
            ?? new DamageType("badRespawnPoint", DamageScaling.ALWAYS, 0.1f, DamageEffects.HURT,
                DeathMessageType.INTENTIONAL_GAME_DESIGN);
        return new DamageSource(BuiltInRegistries.DAMAGE_TYPE.WrapAsHolder(type), null, null, center);
    }

    //CanSetSpawn whether spawn may be set in this dimension, maps to vanilla canSetSpawn
    //NC does not register a RESPAWN_ANCHOR_WORKS environment attribute; the vanilla dimension rule enables anchors in the nether only
    public static bool CanSetSpawn(ServerLevel level, BlockPos pos) => level.Dimension.Path == "the_nether";

    //Charge increases charges by one, updates the block and plays the charge sound, maps to vanilla charge
    public static void Charge(NacreCraft.Registry.Entity? sourceEntity, ServerLevel level, BlockPos pos,
        BlockState state)
    {
        var newState = state.SetValue(ChargesProperty, state.GetValue(ChargesProperty) + 1);
        level.SetBlock(pos, newState, 3);
        level.GameEvent(sourceEntity, GameEvent.BlockChange, pos);
        level.PlaySound(ChargeSound, SoundSource.Blocks, pos, 1.0f, 1.0f);
    }

    //GetScaledChargeLevel scales charges 0..4 to 0..maximum, maps to vanilla getScaledChargeLevel
    public static int GetScaledChargeLevel(BlockState state, int maximum)
        => Mth.Floor((float)state.GetValue(ChargesProperty) / 4.0f * maximum);

    public override bool HasAnalogOutputSignal => true;

    //GetAnalogOutputSignal comparator output scales charges to 0..15, maps to vanilla getAnalogOutputSignal
    public override int GetAnalogOutputSignal(ServerLevel level, BlockPos pos, BlockState state, Direction direction)
        => GetScaledChargeLevel(state, 15);

    //FindStandUpPosition finds a safe standing position around the anchor, maps to vanilla findStandUpPosition
    public static Optional<Vec3> FindStandUpPosition(EntityType<object> type, ServerLevel level, BlockPos pos)
    {
        if (FindStandUpPosition(type, level, pos, true) is { IsPresent: true } safe) return safe;
        return FindStandUpPosition(type, level, pos, false);
    }

    private static Optional<Vec3> FindStandUpPosition(EntityType<object> type, ServerLevel level, BlockPos pos,
        bool checkDangerous)
    {
        foreach (var offset in RespawnOffsets)
        {
            var candidate = pos.Offset(offset);
            if (DismountHelper.FindSafeDismountLocation(type, level, candidate, checkDangerous) is { } location)
                return Optional<Vec3>.Of(location);
        }
        return Optional<Vec3>.Empty();
    }

    private static Vec3i[] BuildRespawnOffsets()
    {
        var horizontal = new[]
        {
            new Vec3i(0, 0, -1), new Vec3i(-1, 0, 0), new Vec3i(0, 0, 1), new Vec3i(1, 0, 0),
            new Vec3i(-1, 0, -1), new Vec3i(1, 0, -1), new Vec3i(-1, 0, 1), new Vec3i(1, 0, 1),
        };
        var result = new List<Vec3i>(horizontal.Length * 3 + 1);
        result.AddRange(horizontal);
        foreach (var offset in horizontal) result.Add(offset.Below());
        foreach (var offset in horizontal) result.Add(offset.Above());
        result.Add(new Vec3i(0, 1, 0));
        return result.ToArray();
    }

    //IsPathfindable respawn anchors are not passable for path finding, maps to vanilla isPathfindable returning false
    public override bool IsPathfindable(BlockState state, PathComputationType type) => false;
}

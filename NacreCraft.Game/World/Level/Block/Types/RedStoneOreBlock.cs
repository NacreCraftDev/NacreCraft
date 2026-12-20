using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level.LevelGen;
using NacreCraft.Game.World.Particle;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//RedStoneOreBlock redstone ore block, maps to vanilla net.minecraft.world.level.block.RedStoneOreBlock
//Attacking, stepping on or using it lights it up with a particle burst; it emits light 9 while lit and cools down on a random tick
public class RedStoneOreBlock : BlockBehaviour
{
    //LIT whether the ore is currently glowing, maps to vanilla LIT
    public static readonly BooleanProperty Lit = BlockStateProperties.Lit;

    private static readonly Direction[] AllDirections = Direction.Values;

    private readonly string _name;

    public RedStoneOreBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Properties states follow lit in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["lit"] = Lit,
    };

    //Default state is unlit, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState().SetValue(Lit, false);

    //DestroySpeed stone ore hardness 3, deepslate ore hardness 4.5, maps to vanilla strength
    public override float DestroySpeed => _name.StartsWith("deepslate_", StringComparison.Ordinal) ? 4.5f : 3.0f;

    //RequiresCorrectToolForDrops redstone ore needs a pickaxe to drop, maps to vanilla requiresCorrectToolForDrops
    public override bool RequiresCorrectToolForDrops => true;

    //RandomTicks the lit state cools down through random ticks, maps to vanilla randomTicks()
    public override bool RandomTicks => true;

    //GetLightEmission emits light 9 only while lit, maps to vanilla lightLevel(litBlockEmission(9))
    public override int GetLightEmission(BlockState state) => state.GetValue(Lit) ? 9 : 0;

    //OnAttack lights the ore when a player starts mining it, maps to vanilla attack
    public override void OnAttack(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state)
    {
        Interact(state, level, pos);
        base.OnAttack(level, player, pos, state);
    }

    //StepOn lights the ore when an entity stands on it unless the entity is stepping carefully, maps to vanilla stepOn
    public override void StepOn(ServerLevel level, BlockPos pos, BlockState state, NacreCraft.Registry.Entity entity)
    {
        if (entity.IsSteppingCarefully()) return;
        Interact(state, level, pos);
    }

    //UseOn lights the ore when a player uses it and returns PASS when the held block item could be placed, maps to vanilla useItemOn
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state,
        Direction face, InteractionHand hand)
    {
        Interact(state, level, pos);
        var stack = player.GetItemInHand(hand);
        if (!stack.IsEmpty() && stack.GetItem() is BlockItem && CanPlaceAgainst(level, pos, state, face))
            return false;
        return true;
    }

    //Interact spawns particles and switches the state to lit, maps to vanilla interact
    private static void Interact(BlockState state, ServerLevel level, BlockPos pos)
    {
        if (state.GetValue(Lit)) return;
        SpawnParticles(level, pos);
        level.SetBlock(pos, state.SetValue(Lit, true), 3);
    }

    //RandomTick cools a lit ore back to unlit, maps to vanilla randomTick
    public override void RandomTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (state.GetValue(Lit)) level.SetBlock(pos, state.SetValue(Lit, false), 3);
    }

    //PlayerDestroy drops 1..5 experience after a player breaks the ore, maps to vanilla spawnAfterBreak
    public override void PlayerDestroy(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state)
    {
        base.PlayerDestroy(level, player, pos, state);
        BlockExperienceDrops.TryDropExperience(level, pos, player.MainHandItem, UniformInt.Of(1, 5));
    }

    //OnExplosionHit drops 1..5 experience when a player-caused blast destroys the ore, maps to vanilla onExplosionHit's doDropExperienceHack
    public override void OnExplosionHit(BlockState state, ServerLevel level, BlockPos pos, Explosion explosion,
        Action<ItemStack, BlockPos> onHit)
    {
        if (state.Owner.IsAir || explosion.Interaction == BlockInteraction.TriggerBlock) return;
        base.OnExplosionHit(state, level, pos, explosion, onHit);
        if (explosion.IndirectSourceEntity is Player)
            BlockExperienceDrops.TryDropExperience(level, pos, ItemStack.Empty, UniformInt.Of(1, 5));
    }

    //AnimateTick keeps emitting dust particles while lit, maps to vanilla animateTick
    //The block animation dispatch invokes this hook on the server and broadcasts the particles to clients
    public override void AnimateTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (state.GetValue(Lit)) SpawnParticles(level, pos);
    }

    //SpawnParticles emits red dust particles on each exposed face of the ore, maps to vanilla spawnParticles
    private static void SpawnParticles(ServerLevel level, BlockPos pos)
    {
        if (ParticleTypes.Find(Identifier.WithDefaultNamespace("dust")) is not DustParticleType dustType) return;
        var redstone = new DustParticleOptions(dustType, DustParticleOptions.RedstoneParticleColor, 1.0f);
        var random = level.Random;
        foreach (var direction in AllDirections)
        {
            var relativePos = pos.Offset(direction);
            if (level.GetBlockState(relativePos) is { } neighbour && neighbour.Owner.SolidRender(neighbour)) continue;
            var axis = direction.AxisValue;
            var dx = axis == Direction.Axis.X ? 0.5 + 0.5625 * direction.StepX : (double)random.NextFloat();
            var dy = axis == Direction.Axis.Y ? 0.5 + 0.5625 * direction.StepY : (double)random.NextFloat();
            var dz = axis == Direction.Axis.Z ? 0.5 + 0.5625 * direction.StepZ : (double)random.NextFloat();
            level.SendParticles(redstone, new Vec3(pos.X + dx, pos.Y + dy, pos.Z + dz), 1);
        }
    }

    //CanPlaceAgainst whether a held block item would find a replaceable placement cell, maps to BlockPlaceContext.canPlace
    //The ore itself is never replaceable, so only the clicked face's neighbour matters
    private static bool CanPlaceAgainst(ServerLevel level, BlockPos pos, BlockState state, Direction face)
    {
        if (state.Owner is BlockBehaviour { CanBeReplaced: true }) return true;
        var targetPos = pos.Offset(face);
        if (level.GetBlockState(targetPos) is not { } target) return true;
        return target.Owner is BlockBehaviour { CanBeReplaced: true };
    }
}

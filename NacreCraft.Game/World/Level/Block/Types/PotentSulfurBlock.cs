using NacreCraft.Game.Server;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Particle;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using State = NacreCraft.Registry.Enums.PotentSulfurState;

namespace NacreCraft.Game.World.Level.Block;

//PotentSulfurBlock potent sulfur, maps to vanilla net.minecraft.world.level.block.PotentSulfurBlock
//Water above it turns it wet, dormant or erupting into a geyser when a lava or magma source sits below; waterlogging and the block entity drive nausea, countdown and eruption
public class PotentSulfurBlock : BaseEntityBlock
{
    //ALLOWED_WATER_BLOCKS_ABOVE how far above water is searched, maps to vanilla ALLOWED_WATER_BLOCKS_ABOVE
    public const int AllowedWaterBlocksAbove = 4;

    //STATE potent sulfur state, maps to vanilla PotentSulfurBlock.STATE
    public static readonly EnumProperty<State> STATE = new("potent_sulfur_state", new[]
    {
        State.dry, State.wet, State.dormant, State.erupting, State.continuous,
    });

    //Geyser tags, maps to vanilla BlockTags.CAUSES_CONTINUOUS_GEYSER_ERUPTIONS and CAUSES_PERIODIC_GEYSER_ERUPTIONS
    private static readonly TagKey<NacreCraft.Registry.Block> CausesContinuousGeyserEruptions =
        TagKey<NacreCraft.Registry.Block>.Create(Registries.BLOCK,
            Identifier.WithDefaultNamespace("causes_continuous_geyser_eruptions"));
    private static readonly TagKey<NacreCraft.Registry.Block> CausesPeriodicGeyserEruptions =
        TagKey<NacreCraft.Registry.Block>.Create(Registries.BLOCK,
            Identifier.WithDefaultNamespace("causes_periodic_geyser_eruptions"));

    //Sound events for the geyser modes, maps to vanilla GEYSER_* sound events
    private static readonly SoundEvent GeyserEruptionStart =
        new(Identifier.WithDefaultNamespace("block.potent_sulfur.geyser_eruption"));
    private static readonly SoundEvent GeyserContinuousStart =
        new(Identifier.WithDefaultNamespace("block.potent_sulfur.geyser_continuous_eruption"));
    private static readonly SoundEvent NoxiousGasSound =
        new(Identifier.WithDefaultNamespace("block.potent_sulfur.noxious_gas"));

    //Local block entity type, vanilla id and raw id 48; BlockEntityTypes does not register it yet
    private static readonly BlockEntityType SulfurEntityType = new PotentSulfurType();

    private readonly string _name;

    public PotentSulfurBlock(string name) : base(name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Properties states follow potent_sulfur_state in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["potent_sulfur_state"] = STATE,
    };

    //Vanilla potent sulfur default state is DRY
    protected override BlockState CreateDefaultState()
        => StateDefinition.PossibleStates[0].SetValue(STATE, State.dry);

    //Vanilla potent sulfur hardness 0.5; the table carries blast=6
    public override float DestroySpeed => 0.5f;

    public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state)
        => new PotentSulfurBlockEntity(pos);

    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
        => ValidBlockState(state, level, pos);

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => ValidBlockState(DefaultBlockState, level, pos);

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
        => ValidBlockState(DefaultBlockState, level, pos);

    private static BlockState ValidBlockState(BlockState state, ServerLevel level, BlockPos pos)
    {
        if (!level.GetFluidState(pos.Offset(Direction.Up)).IsSourceOfType(Fluids.Water))
            return state.SetValue(STATE, State.dry);
        var belowState = level.GetBlockState(pos.Offset(Direction.Down)) ?? Blocks.AIR.DefaultBlockState;
        if (belowState.Is(CausesContinuousGeyserEruptions) && IsSourceIfFluid(belowState))
            return state.SetValue(STATE, State.continuous);
        if (belowState.Is(CausesPeriodicGeyserEruptions) && IsSourceIfFluid(belowState))
        {
            var currentState = state.GetValue(STATE);
            var isGeyser = currentState is State.erupting or State.dormant;
            if (!isGeyser && level.GetBlockEntity<PotentSulfurBlockEntity>(pos) is { } entity)
                entity.ResetCountdown();
            if (currentState == State.erupting) return state;
            return state.SetValue(STATE, State.dormant);
        }
        return state.SetValue(STATE, State.wet);
    }

    private static bool IsSourceIfFluid(BlockState belowState)
    {
        var fluidState = belowState.FluidState;
        return fluidState.IsEmpty || fluidState.IsSource;
    }

    public override void OnPlace(ServerLevel level, BlockPos pos, BlockState state, BlockState oldState,
        bool movedByPiston)
    {
        base.OnPlace(level, pos, state, oldState, movedByPiston);
        if (state.GetValue(STATE) is not (State.erupting or State.continuous)) return;
        level.BlockEvent(pos, this, 0, 0);
        var sound = state.GetValue(STATE) == State.continuous ? GeyserContinuousStart : GeyserEruptionStart;
        level.PlaySound(sound, SoundSource.Blocks, pos, 1.0f, 1.0f);
        level.GameEvent(null, GameEvent.BlockActivate,
            new Vec3(pos.X + 0.5, pos.Y + 0.5, pos.Z + 0.5), GameEvent.Context.Of(state));
    }

    //AnimateTick bubbles and plays the noxious gas sound when water sits above an active pot, maps to vanilla animateTick
    public override void AnimateTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (state.GetValue(STATE) == State.dry) return;
        if (!level.GetFluidState(pos.Offset(Direction.Up)).IsSourceOfType(Fluids.Water)) return;
        if (ParticleTypes.Find(Identifier.WithDefaultNamespace("sulfur_bubbles")) is SimpleParticleType bubbles)
        {
            for (var i = 0; i < 2; i++)
                level.SendParticles(bubbles,
                    new Vec3(pos.X + random.NextFloat(), pos.Y + 1 + random.NextFloat(), pos.Z + random.NextFloat()),
                    1);
        }
        if (random.NextInt(10) == 0)
            level.PlaySound(NoxiousGasSound, SoundSource.Ambient, pos, 1.0f, 1.0f);
    }

    //TriggerEvent records the eruption start tick on the block entity, maps to vanilla triggerEvent
    public override bool TriggerEvent(ServerLevel level, BlockPos pos, BlockState state, int paramA, int paramB)
    {
        if (level.GetBlockEntity<PotentSulfurBlockEntity>(pos) is { } entity)
            entity.EruptionTick = level.GameTime;
        return true;
    }

    private sealed class PotentSulfurType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("potent_sulfur");
        public override int RawId => 48;
        public override BlockEntity Create(BlockPos pos) => new PotentSulfurBlockEntity(pos);
    }

    //PotentSulfurBlockEntity nausea, countdown and geyser launch state, maps to vanilla PotentSulfurBlockEntity
    //BlockEntityTypes does not register the potent sulfur type yet; the local type uses the vanilla id and raw id
    private sealed class PotentSulfurBlockEntity : BlockEntity
    {
        private const int EffectApplicationFrequencyTicks = 10;
        private const int EffectDurationInTicks = 80;
        private const float EffectRange = 3.0f;
        private const int ParticleFrequencyTicks = 20;
        private const int SoundFrequencyTicks = 40;
        private const float GeyserBaseLaunchSpeed = 0.3f;
        private const float GeyserLaunchForce = 0.2f;
        private const long GeyserSalt = -904011478L;

        public int WaitingCountdown = -1;
        public long EruptionTick = -1L;

        public PotentSulfurBlockEntity(BlockPos pos) : base(SulfurEntityType, pos) { }

        public void ResetCountdown() => WaitingCountdown = -1;

        public override void SaveAdditional(CompoundTag tag)
            => tag.PutInt("countdown", WaitingCountdown);

        public override void LoadAdditional(CompoundTag tag)
            => WaitingCountdown = tag.GetIntOr("countdown", -1);

        public override void Tick()
        {
            if (Level is not { } level) return;
            if (EruptionTick == -1L) EruptionTick = level.GameTime;
            if (level.GetBlockState(Pos) is not { } state || ReferenceEquals(state.Owner, null)) return;
            if (state.Owner is not PotentSulfurBlock) return;
            var sulfurState = state.GetValue(STATE);
            if (sulfurState == State.dry) return;
            var sourceBlock = FindNoxiousGasSourceBlock(level, Pos);
            if (sourceBlock is null) return;
            var source = sourceBlock.Value;
            if (sulfurState is State.wet or State.dormant or State.erupting or State.continuous)
            {
                if (sulfurState is State.wet or State.dormant
                    && level.GameTime % EffectApplicationFrequencyTicks == 0L)
                    ApplyNausea(level, source);
            }
            if (sulfurState is State.dormant or State.erupting)
            {
                if (level.GameTime % 20L == 0L) TickCountdown(level, state, sulfurState, source);
            }
            if (sulfurState is State.erupting or State.continuous)
                LaunchEntities(level, source, Pos);
        }

        private void ApplyNausea(ServerLevel level, BlockPos sourceBlock)
        {
            var box = new AABB(sourceBlock.X - 2.5, sourceBlock.Y, sourceBlock.Z - 2.5,
                sourceBlock.X + 3.5, sourceBlock.Y + 1.0, sourceBlock.Z + 3.5);
            foreach (var living in level.GetEntitiesOfClass<LivingEntity>(box, entity => !entity.IsSpectator() && entity.IsAlive()))
            {
                if (!CanBeReachedByNoxiousGas(level, sourceBlock, living.GetEyePosition())) continue;
                living.AddEffect(new MobEffectInstance(MobEffects.NAUSEA, EffectDurationInTicks, 0, true, true));
            }
        }

        private void TickCountdown(ServerLevel level, BlockState state, State sulfurState, BlockPos sourceBlock)
        {
            if (WaitingCountdown <= 0)
            {
                var waterBlocks = sourceBlock.Y - Pos.Y - 1;
                var random = GeyserPositionalRandom(Pos);
                if (sulfurState == State.dormant)
                    WaitingCountdown = 10 * (waterBlocks - 1) + random.NextIntBetweenInclusive(15, 30);
                else
                    WaitingCountdown = waterBlocks - 1 + random.NextIntBetweenInclusive(1, 2);
            }
            if (WaitingCountdown > 0) WaitingCountdown--;
            if (WaitingCountdown != 0) return;
            var stateToSet = sulfurState == State.dormant ? State.erupting : State.dormant;
            level.SetBlock(Pos, state.SetValue(STATE, stateToSet), BlockUpdateFlags.All);
            if (stateToSet == State.dormant)
                level.GameEvent(null, GameEvent.BlockDeactivate, Pos);
        }

        private static void LaunchEntities(ServerLevel level, BlockPos sourceBlock, BlockPos sulfurPos)
        {
            var waterBlocks = sourceBlock.Y - sulfurPos.Y - 1;
            var geyserForceHeight = GetUnobstructedBlockCount(level, sulfurPos.Offset(Direction.Up), waterBlocks);
            var box = new AABB(sulfurPos.X, sulfurPos.Y + 1, sulfurPos.Z,
                sulfurPos.X + 1, sulfurPos.Y + 2, sulfurPos.Z + 1)
                .ExpandTowards(new Vec3(0.0, geyserForceHeight - 1, 0.0));
            foreach (var entity in level.GetEntitiesOfClass<NacreCraft.Registry.Entity>(box,
                         e => !e.IsSpectator() && e.IsAlive()))
            {
                if (entity is NacreCraft.Game.World.Entity.Player player && player.Abilities.Flying) continue;
                if (entity.IsPassenger) continue;
                if (entity.Type is { } type
                    && BuiltInRegistries.ENTITY_TYPE.Get(EntityTypeTags.NOT_AFFECTED_BY_GEYSERS)?.Contains(
                        BuiltInRegistries.ENTITY_TYPE.WrapAsHolder(type)) == true) continue;
                if (entity.Velocity.Y >= GeyserBaseLaunchSpeed + waterBlocks * 0.1) continue;
                entity.AddDeltaMovement(new Vec3(0.0, GeyserLaunchForce, 0.0));
            }
        }

        private static int GetUnobstructedBlockCount(ServerLevel level, BlockPos startPos, int waterBlocks)
        {
            var geyserForceHeight = 6 * waterBlocks;
            for (var i = 0; i < geyserForceHeight; i++)
            {
                var currentPos = startPos.Offset(0, i, 0);
                var state = StateAt(level, currentPos);
                if (IsGeyserPassableBlock(level, currentPos, state)) continue;
                return i;
            }
            return geyserForceHeight;
        }

        private static bool IsGeyserPassableBlock(ServerLevel level, BlockPos pos, BlockState state)
        {
            if (state.IsAir || state.Owner.Id.Path == "water") return true;
            if (state.Owner is not BlockBehaviour behaviour) return true;
            var getter = level as BlockGetter ?? EmptyBlockGetter.Instance;
            return behaviour.GetCollisionShape(state, getter, pos, CollisionContext.Empty).IsEmpty;
        }

        private static BlockPos? FindNoxiousGasSourceBlock(ServerLevel level, BlockPos origin)
        {
            var maxY = origin.Y + AllowedWaterBlocksAbove + 1;
            var cursor = origin.Offset(Direction.Up);
            while (cursor.Y <= maxY)
            {
                var state = StateAt(level, cursor);
                var isWaterLogged = level.GetFluidState(cursor).IsSourceOfType(Fluids.Water);
                if (!isWaterLogged
                    || (state.Owner.Id.Path != "water" && !IsGeyserPassableBlock(level, cursor, state)))
                {
                    if (!state.IsAir && !IsGeyserPassableBlock(level, cursor, state)) break;
                    return cursor;
                }
                cursor = cursor.Offset(Direction.Up);
            }
            return null;
        }

        private static bool CanBeReachedByNoxiousGas(ServerLevel level, BlockPos sourceBlock, Vec3 pos)
        {
            var blockPos = new BlockPos((int)Math.Floor(pos.X), (int)Math.Floor(pos.Y), (int)Math.Floor(pos.Z));
            if (!IsGeyserPassableBlock(level, blockPos, StateAt(level, blockPos))) return false;
            var center = new Vec3(sourceBlock.X + 0.5, sourceBlock.Y + 0.5, sourceBlock.Z + 0.5);
            if (pos.DistanceToSqr(center) > EffectRange * EffectRange) return false;
            var belowPos = pos.WithAxis(Direction.Axis.Y, pos.Y - 1.0);
            var belowBlockPos = new BlockPos((int)Math.Floor(belowPos.X), (int)Math.Floor(belowPos.Y),
                (int)Math.Floor(belowPos.Z));
            return level.GetFluidState(belowBlockPos).IsSourceOfType(Fluids.Water);
        }

        private static BlockState StateAt(IBlockReader level, BlockPos pos)
            => level.GetBlockState(pos) ?? Blocks.AIR.DefaultBlockState;

        private static RandomSource GeyserPositionalRandom(BlockPos pos)
        {
            var seed = ((long)pos.X * 341873128712L) ^ ((long)pos.Y * 132897987541L)
                       ^ ((long)pos.Z * 42317861L) ^ unchecked((long)0xFFFFFFFFCA1DE12AUL) ^ GeyserSalt;
            return new XoroshiroRandomSource(seed);
        }
    }
}

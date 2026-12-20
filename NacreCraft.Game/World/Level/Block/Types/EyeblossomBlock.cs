using NacreCraft.Codec;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Particle;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//EyeblossomBlock open and closed eyeblossom, maps to vanilla net.minecraft.world.level.block.EyeblossomBlock
//The flower switches between its open and closed forms with the day cycle on random ticks and scheduled ticks, playing the
//matching switch sound and spawning trail particles; bees touching it receive poison
public class EyeblossomBlock : FlowerBlock
{
    //Open type effect duration in seconds, maps to vanilla Type.OPEN effectDuration
    private const float OpenEffectDuration = 11.0f;

    //Closed type effect duration in seconds, maps to vanilla Type.CLOSED effectDuration
    private const float ClosedEffectDuration = 7.0f;

    //Open particle color and closed particle color, maps to vanilla Type particleColor
    private const int OpenParticleColor = 16545810;
    private const int ClosedParticleColor = 0x5F5F5F;

    //Switch sounds, maps to SoundEvents.EYEBLOSSOM_OPEN_LONG, EYEBLOSSOM_OPEN, EYEBLOSSOM_CLOSE_LONG, EYEBLOSSOM_CLOSE
    private static readonly SoundEvent OpenLongSound =
        new(Identifier.WithDefaultNamespace("block.eyeblossom.open_long"));
    private static readonly SoundEvent OpenSound =
        new(Identifier.WithDefaultNamespace("block.eyeblossom.open"));
    private static readonly SoundEvent CloseLongSound =
        new(Identifier.WithDefaultNamespace("block.eyeblossom.close_long"));
    private static readonly SoundEvent CloseSound =
        new(Identifier.WithDefaultNamespace("block.eyeblossom.close"));

    //CODEC block type codec carrying the open flag, maps to vanilla EyeblossomBlock.CODEC
    public static readonly MapCodec<RegBlock> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<EyeblossomBlock, bool, BlockPropertiesUnit>(
            Codecs.Bool.FieldOf("open").ForGetter<EyeblossomBlock, bool>(e => e._type == Type.Open),
            BlockCodecs.PropertiesField<EyeblossomBlock>(),
            (open, _) => new EyeblossomBlock(open ? "open_eyeblossom" : "closed_eyeblossom", open)));

    private readonly string _name;
    private readonly Type _type;

    public EyeblossomBlock(string name) : this(name, name == "open_eyeblossom") { }

    public EyeblossomBlock(string name, bool open) : this(name, FromBoolean(open)) { }

    public EyeblossomBlock(string name, Type type)
        : base(name, MakeEffectList(type == Type.Open ? MobEffects.BLINDNESS : MobEffects.NAUSEA,
            type == Type.Open ? OpenEffectDuration : ClosedEffectDuration))
    {
        _name = name;
        _type = type;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Type the two eyeblossom forms OPEN and CLOSED, maps to vanilla EyeblossomBlock.Type
    public enum Type
    {
        Closed,
        Open,
    }

    public override bool RandomTicks => true;

    //GetBeeInteractionEffect bees touching the flower receive poison for twenty-five ticks, maps to vanilla getBeeInteractionEffect
    public override MobEffectInstance? GetBeeInteractionEffect()
        => new(MobEffects.POISON, 25, 0, false, true);

    //OnEntityInside poisons a bee that touches the flower outside peaceful difficulty, maps to vanilla entityInside
    //Vanilla casts the entity to Bee; NC lacks the Bee entity class, so the bee registry path is checked on the entity id
    public override void OnEntityInside(ServerLevel level, BlockPos pos, BlockState state,
        NacreCraft.Registry.Entity? entity)
    {
        if (entity is not LivingEntity living || living.Id.Path != "bee") return;
        var difficulty = Difficulty.ByName(level.DifficultyName) ?? Difficulty.Normal;
        if (ReferenceEquals(difficulty, Difficulty.Peaceful)) return;
        if (living.HasEffect(MobEffects.POISON)) return;
        var effect = GetBeeInteractionEffect();
        if (effect is not null) living.AddEffect(effect);
    }

    //RandomTick switches the flower to match the day cycle and plays the long switch sound, maps to vanilla randomTick
    public override void RandomTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (!TryChangingState(state, level, pos, random)) return;
        var newType = Transform(_type);
        level.PlaySound(LongSwitchSound(newType), SoundSource.Blocks, pos, 1.0f, 1.0f);
    }

    //Tick switches the flower to match the day cycle and plays the short switch sound, maps to vanilla tick
    public override void Tick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (!TryChangingState(state, level, pos, random)) return;
        var newType = Transform(_type);
        level.PlaySound(ShortSwitchSound(newType), SoundSource.Blocks, pos, 1.0f, 1.0f);
    }

    //TryChangingState switches to the other form when the day cycle disagrees with this form, updates the block,
    //spawns particles and schedules nearby eyeblossoms to switch with distance-scaled delays, maps to vanilla tryChangingState
    private bool TryChangingState(BlockState state, ServerLevel level, BlockPos pos, RandomSource random)
    {
        var shouldBeOpen = IsOpenTime(level, pos, _type == Type.Open);
        if (shouldBeOpen == (_type == Type.Open)) return false;
        var newType = Transform(_type);
        level.SetBlock(pos, StateOf(newType), BlockUpdateFlags.All);
        level.GameEvent(null, GameEvent.BlockChange, pos);
        SpawnTransformParticle(level, pos, random, newType);
        for (var dx = -3; dx <= 3; dx++)
        {
            for (var dy = -2; dy <= 2; dy++)
            {
                for (var dz = -3; dz <= 3; dz++)
                {
                    var nearbyPos = pos.Offset(dx, dy, dz);
                    if (level.GetBlockState(nearbyPos) is not { } nearbyState || nearbyState != state) continue;
                    var distance = Math.Sqrt((dx * dx) + (dy * dy) + (dz * dz));
                    var delay = random.NextIntBetweenInclusive((int)(distance * 5.0), (int)(distance * 10.0));
                    level.ScheduleTick(nearbyPos, state.Owner, delay);
                }
            }
        }
        return true;
    }

    //IsOpenTime whether eyeblossoms should be open at the position; NC does not carry the EYEBLOSSOM_OPEN environment attribute,
    //so the overworld day half (ticks 0-11999 of the 24000 tick day) stands in for open and the night half for closed
    public static bool IsOpenTime(ServerLevel level, BlockPos pos, bool fallback)
    {
        var dayTime = ((level.GameTime % 24000) + 24000) % 24000;
        return dayTime < 12000;
    }

    //StateOf the default state of the given eyeblossom form, maps to vanilla Type.state
    public static BlockState StateOf(Type type)
        => Blocks.GetState(type == Type.Open ? "open_eyeblossom" : "closed_eyeblossom");

    //Transform the other form of the given type, maps to vanilla Type.transform
    public static Type Transform(Type type) => type == Type.Open ? Type.Closed : Type.Open;

    //FromBoolean maps the open flag to its form, maps to vanilla Type.fromBoolean
    public static Type FromBoolean(bool open) => open ? Type.Open : Type.Closed;

    //LongSwitchSound the long switch sound for the given form, maps to vanilla Type.longSwitchSound
    public static SoundEvent LongSwitchSound(Type type) => type == Type.Open ? OpenLongSound : CloseLongSound;

    //ShortSwitchSound the short switch sound for the given form, maps to vanilla Type.shortSwitchSound
    public static SoundEvent ShortSwitchSound(Type type) => type == Type.Open ? OpenSound : CloseSound;

    //SpawnTransformParticle spawns a trail particle flying upward from the flower with the form color
    //maps to vanilla Type.spawnTransformParticle
    public static void SpawnTransformParticle(ServerLevel level, BlockPos pos, RandomSource random, Type newType)
    {
        if (ParticleTypes.Find(Identifier.WithDefaultNamespace("trail")) is not TrailParticleType trailType) return;
        var start = Vec3.AtCenterOf(pos);
        var lifetime = 0.5 + random.NextDouble();
        var velocity = new Vec3(random.NextDouble() - 0.5, random.NextDouble() + 1.0, random.NextDouble() - 0.5);
        var target = start.Add(velocity.Multiply(lifetime));
        var color = newType == Type.Open ? OpenParticleColor : ClosedParticleColor;
        var particle = new TrailParticleOption(trailType, target, color, (int)(20.0 * lifetime));
        level.SendParticles(particle, start, 1);
    }
}

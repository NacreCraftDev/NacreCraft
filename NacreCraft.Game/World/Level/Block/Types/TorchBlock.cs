using NacreCraft.Codec;
using NacreCraft.Game.World.Particle;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//TorchBlock standing torch, maps to vanilla net.minecraft.world.level.block.TorchBlock
//A thin column emitting light, standing centered on a sturdy block face; wall torches extend it
public class TorchBlock : BlockBehaviour
{
    //CODEC block definition codec, maps to vanilla TorchBlock.CODEC
    //Fields follow vanilla order: particle_options then properties
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<TorchBlock, SimpleParticleType, BlockPropertiesUnit>(
            BlockCodecs.SimpleParticleTypeCodec.FieldOf("particle_options")
                .ForGetter<TorchBlock, SimpleParticleType>(block => block.GetFlameParticle()),
            BlockCodecs.PropertiesField<TorchBlock>(),
            (particle, _) =>
            {
                var particlePath = ParticlePath(particle);
                return new TorchBlock(CanonicalName(particlePath), particlePath);
            }));

    //Shape standing torch column, maps to vanilla BaseTorchBlock.SHAPE
    private static readonly VoxelShape Shape = RegBlock.Column(4.0, 0.0, 10.0);

    private readonly string _name;

    public TorchBlock(string name) : this(name, FlameParticleForName(name)) { }

    public TorchBlock(string name, string flameParticleName)
    {
        _name = name;
        FlameParticleName = flameParticleName;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //FlameParticleName particle type path emitted by the flame, flame, soul_fire_flame or copper_fire_flame
    protected string FlameParticleName { get; }

    //GetFlameParticle the simple particle type emitted by this torch, maps to vanilla flameParticle
    public SimpleParticleType GetFlameParticle()
        => ParticleTypes.Find(Identifier.WithDefaultNamespace(FlameParticleName)) as SimpleParticleType
           ?? throw new InvalidOperationException($"Unknown flame particle type: {FlameParticleName}");

    //ParticlePath registry path of a flame particle type
    protected static string ParticlePath(SimpleParticleType particle)
        => (BuiltInRegistries.PARTICLE_TYPE.GetKey(particle)
            ?? throw new InvalidOperationException("Flame particle type is not registered")).Path;

    //CanonicalName recovers the vanilla registry path implied by the flame particle for decode
    private static string CanonicalName(string particlePath) => particlePath switch
    {
        "soul_fire_flame" => "soul_torch",
        "copper_fire_flame" => "copper_torch",
        _ => "torch",
    };

    //DestroySpeed torches break instantly, maps to vanilla instabreak
    public override float DestroySpeed => 0.0f;

    //HasCollision torches have no collision, maps to vanilla noCollision
    public override bool HasCollision => false;

    //CanOcclude noCollision also disables light occlusion, maps to vanilla noCollision
    public override bool CanOcclude => false;

    //PushReaction pistons destroy torches, maps to vanilla pushReaction(DESTROY)
    public override NacreCraft.Registry.Enums.PushReaction PushReaction
        => NacreCraft.Registry.Enums.PushReaction.destroy;

    //LightEmission normal torches emit 14, soul torches emit 10, maps to vanilla lightLevel
    public override int LightEmission => _name.Contains("soul", StringComparison.Ordinal) ? 10 : 14;

    //GetShape standing torch column, maps to vanilla BaseTorchBlock.getShape
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos,
        CollisionContext context) => Shape;

    //CanSurvive the center of the upward face of the block below must be sturdy, maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        var belowPos = pos.Offset(Direction.Down);
        return level.GetBlockState(belowPos) is { } belowState
            && belowState.Owner is BlockBehaviour behaviour
            && behaviour.IsFaceSturdy(EmptyBlockGetter.Instance, belowPos, belowState, Direction.Up,
                SupportType.Center);
    }

    //UpdateShape drops the torch when its support below disappears, maps to vanilla BaseTorchBlock.updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (directionToNeighbour == Direction.Down && !CanSurvive(level, pos, state))
            return Blocks.AIR.DefaultBlockState;
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //AnimateTick emits smoke and flame particles above the torch, maps to vanilla animateTick
    public override void AnimateTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        var position = new Vec3(pos.X + 0.5, pos.Y + 0.7, pos.Z + 0.5);
        if (ParticleTypes.Smoke is { } smoke)
            level.SendParticles(smoke.Options, position, 1);
        if (ParticleTypes.Find(Identifier.WithDefaultNamespace(FlameParticleName)) is SimpleParticleType flame)
            level.SendParticles(flame.Options, position, 1);
    }

    //FlameParticleForName maps the torch registry name to its vanilla flame particle path
    internal static string FlameParticleForName(string name)
    {
        if (name.Contains("soul", StringComparison.Ordinal)) return "soul_fire_flame";
        if (name.Contains("copper", StringComparison.Ordinal)) return "copper_fire_flame";
        return "flame";
    }
}

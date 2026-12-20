using NacreCraft.Codec;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;
using StateAxis = NacreCraft.Registry.Enums.Axis;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;

namespace NacreCraft.Game.World.Level.Block;

//InfestedRotatedPillarBlock infested pillar block, maps to vanilla net.minecraft.world.level.block.InfestedRotatedPillarBlock
//Used by infested deepslate; combines the silverfish spawning behavior with the axis property and rotation of a pillar
public class InfestedRotatedPillarBlock : InfestedBlock
{
    //AxisProperty pillar axis, maps to vanilla RotatedPillarBlock.AXIS
    public static readonly EnumProperty<StateAxis> AxisProperty = BlockStateProperties.AxisProperty;

    //BlockRefCodec resolves blocks by registry key, maps to BuiltInRegistries.BLOCK.byNameCodec
    private static readonly Codec<RegBlock> BlockRefCodec = BlockCodecs.BlockKeyCodec.ComapFlatMap(
        key => BuiltInRegistries.BLOCK.GetValue(key) is { } block
            ? DataResult<RegBlock>.Success(block)
            : DataResult<RegBlock>.Error(() => $"Unknown block: {key.Identifier}"),
        block => BuiltInRegistries.BLOCK.GetResourceKey(block)
            ?? ResourceKey<RegBlock>.Create(Registries.BLOCK, block.Id));

    //CODEC block type codec carrying the host block, maps to vanilla InfestedRotatedPillarBlock.CODEC
    public static readonly MapCodec<RegBlock> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<InfestedRotatedPillarBlock, RegBlock, BlockPropertiesUnit>(
            BlockRefCodec.FieldOf("host").ForGetter<InfestedRotatedPillarBlock, RegBlock>(b => b.GetHostBlock()),
            BlockCodecs.PropertiesField<InfestedRotatedPillarBlock>(),
            (host, _) => new InfestedRotatedPillarBlock("infested_rotated_pillar", host)));

    public InfestedRotatedPillarBlock(string name) : base(name) { }

    public InfestedRotatedPillarBlock(string name, string hostPath) : base(name, hostPath) { }

    public InfestedRotatedPillarBlock(string name, RegBlock hostBlock) : base(name, hostBlock) { }

    //Properties states follow axis in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["axis"] = AxisProperty,
    };

    //Default state runs along the Y axis, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState().SetValue(AxisProperty, StateAxis.y);

    //GetStateForPlacement picks the axis of the clicked face, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => DefaultBlockState.SetValue(AxisProperty, ToPropertyAxis(face.AxisValue));

    //Rotate swaps the X and Z axes on a quarter turn, maps to vanilla rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
        => RotatedPillarBlock.RotatePillar(state, rotation);

    //ToPropertyAxis converts a geometry axis into the enum member used by the axis property
    private static StateAxis ToPropertyAxis(Direction.Axis axis) => axis switch
    {
        Direction.Axis.X => StateAxis.x,
        Direction.Axis.Y => StateAxis.y,
        _ => StateAxis.z,
    };
}

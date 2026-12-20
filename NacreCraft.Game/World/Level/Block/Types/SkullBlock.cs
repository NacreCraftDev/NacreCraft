using NacreCraft.Codec;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;

namespace NacreCraft.Game.World.Level.Block;

//SkullBlock a skull or head sitting on top of a block, maps to vanilla net.minecraft.world.level.block.SkullBlock
//Rotation is a sixteen-way segment value; piglin heads have a wider outline than the other types
public class SkullBlock : AbstractSkullBlock
{
    //Types the skull kinds, maps to vanilla SkullBlock.Types; member names are the vanilla serialized names
    public enum Types
    {
        skeleton,
        wither_skeleton,
        player,
        zombie,
        creeper,
        piglin,
        dragon,
    }

    //TypeCodec skull kind codec by serialized name, maps to vanilla SkullBlock.Type.CODEC
    public static readonly Codec<Types> TypeCodec = new StringEnumCodec<Types>(
        (Types.skeleton, "skeleton"),
        (Types.wither_skeleton, "wither_skeleton"),
        (Types.player, "player"),
        (Types.zombie, "zombie"),
        (Types.creeper, "creeper"),
        (Types.piglin, "piglin"),
        (Types.dragon, "dragon"));

    //CODEC block definition codec, maps to vanilla SkullBlock.CODEC
    //Fields follow vanilla order: kind then properties
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<SkullBlock, Types, BlockPropertiesUnit>(
            TypeCodec.FieldOf("kind")
                .ForGetter<SkullBlock, Types>(block => block.GetType()),
            BlockCodecs.PropertiesField<SkullBlock>(),
            (type, _) => new SkullBlock(BlockPath(type, false), type)));

    //BlockPath vanilla registry path for a skull kind on the floor or wall
    internal static string BlockPath(Types type, bool wall) => (type, wall) switch
    {
        (Types.skeleton, false) => "skeleton_skull",
        (Types.skeleton, true) => "skeleton_wall_skull",
        (Types.wither_skeleton, false) => "wither_skeleton_skull",
        (Types.wither_skeleton, true) => "wither_skeleton_wall_skull",
        (Types.player, false) => "player_head",
        (Types.player, true) => "player_wall_head",
        (Types.zombie, false) => "zombie_head",
        (Types.zombie, true) => "zombie_wall_head",
        (Types.creeper, false) => "creeper_head",
        (Types.creeper, true) => "creeper_wall_head",
        (Types.piglin, false) => "piglin_head",
        (Types.piglin, true) => "piglin_wall_head",
        (Types.dragon, false) => "dragon_head",
        _ => "dragon_wall_head",
    };

    //RotationProperty sixteen-way rotation, maps to vanilla BlockStateProperties.ROTATION_16
    public static readonly IntegerProperty RotationProperty = new("rotation", 0, 15);

    private static readonly VoxelShape Shape = RegBlock.Column(8.0, 0.0, 8.0);
    private static readonly VoxelShape PiglinShape = RegBlock.Column(10.0, 0.0, 8.0);

    public SkullBlock(string name) : base(name) { }

    public SkullBlock(string name, Types type) : base(name, type) { }

    //TypeForName derives the skull type from a registry path, skeleton when no known prefix matches
    public static Types TypeForName(string name)
    {
        if (name.StartsWith("wither_skeleton", StringComparison.Ordinal)) return Types.wither_skeleton;
        if (name.StartsWith("player", StringComparison.Ordinal)) return Types.player;
        if (name.StartsWith("zombie", StringComparison.Ordinal)) return Types.zombie;
        if (name.StartsWith("creeper", StringComparison.Ordinal)) return Types.creeper;
        if (name.StartsWith("piglin", StringComparison.Ordinal)) return Types.piglin;
        if (name.StartsWith("dragon", StringComparison.Ordinal)) return Types.dragon;
        return Types.skeleton;
    }

    //Properties states follow powered|rotation in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["powered"] = PoweredProperty,
        ["rotation"] = RotationProperty,
    };

    //Default state is unpowered and has rotation 0, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState().SetValue(RotationProperty, 0);

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => GetType() == Types.piglin ? PiglinShape : Shape;

    //GetStateForPlacement records power and faces the head toward the player's rotation, maps to vanilla getStateForPlacement
    private BlockState GetPlacementState(ServerLevel level, BlockPos pos, Direction horizontalFacing)
    {
        var yaw = horizontalFacing.IsHorizontal ? Direction.GetYRot(horizontalFacing) : 0.0f;
        return BasePlacementState(level, pos)
            .SetValue(RotationProperty, RotationSegment.ConvertToSegment(yaw));
    }

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing) => GetPlacementState(level, pos, horizontalFacing);

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection) => GetPlacementState(level, pos, horizontalFacing);

    //Rotate turns the sixteen-way rotation, maps to vanilla rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(RotationProperty,
            StructureTransforms.RotateSteps(rotation, state.GetValue(RotationProperty), 16));

    //Mirror mirrors the sixteen-way rotation, maps to vanilla mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
        => state.SetValue(RotationProperty,
            StructureTransforms.MirrorSteps(mirror, state.GetValue(RotationProperty), 16));
}

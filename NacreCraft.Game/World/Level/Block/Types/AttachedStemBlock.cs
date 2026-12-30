using NacreCraft.Codec;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;
using StateDirection = NacreCraft.Registry.Enums.Direction;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;

namespace NacreCraft.Game.World.Level.Block;

//AttachedStemBlock attached pumpkin and melon stem, maps to vanilla net.minecraft.world.level.block.AttachedStemBlock
//Points toward the fruit in its facing direction; when the fruit disappears the stem reverts to an age seven stem
public class AttachedStemBlock : Blocks.VegetationBlock
{
    //FacingProperty horizontal direction from the stem to its fruit, maps to vanilla FACING
    public static readonly EnumProperty<StateDirection> FacingProperty = BlockStateProperties.HorizontalFacing;

    //CODEC block type codec carrying fruit, stem, seed and support tag references, maps to vanilla AttachedStemBlock.CODEC
    public static readonly MapCodec<RegBlock> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of5<AttachedStemBlock, ResourceKey<RegBlock>, ResourceKey<RegBlock>, ResourceKey<Item>,
            TagKey<RegBlock>, BlockPropertiesUnit>(
            BlockCodecs.BlockKeyCodec.FieldOf("fruit")
                .ForGetter<AttachedStemBlock, ResourceKey<RegBlock>>(b => b._fruitKey),
            BlockCodecs.BlockKeyCodec.FieldOf("stem")
                .ForGetter<AttachedStemBlock, ResourceKey<RegBlock>>(b => b._stemKey),
            BlockCodecs.ItemKeyCodec.FieldOf("seed")
                .ForGetter<AttachedStemBlock, ResourceKey<Item>>(b => b._seedKey),
            BlockCodecs.BlockTagCodec.FieldOf("support_blocks")
                .ForGetter<AttachedStemBlock, TagKey<RegBlock>>(b => b._supportTag),
            BlockCodecs.PropertiesField<AttachedStemBlock>(),
            (fruit, stem, seed, supportBlocks, _) =>
                new AttachedStemBlock("attached_stem", fruit, stem, seed, supportBlocks)));

    //ShapeByFacing thin arm from the stem toward the fruit, maps to vanilla SHAPES
    private static readonly Dictionary<Direction, VoxelShape> ShapeByFacing =
        Shapes.RotateHorizontal(NacreCraft.Registry.Block.BoxZ(4.0, 0.0, 10.0, 0.0, 10.0));

    private readonly string _name;
    private readonly string _fruitPath;
    private readonly string _stemPath;
    private readonly string _seedPath;
    private readonly ResourceKey<RegBlock> _fruitKey;
    private readonly ResourceKey<RegBlock> _stemKey;
    private readonly ResourceKey<Item> _seedKey;
    private readonly TagKey<RegBlock> _supportTag;

    public AttachedStemBlock(string name)
        : this(name, IsMelon(name) ? "melon" : "pumpkin",
            IsMelon(name) ? "melon_stem" : "pumpkin_stem",
            IsMelon(name) ? "melon_seeds" : "pumpkin_seeds", BlockTags.SupportsStemCrops)
    {
    }

    public AttachedStemBlock(string name, string fruitPath, string stemPath, string seedPath,
        TagKey<RegBlock> supportBlocks)
        : base(name)
    {
        _name = name;
        _fruitPath = fruitPath;
        _stemPath = stemPath;
        _seedPath = seedPath;
        _supportTag = supportBlocks;
        _fruitKey = ResourceKey<RegBlock>.Create(Registries.BLOCK, Identifier.WithDefaultNamespace(fruitPath));
        _stemKey = ResourceKey<RegBlock>.Create(Registries.BLOCK, Identifier.WithDefaultNamespace(stemPath));
        _seedKey = ResourceKey<Item>.Create(Registries.ITEM, Identifier.WithDefaultNamespace(seedPath));
    }

    public AttachedStemBlock(string name, ResourceKey<RegBlock> fruit, ResourceKey<RegBlock> stem,
        ResourceKey<Item> seed, TagKey<RegBlock> supportBlocks)
        : base(name)
    {
        _name = name;
        _fruitKey = fruit;
        _stemKey = stem;
        _seedKey = seed;
        _fruitPath = fruit.Identifier.Path;
        _stemPath = stem.Identifier.Path;
        _seedPath = seed.Identifier.Path;
        _supportTag = supportBlocks;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Properties states follow facing in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = FacingProperty,
    };

    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState().SetValue(FacingProperty, StateDirection.north);

    //Attached stems have no collision and are destroyed by pistons, maps to vanilla Properties
    public override bool HasCollision => false;

    public override NacreCraft.Registry.Enums.PushReaction PushReaction =>
        NacreCraft.Registry.Enums.PushReaction.destroy;

    //SupportTag maps to the stem support block tag passed at registration
    protected override TagKey<NacreCraft.Registry.Block> SupportTag => _supportTag;

    //MayPlaceOn attached stems sit on the same support tag as the stem, maps to vanilla mayPlaceOn
    protected override bool MayPlaceOn(IBlockReader level, BlockPos belowPos, BlockState belowState)
        => belowState.Is(_supportTag);

    //GetShape selects the arm shape pointing along the facing, maps to vanilla getShape
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => ShapeByFacing[state.GetValue(FacingProperty).ToPrimitive()];

    //IsFruit whether the state is the fruit block this stem grows, maps to neighbourState.is(this.fruit)
    private bool IsFruit(BlockState state)
    {
        var fruit = Blocks.GetBlock(_fruitPath);
        return !fruit.IsAir && ReferenceEquals(state.Owner, fruit);
    }

    //UpdateShape reverts to a mature stem when the fruit in front disappears, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (!IsFruit(neighbourState) && directionToNeighbour == state.GetValue(FacingProperty).ToPrimitive())
        {
            var stemState = Blocks.GetState(_stemPath);
            if (!stemState.IsAir) return stemState.TrySetValue(BlockStateProperties.Age7, 7);
        }
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //Rotate turns the facing with the structure rotation, maps to vanilla AttachedStemBlock.rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(FacingProperty,
            StructureTransforms.Rotate(rotation, state.GetValue(FacingProperty).ToPrimitive()).ToState());

    //Mirror mirrors the facing, maps to vanilla AttachedStemBlock.mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
        => Rotate(state, StructureTransforms.GetRotation(mirror, state.GetValue(FacingProperty).ToPrimitive()));

    //SeedPath the seed item registry path carried for clone item lookups
    public string SeedPath => _seedPath;

    //IsMelon whether the attached stem registry name belongs to the melon family
    private static bool IsMelon(string name) => name.Contains("melon", StringComparison.Ordinal);
}

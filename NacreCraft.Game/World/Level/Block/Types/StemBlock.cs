using NacreCraft.Codec;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//StemBlock pumpkin and melon stem, maps to vanilla net.minecraft.world.level.block.StemBlock
//Grows through age 0-7 on farmland; at full age random ticks and bone meal place the fruit on a suitable cell
//next to the stem and turn the stem into the attached stem facing the fruit
public class StemBlock : Blocks.VegetationBlock, BonemealableBlock
{
    //CODEC stem codec carrying fruit, attached stem, seed and support tags, maps to vanilla StemBlock.CODEC
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC =
        BlockCodecs.Wrap(RecordCodecBuilder.Of6<StemBlock,
            ResourceKey<RegBlock>, ResourceKey<RegBlock>, ResourceKey<NacreCraft.Registry.Item>,
            TagKey<RegBlock>, TagKey<RegBlock>, BlockPropertiesUnit>(
            BlockCodecs.BlockKeyCodec.FieldOf("fruit")
                .ForGetter((StemBlock block) => block.Fruit),
            BlockCodecs.BlockKeyCodec.FieldOf("attached_stem")
                .ForGetter((StemBlock block) => block.AttachedStem),
            BlockCodecs.ItemKeyCodec.FieldOf("seed")
                .ForGetter((StemBlock block) => block.Seed),
            BlockCodecs.BlockTagCodec.FieldOf("stem_support_blocks")
                .ForGetter((StemBlock block) => block.StemSupportBlocks),
            BlockCodecs.BlockTagCodec.FieldOf("fruit_support_blocks")
                .ForGetter((StemBlock block) => block.FruitSupportBlocks),
            BlockCodecs.PropertiesField<StemBlock>(),
            (fruit, attachedStem, seed, stemSupportBlocks, fruitSupportBlocks, _) =>
                new StemBlock("stem", fruit, attachedStem, seed, stemSupportBlocks, fruitSupportBlocks)));

    //MaxAge full maturity age, maps to vanilla MAX_AGE
    public const int MaxAge = 7;

    //AgeProperty stem age 0-7, maps to vanilla AGE (BlockStateProperties.AGE_7)
    public static readonly IntegerProperty AgeProperty = BlockStateProperties.Age7;

    //ShapeTable stem height grows two pixels per age level, maps to vanilla SHAPES
    private static readonly VoxelShape[] ShapeTable =
        NacreCraft.Registry.Block.Boxes(7, age => NacreCraft.Registry.Block.Column(2.0, 0.0, 2 + (age * 2)));

    //HorizontalDirections the four horizontal directions in Direction.Plane.HORIZONTAL iteration order
    private static readonly Direction[] HorizontalDirections =
        { Direction.North, Direction.South, Direction.West, Direction.East };

    private readonly string _name;
    private readonly string _fruitPath;
    private readonly string _attachedStemPath;
    private readonly string _seedPath;
    private readonly TagKey<NacreCraft.Registry.Block> _stemSupportTag;
    private readonly TagKey<NacreCraft.Registry.Block> _fruitSupportTag;
    private readonly ResourceKey<RegBlock> _fruitKey;
    private readonly ResourceKey<RegBlock> _attachedStemKey;
    private readonly ResourceKey<NacreCraft.Registry.Item> _seedKey;

    public StemBlock(string name)
        : this(name, IsMelon(name) ? "melon" : "pumpkin", IsMelon(name) ? "attached_melon_stem" : "attached_pumpkin_stem",
            IsMelon(name) ? "melon_seeds" : "pumpkin_seeds", BlockTags.SupportsStemCrops, BlockTags.SupportsStemFruit)
    {
    }

    public StemBlock(string name, string fruitPath, string attachedStemPath, string seedPath,
        TagKey<NacreCraft.Registry.Block> stemSupportBlocks, TagKey<NacreCraft.Registry.Block> fruitSupportBlocks)
        : base(name)
    {
        _name = name;
        _fruitPath = fruitPath;
        _attachedStemPath = attachedStemPath;
        _seedPath = seedPath;
        _stemSupportTag = stemSupportBlocks;
        _fruitSupportTag = fruitSupportBlocks;
        _fruitKey = ResourceKey<RegBlock>.Create(Registries.BLOCK, Identifier.WithDefaultNamespace(fruitPath));
        _attachedStemKey = ResourceKey<RegBlock>.Create(Registries.BLOCK,
            Identifier.WithDefaultNamespace(attachedStemPath));
        _seedKey = ResourceKey<NacreCraft.Registry.Item>.Create(Registries.ITEM,
            Identifier.WithDefaultNamespace(seedPath));
    }

    //StemBlock key-based constructor used by codec decoding, preserving custom namespaces and exact field values
    public StemBlock(string name, ResourceKey<RegBlock> fruit, ResourceKey<RegBlock> attachedStem,
        ResourceKey<NacreCraft.Registry.Item> seed, TagKey<NacreCraft.Registry.Block> stemSupportBlocks,
        TagKey<NacreCraft.Registry.Block> fruitSupportBlocks)
        : base(name)
    {
        _name = name;
        _fruitPath = fruit.Identifier.Path;
        _attachedStemPath = attachedStem.Identifier.Path;
        _seedPath = seed.Identifier.Path;
        _stemSupportTag = stemSupportBlocks;
        _fruitSupportTag = fruitSupportBlocks;
        _fruitKey = fruit;
        _attachedStemKey = attachedStem;
        _seedKey = seed;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Fruit fruit block key, maps to vanilla fruit field
    public ResourceKey<RegBlock> Fruit => _fruitKey;

    //AttachedStem attached stem block key, maps to vanilla attachedStem field
    public ResourceKey<RegBlock> AttachedStem => _attachedStemKey;

    //Seed seed item key, maps to vanilla seed field
    public ResourceKey<NacreCraft.Registry.Item> Seed => _seedKey;

    //StemSupportBlocks tag blocks the stem can be placed on, maps to vanilla stemSupportBlocks field
    public TagKey<RegBlock> StemSupportBlocks => _stemSupportTag;

    //FruitSupportBlocks tag blocks the fruit can grow on, maps to vanilla fruitSupportBlocks field
    public TagKey<RegBlock> FruitSupportBlocks => _fruitSupportTag;

    //Properties states follow age in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["age"] = AgeProperty,
    };

    protected override BlockState CreateDefaultState() => base.CreateDefaultState().SetValue(AgeProperty, 0);

    //Stems have no collision, take part in random ticks and are destroyed by pistons, maps to vanilla Properties
    public override bool HasCollision => false;

    public override bool RandomTicks => true;

    public override NacreCraft.Registry.Enums.PushReaction PushReaction =>
        NacreCraft.Registry.Enums.PushReaction.destroy;

    //Shape follows the age through the eight-step height table, maps to vanilla getShape
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => ShapeTable[state.GetValue(AgeProperty)];

    //SupportTag maps to the stem support block tag passed at registration
    protected override TagKey<NacreCraft.Registry.Block> SupportTag => _stemSupportTag;

    //MayPlaceOn stems only sit on the stem support tag, maps to vanilla mayPlaceOn
    protected override bool MayPlaceOn(IBlockReader level, BlockPos belowPos, BlockState belowState)
        => belowState.Is(_stemSupportTag);

    //RandomTick advances the age under sufficient light or grows the fruit at full age, maps to vanilla randomTick
    public override void RandomTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (level.GetMaxLocalRawBrightness(pos) < 9) return;
        var growthSpeed = CropGrowth.GetGrowthSpeed(this, level, pos);
        if (random.NextInt((int)(25.0f / growthSpeed) + 1) != 0) return;
        var age = state.GetValue(AgeProperty);
        if (age < MaxAge)
        {
            level.SetBlock(pos, state.SetValue(AgeProperty, age + 1), BlockUpdateFlags.Clients);
            return;
        }
        var direction = HorizontalDirections[random.NextInt(HorizontalDirections.Length)];
        var relativePos = pos.Offset(direction);
        if (level.GetBlockState(relativePos) is not { IsAir: true }) return;
        if (level.GetBlockState(relativePos.Offset(Direction.Down)) is not { } below
            || !below.Is(_fruitSupportTag)) return;
        var fruitState = Blocks.GetState(_fruitPath);
        var attachedState = Blocks.GetState(_attachedStemPath);
        if (fruitState.IsAir || attachedState.IsAir) return;
        level.SetBlock(relativePos, fruitState, BlockUpdateFlags.All);
        level.SetBlock(pos, attachedState.SetValue(BlockStateProperties.HorizontalFacing, direction.ToState()),
            BlockUpdateFlags.All);
    }

    //IsValidBonemealTarget bone meal progresses the stem until age seven, maps to vanilla isValidBonemealTarget
    public bool IsValidBonemealTarget(ServerLevel level, BlockPos pos, BlockState state)
        => state.GetValue(AgeProperty) != MaxAge;

    //IsBonemealSuccess bone meal always succeeds when the target is valid, maps to vanilla isBonemealSuccess
    public bool IsBonemealSuccess(ServerLevel level, RandomSource random, BlockPos pos, BlockState state) => true;

    //PerformBonemeal advances two to five ages and retries fruit placement at full maturity, maps to vanilla performBonemeal
    public void PerformBonemeal(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
    {
        var age = Math.Min(MaxAge, state.GetValue(AgeProperty) + random.NextIntBetweenInclusive(2, 5));
        var newState = state.SetValue(AgeProperty, age);
        level.SetBlock(pos, newState, BlockUpdateFlags.Clients);
        if (age == MaxAge) RandomTick(level, pos, newState, random);
    }

    //IsMelon whether the stem registry name belongs to the melon family
    private static bool IsMelon(string name) => name.Contains("melon", StringComparison.Ordinal);

    //SeedPath the seed item registry path carried for clone item lookups
    public string SeedPath => _seedPath;
}

//CropGrowth shared crop growth helpers, maps to vanilla net.minecraft.world.level.block.CropBlock growth and light helpers
//Farmland moisture around the crop boosts growth speed and adjacent same-type crops halve it
internal static class CropGrowth
{
    //GrowsCrops blocks that boost crop growth through moisture, maps to vanilla BlockTags.GROWS_CROPS
    private static readonly TagKey<NacreCraft.Registry.Block> GrowsCrops =
        TagKey<NacreCraft.Registry.Block>.Create(Registries.BLOCK,
            Identifier.WithDefaultNamespace("grows_crops"));

    //MoistureProperty farmland moisture 0-7, mapped by name and type to the farmland block property
    private static readonly IntegerProperty MoistureProperty = new("moisture", 0, 7);

    //GetGrowthSpeed farmland moisture and adjacent same-crop penalty factor, maps to vanilla CropBlock.getGrowthSpeed
    public static float GetGrowthSpeed(NacreCraft.Registry.Block type, ServerLevel level, BlockPos pos)
    {
        var speed = 1.0f;
        var below = pos.Offset(Direction.Down);
        for (var xx = -1; xx <= 1; xx++)
        {
            for (var zz = -1; zz <= 1; zz++)
            {
                var blockSpeed = 0.0f;
                if (level.GetBlockState(below.Offset(xx, 0, zz)) is { } blockState && blockState.Is(GrowsCrops))
                {
                    blockSpeed = 1.0f;
                    if (blockState.GetValueOrElse(MoistureProperty, 0) > 0) blockSpeed = 3.0f;
                }
                if (xx != 0 || zz != 0) blockSpeed /= 4.0f;
                speed += blockSpeed;
            }
        }
        var north = pos.Offset(Direction.North);
        var south = pos.Offset(Direction.South);
        var west = pos.Offset(Direction.West);
        var east = pos.Offset(Direction.East);
        var horizontal = IsSameCrop(level, west, type) || IsSameCrop(level, east, type);
        var vertical = IsSameCrop(level, north, type) || IsSameCrop(level, south, type);
        if (horizontal && vertical)
        {
            speed /= 2.0f;
        }
        else
        {
            var diagonal = IsSameCrop(level, pos.Offset(-1, 0, -1), type)
                           || IsSameCrop(level, pos.Offset(1, 0, -1), type)
                           || IsSameCrop(level, pos.Offset(1, 0, 1), type)
                           || IsSameCrop(level, pos.Offset(-1, 0, 1), type);
            if (diagonal) speed /= 2.0f;
        }
        return speed;
    }

    //HasSufficientLight whether raw brightness reaches the crop minimum of eight, maps to vanilla CropBlock.hasSufficientLight
    public static bool HasSufficientLight(IBlockReader level, BlockPos pos)
        => level.GetMaxLocalRawBrightness(pos) >= 8;

    //IsSameCrop whether the block at the position is the same crop type, maps to blockState.is(type)
    private static bool IsSameCrop(ServerLevel level, BlockPos pos, NacreCraft.Registry.Block type)
        => level.GetBlockState(pos) is { } state && ReferenceEquals(state.Owner, type);
}

using System.Reflection;
using NacreCraft.Codec;
using NacreCraft.Registry;
using NacreCraft.Registry.Codec;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//BlockTypes block type codec registry bridge, maps to vanilla net.minecraft.world.level.block.BlockTypes
//CODEC dispatches block values through BuiltInRegistries.BLOCK_TYPE by the type field, and Bootstrap fills all vanilla block type codecs in registration order
public static class BlockTypes
{
    //CODEC block definition codec, maps to vanilla BlockTypes.CODEC
    //The encoded form is a map carrying type plus the block class codec fields, including the empty properties map
    public static readonly MapCodec<RegBlock> CODEC = new BlockTypeDispatchCodec();

    //GenericBlockCodec codec registered under the "block" type for stock Block instances and NC placeholder blocks, maps to vanilla Block.CODEC
    private static readonly MapCodec<RegBlock> GenericBlockCodec = BuildGenericCodec();

    //Catalog codecs built once from the static CODEC fields of custom block classes and the simple codecs of stock block classes
    private static readonly Dictionary<string, MapCodec<RegBlock>> CodecByTypeId = new(StringComparer.Ordinal);
    private static readonly Dictionary<Type, MapCodec<RegBlock>> CodecByBlockType = new();
    private static readonly Dictionary<string, Type> BlockClassByName = BuildBlockClassLookup();

    static BlockTypes() => BuildCatalog();

    //GenericCodec codec for the stock block type, exposed for block classes without a dedicated codec
    public static MapCodec<RegBlock> GenericCodec => GenericBlockCodec;

    //CodecFor gets the codec registered for a block instance's class, walking base classes for NC helper subclasses
    //Falls back to the generic block codec when no type-specific codec exists, matching vanilla classes inheriting Block.codec
    public static MapCodec<RegBlock> CodecFor(BlockBehaviour block)
    {
        for (var type = block.GetType(); type is not null && type != typeof(BlockBehaviour); type = type.BaseType)
        {
            if (CodecByBlockType.TryGetValue(type, out var codec)) return codec;
        }
        return GenericBlockCodec;
    }

    //Bootstrap registers every vanilla block type codec in vanilla BlockTypes.bootstrap order, idempotent per registry
    public static MapCodec<RegBlock> Bootstrap(Registry<MapCodec<RegBlock>> registry)
    {
        var last = GenericBlockCodec;
        foreach (var (typeId, _, _) in BlockTypeCatalogData.Entries)
        {
            if (!CodecByTypeId.TryGetValue(typeId, out var codec))
                throw new InvalidOperationException($"Block type codec was not built: {typeId}");
            if (!registry.ContainsKey(Identifier.WithDefaultNamespace(typeId)))
                Registry<MapCodec<RegBlock>>.Register(registry, typeId, codec);
            last = codec;
        }
        return last;
    }

    //GetTypeId returns the registry type id of a block's codec, used by the dispatch encoder
    public static Identifier? GetTypeId(RegBlock block)
    {
        var codec = block is BlockBehaviour behaviour ? behaviour.Codec() : GenericBlockCodec;
        return BuiltInRegistries.BLOCK_TYPE.GetKey(codec);
    }

    //BuildCatalog resolves each catalog class and assigns its simple or custom codec
    private static void BuildCatalog()
    {
        CodecByTypeId["block"] = GenericBlockCodec;
        foreach (var (typeId, className, custom) in BlockTypeCatalogData.Entries)
        {
            if (typeId == "block") continue;
            if (!BlockClassByName.TryGetValue(className, out var blockType))
                throw new InvalidOperationException($"Block class for type {typeId} was not found: {className}");
            MapCodec<RegBlock> codec;
            if (custom)
            {
                var field = blockType.GetField("CODEC",
                    BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
                if (field is null || field.FieldType != typeof(MapCodec<RegBlock>))
                    throw new InvalidOperationException(
                        $"Block class {blockType.FullName} must declare public static readonly MapCodec<Block> CODEC");
                codec = (MapCodec<RegBlock>?)field.GetValue(null)
                    ?? throw new InvalidOperationException($"Block class {blockType.FullName} has a null CODEC");
            }
            else
            {
                codec = new SimpleBlockTypeCodec(blockType, typeId);
            }
            CodecByTypeId[typeId] = codec;
            CodecByBlockType[blockType] = codec;
        }
    }

    //BuildGenericCodec builds the vanilla Block.CODEC equivalent carrying only the empty properties map
    private static MapCodec<RegBlock> BuildGenericCodec()
        => RecordCodecBuilder.Of1<RegBlock, BlockPropertiesUnit>(
            BlockCodecs.PropertiesField<RegBlock>(),
            _ => new Blocks.GenericBlock("block"));

    //BuildBlockClassLookup maps NC block class simple names to their Type, including nested Blocks classes
    private static Dictionary<string, Type> BuildBlockClassLookup()
    {
        var lookup = new Dictionary<string, Type>(StringComparer.Ordinal);
        foreach (var type in typeof(BlockBehaviour).Assembly.GetTypes())
        {
            if (type.Namespace != typeof(BlockBehaviour).Namespace) continue;
            if (!typeof(BlockBehaviour).IsAssignableFrom(type)) continue;
            lookup.TryAdd(type.Name, type);
        }
        return lookup;
    }
}

//BlockTypeDispatchCodec dispatch by the type field through BuiltInRegistries.BLOCK_TYPE, maps to vanilla BlockTypes.CODEC
internal sealed class BlockTypeDispatchCodec : AbstractMapCodec<RegBlock>
{
    public override DataResult<RegBlock> Decode<U>(DynamicOps<U> ops, MapLike<U> input)
    {
        var typeTag = input.Get("type");
        if (!typeTag.IsPresent)
            return DataResult<RegBlock>.Error(() => "Block definition is missing the type field");
        var typeIdResult = IdentifierCodec.Instance.Parse(ops, typeTag.Get());
        if (!typeIdResult.Result().IsPresent)
            return DataResult<RegBlock>.Error(() => "Block definition type must be an identifier");
        var typeId = typeIdResult.GetOrThrow();
        if (BuiltInRegistries.BLOCK_TYPE.GetValue(typeId) is not { } codec)
            return DataResult<RegBlock>.Error(() => $"Unknown block type: {typeId}");
        return codec.Decode(ops, input);
    }

    public override RecordBuilder<U> EncodeTo<U>(DynamicOps<U> ops, RegBlock value, RecordBuilder<U> builder)
    {
        var codec = value is BlockBehaviour behaviour ? behaviour.Codec() : BlockTypes.GenericCodec;
        var typeId = BuiltInRegistries.BLOCK_TYPE.GetKey(codec)
            ?? throw new InvalidOperationException($"Block codec is not registered: {codec}");
        codec.EncodeTo(ops, value, builder);
        builder.Add("type", ops.CreateString(typeId.ToString()));
        return builder;
    }
}

//SimpleBlockTypeCodec codec for block classes that only carry the empty properties map, maps to vanilla BlockBehaviour.simpleCodec
internal sealed class SimpleBlockTypeCodec : AbstractMapCodec<RegBlock>
{
    private readonly MapCodec<RegBlock> _inner;

    public SimpleBlockTypeCodec(Type blockType, string typeId)
    {
        _inner = RecordCodecBuilder.Of1<RegBlock, BlockPropertiesUnit>(
            BlockCodecs.PropertiesField<RegBlock>(),
            _ => CreateBlock(blockType, typeId));
    }

    public override DataResult<RegBlock> Decode<U>(DynamicOps<U> ops, MapLike<U> input)
        => _inner.Decode(ops, input);

    public override RecordBuilder<U> EncodeTo<U>(DynamicOps<U> ops, RegBlock value, RecordBuilder<U> builder)
        => _inner.EncodeTo(ops, value, builder);

    //CreateBlock constructs a stock NC block class through its public string or parameterless constructor
    private static RegBlock CreateBlock(Type blockType, string typeId)
    {
        //CropBlock is abstract in NC; vanilla "crop" is the generic crop type shared by wheat and friends, so use the wheat subclass
        if (blockType == typeof(Blocks.CropBlock)) return new Blocks.WheatBlock("wheat");
        if (blockType.IsAbstract)
            throw new InvalidOperationException($"Block type {typeId} maps to abstract class {blockType.FullName}");
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var stringCtor = blockType.GetConstructor(flags, null, new[] { typeof(string) }, null);
        if (stringCtor is not null)
            return (RegBlock)stringCtor.Invoke(new object[] { typeId });
        var defaultCtor = blockType.GetConstructor(flags, null, Type.EmptyTypes, null);
        if (defaultCtor is not null)
            return (RegBlock)defaultCtor.Invoke(null);
        throw new InvalidOperationException(
            $"Block type {typeId} class {blockType.FullName} has no usable constructor for codec decoding");
    }
}

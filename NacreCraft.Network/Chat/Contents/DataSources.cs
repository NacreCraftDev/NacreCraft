using NacreCraft.Codec;
using NacreCraft.Registry;
using NacreCraft.Registry.Codec;

namespace NacreCraft.Network.Chat.Contents;

//DataSource a source supplying compound tags to NBT text components, maps to vanilla net.minecraft.network.chat.contents.data.DataSource
//The Network layer stores the parsed selector/coordinates/storage id; command context execution happens in the Game layer
public interface DataSource
{
    //TypeName discriminator name used by the legacy matcher, maps to the vanilla id mapper keys
    string TypeName { get; }
}

//EntityDataSource entity selector data source, maps to vanilla EntityDataSource
public sealed record EntityDataSource(string Selector) : DataSource
{
    public string TypeName => "entity";
}

//BlockDataSource block position data source, maps to vanilla BlockDataSource
public sealed record BlockDataSource(string Coordinates) : DataSource
{
    public string TypeName => "block";
}

//StorageDataSource command storage data source, maps to vanilla StorageDataSource
public sealed record StorageDataSource(Identifier Id) : DataSource
{
    public string TypeName => "storage";

    public override string ToString() => $"storage={Id}";
}

//DataSources codec and registry of NBT content data sources, maps to vanilla DataSources
public static class DataSources
{
    //CODEC legacy matcher accepting compressed source maps or an explicit source discriminator
    public static readonly MapCodec<DataSource> CODEC = new DataSourceMapCodec();

    private sealed class DataSourceMapCodec : AbstractMapCodec<DataSource>
    {
        private const string TypeField = "source";

        public override DataResult<DataSource> Decode<U>(DynamicOps<U> ops, MapLike<U> input)
        {
            //Explicit form: {"source":"entity","entity":"@p"} or compressed form: {"entity":"@p"}
            if (input.Get(TypeField).IsPresent)
            {
                var typeResult = input.Get(TypeField);
                var typeText = ops.GetStringValue(typeResult.Get());
                if (!typeText.Result().IsPresent)
                    return DataResult<DataSource>.Error(() => "Data source type must be a string");
                return DecodeTyped(ops, input, typeText.GetOrThrow());
            }
            if (input.Get("entity").IsPresent) return DecodeTyped(ops, input, "entity");
            if (input.Get("block").IsPresent) return DecodeTyped(ops, input, "block");
            if (input.Get("storage").IsPresent) return DecodeTyped(ops, input, "storage");
            return DataResult<DataSource>.Error(() => "No matching data source codec found");
        }

        private static DataResult<DataSource> DecodeTyped<U>(DynamicOps<U> ops, MapLike<U> input, string type)
        {
            switch (type)
            {
                case "entity":
                {
                    var value = input.Get("entity");
                    if (!value.IsPresent) return DataResult<DataSource>.Error(() => "Missing entity selector");
                    var text = ops.GetStringValue(value.Get());
                    return text.Result().IsPresent
                        ? DataResult<DataSource>.Success(new EntityDataSource(text.GetOrThrow()))
                        : DataResult<DataSource>.Error(() => "Entity selector must be a string");
                }
                case "block":
                {
                    var value = input.Get("block");
                    if (!value.IsPresent) return DataResult<DataSource>.Error(() => "Missing block coordinates");
                    var text = ops.GetStringValue(value.Get());
                    return text.Result().IsPresent
                        ? DataResult<DataSource>.Success(new BlockDataSource(text.GetOrThrow()))
                        : DataResult<DataSource>.Error(() => "Block coordinates must be a string");
                }
                case "storage":
                {
                    var value = input.Get("storage");
                    if (!value.IsPresent) return DataResult<DataSource>.Error(() => "Missing storage id");
                    var parsed = IdentifierCodec.Instance.Parse(ops, value.Get());
                    return parsed.Result().IsPresent
                        ? DataResult<DataSource>.Success(new StorageDataSource(parsed.GetOrThrow()))
                        : DataResult<DataSource>.Error(() => "Storage id must be an identifier");
                }
                default:
                    return DataResult<DataSource>.Error(() => $"Unknown data source type {type}");
            }
        }

        public override RecordBuilder<U> EncodeTo<U>(DynamicOps<U> ops, DataSource value, RecordBuilder<U> builder)
        {
            //Compressed form, matching the fuzzy encoder of the vanilla legacy matcher
            switch (value)
            {
                case EntityDataSource entity:
                    builder.Add("entity", ops.CreateString(entity.Selector));
                    break;
                case BlockDataSource block:
                    builder.Add("block", ops.CreateString(block.Coordinates));
                    break;
                case StorageDataSource storage:
                    builder.Add("storage", IdentifierCodec.Instance.EncodeStart(ops, storage.Id).GetOrThrow());
                    break;
                default:
                    throw new InvalidOperationException($"Unsupported data source type {value.GetType().Name}");
            }
            return builder;
        }
    }
}

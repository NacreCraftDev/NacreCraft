using NacreCraft.Codec;

namespace NacreCraft.Registry;

//DelegatingOps a DynamicOps wrapper forwarding every operation to a delegate, maps to vanilla net.minecraft.resources.DelegatingOps
public class DelegatingOps<T> : DynamicOps<T>
{
    protected DynamicOps<T> DelegateOps { get; }

    public DelegatingOps(DynamicOps<T> delegateOps) => DelegateOps = delegateOps;

    public virtual T Empty() => DelegateOps.Empty();
    public virtual T EmptyList() => DelegateOps.EmptyList();
    public virtual T EmptyMap() => DelegateOps.EmptyMap();
    public virtual T CreateByte(byte value) => DelegateOps.CreateByte(value);
    public virtual T CreateShort(short value) => DelegateOps.CreateShort(value);
    public virtual T CreateInt(int value) => DelegateOps.CreateInt(value);
    public virtual T CreateLong(long value) => DelegateOps.CreateLong(value);
    public virtual T CreateFloat(float value) => DelegateOps.CreateFloat(value);
    public virtual T CreateDouble(double value) => DelegateOps.CreateDouble(value);
    public virtual T CreateBoolean(bool value) => DelegateOps.CreateBoolean(value);
    public virtual T CreateNumeric(double value) => DelegateOps.CreateNumeric(value);
    public virtual T CreateString(string value) => DelegateOps.CreateString(value);
    public virtual T CreateList(IEnumerable<T> stream) => DelegateOps.CreateList(stream);
    public virtual T CreateMap(IEnumerable<Pair<T, T>> map) => DelegateOps.CreateMap(map);
    public virtual DataResult<double> GetNumberValue(T input) => DelegateOps.GetNumberValue(input);
    public virtual DataResult<long> GetLongValue(T input) => DelegateOps.GetLongValue(input);
    public virtual DataResult<string> GetStringValue(T input) => DelegateOps.GetStringValue(input);
    public virtual DataResult<bool> GetBooleanValue(T input) => DelegateOps.GetBooleanValue(input);
    public virtual DataResult<T> MergeToList(T list, T value) => DelegateOps.MergeToList(list, value);
    public virtual DataResult<T> MergeToList(T list, IReadOnlyList<T> values) => DelegateOps.MergeToList(list, values);
    public virtual DataResult<T> MergeToMap(T map, T key, T value) => DelegateOps.MergeToMap(map, key, value);
    public virtual DataResult<T> MergeToMap(T map, MapLike<T> values) => DelegateOps.MergeToMap(map, values);
    public virtual DataResult<T> MergeToMap(T map, IReadOnlyDictionary<T, T> values) => DelegateOps.MergeToMap(map, values);
    public virtual DataResult<MapLike<T>> GetMap(T input) => DelegateOps.GetMap(input);
    public virtual DataResult<IEnumerable<Pair<T, T>>> GetMapValues(T input) => DelegateOps.GetMapValues(input);
    public virtual DataResult<IEnumerable<T>> GetStream(T input) => DelegateOps.GetStream(input);
    public virtual T Remove(T input, string key) => DelegateOps.Remove(input, key);
    public virtual U ConvertTo<U>(DynamicOps<U> ops, T input) => DelegateOps.ConvertTo(ops, input);
    public virtual RecordBuilder<T> MapBuilder() => DelegateOps.MapBuilder();
}

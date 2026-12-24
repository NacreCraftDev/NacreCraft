using NacreCraft.Nbt;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Maps;

//MapIndex persists the last allocated map id, maps to vanilla net.minecraft.world.level.saveddata.maps.MapIndex
public sealed class MapIndex : SavedData
{
    private const string MapTag = "map";

    public static readonly SavedDataType<MapIndex> Type = new MapIndexDataType();

    private int _lastMapId;

    public MapIndex() : this(-1) { }

    public MapIndex(int lastMapId) => _lastMapId = lastMapId;

    public override string Id => "minecraft:maps/last_id";

    public int LastMapId => _lastMapId;

    //GetNextMapId allocates and marks dirty, maps to vanilla getNextMapId
    public MapId GetNextMapId()
    {
        _lastMapId++;
        SetDirty();
        return new MapId(_lastMapId);
    }

    public override CompoundTag Save(CompoundTag tag)
    {
        tag.PutInt(MapTag, _lastMapId);
        return tag;
    }

    private sealed class MapIndexDataType : SavedDataType<MapIndex>
    {
        public string Id => "minecraft:maps/last_id";

        public MapIndex Create(CompoundTag tag, RegistryAccess registryAccess)
            => new(tag.GetIntOr(MapTag, -1));
    }
}

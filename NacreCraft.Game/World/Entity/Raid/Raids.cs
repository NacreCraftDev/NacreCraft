using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity.Monster;
using NacreCraft.Game.World.Level;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util;
using System.Runtime.CompilerServices;

namespace NacreCraft.Game.World.Entity.Raid;

//Raids per-level raid saved data, maps to vanilla net.minecraft.world.entity.raid.Raids
//NC attaches one in-memory instance per ServerLevel through a conditional weak table; the NBT save/load shape is preserved
public class Raids : SavedData
{
    private const string RaidFileId = "raids";

    public static readonly SavedDataType<Raids> Type = new RaidsDataType();

    private static readonly ConditionalWeakTable<ServerLevel, Raids> LevelTable = new();

    //PlayerProvider lets the server layer supply online players for boss bar tracking without Storage depending on ServerPlayer
    public static Func<ServerLevel, IEnumerable<ServerPlayer>>? PlayerProvider { get; set; }

    private readonly Dictionary<int, Raid> _raidMap = new();
    private int _nextId = 1;
    private int _tick;

    public Raids()
    {
        SetDirty();
    }

    public override string Id => RaidFileId;

    public static Raids Get(ServerLevel level) => LevelTable.GetValue(level, static _ => new Raids());

    public static void Set(ServerLevel level, Raids raids)
    {
        LevelTable.Remove(level);
        LevelTable.Add(level, raids);
    }

    public static void TickLevel(ServerLevel level) => Get(level).Tick(level);

    public static Raid? GetRaidAt(ServerLevel level, BlockPos pos)
        => Get(level).GetNearbyRaid(pos, Raid.ValidRaidRadiusSqr);

    public static Raid? GetNearbyRaid(ServerLevel level, BlockPos pos, int maxDistSqr)
        => Get(level).GetNearbyRaid(pos, maxDistSqr);

    public Raid? Get(int raidId) => _raidMap.TryGetValue(raidId, out var raid) ? raid : null;

    public int? GetId(Raid raid)
    {
        foreach (var (id, value) in _raidMap)
            if (ReferenceEquals(value, raid))
                return id;
        return null;
    }

    public void Tick(ServerLevel level)
    {
        _tick++;
        foreach (var raidId in _raidMap.Keys.ToList())
        {
            var raid = _raidMap[raidId];
            if (level.GameRules is { } rules && !rules.GetBool(GameRules.Raids)) raid.Stop();
            if (raid.IsStopped())
            {
                _raidMap.Remove(raidId);
                SetDirty();
            }
            else
            {
                raid.Tick(level);
            }
        }
        if (_tick % 200 == 0) SetDirty();
    }

    public static bool CanJoinRaid(Raider raider)
        => raider.IsAlive() && raider.CanJoinRaid() && raider.GetNoActionTime() <= Raid.MaxNoActionTime;

    public Raid? CreateOrExtendRaid(ServerPlayer player, BlockPos raidPosition)
    {
        if (player.IsSpectator()) return null;
        var level = player.Level;
        if (level.GameRules is { } rules && !rules.GetBool(GameRules.Raids)) return null;
        var difficulty = Difficulty.ByName(level.DifficultyName) ?? Difficulty.Normal;
        if (ReferenceEquals(difficulty, Difficulty.Peaceful)) return null;

        var raidCenterPos = raidPosition;
        var pois = level.PoiManagerOrNull?.FindAll(IsVillagePoi, raidPosition, 64);
        if (pois is { Count: > 0 })
        {
            double sumX = 0, sumY = 0, sumZ = 0;
            foreach (var poi in pois)
            {
                sumX += poi.Pos.X;
                sumY += poi.Pos.Y;
                sumZ += poi.Pos.Z;
            }
            raidCenterPos = new BlockPos(Mth.Floor(sumX / pois.Count), Mth.Floor(sumY / pois.Count),
                Mth.Floor(sumZ / pois.Count));
        }

        var raid = GetRaidAt(level, raidCenterPos) ?? new Raid(raidCenterPos, difficulty);
        if (!raid.IsStarted() && !_raidMap.Values.Any(existing => ReferenceEquals(existing, raid)))
            _raidMap[GetUniqueId()] = raid;
        if (!raid.IsStarted() || raid.GetRaidOmenLevel() < raid.GetMaxRaidOmenLevel())
            raid.AbsorbRaidOmen(player);
        SetDirty();
        return raid;
    }

    private int GetUniqueId()
    {
        var id = _nextId + 1;
        _nextId = id;
        return id;
    }

    public Raid? GetNearbyRaid(BlockPos pos, int maxDistSqr)
    {
        Raid? closest = null;
        var closestDistanceSqr = (double)maxDistSqr;
        foreach (var raid in _raidMap.Values)
        {
            var center = raid.GetCenter();
            var dx = center.X - pos.X;
            var dy = center.Y - pos.Y;
            var dz = center.Z - pos.Z;
            var distance = (double)dx * dx + (double)dy * dy + (double)dz * dz;
            if (!raid.IsActive() || distance >= closestDistanceSqr) continue;
            closest = raid;
            closestDistanceSqr = distance;
        }
        return closest;
    }

    public List<BlockPos> GetRaidCentersInChunk(ChunkPos chunkPos)
    {
        var result = new List<BlockPos>();
        foreach (var raid in _raidMap.Values)
        {
            var center = raid.GetCenter();
            if (center.X >> 4 == chunkPos.X && center.Z >> 4 == chunkPos.Z) result.Add(center);
        }
        return result;
    }

    public static Raids Load(CompoundTag tag)
    {
        var raids = new Raids();
        if (tag.GetList("raids") is { } raidList)
        {
            foreach (var entry in raidList)
                if (entry is CompoundTag raidTag)
                {
                    var id = raidTag.GetIntOr("id", 0);
                    raids._raidMap[id] = Raid.Load(raidTag);
                }
        }
        raids._nextId = tag.GetIntOr("next_id", 1);
        raids._tick = tag.GetIntOr("tick", 0);
        raids.SetDirty();
        return raids;
    }

    public override CompoundTag Save(CompoundTag tag)
    {
        var list = new ListTag();
        foreach (var (id, raid) in _raidMap)
        {
            var raidTag = new CompoundTag();
            raidTag.PutInt("id", id);
            raid.SaveTo(raidTag);
            list.Add(raidTag);
        }
        tag.Put("raids", list);
        tag.PutInt("next_id", _nextId);
        tag.PutInt("tick", _tick);
        return tag;
    }

    public static bool IsVillage(ServerLevel level, BlockPos pos)
    {
        if (level is PersistentServerLevel persistent && persistent.IsVillage(pos)) return true;
        var manager = level.PoiManagerOrNull;
        if (manager is null) return false;
        return manager.FindAll(IsVillagePoi, pos, 64).Count > 0;
    }

    public static bool IsVillagePoi(PoiType type)
        => type.Id.Path is "home" or "meeting" or "armorer" or "butcher" or "cartographer" or "cleric"
            or "farmer" or "fisherman" or "fletcher" or "leatherworker" or "librarian" or "mason"
            or "shepherd" or "toolsmith" or "weaponsmith";

    private sealed class RaidsDataType : SavedDataType<Raids>
    {
        public string Id => RaidFileId;

        public Raids Create(CompoundTag tag, RegistryAccess registryAccess) => Load(tag);
    }
}

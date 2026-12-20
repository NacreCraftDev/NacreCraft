using NacreCraft.Config;
using NacreCraft.Game.World.Crafting;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level;
using NacreCraft.Logging;
using NacreCraft.Nbt;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Primitives;
using NacreCraft.Registry;

namespace NacreCraft.Game.Server;

//PlayerDataStorage player data storage, maps to vanilla PlayerDataStorage
//Path <world dir>/players/<uuid>.dat; the root is directly the player NBT with no Data wrapper, matching vanilla
//Currently persists position/facing/health/attributes/game type/xp/inventory; status effects are added once the matching system is wired up
public sealed class PlayerDataStorage
{
    //OverworldDimension the player's dimension name; the single-dimension phase fixes it to the overworld
    private const string OverworldDimension = "minecraft:overworld";

    private readonly string _directory;
    private readonly string _statsDirectory;

    public PlayerDataStorage(string worldDir)
    {
        _directory = Path.Combine(worldDir, "players");
        _statsDirectory = Path.Combine(worldDir, "stats");
    }

    //StatsPathFor the per-player statistics file, maps to the vanilla world/stats/<uuid>.json path
    public string StatsPathFor(ServerPlayer player)
        => Path.Combine(_statsDirectory, player.Profile.Id.ToString("D") + ".json");

    //Save writes the player save; a temp file atomic replace prevents a half write from corrupting it
    //A disk write failure only logs without throwing, to avoid one player's save problem halting the main loop
    public void Save(ServerPlayer player)
    {
        try
        {
            Directory.CreateDirectory(_directory);
            var path = PathFor(player);
            var tmp = path + ".tmp";
            NbtIo.WriteCompressed(CreateTag(player), tmp);
            File.Move(tmp, path, overwrite: true);
            //Statistics live beside playerdata in their own file, maps to vanilla ServerStatsCounter.save
            player.Stats.Save();
        }
        catch (Exception e)
        {
            Log.Error($"Player save write failed {player.Profile.Name}: {e}");
        }
    }

    //LoadInto reads the player save and applies it to the player object; returns whether a save was hit
    //No save is handled as a new player; a corrupt save is likewise handled as a new player without blocking entry
    public bool LoadInto(ServerPlayer player)
    {
        var path = PathFor(player);
        if (!File.Exists(path)) return false;
        try
        {
            Apply(NbtIo.ReadCompressed(path, NbtAccounter.UnlimitedHeap()), player);
            return true;
        }
        catch (Exception e)
        {
            Log.Error($"Player save read failed {path}: {e.Message}, treating as a new player");
            return false;
        }
    }

    //ReadSavedTag reads the raw player save tag without constructing a player, used by configuration spawn preparation
    //Maps to the loadPlayerData read of vanilla PrepareSpawnTask; missing or corrupt saves return null
    public CompoundTag? ReadSavedTag(Guid uuid)
    {
        var path = PathFor(uuid);
        if (!File.Exists(path)) return null;
        try
        {
            return NbtIo.ReadCompressed(path, NbtAccounter.UnlimitedHeap());
        }
        catch (Exception e)
        {
            Log.Error($"Player save read failed {path}: {e.Message}");
            return null;
        }
    }

    //PathFor the player save file path; uuid uses the standard hyphenated form aligned with the vanilla file name
    private string PathFor(ServerPlayer player) => PathFor(player.Profile.Id);

    private string PathFor(Guid uuid)
        => Path.Combine(_directory, uuid.ToString("D") + ".dat");

    //CreateTag builds the player NBT with field names aligned with vanilla Entity/Player save
    //Exposed for /data get entity to read player entity data, sharing the same serialization as the save
    public static CompoundTag CreateTag(ServerPlayer player)
    {
        var tag = new CompoundTag();
        tag.PutInt("DataVersion", SharedConstants.WorldDataVersion);
        //The entity half comes from the shared implementation, which already writes Pos, Rotation, UUID, Motion, OnGround
        //and Tags, plus Health and attributes through the living layer; maps to vanilla PlayerList.save calling
        //player.saveWithoutId, so none of those may be written again below or the two copies would drift
        player.SaveWithoutId(tag);
        //The ability state must carry flying, so creative-toggled flight is still there on rejoin, maps to the abilities of vanilla Player.addAdditionalSaveData
        player.Abilities.WriteTo(tag);
        tag.PutInt("playerGameType", player.GameType.Id);
        tag.PutString("Dimension", OverworldDimension);
        tag.PutInt("SelectedItemSlot", player.Inventory.SelectedSlot);
        tag.PutInt("XpLevel", player.XpLevel);
        tag.PutFloat("XpP", player.XpP);
        tag.PutInt("XpTotal", player.XpTotal);
        if (player.GetRaidOmenPosition() is { } raidOmenPosition)
            tag.PutIntArray("RaidOmenPos", new[] { raidOmenPosition.X, raidOmenPosition.Y, raidOmenPosition.Z });
        var recipeBook = new CompoundTag();
        player.RecipeBook.WriteNbt(recipeBook);
        tag.Put(ServerRecipeBook.RecipeBookTag, recipeBook);
        tag.Put("Inventory", InventoryToTag(player.Inventory));
        return tag;
    }

    //Apply restores state from player NBT; missing fields keep default values
    public static void Apply(CompoundTag tag, ServerPlayer player)
    {
        //The entity half is read back by the shared implementation, which restores position, rotation, motion, on-ground,
        //health and attributes on the way; maps to vanilla PlayerList.load calling player.load
        player.Load(tag);
        //The uuid in the save is not trusted: a player's identity is its profile, and saves written before the two layers
        //shared a serializer stored the int array in the .NET layout instead of the big endian one the entity save uses
        player.Uuid = player.Profile.Id;
        //Read abilities back first, then recompute once by the saved game type
        //Order matches vanilla: Player reads abilities first, ServerPlayer sets gameMode after
        //The creative derivation branch does not touch flying, so the player's toggled flight state is kept
        player.Abilities.ReadFrom(tag);
        var savedGameType = tag.Contains("playerGameType")
            ? GameType.ById(tag.GetIntValue("playerGameType"))
            : null;
        player.GameType = savedGameType ?? player.GameType;
        player.Inventory.SelectedSlot = tag.GetIntValue("SelectedItemSlot");
        player.XpLevel = tag.GetIntValue("XpLevel");
        player.XpP = tag.GetFloatValue("XpP");
        player.XpTotal = tag.GetIntValue("XpTotal");
        if (tag.GetIntArray("RaidOmenPos") is { Value: { Length: >= 3 } raidOmenPos })
            player.SetRaidOmenPosition(new BlockPos(raidOmenPos[0], raidOmenPos[1], raidOmenPos[2]));
        else
            player.ClearRaidOmenPosition();
        if (tag.GetCompound(ServerRecipeBook.RecipeBookTag) is { } recipeBook)
            player.RecipeBook.ReadNbt(recipeBook, id => RecipeManager.Active is null || RecipeManager.Active.GetRecipe(id) is not null);
        ApplyInventory(tag.GetList("Inventory"), player.Inventory);
    }

    //InventoryToTag converts the player inventory to the vanilla 1.20.5+ structure id + count + Slot
    //Components are all empty for now; add the components layer here once component-bearing items are wired up
    private static ListTag InventoryToTag(PlayerInventory inventory)
    {
        var list = new ListTag();
        for (var slot = 0; slot < inventory.Size; slot++)
        {
            var stack = inventory.GetItem(slot);
            if (stack.IsEmpty()) continue;
            var entry = new CompoundTag();
            entry.PutByte("Slot", (byte)slot);
            entry.PutString("id", stack.GetItem().Id.ToString());
            entry.PutInt("count", stack.GetCount());
            list.Add(entry);
        }
        return list;
    }

    //ApplyInventory restores the inventory; unregistered item names and invalid counts are skipped
    private static void ApplyInventory(ListTag? list, PlayerInventory inventory)
    {
        if (list is null) return;
        for (var i = 0; i < list.Count; i++)
        {
            var entry = list.GetCompound(i);
            if (entry is null) continue;
            var idText = entry.GetStringValue("id");
            var count = entry.GetIntValue("count");
            var slot = entry.GetByteValue("Slot");
            if (idText.Length == 0 || count <= 0) continue;
            //The item name carries a namespace; without a colon TryParse adds the default namespace, aligned with vanilla Identifier parsing
            var itemId = Identifier.TryParse(idText);
            if (itemId is null) continue;
            var holder = BuiltInRegistries.ITEM.Get(itemId.Value);
            if (holder is null)
            {
                Log.Warning($"Player save item is not registered, skipped {idText}");
                continue;
            }
            inventory.SetItem(slot, new ItemStack(holder, count, DataComponentPatch.Empty));
        }
    }

}

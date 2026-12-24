using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//JukeboxBlockEntity jukebox block entity, maps to vanilla net.minecraft.world.level.block.entity.JukeboxBlockEntity
//Holds one music disc and drives its JukeboxSongPlayer; has_record, comparator output and hopper insertion/ejection follow the stored stack
public sealed class JukeboxBlockEntity : BlockEntity, Container
{
    public const string SongItemTagId = "RecordItem";
    public const string TicksSinceSongStartedTagId = "ticks_since_song_started";

    private readonly JukeboxSongPlayer _songPlayer;
    private ItemStack _item = ItemStack.Empty;

    public JukeboxBlockEntity(BlockPos pos) : base(BlockEntityTypes.JUKEBOX, pos)
    {
        _songPlayer = new JukeboxSongPlayer(OnSongChanged, pos);
    }

    public JukeboxSongPlayer GetSongPlayer() => _songPlayer;

    public JukeboxSongPlayer SongPlayer => _songPlayer;

    public bool HasRecord => !_item.IsEmpty();

    public int Size => 1;

    public ItemStack GetItem(int slot) => slot == 0 ? _item : ItemStack.Empty;

    public void SetItem(int slot, ItemStack stack)
    {
        if (slot != 0) return;
        SetTheItem(stack ?? ItemStack.Empty);
    }

    public ItemStack RemoveItem(int slot, int count)
    {
        if (slot != 0 || count <= 0 || _item.IsEmpty()) return ItemStack.Empty;
        var removed = _item.CopyWithCount(Math.Min(count, _item.GetCount()));
        SetTheItem(ItemStack.Empty);
        return removed;
    }

    public ItemStack RemoveItemNoUpdate(int slot)
    {
        if (slot != 0) return ItemStack.Empty;
        var previous = _item;
        _item = ItemStack.Empty;
        return previous;
    }

    public bool IsEmpty() => _item.IsEmpty();

    public void ClearContent() => SetTheItem(ItemStack.Empty);

    public bool CanPlaceItem(int slot, ItemStack stack)
        => slot == 0 && _item.IsEmpty() && stack.Get<object>(DataComponents.JUKEBOX_PLAYABLE) is JukeboxPlayable;

    public void SetChanged() => Level?.BlockEntityChanged(Pos);

    //OnSongChanged notifies comparators and marks the block entity dirty when playback starts or stops
    public void OnSongChanged()
    {
        if (Level is ServerLevel level && level.GetBlockState(Pos) is { } state)
            level.UpdateNeighborsAt(Pos, state.Owner);
        SetChanged();
    }

    private void NotifyItemChanged(bool wasInserted)
    {
        if (Level is not ServerLevel level) return;
        if (level.GetBlockState(Pos) is not { } current || current.Owner is not JukeboxBlock) return;
        level.SetBlock(Pos, current.SetValue(JukeboxBlock.HasRecordProperty, wasInserted), 2);
        level.GameEvent(null, GameEvent.BlockChange, Pos);
    }

    //SetTheItem stores the disc, updates HAS_RECORD and starts or stops the song, maps to vanilla setTheItem
    public void SetTheItem(ItemStack stack)
    {
        _item = stack ?? ItemStack.Empty;
        var inserted = !_item.IsEmpty();
        NotifyItemChanged(inserted);
        if (inserted && _item.Get<object>(DataComponents.JUKEBOX_PLAYABLE) is JukeboxPlayable playable)
        {
            _songPlayer.Play(playable.Song);
            if (Level is ServerLevel level)
            {
                var songId = BuiltInRegistries.JUKEBOX_SONG.GetId(playable.Song.Value);
                if (songId >= 0) level.LevelEvent(LevelEvent.SoundPlayJukeboxSong, Pos, songId);
            }
        }
        else
        {
            _songPlayer.Stop();
            if (Level is ServerLevel level) level.LevelEvent(LevelEvent.SoundStopJukeboxSong, Pos, 0);
        }
        SetChanged();
    }

    public ItemStack GetTheItem() => _item;

    public ItemStack SplitTheItem(int count)
    {
        var taken = _item.CopyWithCount(_item.IsEmpty() ? 0 : Math.Min(count, _item.GetCount()));
        SetTheItem(ItemStack.Empty);
        return taken;
    }

    //GetComparatorOutput reads the comparator output from the stored disc's song, zero when no song is present
    public int GetComparatorOutput()
        => _item.Get<object>(DataComponents.JUKEBOX_PLAYABLE) is JukeboxPlayable playable
            ? playable.Song.Value.ComparatorOutput
            : 0;

    //PopOutTheItem drops the stored disc and clears the block state, maps to vanilla popOutTheItem
    public void PopOutTheItem()
    {
        if (Level is not ServerLevel level) return;
        var stack = _item;
        if (stack.IsEmpty()) return;
        SetTheItem(ItemStack.Empty);
        var itemEntity = new ItemEntity(EntityTypes.ITEM, Pos.X + 0.5, Pos.Y + 1.01, Pos.Z + 0.5, stack.Copy());
        itemEntity.SetDefaultPickUpDelay();
        level.AddEntity(itemEntity);
        _songPlayer.Stop();
    }

    //SetSongItemWithoutPlaying restores a saved disc without starting playback, used by load and tests
    public void SetSongItemWithoutPlaying(ItemStack stack)
    {
        _item = stack ?? ItemStack.Empty;
        if (_item.Get<object>(DataComponents.JUKEBOX_PLAYABLE) is JukeboxPlayable playable)
            _songPlayer.SetSongWithoutPlaying(playable.Song, 0L);
        else
            _songPlayer.Stop();
        OnSongChanged();
    }

    //TryForcePlaySong starts the stored disc's song, maps to vanilla tryForcePlaySong
    public void TryForcePlaySong()
    {
        if (_item.Get<object>(DataComponents.JUKEBOX_PLAYABLE) is JukeboxPlayable playable)
            _songPlayer.Play(playable.Song);
    }

    //Tick advances the song playback counter and stops when the song ends
    public override void Tick() => _songPlayer.Tick();

    public override void SaveAdditional(CompoundTag tag)
    {
        base.SaveAdditional(tag);
        if (!_item.IsEmpty()) ItemStack.WriteNbt(tag, SongItemTagId, _item);
        if (_songPlayer.GetSong() is not null)
            tag.PutLong(TicksSinceSongStartedTagId, _songPlayer.GetTicksSinceSongStarted());
    }

    public override void LoadAdditional(CompoundTag tag)
    {
        base.LoadAdditional(tag);
        var newItem = tag.GetCompound(SongItemTagId) is { } itemTag ? ItemStack.ReadNbt(itemTag) : ItemStack.Empty;
        if (!_item.IsEmpty() && !_item.IsSameItemAndComponentsAs(newItem))
            _songPlayer.Stop();
        _item = newItem;
        if (tag.GetLong(TicksSinceSongStartedTagId) is not { } ticksTag) return;
        var ticks = ticksTag.Value;
        if (_item.Get<object>(DataComponents.JUKEBOX_PLAYABLE) is JukeboxPlayable playable)
            _songPlayer.SetSongWithoutPlaying(playable.Song, ticks);
    }

    //OnRemoved drops the disc when the block is broken, maps to vanilla preRemoveSideEffects
    public override void OnRemoved() => PopOutTheItem();
}

using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using GameStats = NacreCraft.Game.Stats.Stats;

namespace NacreCraft.Game.World.Level.Block;

//JukeboxBlock jukebox, maps to vanilla net.minecraft.world.level.block.JukeboxBlock
//Holds a music disc, emits a full signal while the song plays and exposes the song comparator output
public class JukeboxBlock : BaseEntityBlock
{
    //HasRecordProperty whether a disc is inserted, maps to vanilla HAS_RECORD
    public static readonly BooleanProperty HasRecordProperty = new("has_record");

    private readonly string _name;

    public JukeboxBlock(string name) : base(name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //ExplosionResistance jukebox blast resistance 6, maps to vanilla strength(2.0f, 6.0f)
    public override float ExplosionResistance => 6.0f;

    //Properties states follow has_record in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["has_record"] = HasRecordProperty,
    };

    //Default state has no record, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState().SetValue(HasRecordProperty, false);

    //DestroySpeed jukebox hardness 2, maps to vanilla strength(2.0f, 6.0f)
    public override float DestroySpeed => 2.0f;

    //NewBlockEntity creates the jukebox block entity holding the disc and playback state, maps to vanilla newBlockEntity
    public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => new JukeboxBlockEntity(pos);

    //SetPlacedBy syncs has_record when the placed block entity already carries a record from block entity data, maps to vanilla setPlacedBy
    public override void SetPlacedBy(ServerLevel level, BlockPos pos, BlockState state, ServerPlayer player)
    {
        if (level.GetBlockEntity<JukeboxBlockEntity>(pos) is { HasRecord: true }
            && !state.GetValue(HasRecordProperty))
            level.SetBlock(pos, state.SetValue(HasRecordProperty, true), 2);
    }

    //UseOn right-click pops the disc when empty-handed or inserts a playable disc into an empty jukebox, maps to vanilla useWithoutItem and useItemOn
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face,
        InteractionHand hand)
    {
        var held = player.GetItemInHand(hand);
        if (state.GetValue(HasRecordProperty))
        {
            PopOutTheItem(level, pos, state);
            return true;
        }
        if (held.IsEmpty()) return false;
        return TryInsert(level, player, pos, state, held);
    }

    //UseOn empty-hand overload maps to vanilla useWithoutItem
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face)
    {
        if (!state.GetValue(HasRecordProperty)) return false;
        PopOutTheItem(level, pos, state);
        return true;
    }

    //TryInsert inserts a music disc carrying the jukebox playable component, maps to vanilla JukeboxPlayable.tryInsertIntoJukebox
    private bool TryInsert(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, ItemStack toInsert)
    {
        if (toInsert.Get<object>(DataComponents.JUKEBOX_PLAYABLE) is not JukeboxPlayable) return false;
        if (level.GetBlockEntity<JukeboxBlockEntity>(pos) is not { } jukebox) return false;
        if (!jukebox.CanPlaceItem(0, toInsert)) return false;
        var inserted = ConsumeOne(toInsert, player);
        jukebox.SetTheItem(inserted);
        player.AwardStat(GameStats.Custom.Get(GameStats.CustomStat("play_record")));
        return true;
    }

    //PopOutTheItem drops the disc and clears has_record, maps to JukeboxBlockEntity.popOutTheItem
    private static void PopOutTheItem(ServerLevel level, BlockPos pos, BlockState state)
    {
        if (level.GetBlockEntity<JukeboxBlockEntity>(pos) is { } jukebox)
            jukebox.PopOutTheItem();
        else
        {
            level.SetBlock(pos, state.SetValue(HasRecordProperty, false), 2);
            level.LevelEvent(LevelEvent.SoundStopJukeboxSong, pos, 0);
        }
    }

    //ConsumeOne returns a one-count copy and shrinks the stack unless the player is in creative, maps to ItemStack.consumeAndReturn
    private static ItemStack ConsumeOne(ItemStack stack, ServerPlayer player)
    {
        var split = stack.CopyWithCount(1);
        if (player.GameType != NacreCraft.Game.World.Level.GameType.Creative) stack.Shrink(1);
        return split;
    }

    //AffectNeighborsAfterRemoval notifies neighbours so comparators recompute, maps to vanilla affectNeighborsAfterRemoval
    public override void AffectNeighborsAfterRemoval(ServerLevel level, BlockPos pos, BlockState state,
        bool movedByPiston)
        => Containers.UpdateNeighboursAfterDestroy(state, level, pos);

    public override bool IsSignalSource => true;

    //OwnSignal full signal while a song plays, maps to vanilla ownSignal
    public override int OwnSignal(ServerLevel level, BlockPos pos, BlockState state)
        => level.GetBlockEntity<JukeboxBlockEntity>(pos) is { SongPlayer.IsPlaying: true } ? 15 : 0;

    public override bool HasAnalogOutputSignal => true;

    //GetAnalogOutputSignal song comparator output, maps to vanilla getAnalogOutputSignal
    public override int GetAnalogOutputSignal(ServerLevel level, BlockPos pos, BlockState state, Direction direction)
        => level.GetBlockEntity<JukeboxBlockEntity>(pos) is { } jukebox ? jukebox.GetComparatorOutput() : 0;
}

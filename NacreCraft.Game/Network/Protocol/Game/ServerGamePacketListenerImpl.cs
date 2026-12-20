using NacreCraft.Game.Advancements.Triggers;
using NacreCraft.Game.Commands;
using NacreCraft.Game.Stats;
using GameStats = NacreCraft.Game.Stats.Stats;
using NacreCraft.Network.Protocol.Common;
using NacreCraft.Network.Protocol.Cookie;
using NacreCraft.Network.Protocol.Login;
using NacreCraft.Network.Protocol.Ping;
using NacreCraft.Game.Server;
using NacreCraft.Game.World;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Crafting;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Logging;
using NacreCraft.Network;
using NacreCraft.Network.Chat;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Network.Protocol;
using NacreCraft.Primitives;
using NacreCraft.Storage;
using NacreCraft.Util;
//Aliases avoid the Entity/Block stubs in NacreCraft.Registry clashing with the business types
using SoundEvents = NacreCraft.Registry.SoundEvents;
using SoundSource = NacreCraft.Registry.SoundSource;
using BlockState = NacreCraft.Registry.State.BlockState;

namespace NacreCraft.Game.Network.Protocol.Game;

//ServerGamePacketListenerImpl server play phase listener implementation
//Maps to vanilla ServerGamePacketListenerImpl
//Core registered packets such as HandleChat/HandleMovePlayer/HandleClientCommand/HandleAcceptTeleportation log at Debug
//The remaining methods inherited from ServerCommonPacketListener/ServerCookiePacketListener/ServerPingPacketListener are empty for now
//Protocol explicitly returns Play because the inherited default is Configuration
public sealed class ServerGamePacketListenerImpl : ServerGamePacketListener, TickablePacketListener
{
    private readonly Connection _connection;
    private readonly GameProfile _profile;
    //_ackBlockChangesUpTo block change sequence pending acknowledgment, -1 means none, maps to vanilla ackBlockChangesUpTo
    private int _ackBlockChangesUpTo = -1;
    //_tickCount the listener's own tick count, maps to vanilla ServerGamePacketListenerImpl.tickCount
    private int _tickCount;
    //_awaitingTeleport teleport id awaiting client acknowledgment, -1 means none, maps to vanilla awaitingTeleport
    private int _awaitingTeleport = -1;
    //_awaitingPositionFromClient target position awaiting acknowledgment, maps to vanilla awaitingPositionFromClient
    //While non-null, client-reported coordinates are all treated as in-flight packets from before the teleport and the position is not adopted
    private Vec3? _awaitingPositionFromClient;
    //_awaitingTeleportTime tick of the last position packet sent; if unacknowledged for over 20 ticks it is resent, maps to vanilla awaitingTeleportTime
    private int _awaitingTeleportTime;
    //_isDestroyingBlock whether a block is being mined, maps to vanilla isDestroyingBlock
    private bool _isDestroyingBlock;
    //_destroyPos current mining target, maps to vanilla destroyPos
    private BlockPos _destroyPos = BlockPos.Zero;
    //_destroyProgressStart start tick of this mining; progress is computed from its difference with the current tick, maps to vanilla destroyProgressStart
    private int _destroyProgressStart;
    //_lastSentDestroyState last crack stage sent, 0-10; the stage is not resent when unchanged, maps to vanilla lastSentState
    private int _lastSentDestroyState = -1;
    //_hasDelayedDestroy a pending finish-destroy for when the client has released but the server-estimated progress is not yet reached, maps to vanilla hasDelayedDestroy
    private bool _hasDelayedDestroy;
    private BlockPos _delayedDestroyPos = BlockPos.Zero;
    private int _delayedDestroyTickStart;

    public ServerGamePacketListenerImpl(Connection connection, GameProfile profile)
    {
        _connection = connection;
        _profile = profile;
    }

    //Explicitly returns Play because ServerCookiePacketListener's default Protocol is Configuration
    ConnectionProtocol PacketListener.Protocol => ConnectionProtocol.Play;

    //TickListener acks the accumulated block change sequence to the client every tick, maps to vanilla ServerGamePacketListenerImpl.tick
    //The client uses it to end its local prediction; without the ack, predicted blocks stay on the client until the chunk is reloaded
    public void TickListener()
    {
        _tickCount++;
        //If the teleport stays unacknowledged it is resent in place, maps to vanilla updateAwaitingTeleport
        if (_awaitingPositionFromClient is not null && _tickCount - _awaitingTeleportTime > AwaitingTeleportTimeoutTicks)
            ResendTeleport();
        TickDestroyProgress();
        if (_ackBlockChangesUpTo < 0) return;
        _connection.Send(new ClientboundBlockChangedAckPacket(_ackBlockChangesUpTo));
        _ackBlockChangesUpTo = -1;
    }

    //AwaitingTeleportTimeoutTicks teleport resend interval, maps to vanilla 20 ticks
    private const int AwaitingTeleportTimeoutTicks = 20;

    //Teleport initiates a teleport from the server, maps to vanilla ServerGamePacketListenerImpl.teleport
    //target/yaw/pitch are the converted absolute values; they are applied to the player state and recorded as the position awaiting acknowledgment
    //Relative components are sent in the packet; the client adds them to its own current values per relatives to recover the absolute position
    //During the wait, stale client-reported coordinates are no longer adopted, so in-flight packets cannot push the player back to the pre-teleport position
    public void Teleport(Vec3 target, float yaw, float pitch,
        double relX, double relY, double relZ, float relYaw, float relPitch, int relatives)
    {
        var player = Player;
        if (player is null) return;
        player.Position = target;
        player.Yaw = yaw;
        player.Pitch = pitch;
        _awaitingPositionFromClient = target;
        _awaitingTeleport = NextTeleportId();
        SendPositionPacket(relX, relY, relZ, relYaw, relPitch, relatives);
    }

    //ResendTeleport timeout resend, maps to the resend branch of vanilla updateAwaitingTeleport
    //The resend uses absolute values with relatives cleared, so the client snaps directly to the target position using its own current rotation
    private void ResendTeleport()
    {
        var player = Player;
        if (player is null || _awaitingPositionFromClient is not { } target) return;
        _awaitingTeleport = NextTeleportId();
        SendPositionPacket(target.X, target.Y, target.Z, player.Yaw, player.Pitch, 0);
    }

    //NextTeleportId increments the teleport id, wrapping to 0 on overflow, matching the vanilla teleport value
    private int NextTeleportId()
        => _awaitingTeleport == int.MaxValue ? 0 : _awaitingTeleport + 1;

    //SendPositionPacket sends the position packet and records the send tick
    private void SendPositionPacket(double x, double y, double z, float yRot, float xRot, int relatives)
    {
        _awaitingTeleportTime = _tickCount;
        _connection.Send(new ClientboundPlayerPositionPacket(x, y, z, yRot, xRot, relatives, _awaitingTeleport));
    }

    //AckBlockChanges records the maximum pending block change sequence, maps to vanilla ackBlockChangesUpTo
    private void AckBlockChanges(int sequence)
    {
        if (sequence > _ackBlockChangesUpTo) _ackBlockChangesUpTo = sequence;
    }

    //Player the associated player object, injected by DedicatedServer.TransitionToGame
    //Used to apply client response packets to the player state
    public ServerPlayer? Player { get; set; }

    //Players player list, injected by DedicatedServer.TransitionToGame
    //Block changes must be broadcast to online players
    public PlayerList? Players { get; set; }

    //BlockEntities block entity collection, injected by DedicatedServer.TransitionToGame
    //Old block entities must be cleaned up in sync when a block is replaced or destroyed
    public BlockEntityManager? BlockEntities { get; set; }

    //Commands command manager, injected by DedicatedServer.TransitionToGame
    public CommandManager? Commands { get; set; }

    //HandlePlayerAction player action, maps to vanilla handlePlayerAction
    //START branch: creative mode is instant break and the client does not send STOP after breaking, so it must be handled here
    //Survival first computes progress once; blocks with progress >= 1 break immediately, otherwise a per-tick mining state is entered
    //The ABORT/STOP branches clear the state and finish up like vanilla; destroy progress packets are broadcast uniformly by this class
    public void HandlePlayerAction(ServerboundPlayerActionPacket packet)
    {
        if (Player is null || Players is null) return;
        if (Player.Level is not PersistentServerLevel level) return;
        //Vanilla records an ack for all three destroy actions, sent uniformly by TickListener
        AckBlockChanges(packet.Sequence);
        switch (packet.Action)
        {
            case ServerboundPlayerActionPacket.ActionType.StartDestroyBlock:
                StartDestroyBlock(level, packet.Pos);
                return;
            case ServerboundPlayerActionPacket.ActionType.StopDestroyBlock:
                StopDestroyBlock(level, packet.Pos);
                return;
            case ServerboundPlayerActionPacket.ActionType.AbortDestroyBlock:
                AbortDestroyBlock(level, packet.Pos);
                return;
            case ServerboundPlayerActionPacket.ActionType.DropItem:
            {
                if (Player.IsSpectator()) return;
                var drop = Player.Drop(false);
                Log.Debug($"Drop item single profile={_profile.Name} drop={drop?.EntityId}");
                return;
            }
            case ServerboundPlayerActionPacket.ActionType.DropAllItems:
            {
                if (Player.IsSpectator()) return;
                var drop = Player.Drop(true);
                Log.Debug($"Drop item stack profile={_profile.Name} drop={drop?.EntityId}");
                return;
            }
            case ServerboundPlayerActionPacket.ActionType.ReleaseUseItem:
                Player.ReleaseUsingItem();
                return;
            case ServerboundPlayerActionPacket.ActionType.SwapItemWithOffhand:
            {
                if (Player.IsSpectator()) return;
                var main = Player.GetItemInHand(InteractionHand.MainHand);
                var off = Player.GetItemInHand(InteractionHand.OffHand);
                Player.SetItemInHand(InteractionHand.OffHand, main);
                Player.SetItemInHand(InteractionHand.MainHand, off);
                Player.StopUsingItem();
                Player.ContainerMenu?.BroadcastChanges();
                return;
            }
            case ServerboundPlayerActionPacket.ActionType.Stab:
                return;
        }
    }

    //StartDestroyBlock starts breaking a block, maps to the START branch of vanilla handleBlockBreakAction
    //Creative breaks instantly; survival records the target into the mining state advanced each tick by TickDestroyProgress
    //Instant blocks (progress >= 1 in one step) break directly without sending crack packets
    private void StartDestroyBlock(PersistentServerLevel level, BlockPos pos)
    {
        var player = Player!;
        //Outside the build height the action is dropped, but the client predicted it away and has to be told the real state
        if (pos.Y > level.MaxBuildHeight - 1)
        {
            SendBlockCorrection(level, pos);
            return;
        }
        //Vanilla gives the block an attack callback at the moment mining starts; the note block relies on it for left-click audition
        if (level.GetBlockState(pos) is { Owner: BlockBehaviour behaviour } attacked)
            behaviour.OnAttack(level, player, pos, attacked);
        if (player.GameType == GameType.Creative)
        {
            var broken = ServerBlockUpdates.BreakBlock(level, Players!, player, pos);
            //Nothing to break means the client is ahead of the server: send the real state so its prediction ends there
            if (!broken) SendBlockCorrection(level, pos);
            Log.Debug($"Break block (creative) {pos} result={broken} profile={_profile.Name}");
            return;
        }
        _destroyProgressStart = _tickCount;
        var state = level.GetBlockState(pos);
        //Vanilla rolls a mismatched prediction back through the client block-state prediction system; this client does not
        //implement it, so the correction has to be a block update, otherwise a block the server already removed never clears
        if (state is null || state.Value == Blocks.AIR.DefaultBlockState)
        {
            SendBlockCorrection(level, pos);
            return;
        }
        var progress = BlockBehaviour.GetDestroyProgress(state.Value);
        if (progress >= 1f)
        {
            DestroyBlockAndAck(pos);
            return;
        }
        //The target changed but the previous one was not finished; clear the old position's cracks first so they do not linger on other players' screens
        if (_isDestroyingBlock)
        {
            BroadcastDestroyProgress(level, _destroyPos, -1);
            SendBlockCorrection(level, _destroyPos);
        }
        _isDestroyingBlock = true;
        _destroyPos = pos;
        var stage = (int)(progress * 10f);
        BroadcastDestroyProgress(level, pos, stage);
        _lastSentDestroyState = stage;
    }

    //StopDestroyBlock client released, maps to the STOP branch of vanilla handleBlockBreakAction
    //If the target is not the one being mined it is ignored; at a server-estimated progress of 0.7 it breaks directly
    //Below 0.7 a delayed destroy is parked and finished over later ticks, maps to vanilla hasDelayedDestroy
    private void StopDestroyBlock(PersistentServerLevel level, BlockPos pos)
    {
        if (!_isDestroyingBlock || _destroyPos != pos) return;
        var state = level.GetBlockState(pos);
        if (state is null || state.Value == Blocks.AIR.DefaultBlockState) return;
        var ticksSpent = _tickCount - _destroyProgressStart;
        var progress = BlockBehaviour.GetDestroyProgress(state.Value) * (ticksSpent + 1);
        if (progress >= 0.7f)
        {
            _isDestroyingBlock = false;
            BroadcastDestroyProgress(level, pos, -1);
            DestroyBlockAndAck(pos);
            return;
        }
        if (_hasDelayedDestroy) return;
        _isDestroyingBlock = false;
        _hasDelayedDestroy = true;
        _delayedDestroyPos = pos;
        _delayedDestroyTickStart = _destroyProgressStart;
    }

    //AbortDestroyBlock aborts mining, maps to the ABORT branch of vanilla handleBlockBreakAction
    //Looking away mid-mine goes here; it clears the cracks it owns, and also clears the old position's when the target does not match
    private void AbortDestroyBlock(PersistentServerLevel level, BlockPos pos)
    {
        _isDestroyingBlock = false;
        if (_destroyPos != pos) BroadcastDestroyProgress(level, _destroyPos, -1);
        BroadcastDestroyProgress(level, pos, -1);
        _lastSentDestroyState = -1;
    }

    //TickDestroyProgress advances mining progress every tick, maps to vanilla ServerPlayerGameMode.tick
    //Delayed destroy branch: the client has released, so finish the remainder the server considers still owed
    //Normal branch: if the block is replaced by air mid-way, cancel and clear the cracks; otherwise accumulate progress and broadcast the crack stage
    private void TickDestroyProgress()
    {
        if (Player is null) return;
        if (Player.Level is not PersistentServerLevel level) return;
        if (_hasDelayedDestroy)
        {
            var delayedState = level.GetBlockState(_delayedDestroyPos);
            if (delayedState is null || delayedState.Value == Blocks.AIR.DefaultBlockState)
            {
                _hasDelayedDestroy = false;
                return;
            }
            if (IncrementDestroyProgress(level, delayedState.Value, _delayedDestroyPos, _delayedDestroyTickStart) >= 1f)
            {
                _hasDelayedDestroy = false;
                DestroyBlockAndAck(_delayedDestroyPos);
            }
            return;
        }
        if (!_isDestroyingBlock) return;
        var state = level.GetBlockState(_destroyPos);
        if (state is null || state.Value == Blocks.AIR.DefaultBlockState)
        {
            BroadcastDestroyProgress(level, _destroyPos, -1);
            _lastSentDestroyState = -1;
            _isDestroyingBlock = false;
            return;
        }
        IncrementDestroyProgress(level, state.Value, _destroyPos, _destroyProgressStart);
    }

    //IncrementDestroyProgress accumulates destroy progress and returns the total, maps to vanilla incrementDestroyProgress
    //Progress is the per-tick increment times ticks spent; the crack stage is an integer 0-10 and is not resent when unchanged
    private float IncrementDestroyProgress(PersistentServerLevel level, BlockState state, BlockPos pos, int startTick)
    {
        var ticksSpent = _tickCount - startTick;
        var progress = BlockBehaviour.GetDestroyProgress(state) * (ticksSpent + 1);
        var stage = (int)(progress * 10f);
        if (stage != _lastSentDestroyState)
        {
            BroadcastDestroyProgress(level, pos, stage);
            _lastSentDestroyState = stage;
        }
        return progress;
    }

    //BroadcastDestroyProgress broadcasts block destroy progress, maps to vanilla ServerLevel.destroyBlockProgress
    //The breaker does not receive it; the client has a local prediction animation for the block it is mining and receiving it would conflict
    //Only sent to same-dimension players within 32 blocks; further away the cracks are not visible
    private void BroadcastDestroyProgress(PersistentServerLevel level, BlockPos pos, int progress)
    {
        if (Players is null || Player is null) return;
        var packet = new ClientboundBlockDestructionPacket(Player.EntityId, pos, progress);
        foreach (var other in Players.Players)
        {
            if (ReferenceEquals(other, Player) || other.Level != level) continue;
            var dx = pos.X - other.Position.X;
            var dy = pos.Y - other.Position.Y;
            var dz = pos.Z - other.Position.Z;
            if (dx * dx + dy * dy + dz * dz >= 1024.0) continue;
            other.Connection.Send(packet);
        }
    }

    //DestroyBlockAndAck destroys the block and syncs the failure result back to the client, maps to vanilla destroyAndAck
    //If the destroy did not take effect (e.g. the block was already replaced) the true server state is sent back, ending the client's local prediction
    private void DestroyBlockAndAck(BlockPos pos)
    {
        var player = Player;
        if (player is null || Players is null) return;
        if (player.Level is not PersistentServerLevel level) return;
        if (ServerBlockUpdates.BreakBlock(level, Players, player, pos)) return;
        SendBlockCorrection(level, pos);
    }

    //SendBlockCorrection sends the server's actual state back, ending the client's local prediction for that position
    //Vanilla does this whenever an action was rejected: without it the client keeps the block it predicted away
    private void SendBlockCorrection(PersistentServerLevel level, BlockPos pos)
    {
        var player = Player;
        if (player is null) return;
        var state = level.GetBlockState(pos);
        if (state is not null) player.Connection.Send(new ClientboundBlockUpdatePacket(pos, state.Value.Id));
    }

    //HandleUseItemOn player using on a block; first handed to the block's own behavior, then to held block placement if unhandled
    public void HandleUseItemOn(ServerboundUseItemOnPacket packet)
    {
        if (Player is null || Players is null) return;
        if (Player.Level is not PersistentServerLevel level) return;
        //Vanilla records the ack before entering the placement flow; the client prediction must end regardless of success
        AckBlockChanges(packet.Sequence);
        var pos = packet.BlockHit.BlockPos;
        var face = packet.BlockHit.Direction;
        //Out-of-range build height only shows an action bar message and does not take effect, maps to the maxY/minY checks in vanilla handleUseItemOn
        //The upper bound is 319 and the lower bound is -64, matching the height shown by the client's F3
        var maxY = level.MaxBuildHeight - 1;
        var minY = level.MinBuildHeight;
        if (pos.Y > maxY)
        {
            Player.SendBuildLimitMessage(true, maxY);
            return;
        }
        if (pos.Y < minY)
        {
            Player.SendBuildLimitMessage(false, minY);
            return;
        }
        //Vanilla order: block's own behavior -> item useOn -> block item placement
        //When sneaking and holding something, the block's own behavior is skipped, maps to vanilla suppressUsingBlock
        //Otherwise sneaking to press a button or open a chest would still trigger it; vanilla then only uses the item and places
        var haveSomethingInOurHands = !Player.Inventory.GetSelectedItem().IsEmpty()
            || !Player.Inventory.GetItem(PlayerInventory.OffhandSlot).IsEmpty();
        var suppressUsingBlock = Player.IsSneaking && haveSomethingInOurHands;
        var handled = !suppressUsingBlock && ServerBlockUpdates.UseOn(level, Player, pos, face, packet.Hand);
        if (!handled) handled = ServerBlockUpdates.UseItemOn(level, Player, pos, face, packet.Hand);
        if (!handled)
        {
            var heldStack = packet.Hand == InteractionHand.OffHand
                ? Player.Inventory.GetItem(PlayerInventory.OffhandSlot)
                : Player.Inventory.GetSelectedItem();
            if (heldStack.GetItem() is IItemBehaviour behaviour)
                handled = behaviour.UseOn(level, Player, pos, face, packet.Hand, heldStack) is InteractionResult.SuccessResult;
        }
        if (!handled)
        {
            var hit = packet.BlockHit.Location;
            handled = ServerBlockUpdates.PlaceHeldBlock(level, Players, Player, pos, face, packet.Hand,
                new NacreCraft.Primitives.Vec3(hit.X - pos.X, hit.Y - pos.Y, hit.Z - pos.Z));
            //The facing of the attached block is entirely determined by this cell's state; if the client display does not match, the problem is in state encoding or the packet sent
            var placePos = pos.Offset(face);
            if (handled && level.GetBlockState(placePos) is { } placed)
                Log.Debug($"Place result {placed.Owner.Id}[{placed.Id}] pos={placePos} face={face} yaw={Player.Yaw} properties={string.Join(",", placed.GetValues().Select(pv => $"{pv.Property.Name}={pv.Value}"))}");
        }
        //Placement failed while hugging the bounds means the height is insufficient, maps to the two messages after vanilla wasBlockPlacementAttempt
        if (!handled && face == Direction.Up && pos.Y >= maxY) Player.SendBuildLimitMessage(true, maxY);
        else if (!handled && face == Direction.Down && pos.Y <= minY) Player.SendBuildLimitMessage(false, minY);
        Log.Debug($"Use block {pos} handled={handled} profile={_profile.Name}");
    }

    //HandleChat player chat broadcast, maps to vanilla handleChat
    //Not wired into the signing chain; broadcasts chat.type.text via system_chat, displaying the same as vanilla player chat
    public void HandleChat(ServerboundChatPacket packet)
    {
        if (Player is null || Players is null) return;
        var message = packet.Message;
        if (string.IsNullOrEmpty(message)) return;
        //Vanilla writeUtf(message,256) should fail at the client encoding stage when too long; this blocks it once more
        if (message.Length > ServerboundChatPacket.MaxMessageLength) return;
        var name = Player.Profile.Name;
        Log.Info($"Chat {name}: {message}");
        Players.BroadcastSystemMessage(CreateChatMessage(name, message), false);
    }

    //CreateChatMessage builds the player chat component, maps to the chat.type.text decoration of vanilla ChatType.bind(CHAT,player)
    public static Component CreateChatMessage(string senderName, string message)
        => Component.Translatable("chat.type.text", Component.Literal(senderName), Component.Literal(message));

    //HandleMovePlayer player movement packet; syncs coordinates and rotation to ServerPlayer
    //Player coordinates are client-authoritative and the server only writes them back; view updates from crossing chunks are detected by ServerPlayer.Tick
    //On-ground must also be written back; entity tracking uses it to decide whether to send an onGround change packet
    //While a teleport awaits acknowledgment only rotation is accepted; client-reported coordinates are still in-flight values from before the teleport
    //Adopting them would push the player back to the old coordinates and entity tracking would immediately broadcast the old position, leaving observers' models stuck at the old spot
    public void HandleMovePlayer(ServerboundMovePlayerPacket packet)
    {
        var player = Player;
        if (player is null) return;
        //The client is not trusted with its own position: the same checks vanilla applies before adopting the packet
        if (ContainsInvalidValues(packet.X, packet.Y, packet.Z, packet.YRot, packet.XRot))
        {
            player.Disconnect("Invalid player movement");
            return;
        }
        if (_awaitingPositionFromClient is not null)
        {
            if (packet.HasRot)
            {
                player.Yaw = packet.YRot;
                player.Pitch = packet.XRot;
            }
            return;
        }
        if (packet.HasPos)
            player.Position = new Vec3(
                ClampHorizontal(packet.X), ClampVertical(packet.Y), ClampHorizontal(packet.Z));
        if (packet.HasRot)
        {
            player.Yaw = packet.YRot;
            player.Pitch = packet.XRot;
        }
        player.OnGround = packet.OnGround;
    }

    //ContainsInvalidValues NaN positions and non-finite rotations are rejected outright, maps to vanilla containsInvalidValues
    private static bool ContainsInvalidValues(double x, double y, double z, float yRot, float xRot)
        => double.IsNaN(x) || double.IsNaN(y) || double.IsNaN(z)
            || !float.IsFinite(yRot) || !float.IsFinite(xRot);

    //ClampHorizontal/ClampVertical bound a client-reported coordinate to the world limits, maps to vanilla clampHorizontal/clampVertical
    //Beyond them nothing exists, and letting such a value through would put the follow-up block queries outside the int range
    private const double HorizontalLimit = 3.0E7;
    private const double VerticalLimit = 2.0E7;

    private static double ClampHorizontal(double value)
        => Math.Clamp(value, -HorizontalLimit, HorizontalLimit);

    private static double ClampVertical(double value)
        => Math.Clamp(value, -VerticalLimit, VerticalLimit);

    //HandleClientCommand client command packet such as requesting respawn, maps to vanilla handleClientCommand
    public void HandleClientCommand(ServerboundClientCommandPacket packet)
    {
        Log.Debug($"HandleClientCommand profile={_profile.Name} action={packet.Action}");
        var player = Player;
        if (player is null) return;
        switch (packet.Action)
        {
            case ClientCommandAction.PerformRespawn:
                //A living player asking to respawn is ignored, maps to vanilla only acting while the player is dead
                if (!player.IsDeadOrDying) return;
                player.OwnerList?.Respawn(player);
                return;
            case ClientCommandAction.RequestStats:
                if (player.Stats is ServerStatsCounter stats)
                {
                    stats.MarkAllDirty();
                    stats.SendStats(player);
                }
                return;
            case ClientCommandAction.RequestGameRuleValues:
                SendGameRuleValues(player);
                return;
        }
    }

    //SendGameRuleValues sends the current rule values to one player, maps to vanilla sendGameRuleValues
    private void SendGameRuleValues(ServerPlayer player)
    {
        var values = new Dictionary<Identifier, string>();
        foreach (var rule in NacreCraft.Game.World.Level.GameRules.All)
        {
            var value = rule.Type == NacreCraft.Registry.GameRuleType.Bool
                ? (player.Server?.GameRules.GetBool(rule) ?? (bool)rule.DefaultValue ? "true" : "false")
                : (player.Server?.GameRules.GetInt(rule) ?? (int)rule.DefaultValue).ToString();
            values[rule.Id] = value;
        }
        player.Connection.Send(new ClientboundGameRuleValuesPacket(values));
    }

    //HandleAcceptTeleportPacket client acknowledges the teleport, maps to vanilla handleAcceptTeleportation
    //Only a matching id snaps the player to the awaited target position and clears the wait; afterwards reported positions are adopted again
    //A mismatched id means the ack belongs to a different teleport round; the wait is kept and TickListener resends
    public void HandleAcceptTeleportPacket(ServerboundAcceptTeleportationPacket packet)
    {
        var player = Player;
        if (player is null || _awaitingPositionFromClient is not { } target) return;
        if (packet.Id != _awaitingTeleport)
        {
            //On mismatch the player stays in the waiting state and every reported movement position is discarded
            //Every 20 ticks the resent position packet yanks them back to the target with absolute values, so any movement after the teleport pulls them back
            //This warning is the only entry point for that symptom; if none appears, the ack never reached the server
            Log.Warning($"Teleport ack id mismatch received={packet.Id} waiting={_awaitingTeleport} profile={_profile.Name}");
            return;
        }
        player.Position = target;
        _awaitingPositionFromClient = null;
        _awaitingTeleport = -1;
    }

    //HandleAnimate swing animation, maps to the broadcast branch of vanilla handleAnimate
    //Sends animate to other players; the client already played its own swing locally so it is not echoed
    public void HandleAnimate(ServerboundSwingPacket packet)
    {
        var player = Player;
        if (player is null) return;
        player.Swing();
        player.ResetAttackStrengthTicker();
        if (Players is null) return;
        Players.BroadcastAllExcept(player,
            new ClientboundAnimatePacket(player.EntityId, AnimateAction(packet.Hand)));
    }

    //AnimateAction swing action id, maps to the main hand/off hand constants of vanilla ClientboundAnimatePacket
    private static int AnimateAction(InteractionHand hand)
        => hand == InteractionHand.OffHand ? ClientboundAnimatePacket.SwingOffHand : ClientboundAnimatePacket.SwingMainHand;

    //The following 54 methods of ServerGamePacketListener have no registered PacketType this round and will not decode to the empty implementations

    //HandleChatCommand player executing a slash command; handed to the command manager to parse and run
    public void HandleChatCommand(ServerboundChatCommandPacket packet)
        => ExecuteChatCommand(packet.Command);

    //HandleSignedChatCommand signed commands are not verified and go down the same execution path as unsigned ones
    public void HandleSignedChatCommand(ServerboundChatCommandSignedPacket packet)
        => ExecuteChatCommand(packet.Command);

    //ExecuteChatCommand unified entry for chat commands
    private void ExecuteChatCommand(string command)
    {
        var player = Player;
        if (player is null || Commands is null) return;
        Log.Debug($"HandleChatCommand profile={_profile.Name} command={command}");
        Commands.Execute(player, command);
    }

    //HandleChatAck acknowledges the last-seen message offset; the signature chain is not enabled so this only logs
    public void HandleChatAck(ServerboundChatAckPacket packet)
        => Log.Debug($"Chat ack offset={packet.Offset} profile={_profile.Name}");
    //HandleContainerButtonClick container button click; handed to the current menu
    //Interactions without slot numbers like selecting a stonecutter recipe go here, maps to clickMenuButton in vanilla handleContainerButtonClick
    public void HandleContainerButtonClick(ServerboundContainerButtonClickPacket packet)
    {
        var player = Player;
        if (player?.ContainerMenu is not { } menu) return;
        if (packet.ContainerId != menu.ContainerId) return;
        menu.ClickMenuButton(player, packet.ButtonId);
    }

    //HandleContainerClick container click; handed to the player's current menu
    //Vanilla compares stateId and the carriedItem hash here for anti-cheat; this project processes the full stack without validation
    public void HandleContainerClick(ServerboundContainerClickPacket packet)
    {
        var player = Player;
        if (player?.ContainerMenu is not { } menu)
        {
            Log.Warning($"[Container] click packet arrived but the player has no menu profile={_profile.Name} slot={packet.SlotNum}");
            return;
        }
        if (packet.ContainerId != menu.ContainerId)
        {
            Log.Warning($"[Container] click packet container id mismatch packet={packet.ContainerId} server={menu.ContainerId} profile={_profile.Name}");
            return;
        }
        //Container clicks are low-frequency, so an Info log helps cross-check client behavior; the slot and click type must match the client pressing Q
        Log.Info($"[Container] click slot={packet.SlotNum} button={packet.ButtonNum} type={packet.Input} profile={_profile.Name}");
        menu.Clicked(packet.SlotNum, packet.ButtonNum, packet.Input, player);
    }

    //HandlePlaceRecipe fills the open recipe-book menu from the selected display entry, maps to vanilla handlePlaceRecipe
    public void HandlePlaceRecipe(ServerboundPlaceRecipePacket packet)
    {
        var player = Player;
        if (player is null || player.IsSpectator()) return;
        if (player.ContainerMenu is not RecipeBookMenu menu || menu.ContainerId != packet.ContainerId) return;
        if (!menu.StillValid(player)) return;
        var manager = RecipeManager.Active;
        if (manager is null) return;
        var displayInfo = manager.GetRecipeFromDisplay(packet.Recipe);
        if (displayInfo is null) return;
        var recipe = displayInfo.Parent;
        if (!player.RecipeBook.Contains(recipe.Id)) return;
        if (recipe.Value.Placement.IsImpossibleToPlace) return;
        var action = menu.HandlePlacement(packet.UseMaxItems, player.HasInfiniteMaterials(), recipe,
            player.Level, player.Inventory);
        if (action == RecipeBookMenu.PostPlaceAction.PlaceGhostRecipe)
            player.Connection.Send(new ClientboundPlaceGhostRecipePacket(menu.ContainerId, displayInfo.Display.Display));
    }

    //HandleContainerClose client closing a menu, maps to player.doCloseContainer in vanilla handleContainerClose
    //Only switches back to the inventory menu and does not echo container_close; the client already closed the screen itself
    public void HandleContainerClose(ServerboundContainerClosePacket packet) => Player?.DoCloseContainer();
    //ResolveEntityById looks up an online player first, then the level's entity manager and fallback entity enumeration
    //The fallback keeps the handlers usable with lightweight ServerLevel implementations outside PersistentServerLevel
    private NacreCraft.Registry.Entity? ResolveEntityById(int entityId)
    {
        if (Players?.GetPlayerByEntityId(entityId) is { } online) return online;
        if (Player?.Level is ServerLevel level)
        {
            if (level is PersistentServerLevel persistent
                && persistent.EntityManager.GetByEntityId(entityId) is { } managed)
                return managed;
            foreach (var entity in level.GetAllEntities())
                if (entity.EntityId == entityId) return entity;
        }
        return null;
    }

    //HandleAttack left-click attacking an entity; the 26.2 attack packet is separate from the swing packet
    //The target is looked up among online players first, then in level entities; the full attack (cooldown, critical,
    //sweep, knockback, weapon durability and sounds) lives on ServerPlayer.Attack
    public void HandleAttack(ServerboundAttackPacket packet)
    {
        var attacker = Player;
        if (attacker is null) return;
        if (packet.EntityId == attacker.EntityId) return;
        var target = ResolveEntityById(packet.EntityId);
        if (target is null) return;
        var damaged = attacker.Attack(target);
        Log.Debug($"Attack target={target.Id} entityId={target.EntityId} hit={damaged} profile={_profile.Name}");
    }
    //PlayLeashSound plays an interaction sound on the target or at its position for non-living leashables
    private static void PlayLeashSound(ServerLevel level, NacreCraft.Registry.Entity target, SoundEvent sound)
    {
        if (target is LivingEntity living) living.PlaySound(sound, 1f, 1f);
        else level.PlaySound(sound, SoundSource.Neutral, target.BlockPosition(), 1f, 1f);
    }

    //HandleLeashInteraction runs the base Entity.interact leash logic for any leashable target
    //It covers sneaking transfer of nearby leashed mobs, shears detaching all leads, untieing and lead attachment
    private static InteractionResult HandleLeashInteraction(ServerLevel level, ServerPlayer player, InteractionHand hand,
        NacreCraft.Registry.Entity target)
    {
        var held = player.GetItemInHand(hand);
        if (player.IsSecondaryUseActive() && target is Leashable selfLeash && target.IsAlive()
            && selfLeash.CanBeLeashed() && target is not LivingEntity { IsBaby: true })
        {
            var mobsToLeash = Leashable.LeashableInArea(level, target.Pos,
                leashable => ReferenceEquals(leashable.GetLeashHolder(), player));
            var anyLeashed = false;
            foreach (var mob in mobsToLeash)
            {
                if (!mob.CanHaveALeashAttachedTo(target)) continue;
                mob.SetLeashedTo(target, true);
                anyLeashed = true;
            }
            if (anyLeashed)
            {
                level.PlaySound(SoundEvents.LeadTied, SoundSource.Neutral, target.BlockPosition(), 1f, 1f);
                return InteractionResult.SuccessServer.WithoutItem();
            }
        }
        if (!held.IsEmpty() && held.GetItem() is ShearsItem && DropAllLeashConnections(level, target))
        {
            if (!player.HasInfiniteMaterials() && held.Get<object>(DataComponents.MAX_DAMAGE) is int maxDamage && maxDamage > 0)
            {
                var damage = (held.Get<object>(DataComponents.DAMAGE) is int current ? current : 0) + 1;
                if (damage >= maxDamage) held.SetCount(0);
                else held.Set<object>(DataComponents.DAMAGE, damage);
            }
            return InteractionResult.Success;
        }
        if (target.IsAlive() && target is Leashable leashable)
        {
            if (ReferenceEquals(leashable.GetLeashHolder(), player))
            {
                if (player.HasInfiniteMaterials()) leashable.RemoveLeash();
                else leashable.DropLeash();
                PlayLeashSound(level, target, SoundEvents.LeadUntied);
                return InteractionResult.SuccessServer.WithoutItem();
            }
            if (!held.IsEmpty() && held.GetItem().Id == Identifier.WithDefaultNamespace("lead")
                && leashable.GetLeashHolder() is not NacreCraft.Game.World.Entity.Player)
            {
                if (leashable.CanHaveALeashAttachedTo(player))
                {
                    if (leashable.IsLeashed()) leashable.DropLeash();
                    leashable.SetLeashedTo(player, true);
                    PlayLeashSound(level, target, SoundEvents.LeadTied);
                    if (!player.HasInfiniteMaterials()) held.Shrink(1);
                    return InteractionResult.SuccessServer;
                }
            }
        }
        return InteractionResult.Pass;
    }

    //DropAllLeashConnections detaches leads held by the target and leads attached to it, maps to Entity.dropAllLeashConnections
    private static bool DropAllLeashConnections(ServerLevel level, NacreCraft.Registry.Entity target)
    {
        var dropped = false;
        foreach (var leashable in Leashable.LeashableLeashedTo(target))
        {
            leashable.DropLeash();
            dropped = true;
        }
        if (target is Leashable self && self.IsLeashed())
        {
            self.DropLeash();
            dropped = true;
        }
        if (dropped)
            level.PlaySound(SoundEvents.ShearsSnip, SoundSource.Players, target.BlockPosition(), 1f, 1f);
        return dropped;
    }

    //HandleInteract right-click entity; mounting/trading/feeding/leashing/item frame/armor stand all go through this packet
    //Maps to vanilla ServerGamePacketListenerImpl.handleInteract plus the entity interaction dispatch in Player.interactOn
    public void HandleInteract(ServerboundInteractPacket packet)
    {
        var player = Player;
        if (player is null) return;
        Players?.BroadcastAllExcept(player,
            new ClientboundAnimatePacket(player.EntityId, AnimateAction(packet.Hand)));
        if (player.Level is not ServerLevel level) return;
        var target = ResolveEntityById(packet.EntityId);
        if (target is null || ReferenceEquals(target, player)) return;
        if (player.IsSpectator())
        {
            if (target is MenuProvider provider) player.OpenMenu(provider);
            return;
        }
        if (!level.WorldBorder.IsWithinBounds(target.BlockPosition())) return;
        if (!player.CanInteractWithEntity(target)) return;
        player.SetSneaking(packet.UsingSecondaryAction);

        var hand = packet.Hand;
        var secondary = packet.UsingSecondaryAction;
        var held = player.GetItemInHand(hand);
        InteractionResult result = InteractionResult.Pass;

        if (target is Interaction interaction)
        {
            result = interaction.Interact(player, hand, packet.Location);
        }
        else if (target is NacreCraft.Game.World.Entity.Decoration.ItemFrame itemFrame)
        {
            result = itemFrame.Interact(player, hand);
        }
        else if (target is NacreCraft.Game.World.Entity.Decoration.LeashFenceKnotEntity knot)
        {
            result = knot.Interact(player, hand);
        }
        else if (target is NacreCraft.Game.World.Entity.Decoration.ArmorStand armorStand)
        {
            var isNameTag = !held.IsEmpty() && held.GetItem() is NameTagItem;
            if (!isNameTag) result = armorStand.Interact(player, hand, packet.Location);
            if (!result.ConsumesAction) result = HandleLeashInteraction(level, player, hand, target);
            if (!result.ConsumesAction && isNameTag && held.GetItem() is NameTagItem nameTag)
                result = nameTag.InteractLivingEntity(held, player, armorStand);
        }
        else if (target is LivingEntity living)
        {
            if (!living.IsAlive()) return;
            //Mob important interactions: name tag first, then the base leash logic, then the mob's own interaction
            if (!held.IsEmpty() && held.GetItem() is NameTagItem nameTag)
                result = nameTag.InteractLivingEntity(held, player, living);
            if (!result.ConsumesAction)
                result = HandleLeashInteraction(level, player, hand, target);
            if (!result.ConsumesAction)
                result = Bucketable.TryBucketMobPickup(player, hand, living) ?? InteractionResult.Pass;
            if (!result.ConsumesAction && living is Mob mob)
                result = mob.MobInteract(player, hand);
        }
        else
        {
            result = HandleLeashInteraction(level, player, hand, target);
        }

        if (result is InteractionResult.SuccessResult success)
        {
            if (success.WasItemInteraction() && success.HeldItemTransformedTo() is { } transformed)
                player.SetItemInHand(hand, transformed);
            player.ContainerMenu?.BroadcastChanges();
        }
        Log.Debug($"Interact entity target={packet.EntityId} type={target.Id} hand={hand} secondary={secondary} result={result.GetType().Name} profile={_profile.Name}");
    }

    //HandleSpectatorAction switches or clears the spectator camera, maps to vanilla handleSpectatorAction
    public void HandleSpectatorAction(ServerboundSpectatorActionPacket packet)
    {
        var player = Player;
        if (player is null || !player.IsSpectator()) return;
        if (packet.SpectateEntityId is not { } targetId)
        {
            player.SetCamera(null);
            return;
        }
        if (targetId == player.EntityId) return;
        var target = ResolveEntityById(targetId);
        if (target is null || target.IsRemoved) return;
        if (target.Type is { TrackingRangeChunks: 0 } || !target.IsPickable) return;
        if (!ReferenceEquals(player.Level, target.Level)) return;
        if (!player.Level.WorldBorder.IsWithinBounds(target.BlockPosition())) return;
        if (!player.CanInteractWithEntity(target, 3.0)) return;
        player.SetCamera(target);
    }
    //HandlePlayerAbilities client reports starting/stopping flight, maps to vanilla handlePlayerAbilities
    //Without mayfly permission the report is treated as not flying; a survival client editing the packet cannot fly
    public void HandlePlayerAbilities(ServerboundPlayerAbilitiesPacket packet)
    {
        if (Player is not { } player) return;
        player.Abilities.Flying = packet.IsFlying && player.Abilities.MayFly;
    }
    //HandlePlayerCommand player state switches, maps to vanilla handlePlayerCommand
    public void HandlePlayerCommand(ServerboundPlayerCommandPacket packet)
    {
        var player = Player;
        if (player is null) return;
        switch (packet.Action)
        {
            case PlayerCommandAction.StopSleeping:
                if (player.IsSleeping)
                {
                    player.IsSleeping = false;
                    player.SleepTimer = 0;
                }
                return;
            case PlayerCommandAction.StartSprinting:
                player.SetSprinting(true);
                return;
            case PlayerCommandAction.StopSprinting:
                player.SetSprinting(false);
                return;
            case PlayerCommandAction.StartRidingJump:
                if (player.Vehicle is PlayerRideableJumping jumping) jumping.HandleStartJump(packet.Data);
                return;
            case PlayerCommandAction.StopRidingJump:
                if (player.Vehicle is PlayerRideableJumping stopJumping) stopJumping.HandleStopJump();
                return;
            case PlayerCommandAction.OpenInventory:
                if (player.Vehicle is HasCustomInventoryScreen screen) screen.OpenCustomInventoryScreen(player);
                return;
            case PlayerCommandAction.StartFallFlying:
                if (player.Vehicle is not null || player.OnGround || player.IsInWater || player.IsFallFlying) return;
                var chest = player.GetItemBySlot(EquipmentSlot.CHEST);
                if (chest.IsEmpty() || chest.GetItem().Id.Path != "elytra") return;
                player.IsFallFlying = true;
                return;
        }
    }

    //HandlePlayerInput player keyboard input; the sneak state is driven by the input bit, maps to vanilla handlePlayerInput setting the shift key state
    //Sprint is not handled here but managed by the player_command start/stop action; otherwise the input bit would override an active sprint
    public void HandlePlayerInput(ServerboundPlayerInputPacket packet)
    {
        Player?.SetSneaking(packet.Input.Shift);
    }
    public void HandleSetCarriedItem(ServerboundSetCarriedItemPacket packet)
    {
        var player = Player;
        if (player is null) return;
        //Not applying the slot would make later placement and use keep reading the old slot's item, mismatching the client's actual held item
        if (packet.Slot >= 0 && packet.Slot < PlayerInventory.HotbarSlots)
        {
            player.Inventory.SelectedSlot = packet.Slot;
            return;
        }
        Log.Warning($"Hotbar slot out of range {packet.Slot} profile={_profile.Name}");
        player.Disconnect("Invalid hotbar selection (Hacking?)");
    }

    //HandleSetCreativeModeSlot creative inventory slot set, maps to vanilla handleSetCreativeModeSlot
    //slotNum<0 means dropping an item; this project has no world drop entities yet, so the drop branch is ignored
    //Slot validation 1-45 and the count cap align with vanilla; changes are broadcast after setting
    public void HandleSetCreativeModeSlot(ServerboundSetCreativeModeSlotPacket packet)
    {
        var player = Player;
        if (player?.ContainerMenu is not { } menu || player.GameType != GameType.Creative) return;
        var validSlot = packet.SlotNum >= 1 && packet.SlotNum < menu.Slots.Count;
        var validData = packet.Stack.IsEmpty()
            || packet.Stack.GetCount() <= packet.Stack.GetItem().GetDefaultMaxStackSize();
        if (validSlot && validData)
        {
            menu.GetSlot(packet.SlotNum).Set(packet.Stack);
            menu.BroadcastChanges();
        }
        else if (!validSlot && packet.SlotNum < 0 && validData && !packet.Stack.IsEmpty())
        {
            player.Drop(packet.Stack.Copy(), randomly: true, thrownFromHand: true);
        }
    }
    //HandleSignUpdate applies the four edited sign lines after verifying the edit lock, maps to vanilla handleSignUpdate
    public void HandleSignUpdate(ServerboundSignUpdatePacket packet)
    {
        var player = Player;
        if (player is null || player.Level is not ServerLevel level) return;
        if (level.GetBlockEntity<SignBlock.SignEntity>(packet.Pos) is not { } sign) return;
        if (sign.IsWaxed || sign.GetPlayerWhoMayEdit() != player.Uuid)
        {
            Log.Warning($"Sign update rejected non-editable sign pos={packet.Pos} profile={_profile.Name}");
            return;
        }
        var lines = new[] { packet.Line0, packet.Line1, packet.Line2, packet.Line3 };
        var filtering = player.IsTextFilteringEnabled();
        sign.UpdateText(text =>
        {
            for (var i = 0; i < 4; i++)
            {
                var clean = StripFormatting(lines[i]);
                var style = text.GetMessage(i, filtering).Style;
                text = text.SetMessage(i, Component.Literal(clean).WithStyle(style));
            }
            return text;
        }, packet.IsFrontText);
        sign.SetAllowedPlayerEditor(null);
    }

    //StripFormatting removes legacy section-sign formatting codes from sign input, maps to ChatFormatting.stripFormatting
    private static string StripFormatting(string input)
    {
        if (input.IndexOf('§') < 0) return input;
        var builder = new System.Text.StringBuilder(input.Length);
        for (var i = 0; i < input.Length; i++)
        {
            if (input[i] == '§' && i + 1 < input.Length) { i++; continue; }
            builder.Append(input[i]);
        }
        return builder.ToString();
    }

    //HandleUseItem player using an item into the air, maps to vanilla handleUseItem
    //Takes the item from the corresponding hand, ignores an empty stack, and corrects rotation from the client report
    //Throwable items are released here; other item use behavior awaits the item system
    public void HandleUseItem(ServerboundUseItemPacket packet)
    {
        var player = Player;
        if (player is null) return;
        //Using into the air also carries a block change sequence and must likewise end the client prediction
        AckBlockChanges(packet.Sequence);
        var stack = packet.Hand == InteractionHand.OffHand
            ? player.Inventory.GetItem(PlayerInventory.OffhandSlot)
            : player.Inventory.GetSelectedItem();
        if (stack.IsEmpty()) return;
        var yRot = Mth.WrapDegrees(packet.YRot);
        var xRot = Mth.WrapDegrees(packet.XRot);
        if (yRot != player.Yaw || xRot != player.Pitch)
        {
            player.Yaw = yRot;
            player.Pitch = xRot;
        }
        //Snowballs, eggs, ender pearls and fireballs are thrown directly, maps to spawnProjectileFromRotation in vanilla SnowballItem.use
        if (player.Level is ServerLevel level)
        {
            if (stack.GetItem() is ProjectileItem projectileItem && level is PersistentServerLevel persistentLevel)
            {
                projectileItem.Use(persistentLevel, player, stack);
                //Creative throws are not consumed, maps to the vanilla abilities.instabuild branch
                if (player.GameType != GameType.Creative)
                {
                    stack.SetCount(stack.GetCount() - 1);
                    player.ContainerMenu?.SendAllDataToRemote();
                }
            }
            else if (stack.GetItem() is IItemBehaviour behaviour)
            {
                var result = behaviour.Use(level, player, packet.Hand, stack);
                if (result is InteractionResult.SuccessResult && behaviour.GetUseDuration(stack, player) > 0)
                    player.StartUsingItem(packet.Hand);
            }
        }
        Log.Debug($"Use item {stack.GetItem().Id} hand={packet.Hand} sequence={packet.Sequence} profile={_profile.Name}");
    }
    //HandleTeleportToEntityPacket spectator teleport to an entity, maps to vanilla handleTeleportToEntityPacket
    public void HandleTeleportToEntityPacket(ServerboundTeleportToEntityPacket packet)
    {
        var player = Player;
        if (player is null || !player.IsSpectator()) return;
        if (player.Level is not PersistentServerLevel level) return;
        if (level.GetEntity(packet.Uuid) is not { } target || target.IsRemoved) return;
        player.TeleportTo(target.Pos, target.YRot, target.XRot);
    }

    //HandlePaddleBoat rowing input, maps to vanilla handlePaddleBoat
    public void HandlePaddleBoat(ServerboundPaddleBoatPacket packet)
    {
        var player = Player;
        if (player?.Vehicle is NacreCraft.Game.World.Entity.Vehicle.Boat.AbstractBoat boat)
            boat.SetPaddleState(packet.Left, packet.Right);
    }

    //HandleMoveVehicle vehicle movement reported by the controlling passenger, maps to vanilla handleMoveVehicle
    public void HandleMoveVehicle(ServerboundMoveVehiclePacket packet)
    {
        var player = Player;
        if (player?.Vehicle is not { } vehicle) return;
        if (!ReferenceEquals(vehicle.GetFirstPassenger(), player)) return;
        if (double.IsNaN(packet.X) || double.IsNaN(packet.Y) || double.IsNaN(packet.Z)
            || double.IsInfinity(packet.X) || double.IsInfinity(packet.Y) || double.IsInfinity(packet.Z)
            || float.IsNaN(packet.YRot) || float.IsNaN(packet.XRot)) return;
        var dx = packet.X - vehicle.Pos.X;
        var dy = packet.Y - vehicle.Pos.Y;
        var dz = packet.Z - vehicle.Pos.Z;
        //Reject absurd jumps similar to the vanilla 100-block vehicle movement cap
        if (dx * dx + dy * dy + dz * dz > 10000.0) return;
        vehicle.SetPos(packet.X, packet.Y, packet.Z);
        vehicle.YRot = packet.YRot;
        vehicle.XRot = packet.XRot;
        vehicle.OnGround = packet.OnGround;
    }
    public void HandleAcceptPlayerLoad(ServerboundPlayerLoadedPacket packet)
    {
        //Signal that the client finished loading terrain and entered the world
        Log.Info($"Client finished loading and entered the world profile={_profile.Name}");
    }
    //HandleRecipeBookSeenRecipePacket clears the new-recipe highlight for the opened display, maps to vanilla handler
    public void HandleRecipeBookSeenRecipePacket(ServerboundRecipeBookSeenRecipePacket packet)
    {
        var player = Player;
        if (player is null) return;
        var info = RecipeManager.Active?.GetRecipeFromDisplay(packet.Recipe);
        if (info is null) return;
        player.RecipeBook.MarkSeen(info.Display.Id);
    }
    //HandleBundleItemSelectedPacket toggles the selected bundle entry in the open menu, maps to vanilla handler
    public void HandleBundleItemSelectedPacket(ServerboundSelectBundleItemPacket packet)
        => Player?.ContainerMenu?.SetSelectedBundleItemIndex(packet.SlotId, packet.SelectedItemIndex);
    //HandleRecipeBookChangeSettingsPacket updates the open/filtering flags of one recipe book type, maps to vanilla handler
    public void HandleRecipeBookChangeSettingsPacket(ServerboundRecipeBookChangeSettingsPacket packet)
    {
        if (Player is not { } player) return;
        if (packet.BookType is < 0 or > 3) return;
        player.RecipeBook.SetBookSetting(packet.BookType, packet.IsOpen, packet.IsFiltering);
    }
    //HandleSeenAdvancements records the selected advancement tab, maps to vanilla handleSeenAdvancements
    public void HandleSeenAdvancements(ServerboundSeenAdvancementsPacket packet)
    {
        var player = Player;
        if (player is null) return;
        if (packet.Action == 0 && packet.Tab is { } tab)
            player.Advancements.SetSelectedTab(tab);
    }
    //HandleCustomCommandSuggestions client requests command completion with tab; the server computes and replies with a suggestions packet
    //Vanilla has the same-named method; without implementing this the client is left with local completion only (literals and coordinates) and shows none of the entity/item candidates
    public void HandleCustomCommandSuggestions(ServerboundCommandSuggestionPacket packet)
    {
        var player = Player;
        if (player is null || Commands is null) return;
        var suggestions = Commands.GetCompletions(player, packet.Command);
        //For troubleshooting missing time completion; only logs for the time command and will be removed once located
        if (packet.Command.StartsWith("time", StringComparison.OrdinalIgnoreCase))
            Log.Info($"Command suggestions request id={packet.Id} command=\"{packet.Command}\" candidates={suggestions.List.Count} range=[{suggestions.Range.Start},{suggestions.Range.Length}]");
        var entries = new List<CommandSuggestionEntry>(suggestions.List.Count);
        foreach (var suggestion in suggestions.List)
            entries.Add(new CommandSuggestionEntry(suggestion.Text, suggestion.Tooltip as Component));
        player.Connection.Send(new ClientboundCommandSuggestionsPacket(
            packet.Id, suggestions.Range.Start, suggestions.Range.Length, entries));
    }
    //HandleSetCommandBlock applies a command block edit, maps to vanilla handleSetCommandBlock
    //Only game masters may edit; a missing block entity means the block was replaced, so the packet is dropped silently
    public void HandleSetCommandBlock(ServerboundSetCommandBlockPacket packet)
    {
        var player = Player;
        if (player is null || !player.HasPermissions((int)NacreCraft.Registry.PermissionLevel.Gamemasters)) return;
        if (player.Level is not ServerLevel level) return;
        if (level.GetBlockEntity<NacreCraft.Game.World.Level.Block.CommandBlockEntity>(packet.Pos) is not { } entity)
            return;
        entity.SetCommand(packet.Command);
        entity.SetTrackOutput(packet.TrackOutput);
        entity.SetConditional(packet.Conditional);
        entity.SetAutomatic(packet.Automatic);
        entity.SetMode(packet.Mode);
        //Echo the updated state back so the editing client sees the stored values
        level.BlockEntityChanged(packet.Pos);
    }
    //HandleSetCommandMinecart edits the command block state inside a command minecart, maps to vanilla handleSetCommandMinecart
    public void HandleSetCommandMinecart(ServerboundSetCommandMinecartPacket packet)
    {
        var player = Player;
        if (player is null) return;
        if (!player.HasPermissions((int)PermissionLevel.Gamemasters))
        {
            player.SendSystemMessage(Component.Translatable("advMode.notAllowed"));
            return;
        }
        if (player.Level is not ServerLevel level) return;
        if (ResolveEntityById(packet.Entity) is not NacreCraft.Game.World.Entity.Vehicle.Minecart.MinecartCommandBlock cart)
            return;
        var commandBlock = cart.CommandBlock;
        commandBlock.SetCommand(packet.Command);
        commandBlock.SetTrackOutput(packet.TrackOutput);
        if (!packet.TrackOutput) commandBlock.SetLastOutput(null);
        var enabled = level.GameRules?.GetBool(NacreCraft.Game.World.Level.GameRules.CommandBlocksWork) ?? true;
        if (enabled) cart.OnCommandBlockUpdated(level);
        if (!string.IsNullOrEmpty(packet.Command))
            player.SendSystemMessage(Component.Translatable(enabled ? "advMode.setCommand.success" : "advMode.setCommand.disabled", packet.Command ?? ""));
    }
    //HandlePickItemFromBlock middle-click pick block, maps to vanilla handlePickItemFromBlock following tryPickItem
    //The IncludeData variant carrying block entity data will be extended once block entity component serialization is complete
    public void HandlePickItemFromBlock(ServerboundPickItemFromBlockPacket packet)
    {
        var player = Player;
        if (player?.Level is not ServerLevel level) return;
        var state = level.GetBlockState(packet.Pos);
        //States without an Owner such as unloaded chunks or air are ignored
        if (state is not { } blockState || blockState.Owner is not BlockBehaviour behaviour
            || blockState.IsAir) return;
        //Blocks with block entity data such as banners, shields and loot containers supply a custom clone stack
        var stack = behaviour.GetCloneItemStack(level, packet.Pos, blockState);
        if (stack.IsEmpty()) return;
        var inventory = player.Inventory;
        //Vanilla tryPickItem order: find the same item in the whole inventory -> switch to it if in the hotbar, swap it out if in the main inventory -> only give a new one if neither and in creative mode
        var matching = inventory.FindSlotMatchingItem(stack);
        if (matching != -1)
        {
            if (matching < PlayerInventory.HotbarSlots) inventory.SelectedSlot = matching;
            else inventory.PickSlot(matching);
        }
        else if (inventory.InfiniteMaterials)
        {
            inventory.AddAndPickItem(stack);
        }
        _connection.Send(new ClientboundSetHeldSlotPacket(inventory.SelectedSlot));
        player.ContainerMenu?.BroadcastChanges();
    }

    //HandlePickItemFromEntity middle-click pick entity, maps to vanilla handlePickItemFromEntity
    public void HandlePickItemFromEntity(ServerboundPickItemFromEntityPacket packet)
    {
        var player = Player;
        if (player is null || player.Level is not ServerLevel) return;
        var entity = ResolveEntityById(packet.Id);
        if (entity is null || !player.CanInteractWithEntity(entity, 3.0)) return;
        var stack = PickResultOf(entity);
        if (stack is not null && !stack.IsEmpty()) PickItem(player, stack);
    }

    //PickResultOf maps an entity to the item given by middle click
    private static ItemStack? PickResultOf(NacreCraft.Registry.Entity entity)
    {
        switch (entity)
        {
            case NacreCraft.Game.World.Entity.Decoration.ItemFrame frame:
                return frame.GetPickResult();
            case NacreCraft.Game.World.Entity.Decoration.ArmorStand stand:
                return stand.GetPickResult();
            case NacreCraft.Game.World.Entity.Decoration.LeashFenceKnotEntity knot:
                return knot.GetPickResult();
            case NacreCraft.Game.World.Entity.Vehicle.VehicleEntity vehicle:
                return vehicle.GetPickResult();
            case Mob mob:
                if (mob.Type is null) return null;
                foreach (var pair in BuiltInRegistries.ITEM.EntrySet)
                {
                    if (pair.Value is SpawnEggItem egg && ReferenceEquals(egg.EntityType, mob.Type))
                        return new ItemStack(egg.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
                }
                return null;
            default:
                return null;
        }
    }

    //PickItem switches to an existing matching slot or gives a copy in creative, maps to vanilla tryPickItem
    private void PickItem(ServerPlayer player, ItemStack stack)
    {
        var inventory = player.Inventory;
        var slot = inventory.FindSlotMatchingItem(stack);
        if (slot != -1)
        {
            if (slot < PlayerInventory.HotbarSlots) inventory.SelectedSlot = slot;
            else inventory.PickSlot(slot);
        }
        else if (player.HasInfiniteMaterials())
        {
            inventory.AddAndPickItem(stack.Copy());
        }
        player.Connection.Send(new ClientboundSetHeldSlotPacket(inventory.SelectedSlot));
        player.ContainerMenu?.BroadcastChanges();
    }
    //HandleRenameItem updates the anvil name field, maps to vanilla handleRenameItem
    public void HandleRenameItem(ServerboundRenameItemPacket packet)
    {
        var player = Player;
        if (player?.ContainerMenu is not AnvilMenu menu) return;
        if (!menu.StillValid(player))
        {
            Log.Debug($"Player interacted with invalid anvil menu profile={_profile.Name}");
            return;
        }
        if (menu.SetItemName(packet.Name)) menu.BroadcastChanges();
    }

    //HandleSetBeaconPacket applies the chosen beacon effects and consumes the payment item, maps to vanilla handleSetBeaconPacket
    public void HandleSetBeaconPacket(ServerboundSetBeaconPacket packet)
    {
        var player = Player;
        if (player?.ContainerMenu is not BeaconMenu menu) return;
        if (!menu.StillValid(player))
        {
            Log.Debug($"Player interacted with invalid beacon menu profile={_profile.Name}");
            return;
        }
        var primary = BeaconMenu.DecodePacketEffect(packet.Primary);
        var secondary = BeaconMenu.DecodePacketEffect(packet.Secondary);
        if (menu.UpdateEffects(primary, secondary))
        {
            menu.BroadcastChanges();
        }
        else
        {
            Log.Warning($"Player tried to set invalid beacon effects profile={_profile.Name}");
            player.Disconnect("Invalid beacon effects");
        }
    }

    //HandleSetGameRule validates and applies rule values, maps to vanilla handleSetGameRule
    public void HandleSetGameRule(ServerboundSetGameRulePacket packet)
    {
        var player = Player;
        if (player is null) return;
        if (!player.HasPermissions((int)PermissionLevel.Gamemasters))
        {
            Log.Warning($"Player tried to set game rule values without permission profile={_profile.Name}");
            return;
        }
        var server = player.Server;
        if (server is null) return;
        var rules = packet.Entries as IReadOnlyList<GameRuleEntryData>;
        if (rules is null) return;
        foreach (var entry in rules)
        {
            var rule = NacreCraft.Game.World.Level.GameRules.Find(entry.Key.ToString());
            if (rule is null)
            {
                Log.Warning($"Received request to set unknown game rule: {entry.Key}");
                continue;
            }
            object? parsed = null;
            if (rule.Type == NacreCraft.Registry.GameRuleType.Bool)
            {
                if (bool.TryParse(entry.Value, out var b)) parsed = b;
            }
            else if (int.TryParse(entry.Value, out var i) && i >= rule.Min && i <= rule.Max)
            {
                parsed = i;
            }
            if (parsed is null) continue;
            server.GameRules.SetRule(rule, parsed);
            server.Notifications?.OnGameRuleChanged(rule, parsed);
            var valueText = parsed is bool flag ? (flag ? "true" : "false") : parsed.ToString() ?? "";
            foreach (var op in server.PlayerList.Players)
            {
                if (!server.OpList.IsOp(op.Profile)) continue;
                op.SendSystemMessage(Component.Translatable("commands.gamerule.set", rule.Id.ToString(), valueText));
            }
        }
    }
    //HandleSetStructureBlock writes the fields the structure block screen sent, then runs the requested action
    //Maps to vanilla handleSetStructureBlock; the save/load/scan results go back as the same translation keys
    public void HandleSetStructureBlock(ServerboundSetStructureBlockPacket packet)
    {
        var player = Player;
        if (player is null || !player.HasPermissions((int)NacreCraft.Registry.PermissionLevel.Gamemasters)) return;
        if (player.Level is not ServerLevel level) return;
        if (level.GetBlockEntity<StructureBlockEntity>(packet.Pos) is not { } structure) return;

        structure.SetMode(packet.Mode);
        structure.SetStructureName(packet.Name);
        structure.SetOffset(packet.Offset);
        structure.SetSize(packet.Size);
        structure.SetMirror(packet.Mirror);
        structure.SetRotation(packet.Rotation);
        structure.SetMetaData(packet.Data);
        structure.SetIgnoreEntities(packet.IgnoreEntities);
        structure.SetStrict(packet.Strict);
        structure.SetShowAir(packet.ShowAir);
        structure.SetShowBoundingBox(packet.ShowBoundingBox);
        structure.SetIntegrity(packet.Integrity);
        structure.SetSeed(packet.Seed);

        if (!structure.HasStructureName)
        {
            player.SendSystemMessage(Component.Translatable("structure_block.invalid_structure_name", packet.Name));
        }
        else
        {
            var name = structure.Name;
            switch (packet.UpdateType)
            {
                case StructureBlockEntity.UpdateType.SaveArea:
                    player.SendSystemMessage(structure.SaveStructure(true)
                        ? Component.Translatable("structure_block.save_success", name)
                        : Component.Translatable("structure_block.save_failure", name));
                    break;
                case StructureBlockEntity.UpdateType.LoadArea:
                    if (!structure.IsStructureLoadable())
                        player.SendSystemMessage(Component.Translatable("structure_block.load_not_found", name));
                    else if (structure.PlaceStructureIfSameSize(level))
                        player.SendSystemMessage(Component.Translatable("structure_block.load_success", name));
                    else
                        player.SendSystemMessage(Component.Translatable("structure_block.load_prepare", name));
                    break;
                case StructureBlockEntity.UpdateType.ScanArea:
                    player.SendSystemMessage(structure.DetectSize()
                        ? Component.Translatable("structure_block.size_success", name)
                        : Component.Translatable("structure_block.size_failure"));
                    break;
            }
        }
        level.BlockEntityChanged(packet.Pos);
    }
    //HandleSetTestBlock edits a test block's mode and message, maps to vanilla handleSetTestBlock
    public void HandleSetTestBlock(ServerboundSetTestBlockPacket packet)
    {
        var player = Player;
        if (player is null || !player.HasPermissions((int)PermissionLevel.Gamemasters)) return;
        if (player.Level is not ServerLevel level) return;
        if (packet.Position is not BlockPos pos || packet.Mode is not int modeId) return;
        if (level.GetBlockEntity<TestBlockEntity>(pos) is not { } testBlock) return;
        var mode = (NacreCraft.Registry.Enums.TestBlockMode)modeId;
        testBlock.SetMode(mode);
        testBlock.SetMessage(packet.Message);
        level.BlockEntityChanged(pos);
    }
    //HandleTestInstanceBlockAction queries or edits a test instance block, maps to vanilla handleTestInstanceBlockAction
    public void HandleTestInstanceBlockAction(ServerboundTestInstanceBlockActionPacket packet)
    {
        var player = Player;
        if (player is null || !player.HasPermissions((int)PermissionLevel.Gamemasters)) return;
        if (player.Level is not ServerLevel level) return;
        if (packet.Pos is not BlockPos pos || packet.Action is not int action || packet.Data is not TestInstanceBlockData data)
            return;
        if (level.GetBlockState(pos) is not { } state || state.Owner is not TestInstanceBlock) return;
        if (level.GetBlockEntity<BlockEntity>(pos) is null) return;
        if (action is 0 or 1)
        {
            var instance = data.Test is { } testId
                ? NacreCraft.Game.GameTest.Framework.TestRegistries.GetInstance(testId)
                : null;
            var status = instance is null
                ? Component.Translatable("test_instance.description.no_test")
                : Component.Translatable("test_instance.description.test", instance.Structure().ToString());
            Vec3i? size = action == 1 ? data.Size : null;
            object? sizeObject = size;
            player.Connection.Send(new ClientboundTestInstanceBlockStatus(status, sizeObject!));
            return;
        }
        var entity = NacreCraft.Game.GameTest.Framework.TestInstanceBlockEntity.GetOrCreate(level, pos);
        if (data.Test is { } id) entity.TestId = id;
        entity.Size = data.Size;
        entity.Rotation = (NacreCraft.Game.World.Level.LevelGen.Structure.Rotation)data.Rotation;
        entity.IgnoreEntities = data.IgnoreEntities;
        entity.CurrentStatus = (NacreCraft.Game.GameTest.Framework.TestInstanceBlockEntity.Status)data.Status;
        entity.ErrorMessage = data.ErrorMessage?.GetString();
        switch (action)
        {
            case 3:
                entity.ResetTest();
                break;
            case 4:
            case 5:
            case 6:
                entity.PlaceStructure();
                break;
        }
        level.BlockEntityChanged(pos);
    }
    public void HandleSelectTrade(ServerboundSelectTradePacket packet)
    {
        var player = Player;
        if (player?.ContainerMenu is not MerchantMenu menu) return;
        if (!menu.StillValid(player)) return;
        menu.SetSelectionHint(packet.Item);
        menu.TryMoveItems(packet.Item);
        menu.BroadcastChanges();
    }
    //HandleEditBook updates a writable book or signs it into a written book, maps to vanilla handleEditBook
    public void HandleEditBook(ServerboundEditBookPacket packet)
    {
        var player = Player;
        if (player is null) return;
        var slot = packet.Slot;
        if (!((slot >= 0 && slot < PlayerInventory.HotbarSlots) || slot == PlayerInventory.OffhandSlot)) return;
        var held = player.Inventory.GetItem(slot);
        if (held.IsEmpty() || held.Get<object>(DataComponents.WRITABLE_BOOK_CONTENT) is null) return;
        var pages = packet.Pages;
        if (pages.Count > WritableBookContent.MaxPages) return;
        foreach (var page in pages)
            if (page.Length > WritableBookContent.PageEditLength) return;
        if (packet.Title is not null)
        {
            if (packet.Title.Length > WrittenBookContent.TitleMaxLength) return;
            var writtenBookItem = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("written_book"));
            if (writtenBookItem is null) return;
            var written = held.TransmuteCopy(writtenBookItem, 1);
            written.Remove<object>(DataComponents.WRITABLE_BOOK_CONTENT);
            var bookPages = new List<Filterable<Component>>(pages.Count);
            foreach (var page in pages)
                bookPages.Add(Filterable<Component>.PassThrough(Component.Literal(page)));
            var content = new WrittenBookContent(Filterable<string>.PassThrough(packet.Title), player.Profile.Name, 0,
                bookPages, true);
            written.Set<object>(DataComponents.WRITTEN_BOOK_CONTENT, content);
            player.Inventory.SetItem(slot, written);
        }
        else
        {
            var filterable = new List<Filterable<string>>(pages.Count);
            foreach (var page in pages)
                filterable.Add(Filterable<string>.PassThrough(page));
            held.Set<object>(DataComponents.WRITABLE_BOOK_CONTENT, new WritableBookContent(filterable));
            player.Inventory.SetItem(slot, held);
        }
        player.ContainerMenu?.BroadcastChanges();
    }
    //HandleEntityTagQuery sends the entity NBT to game masters, maps to vanilla handleEntityTagQuery
    public void HandleEntityTagQuery(ServerboundEntityTagQueryPacket packet)
    {
        var player = Player;
        if (player is null || !player.HasPermissions((int)PermissionLevel.Gamemasters)) return;
        if (player.Level is not ServerLevel) return;
        var entity = ResolveEntityById(packet.EntityId);
        if (entity is null) return;
        var tag = new NacreCraft.Nbt.CompoundTag();
        entity.SaveWithoutId(tag);
        player.Connection.Send(new ClientboundTagQueryPacket(packet.TransactionId, tag));
    }
    //HandleContainerSlotStateChanged toggles a crafter slot's enabled state, maps to vanilla handleContainerSlotStateChanged
    public void HandleContainerSlotStateChanged(ServerboundContainerSlotStateChangedPacket packet)
    {
        var player = Player;
        if (player is null || player.IsSpectator()) return;
        if (player.ContainerMenu is not CrafterMenu menu || packet.ContainerId != menu.ContainerId) return;
        menu.SetSlotState(packet.SlotId, packet.NewState);
    }
    //HandleBlockEntityTagQuery sends block entity NBT to game masters, maps to vanilla handleBlockEntityTagQuery
    public void HandleBlockEntityTagQuery(ServerboundBlockEntityTagQueryPacket packet)
    {
        var player = Player;
        if (player is null || !player.HasPermissions((int)PermissionLevel.Gamemasters)) return;
        if (player.Level is not ServerLevel level) return;
        if (packet.Pos is not BlockPos pos) return;
        var blockEntity = level.GetBlockEntity<BlockEntity>(pos);
        var tag = new NacreCraft.Nbt.CompoundTag();
        blockEntity?.SaveAdditional(tag);
        player.Connection.Send(new ClientboundTagQueryPacket(packet.TransactionId, tag));
    }

    //HandleSetJigsawBlock writes the connection fields the jigsaw screen sent, maps to vanilla handleSetJigsawBlock
    public void HandleSetJigsawBlock(ServerboundSetJigsawBlockPacket packet)
    {
        var player = Player;
        if (player is null || !player.HasPermissions((int)NacreCraft.Registry.PermissionLevel.Gamemasters)) return;
        if (player.Level is not ServerLevel level) return;
        if (level.GetBlockEntity<JigsawBlockEntity>(packet.Pos) is not { } jigsaw) return;
        jigsaw.SetName(packet.Name);
        jigsaw.SetTarget(packet.Target);
        jigsaw.SetPool(packet.Pool);
        jigsaw.SetFinalState(packet.FinalState);
        jigsaw.SetJoint(packet.Joint);
        jigsaw.SetPlacementPriority(packet.PlacementPriority);
        jigsaw.SetSelectionPriority(packet.SelectionPriority);
        level.BlockEntityChanged(packet.Pos);
    }

    //HandleJigsawGenerate assembles the pool into the world from that block, maps to vanilla handleJigsawGenerate
    public void HandleJigsawGenerate(ServerboundJigsawGeneratePacket packet)
    {
        var player = Player;
        if (player is null || !player.HasPermissions((int)NacreCraft.Registry.PermissionLevel.Gamemasters)) return;
        if (player.Level is not ServerLevel level) return;
        level.GetBlockEntity<JigsawBlockEntity>(packet.Pos)?.Generate(level, packet.Levels, packet.KeepJigsaws);
    }
    //HandleChangeDifficulty changes the world difficulty for game masters, maps to vanilla handleChangeDifficulty
    public void HandleChangeDifficulty(ServerboundChangeDifficultyPacket packet)
    {
        var player = Player;
        if (player is null) return;
        if (!player.HasPermissions((int)PermissionLevel.Gamemasters))
        {
            Log.Warning($"Player tried to change difficulty without permission profile={_profile.Name}");
            return;
        }
        var difficulty = NacreCraft.Game.World.Level.Difficulty.ById(packet.Difficulty);
        if (difficulty is null) return;
        var server = player.Server;
        if (server is null) return;
        var levelData = server.LevelData;
        if (levelData.DifficultyLocked) return;
        if (levelData.DifficultyName.Equals(difficulty.Name, StringComparison.OrdinalIgnoreCase)) return;
        levelData.DifficultyName = difficulty.Name;
        foreach (var key in server.DimensionKeys)
            if (server.GetLevel(key) is { } level) level.DifficultyName = difficulty.Name;
        server.Settings.SetDifficulty(difficulty.Name);
        server.Settings.SaveCurrent();
        server.PlayerList.BroadcastAll(new ClientboundChangeDifficultyPacket(difficulty, levelData.DifficultyLocked));
    }
    //HandleChangeGameMode client switching game mode with F3+F4, requires permission level 2
    //The client entry is disabled by permission level; this is the server-side check against spoofing
    //After switching, only the operator is acked, maps to the private commands.gamemode.success.self message of vanilla F3+F4
    public void HandleChangeGameMode(ServerboundChangeGameModePacket packet)
    {
        if (Player is null || Players is null) return;
        if (!Player.HasPermissions(2)) return;
        if (Player.GameType == packet.Mode) return;
        Players.ChangeGameMode(Player, packet.Mode);
        Player.Connection.Send(new ClientboundSystemChatPacket(
            Component.Literal($"Your game mode has been set to {packet.Mode.Name}"), false));
    }
    //HandleLockDifficulty locks or unlocks the world difficulty, maps to vanilla handleLockDifficulty
    public void HandleLockDifficulty(ServerboundLockDifficultyPacket packet)
    {
        var player = Player;
        if (player is null || !player.HasPermissions((int)PermissionLevel.Gamemasters)) return;
        var server = player.Server;
        if (server is null) return;
        var levelData = server.LevelData;
        if (levelData.DifficultyLocked == packet.Locked) return;
        levelData.DifficultyLocked = packet.Locked;
        var difficulty = NacreCraft.Game.World.Level.Difficulty.ByName(levelData.DifficultyName)
                         ?? NacreCraft.Game.World.Level.Difficulty.Normal;
        server.PlayerList.BroadcastAll(new ClientboundChangeDifficultyPacket(difficulty, packet.Locked));
    }
    //HandleChatSessionUpdate stores the client's chat session report; key validation is not enabled in this server
    public void HandleChatSessionUpdate(ServerboundChatSessionUpdatePacket packet)
        => Log.Debug($"Chat session update profile={_profile.Name}");
    //HandleConfigurationAcknowledged is accepted during play when no reconfiguration was requested
    public void HandleConfigurationAcknowledged(ServerboundConfigurationAcknowledgedPacket packet)
        => Log.Debug($"Configuration acknowledged without pending switch profile={_profile.Name}");
    public void HandleChunkBatchReceived(ServerboundChunkBatchReceivedPacket packet)
        => Player?.ChunkSender?.OnChunkBatchReceived(packet.DesiredChunksPerTick);
    public void HandleDebugSubscriptionRequest(ServerboundDebugSubscriptionRequestPacket packet)
        => Player?.RequestDebugSubscriptions(packet.Subscriptions);
    //HandleClientTickEnd closes one client tick; movement tracking resets the known movement like vanilla
    public void HandleClientTickEnd(ServerboundClientTickEndPacket packet)
    {
        Player?.ResetKnownMovement();
    }

    //The following common packets drive client options and resource pack state
    public void HandleClientInformation(ServerboundClientInformationPacket packet)
    {
        var player = Player;
        if (player is null) return;
        var information = new ClientInformation(packet.Language, packet.ViewDistance, packet.ChatVisibility,
            packet.ChatColors, packet.ModelCustomisation, packet.MainHand, packet.TextFiltering, packet.AllowListing,
            packet.ParticleStatus);
        player.UpdateOptions(information);
    }
    //HandleCustomPayload logs client plugin messages; no server plugin channels consume them
    public void HandleCustomPayload(ServerboundCustomPayloadPacket packet)
        => Log.Debug($"Custom payload id={packet.Id} bytes={packet.Payload.Length} profile={_profile.Name}");
    public void HandleKeepAlive(ServerboundKeepAlivePacket packet)
    {
        //Logs the response id and associated player; when keepalive is abnormal this distinguishes a missing response from an unassociated player
        Log.Debug($"HandleKeepAlive received id={packet.Id} player={(Player is null ? "null" : Player.Profile.Name)}");
        Player?.HandleKeepAliveResponse(packet.Id);
    }
    //HandlePong records the latency probe response, maps to vanilla handlePongResponse
    public void HandlePong(ServerboundPongPacket packet)
    {
        Log.Debug($"Pong received id={packet.Id} profile={_profile.Name}");
    }
    //HandleResourcePack tracks client pack status and disconnects required pack rejection, maps to vanilla handleResourcePackResponse
    public void HandleResourcePack(ServerboundResourcePackPacket packet)
    {
        var player = Player;
        if (player is null) return;
        player.HandleResourcePackStatus(packet.Id, packet.Action);
        if (packet.Action == ResourcePackAction.Declined && player.Server?.IsResourcePackRequired() == true)
        {
            Log.Info($"Disconnecting {_profile.Name} due to resource pack {packet.Id} rejection");
            player.Disconnect(Component.Translatable("multiplayer.requiredTexturePrompt.disconnect"));
        }
    }

    //HandleCustomClickAction logs the dialog custom action like vanilla until a dialog action registry exists
    public void HandleCustomClickAction(ServerboundCustomClickActionPacket packet)
        => Log.Debug($"Custom click action id={packet.Id} payload={packet.Payload.Length} profile={_profile.Name}");

    //Inherited from ServerCookiePacketListener
    //HandleCookieResponse rejects unsolicited cookie responses like vanilla
    public void HandleCookieResponse(ServerboundCookieResponsePacket packet)
        => Player?.Disconnect("multiplayer.disconnect.unexpected_query_response");

    //Inherited from ServerPingPacketListener
    //The client's PingDebugMonitor periodically sends ping_request; the same timestamp is echoed back for the client to compute round-trip latency
    //The play pong protocol id differs from Status; the current outbound protocol table assigns the ID by packet class, so it need not be specified here
    public void HandlePingRequest(ServerboundPingRequestPacket packet)
        => Player?.Connection.Send(new ClientboundPongResponsePacket(packet.Time));

    public void OnDisconnect(string reason)
    {
        Log.Info($"play phase disconnect reason={reason} profile={_profile.Name}");
    }
}

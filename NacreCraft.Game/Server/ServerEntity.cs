using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util;
using AttributeInstance = NacreCraft.Registry.EntityAttribute.AttributeInstance;
using AttributeModifier = NacreCraft.Registry.EntityAttribute.AttributeModifier;

namespace NacreCraft.Game.Server;

//ServerEntity the server-side tracking state of one entity, maps to vanilla net.minecraft.server.level.ServerEntity
//Decides when position, rotation, metadata, attributes, equipment, passengers and velocity changes are sent to viewers.
//A Synchronizer supplied by the caller fans packets out to the tracking players; the legacy constructor without one keeps
//the state-machine helpers (LastPos/Tick/ShouldSendPosition) usable standalone for tests.
public sealed class ServerEntity
{
    //Position/rotation tolerances, maps to the vanilla constants
    public const double DeltaPositionTolerance = 7.62939453125E-6;
    public const float RotationTolerance = 1f;
    public const int ForcedPosUpdatePeriod = 60;
    public const int ForcedTeleportPeriod = 400;
    public const int TeleportThresholdBlocks = 8;
    private const double MotionEpsilon = 1.0E-7;
    private const double DeltaScale = 4096.0;
    private static readonly EquipmentSlot[] EquipmentSlots = Enum.GetValues<EquipmentSlot>();

    //Synchronizer fans built packets out to viewers, maps to vanilla ServerEntity.Synchronizer
    public interface Synchronizer
    {
        void SendToTrackingPlayers(Packet<ClientGamePacketListener> packet);
        void SendToTrackingPlayersAndSelf(Packet<ClientGamePacketListener> packet);
        void SendToTrackingPlayersFiltered(Packet<ClientGamePacketListener> packet, Predicate<ServerPlayer> filter);
    }

    private readonly ServerLevel? _level;
    private readonly Entity _entity;
    private readonly bool _trackDelta;
    private readonly Synchronizer? _synchronizer;

    private Vec3 _positionBase;
    private byte _lastSentYRot;
    private byte _lastSentXRot;
    private byte _lastSentYHeadRot;
    private Vec3 _lastSentMovement;
    private int _tickCount;
    private int _teleportDelay;
    private bool _wasOnGround;
    private bool _wasRiding;
    private List<int> _lastPassengers = new();
    private int _lastLeashHolderId;
    private Dictionary<EquipmentSlot, ItemStack> _lastEquipment = new();

    public ServerEntity(Entity entity, int updateInterval)
        : this(null, entity, updateInterval, true, null) { }

    public ServerEntity(Entity entity, int updateInterval, bool trackDelta, Synchronizer? synchronizer)
        : this(null, entity, updateInterval, trackDelta, synchronizer) { }

    public ServerEntity(ServerLevel? level, Entity entity, int updateInterval, bool trackDelta,
        Synchronizer? synchronizer)
    {
        _level = level;
        _entity = entity ?? throw new ArgumentNullException(nameof(entity));
        UpdateInterval = Math.Max(1, updateInterval);
        _trackDelta = trackDelta;
        _synchronizer = synchronizer;
        _positionBase = entity.Pos;
        LastPos = entity.Pos;
        _lastSentMovement = entity.Velocity;
        _lastSentYRot = Mth.PackDegrees(entity.YRot);
        _lastSentXRot = Mth.PackDegrees(entity.XRot);
        _lastSentYHeadRot = _lastSentYRot;
        _wasOnGround = entity.OnGround;
        _lastPassengers = entity.Passengers.Select(passenger => passenger.EntityId).ToList();
        _lastLeashHolderId = entity.GetLeashHolder()?.EntityId ?? 0;
        SnapshotEquipment(_lastEquipment);
    }

    //Entity the tracked entity
    public Entity Entity => _entity;

    //UpdateInterval ticks between position updates, 20 for most entities
    public int UpdateInterval { get; }

    //LastPos the last position sent or recorded as the update baseline
    public Vec3 LastPos { get; private set; }

    //TicksSinceLastUpdate ticks elapsed since a position update was emitted
    public int TicksSinceLastUpdate { get; private set; }

    //Tick advances the update interval, maps to vanilla ServerEntity.tick
    public void Tick()
    {
        TicksSinceLastUpdate++;
        _tickCount++;
    }

    //ShouldSendPosition whether enough ticks passed and the entity moved, maps to vanilla the position branch
    //Kept as the compact legacy entry point; SendChanges uses the same threshold with the full packet rules.
    public bool ShouldSendPosition()
    {
        if (TicksSinceLastUpdate < UpdateInterval) return false;
        TicksSinceLastUpdate = 0;
        var moved = _entity.Pos.DistanceToSqr(LastPos) > 0.0001;
        if (moved)
        {
            LastPos = _entity.Pos;
            _positionBase = _entity.Pos;
        }
        return moved;
    }

    public Vec3 GetPositionBase() => _positionBase;
    public Vec3 GetLastSentMovement() => _lastSentMovement;
    public float GetLastSentXRot() => Mth.UnpackDegrees(_lastSentXRot);
    public float GetLastSentYRot() => Mth.UnpackDegrees(_lastSentYRot);
    public float GetLastSentYHeadRot() => Mth.UnpackDegrees(_lastSentYHeadRot);

    //SendChanges emits one tracking round for this entity, maps to vanilla ServerEntity.sendChanges
    public void SendChanges()
    {
        if (_synchronizer is null) return;
        SendPassengersIfChanged();
        var entity = _entity;
        var currentPos = entity.Pos;
        var force = entity.IsRemoved || TicksSinceLastUpdate >= UpdateInterval;
        if (force && _tickCount > 0 && _tickCount % UpdateInterval != 0)
        {
            //A caller invoking SendChanges without matching Tick calls still gets one round; ticks are not reset
        }

        if (force || TicksSinceLastUpdate == 0)
        {
            var yRotByte = Mth.PackDegrees(entity.YRot);
            var xRotByte = Mth.PackDegrees(entity.XRot);
            var yRotChanged = Math.Abs((sbyte)(yRotByte - _lastSentYRot)) >= RotationTolerance
                              || Math.Abs(Mth.WrapDegrees(Mth.UnpackDegrees(yRotByte) - Mth.UnpackDegrees(_lastSentYRot))) >= RotationTolerance;
            var xRotChanged = Math.Abs(Mth.WrapDegrees(Mth.UnpackDegrees(xRotByte) - Mth.UnpackDegrees(_lastSentXRot))) >= RotationTolerance;
            var rotationChanged = yRotChanged || xRotChanged;

            if (entity.IsPassenger)
            {
                if (rotationChanged)
                {
                    _synchronizer.SendToTrackingPlayers(new ClientboundMoveEntityPacket.Rot(
                        entity.EntityId, yRotByte, xRotByte, entity.OnGround));
                    _lastSentYRot = yRotByte;
                    _lastSentXRot = xRotByte;
                }
                _positionBase = currentPos;
                LastPos = currentPos;
                _wasRiding = true;
            }
            else
            {
                _teleportDelay++;
                var moved = currentPos.DistanceToSqr(_positionBase);
                var needsPosition = moved >= DeltaPositionTolerance || _tickCount % ForcedPosUpdatePeriod == 0;
                var deltaX = currentPos.X - LastPos.X;
                var deltaY = currentPos.Y - LastPos.Y;
                var deltaZ = currentPos.Z - LastPos.Z;
                var largeDelta = Math.Abs(deltaX) > TeleportThresholdBlocks
                                 || Math.Abs(deltaY) > TeleportThresholdBlocks
                                 || Math.Abs(deltaZ) > TeleportThresholdBlocks;
                var onGroundChanged = _wasOnGround != entity.OnGround;
                Packet<ClientGamePacketListener>? movement = null;
                var sentPosition = false;
                var sentRotation = false;
                if (largeDelta || _teleportDelay > ForcedTeleportPeriod || _wasRiding || onGroundChanged)
                {
                    _wasOnGround = entity.OnGround;
                    _teleportDelay = 0;
                    movement = new ClientboundEntityPositionSyncPacket(entity.EntityId, currentPos,
                        entity.Velocity, entity.YRot, entity.XRot, entity.OnGround);
                    sentPosition = true;
                    sentRotation = true;
                }
                else if ((needsPosition && rotationChanged) || entity is Projectile)
                {
                    var xa = (short)(EncodeDelta(currentPos.X) - EncodeDelta(_positionBase.X));
                    var ya = (short)(EncodeDelta(currentPos.Y) - EncodeDelta(_positionBase.Y));
                    var za = (short)(EncodeDelta(currentPos.Z) - EncodeDelta(_positionBase.Z));
                    movement = new ClientboundMoveEntityPacket.PosRot(entity.EntityId, xa, ya, za,
                        yRotByte, xRotByte, entity.OnGround);
                    sentPosition = true;
                    sentRotation = true;
                }
                else if (needsPosition)
                {
                    var xa = (short)(EncodeDelta(currentPos.X) - EncodeDelta(_positionBase.X));
                    var ya = (short)(EncodeDelta(currentPos.Y) - EncodeDelta(_positionBase.Y));
                    var za = (short)(EncodeDelta(currentPos.Z) - EncodeDelta(_positionBase.Z));
                    movement = new ClientboundMoveEntityPacket.Pos(entity.EntityId, xa, ya, za, entity.OnGround);
                    sentPosition = true;
                }
                else if (rotationChanged)
                {
                    movement = new ClientboundMoveEntityPacket.Rot(entity.EntityId, yRotByte, xRotByte, entity.OnGround);
                    sentRotation = true;
                }

                var velocity = entity.Velocity;
                var velocityDelta = velocity.DistanceToSqr(_lastSentMovement);
                if (_trackDelta && (velocityDelta > MotionEpsilon && (velocityDelta > 0 || velocity.DistanceToSqr(Vec3.Zero) > 0)))
                {
                    _lastSentMovement = velocity;
                    _synchronizer.SendToTrackingPlayers(new ClientboundSetEntityMotionPacket(entity.EntityId, velocity));
                }

                if (movement is not null) _synchronizer.SendToTrackingPlayers(movement);
                SendDirtyEntityData();
                SendEquipmentIfChanged();
                SendLeashIfChanged();
                if (sentPosition)
                {
                    _positionBase = currentPos;
                    LastPos = currentPos;
                }
                if (sentRotation)
                {
                    _lastSentYRot = yRotByte;
                    _lastSentXRot = xRotByte;
                }
                _wasRiding = false;
            }

            var headRot = Mth.PackDegrees(entity.YRot);
            if (Math.Abs(Mth.WrapDegrees(Mth.UnpackDegrees(headRot) - Mth.UnpackDegrees(_lastSentYHeadRot))) >= RotationTolerance)
            {
                _synchronizer.SendToTrackingPlayers(new ClientboundRotateHeadPacket(entity.EntityId, headRot));
                _lastSentYHeadRot = headRot;
            }
            TicksSinceLastUpdate = 0;
        }
        else
        {
            SendDirtyEntityData();
            SendEquipmentIfChanged();
        }
    }

    private void SendPassengersIfChanged()
    {
        if (_synchronizer is null) return;
        var passengers = _entity.Passengers.Select(passenger => passenger.EntityId).ToList();
        if (passengers.SequenceEqual(_lastPassengers)) return;
        _lastPassengers = passengers;
        _synchronizer.SendToTrackingPlayers(new ClientboundSetPassengersPacket(_entity.EntityId, passengers.ToArray()));
    }

    private void SendLeashIfChanged()
    {
        if (_synchronizer is null) return;
        var holderId = _entity.GetLeashHolder()?.EntityId ?? 0;
        if (holderId == _lastLeashHolderId) return;
        _lastLeashHolderId = holderId;
        _synchronizer.SendToTrackingPlayers(new ClientboundSetEntityLinkPacket(_entity.EntityId, holderId));
    }

    private void SendDirtyEntityData()
    {
        if (_synchronizer is null) return;
        var entity = _entity;
        var values = entity.SyncedData.GetDirtyValues();
        if (values is { Count: > 0 })
        {
            var items = new EntityDataItem[values.Count];
            for (var i = 0; i < values.Count; i++)
            {
                var value = values[i];
                var serializer = EntityDataSerializers.Get(value.SerializerId);
                items[i] = new EntityDataItem(value.Index, value.SerializerId,
                    serializer?.Copy(value.Value) ?? value.Value);
            }
            _synchronizer.SendToTrackingPlayersAndSelf(new ClientboundSetEntityDataPacket(entity.EntityId, items));
            entity.SyncedData.ClearDirty();
        }
        if (entity.Attributes is { } attributes && attributes.AttributesToSync.Count > 0)
        {
            _synchronizer.SendToTrackingPlayersAndSelf(BuildAttributes(entity.EntityId, attributes.AttributesToSync));
            attributes.ClearAttributesToSync();
        }
    }

    private void SendEquipmentIfChanged()
    {
        if (_synchronizer is null) return;
        var changed = new List<KeyValuePair<EquipmentSlot, ItemStack>>();
        foreach (var slot in EquipmentSlots)
        {
            var current = _entity is LivingEntity living ? living.GetItemBySlot(slot) : ItemStack.Empty;
            _lastEquipment.TryGetValue(slot, out var previous);
            if (previous is not null && !previous.IsEmpty() == !current.IsEmpty()
                && (previous.IsEmpty() || previous.IsSameItemAndComponentsAs(current))) continue;
            changed.Add(new KeyValuePair<EquipmentSlot, ItemStack>(slot, current.Copy()));
            _lastEquipment[slot] = current.Copy();
        }
        if (changed.Count > 0)
            _synchronizer.SendToTrackingPlayers(new ClientboundSetEquipmentPacket(_entity.EntityId, changed));
    }

    private void SnapshotEquipment(Dictionary<EquipmentSlot, ItemStack> snapshot)
    {
        foreach (var slot in EquipmentSlots)
            snapshot[slot] = _entity is LivingEntity living ? living.GetItemBySlot(slot).Copy() : ItemStack.Empty;
    }

    //AddPairing sends the add/initial snapshot and starts tracking for one player, maps to vanilla addPairing
    public void AddPairing(ServerPlayer player)
    {
        ArgumentNullException.ThrowIfNull(player);
        var packets = new List<Packet<ClientGamePacketListener>>();
        SendPairingData(player, packets.Add);
        var batch = new ClientboundBundlePacket(packets);
        if (_synchronizer is not null)
            _synchronizer.SendToTrackingPlayersFiltered(batch, candidate => ReferenceEquals(candidate, player));
        else
            player.Connection.Send(batch);
    }

    //RemovePairing sends the remove packet for one viewer, maps to vanilla removePairing
    public void RemovePairing(ServerPlayer player)
    {
        ArgumentNullException.ThrowIfNull(player);
        var packet = new ClientboundRemoveEntitiesPacket(new[] { _entity.EntityId });
        if (_synchronizer is not null)
            _synchronizer.SendToTrackingPlayersFiltered(packet, candidate => ReferenceEquals(candidate, player));
        else
            player.Connection.Send(packet);
    }

    //SendPairingData fills the initial packets for a new viewer, maps to vanilla sendPairingData
    public void SendPairingData(ServerPlayer player, Action<Packet<ClientGamePacketListener>> consumer)
    {
        ArgumentNullException.ThrowIfNull(consumer);
        var entity = _entity;
        var type = entity.Type;
        if (type is null) return;
        var pos = entity.Pos;
        consumer(new ClientboundAddEntityPacket(entity.EntityId, entity.Uuid, type,
            pos.X, pos.Y, pos.Z, entity.Velocity,
            Mth.PackDegrees(entity.XRot), Mth.PackDegrees(entity.YRot), Mth.PackDegrees(entity.YRot),
            entity.GetAddEntityData()));
        var metadata = entity.SyncedData.CollectAll();
        if (metadata.Count > 0)
        {
            var items = new EntityDataItem[metadata.Count];
            for (var i = 0; i < metadata.Count; i++)
            {
                var value = metadata[i];
                var serializer = EntityDataSerializers.Get(value.SerializerId);
                items[i] = new EntityDataItem(value.Index, value.SerializerId,
                    serializer?.Copy(value.Value) ?? value.Value);
            }
            consumer(new ClientboundSetEntityDataPacket(entity.EntityId, items));
        }
        if (entity.Attributes is { SyncableAttributes.Count: > 0 } attributes)
            consumer(BuildAttributes(entity.EntityId, attributes.SyncableAttributes));
        if (entity is LivingEntity living)
        {
            var slots = new List<KeyValuePair<EquipmentSlot, ItemStack>>();
            foreach (var slot in EquipmentSlots)
            {
                var stack = living.GetItemBySlot(slot);
                if (!stack.IsEmpty()) slots.Add(new KeyValuePair<EquipmentSlot, ItemStack>(slot, stack.Copy()));
            }
            if (slots.Count > 0)
                consumer(new ClientboundSetEquipmentPacket(entity.EntityId, slots));
        }
        if (entity.Passengers.Count > 0)
            consumer(new ClientboundSetPassengersPacket(entity.EntityId,
                entity.Passengers.Select(passenger => passenger.EntityId).ToArray()));
        if (entity.IsPassenger && entity.GetLeashHolder() is null)
        {
            //Vehicle link is represented by the passengers packet on the vehicle; nothing else is needed here
        }
        if (entity.GetLeashHolder() is { } leashHolder)
            consumer(new ClientboundSetEntityLinkPacket(entity.EntityId, leashHolder.EntityId));
    }

    private static ClientboundUpdateAttributesPacket BuildAttributes(int entityId,
        IReadOnlyCollection<AttributeInstance> instances)
    {
        var snapshots = new AttributeSnapshot[instances.Count];
        var index = 0;
        foreach (var instance in instances)
        {
            var modifiers = new List<AttributeModifier>(instance.Modifiers);
            snapshots[index++] = new AttributeSnapshot(instance.Attribute, instance.BaseValue, modifiers);
        }
        return new ClientboundUpdateAttributesPacket(entityId, snapshots);
    }

    private static long EncodeDelta(double value) => (long)Math.Round(value * DeltaScale);
}

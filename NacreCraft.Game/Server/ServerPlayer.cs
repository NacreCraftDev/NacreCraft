using NacreCraft.Network.Protocol.Common;
using NacreCraft.Game.Advancements;
using NacreCraft.Game.Advancements.Triggers;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Stats;
using NacreCraft.Network.Protocol.Login;
using NacreCraft.Game.Util.Debug;
using NacreCraft.Game.Server.Waypoints;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Crafting;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Food;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Items.Trading;
using NacreCraft.Game.World.Level;
using NacreCraft.Logging;
using NacreCraft.Network;
using NacreCraft.Network.Chat;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Primitives;
//Attribute-related types carry their own namespace; only the needed names are taken here
using AttributeMap = NacreCraft.Registry.EntityAttribute.AttributeMap;
using AttributeSupplier = NacreCraft.Registry.EntityAttribute.AttributeSupplier;
using AttributeDef = NacreCraft.Registry.EntityAttribute.Attribute;
using EntityAttributes = NacreCraft.Registry.EntityAttribute.Attributes;
//The effect class has the same name as the registry placeholder interface, so the effect implementation class gets a short alias
using GameMobEffect = NacreCraft.Game.World.Effect.MobEffect;
//The instance property Stats shadows the static Stats class inside this file, so constant lookups go through an alias
using GameStats = NacreCraft.Game.Stats.Stats;

namespace NacreCraft.Game.Server;

//ServerPlayer server-side player object, maps to vanilla ServerPlayer
//Minimal implementation holding Connection/GameProfile/position/game type for PlayerList to manage
//Does not extend NacreCraft.Registry.Entity to avoid confusion with the existing entity system; this round only does the network-layer player
//Implements ITrackedEntity so players and entities share one tracking sync path
//Implements SyncedDataHolder so metadata sync shares a mechanism with entities such as drops
public sealed class ServerPlayer : Player
{
    public GameProfile Profile { get; }
    public Connection Connection { get; }

    //_usingItemHand hand currently running a timed use action, null when idle
    private InteractionHand? _usingItemHand;
    private int _useItemRemainingTicks;

    public bool IsUsingItem => _usingItemHand is not null;

    public InteractionHand? UsingItemHand => _usingItemHand;

    //IsBlocking whether the active use action holds a shield, maps to vanilla LivingEntity.isBlocking for players
    public override bool IsBlocking() => IsUsingItem && GetUseItem().GetItem() is ShieldItem;

    public ItemStack GetUseItem()
        => _usingItemHand is { } hand ? GetItemInHand(hand) : ItemStack.Empty;

    public int GetUseItemRemainingTicks() => _useItemRemainingTicks;

    //StartUsingItem begins a timed use action, maps to vanilla startUsingItem
    public void StartUsingItem(InteractionHand hand)
    {
        var stack = GetItemInHand(hand);
        _usingItemHand = hand;
        _useItemRemainingTicks = stack.GetItem() is IItemBehaviour behaviour
            ? behaviour.GetUseDuration(stack, this)
            : 0;
        if (!stack.IsEmpty()) CriteriaTriggers.UsingItem.Trigger(this, stack);
    }

    public void StopUsingItem()
    {
        _usingItemHand = null;
        _useItemRemainingTicks = 0;
    }

    //ReleaseUsingItem lets the item react to an early release, maps to vanilla releaseUsingItem
    public void ReleaseUsingItem()
    {
        if (_usingItemHand is { } hand && GetItemInHand(hand).GetItem() is IItemBehaviour behaviour
                                         && Level is ServerLevel level)
        {
            behaviour.ReleaseUsing(level, this, GetItemInHand(hand), _useItemRemainingTicks);
        }
        StopUsingItem();
    }

    //TickUsingItem counts the use action down and finishes it, maps to the useItemRemainingTicks branch of LivingEntity.tick
    private void TickUsingItem()
    {
        if (_usingItemHand is not { } hand) return;
        if (--_useItemRemainingTicks > 0)
        {
            var stack = GetItemInHand(hand);
            if (stack.GetItem() is IItemBehaviour behaviour && Level is ServerLevel level)
                behaviour.OnUseTick(level, this, stack, _useItemRemainingTicks);
            return;
        }
        var used = GetItemInHand(hand);
        if (used.GetItem() is IItemBehaviour finish && Level is ServerLevel serverLevel)
            SetItemInHand(hand, finish.FinishUsing(serverLevel, this, used));
        StopUsingItem();
    }

    //OpenItemGui opens the written-book viewer and resolves unresolved pages, maps to vanilla ServerPlayer.openItemGui
    public void OpenItemGui(ItemStack stack, InteractionHand hand)
    {
        if (stack.Get<object>(DataComponents.WRITTEN_BOOK_CONTENT) is WrittenBookContent content)
        {
            if (!content.Resolved)
            {
                stack.Set<object>(DataComponents.WRITTEN_BOOK_CONTENT, content.MarkResolved());
                ContainerMenu?.BroadcastChanges();
            }
            Connection.Send(new ClientboundOpenBookPacket(hand));
        }
    }

    //Server the owning server, assigned when the player enters the world
    //Vanilla reaches it through level.getServer(); NC levels carry no server reference, so the player keeps the link the food and difficulty
    //lookups need instead. Null for a detached player instance
    public MinecraftServer? Server { get; internal set; }

    //Level the dimension this player is in, viewed as the concrete server level
    //The base holds it as a plain object because the registry layer cannot name the level types; this is the same storage
    //behind a typed view, not a second field
    public new ServerLevel Level
    {
        get => (ServerLevel)base.Level!;
        internal set => base.Level = value;
    }

    //GameType the player's game type, initialized from the server default in PlaceNewPlayer
    //On switch it syncs the inventory's infinite materials flag: creative swallows items it cannot fit without counting it as failure
    //Only creative sets instabuild, spectator does not, consistent with vanilla updatePlayerAbilities
    public GameType GameType
    {
        get => _gameType;
        set
        {
            _gameType = value;
            Inventory.InfiniteMaterials = value == GameType.Creative;
            //Abilities are recomputed with the mode; the creative branch does not touch the flight state, so the player's toggled flight survives a mode switch, maps to vanilla updatePlayerAbilities
            Abilities.ApplyGameType(value);
        }
    }

    private GameType _gameType = GameType.Survival;

    //Abilities player ability state; the join ability packet and the player save both read it, maps to vanilla Player.abilities
    public Abilities Abilities { get; } = new();

    //LastAttacker the player who landed the killing blow, recorded by PlayerList.Hurt so the death announcement can name
    //them; the death event itself carries no damage source, so this is where the name has to come from
    public ServerPlayer? LastAttacker { get; set; }

    //PermissionLevel permission level 0-4, set by PlayerList from ops.json on join
    //After op/deop changes PlayerList updates it and syncs the client, maps to the vanilla ServerPlayer permission level
    public int PermissionLevel { get; set; }

    //HasPermissions whether it reaches the given permission level, maps to vanilla ServerPlayer.hasPermissions
    public bool HasPermissions(int level) => PermissionLevel >= level;

    //Position/Yaw/Pitch typed views onto the entity's own position and rotation
    //The server code that predates the entity base keeps using these names; the storage is Pos/YRot/XRot
    public Vec3 Position { get => Pos; set => Pos = value; }
    public float Yaw { get => YRot; set => YRot = value; }
    public float Pitch { get => XRot; set => XRot = value; }

    //_lastActivePosition the previous tick's position; differing from the current one means the player is active
    private Vec3 _lastActivePosition;

    //LastActiveMillis the last active moment, the baseline for the idle kick timer
    public long LastActiveMillis { get; private set; } = Environment.TickCount64;

    //IsSleeping whether the player is in a bed; bed interaction is not ported yet, so the flag is set by whoever adds it
    public bool IsSleeping { get; set; }

    //SleepTimer ticks spent in bed, used to decide deep sleep
    public int SleepTimer { get; set; }

    //IsSleepingLongEnough whether the player slept long enough to skip the night, maps to vanilla isSleepingLongEnough
    public bool IsSleepingLongEnough => IsSleeping && SleepTimer >= 100;

    //RespawnPos personal respawn point, maps to the player respawn position set by the vanilla spawnpoint command; empty falls back to the world spawn
    public Vec3? RespawnPos { get; set; }

    //RaidOmenPosition position where the player's raid omen starts a raid, maps to vanilla ServerPlayer.raidOmenPosition
    public BlockPos? RaidOmenPosition { get; private set; }

    public void SetRaidOmenPosition(BlockPos raidOmenPosition) => RaidOmenPosition = raidOmenPosition;

    public BlockPos? GetRaidOmenPosition() => RaidOmenPosition;

    public void ClearRaidOmenPosition() => RaidOmenPosition = null;

    //RespawnAngle personal respawn facing
    public float RespawnAngle { get; set; }

    //--- spectator camera, maps to vanilla ServerPlayer.camera ---

    //IsSpectator whether in spectator mode, maps to vanilla isSpectator
    //Velocity and OnGround come from the entity base: movement is reported by the client and written straight onto them
    public override bool IsSpectator() => GameType == GameType.Spectator;

    //HasInfiniteMaterials creative mode grants infinite materials, maps to vanilla hasInfiniteMaterials
    public override bool HasInfiniteMaterials() => GameType == GameType.Creative;

    //IsCreative whether in creative mode, maps to vanilla Player.isCreative
    public override bool IsCreative() => GameType == GameType.Creative;

    //_camera the current spectator camera entity; null means the view is on the player, maps to the vanilla camera field
    private ITrackedEntity? _camera;

    //GetCamera the current camera entity; returns the player itself when not spectating, maps to vanilla getCamera
    public ITrackedEntity GetCamera() => _camera ?? this;

    //SetCamera switches the spectator camera, maps to vanilla ServerPlayer.setCamera
    //null means returning to the player's own view; switching syncs the position to the camera and sends the set-camera packet
    //Cross-dimension spectating is not implemented: ServerPlayer.Level is fixed after construction, so a camera in another dimension only follows position without changing dimension
    public void SetCamera(ITrackedEntity? newCamera)
    {
        var oldCamera = GetCamera();
        _camera = newCamera ?? this;
        if (ReferenceEquals(oldCamera, _camera)) return;
        //The position lands at the camera; chunk loading and entity tracking follow the camera, maps to teleportTo in vanilla setCamera
        var pos = _camera.Pos;
        if (Listener is { } listener)
            listener.Teleport(pos, Yaw, Pitch, pos.X, pos.Y, pos.Z, Yaw, Pitch, 0);
        else
            Position = pos;
        Connection.Send(new ClientboundSetCameraPacket(_camera.EntityId));
    }

    //TickCamera each tick a spectator follows the camera position, maps to the camera branch of vanilla ServerPlayer.tick
    //When the camera entity is removed it returns to the player's own view; the position lands directly in server state and the client view is already taken over by the camera packet
    private void TickCamera()
    {
        if (_camera is not { } camera || ReferenceEquals(camera, this)) return;
        if (camera is NacreCraft.Registry.Entity { IsRemoved: true })
        {
            SetCamera(null);
            return;
        }
        Position = camera.Pos;
        Yaw = camera.YRot;
        Pitch = camera.XRot;
    }

    //--- pose and shared flags, maps to vanilla Entity.DATA_SHARED_FLAGS_ID and DATA_POSE ---

    //PoseStanding/PoseCrouching pose ids, aligned with the vanilla Pose enum
    public const int PoseStanding = 0;
    public const int PoseCrouching = 5;

    //IsSneaking sneak state, toggled by the player_command packet
    //The metadata container and the sprint flag come from the entity base
    public bool IsSneaking { get; private set; }

    //A player is ticked by the server's player loop, not by the level entity manager
    public override bool TicksByEntityManager => false;

    //SharedFlags shared flags: bit 1 sneak, bit 3 sprint, the rest unused here
    public byte SharedFlags => (byte)((IsSneaking ? 1 << 1 : 0) | (IsSprinting ? 1 << 3 : 0));

    //PoseId current pose; the model crouches when sneaking
    public int PoseId => IsSneaking ? PoseCrouching : PoseStanding;

    //SetSprinting toggles sprint, maps to vanilla setSprinting
    public void SetSprinting(bool value)
    {
        IsSprinting = value;
        SyncSharedState();
    }

    //SetSneaking toggles sneak, maps to vanilla setShiftKeyDown
    public void SetSneaking(bool value)
    {
        IsSneaking = value;
        SyncSharedState();
    }

    //IsSecondaryUseActive the sneak key doubles as the secondary use key, maps to vanilla isSecondaryUseActive
    public override bool IsSecondaryUseActive() => IsSneaking;

    //SyncSharedState writes the shared flags and pose into metadata; Set only bumps the version when the value changed
    private void SyncSharedState()
    {
        SyncedData.Set(NacreCraft.Registry.Entity.SharedFlagsIndex, SharedFlags);
        SyncedData.Set(NacreCraft.Registry.Entity.PoseIndex, PoseId);
    }

    //ChunkSender progressive chunk sender, injected by PlayerList in PlaceNewPlayer and driven by tick
    public ChunkSender? ChunkSender { get; set; }

    //ViewDistanceChunks the player's view distance in chunks, taken from server config in PlaceNewPlayer
    //Entity tracking decides visibility by the smaller of it and the entity tracking distance
    public int ViewDistanceChunks { get; set; }

    //KeepAliveIntervalMillis heartbeat interval aligned with vanilla 15 seconds; it keeps the client's 30-second netty read timeout from firing
    public const long KeepAliveIntervalMillis = 15000;

    //Inventory player inventory, created with the player object; menu slots ultimately land here
    public PlayerInventory Inventory { get; } = new();

    //ClientInformation client options reported by the client information packet, maps to vanilla ServerPlayer.clientInformation
    public ClientInformation ClientInformation { get; internal set; } = ClientInformation.Default;

    //_resourcePackStatus per-pack client status, maps to vanilla ServerCommonPacketListenerImpl resource pack tracking
    private readonly Dictionary<Guid, ResourcePackAction> _resourcePackStatus = new();

    //HandleResourcePackStatus records the latest status reported for a pack
    public void HandleResourcePackStatus(Guid id, ResourcePackAction action)
    {
        _resourcePackStatus[id] = action;
        if (action.IsTerminal()) _resourcePackStatus.Remove(id);
    }

    //UpdateOptions replaces the client options, maps to vanilla ServerPlayer.updateOptions
    public void UpdateOptions(ClientInformation information)
    {
        ClientInformation = information;
        IsTextFilteringEnabledValue = information.TextFiltering;
    }

    //_textFiltering cached flag mirrored from ClientInformation for Player.IsTextFilteringEnabled
    private bool IsTextFilteringEnabledValue;

    //IsTextFilteringEnabled whether the client requested filtered chat text, maps to vanilla isTextFilteringEnabled
    public override bool IsTextFilteringEnabled() => IsTextFilteringEnabledValue;

    //Advancements per-player advancement progress and trigger listeners, maps to vanilla ServerPlayer.advancements
    public PlayerAdvancements Advancements { get; } = new();

    //RecipeBook per-player recipe book state, maps to vanilla ServerPlayer.recipeBook
    public ServerRecipeBook RecipeBook { get; } = new();

    //GetRecipeBook vanilla-named accessor for the recipe book
    public ServerRecipeBook GetRecipeBook() => RecipeBook;

    //AwardRecipes unlocks recipes in the player's recipe book, maps to vanilla ServerPlayer.awardRecipes
    public int AwardRecipes(IEnumerable<RecipeHolder> recipes) => RecipeBook.AddRecipes(recipes, this);

    //AwardRecipesByKey unlocks recipes by id through the active recipe manager, maps to vanilla awardRecipesByKey
    public void AwardRecipesByKey(IEnumerable<Identifier> recipeIds)
    {
        var manager = RecipeManager.Active;
        if (manager is null) return;
        var recipes = new List<RecipeHolder>();
        foreach (var id in recipeIds)
            if (manager.GetRecipe(id) is { } holder) recipes.Add(holder);
        AwardRecipes(recipes);
    }

    //ResetRecipes removes recipes from the player's recipe book, maps to vanilla ServerPlayer.resetRecipes
    public int ResetRecipes(IEnumerable<RecipeHolder> recipes) => RecipeBook.RemoveRecipes(recipes, this);

    //TriggerRecipeCrafted fires the recipe_crafted criterion, maps to vanilla Player.triggerRecipeCrafted
    public void TriggerRecipeCrafted(RecipeHolder recipe, IReadOnlyList<ItemStack> stacks)
        => CriteriaTriggers.RecipeCrafted.Trigger(this, recipe.Id, stacks);

    //SendInitialRecipeBook sends the recipe book settings and known displays, maps to vanilla ServerRecipeBook.sendInitialRecipeBook
    public void SendInitialRecipeBook() => RecipeBook.SendInitialRecipeBook(this);

    //Stats per-player statistic counters, maps to vanilla ServerPlayer.stats
    //PlayerList swaps in a file-backed counter when the player enters the world; detached instances keep the in-memory one
    public ServerStatsCounter Stats { get; internal set; } = new();

    //AwardStat increments a statistic, maps to vanilla Player.awardStat
    public void AwardStat(Stat stat, int count = 1) => Stats.Increment(this, stat, count);

    public void AwardStat<T>(NacreCraft.Game.Stats.StatType<T> type, T value, int count = 1) where T : notnull
        => AwardStat(type.Get(value), count);

    //TriggerInventoryChanged notifies the inventory_changed advancement trigger, with the inserted stack when known
    public void TriggerInventoryChanged(ItemStack? changed = null)
        => CriteriaTriggers.InventoryChanged.Trigger(this, changed);

    //OwnerList the owning player list; sounds broadcast to the whole server, injected by PlayerList.PlaceNewPlayer
    public PlayerList? OwnerList { get; set; }

    //_requestedDebugSubscriptions the debug subscriptions the client asked for, replaced wholesale by each request
    private HashSet<DebugSubscription> _requestedDebugSubscriptions = new();

    //RequestDebugSubscriptions stores the latest request, maps to vanilla ServerPlayer.requestDebugSubscriptions
    public void RequestDebugSubscriptions(HashSet<DebugSubscription> subscriptions)
        => _requestedDebugSubscriptions = new HashSet<DebugSubscription>(subscriptions);

    //DebugSubscriptions the subscriptions actually in effect
    //Vanilla returns an empty set when the player lacks the required permissions, which is also what gates the synchronizers
    public IReadOnlyCollection<DebugSubscription> DebugSubscriptions()
    {
        var server = OwnerList?.Server;
        if (server is null || !server.DebugSubscribers.HasRequiredPermissions(this))
            return Array.Empty<DebugSubscription>();
        return _requestedDebugSubscriptions;
    }

    //AddItem core give entry, maps to vanilla Player.addItem
    //All paths handing items to the player converge here; returns whether at least one was placed
    //What cannot be placed stays in the passed stack; the caller decides whether to drop it or leave it in place
    public bool AddItem(ItemStack stack)
    {
        var before = stack.GetCount();
        var added = Inventory.Add(stack);
        if (!added) return false;
        var inserted = before - stack.GetCount();
        if (inserted > 0) TriggerInventoryChanged(stack.CopyWithCount(inserted));
        return true;
    }

    //GiveItem gives an item, dropping what cannot fit at the feet and playing the pickup sound when something was placed; returns the count actually placed
    //maps to the inventory.add plus player.drop combination in the vanilla give command; command giving and picking up share this path
    public int GiveItem(ItemStack stack)
    {
        var total = stack.GetCount();
        var item = stack.GetItem();
        Inventory.Add(stack);
        var placed = total - stack.GetCount();
        if (placed > 0)
        {
            AwardStat(GameStats.ItemPickedUp.Get(item), placed);
            TriggerInventoryChanged(stack.CopyWithCount(placed));
            PlayPickupSound();
        }
        if (!stack.IsEmpty()) Drop(stack, randomly: false, thrownFromHand: false);
        ContainerMenu?.SendAllDataToRemote();
        return placed;
    }

    //PlayPickupSound plays the item pickup sound, maps to vanilla ServerPlayer.onItemPickup
    //Volume 0.2, pitch jittering around double by the vanilla formula; this is the only sound exit for items entering the inventory
    public void PlayPickupSound()
    {
        if (OwnerList is null) return;
        var pitch = (Random.Shared.NextSingle() - Random.Shared.NextSingle()) * 0.7f + 1.0f;
        ServerSounds.PlaySound(OwnerList, SoundEvents.ItemPickup, SoundSource.Players,
            Position.X, Position.Y, Position.Z, 0.2f, pitch * 2.0f);
    }

    //DropPickupDelay pickup delay ticks after dropping, maps to vanilla 40 ticks
    private const int DropPickupDelay = 40;

    //Drop drops the item in the selected slot, maps to vanilla ServerPlayer.drop(boolean)
    //all true drops the whole slot, false drops one; the inventory change is synced to the client
    public ItemEntity? Drop(bool all)
    {
        var removed = Inventory.RemoveFromSelected(all);
        ContainerMenu?.SendAllDataToRemote();
        return Drop(removed, randomly: false, thrownFromHand: true);
    }

    //Drop spawns the drop entity and adds it to the level, maps to vanilla LivingEntity.drop and createItemStackToDrop
    //The position is 0.3 blocks below the eyes; after dropping it has a 40-tick pickup delay so it is not picked back immediately
    public ItemEntity? Drop(ItemStack stack, bool randomly, bool thrownFromHand)
    {
        if (stack.IsEmpty()) return null;
        if (Level is not PersistentServerLevel level) return null;
        var drop = new ItemEntity(EntityTypes.ITEM)
        {
            Pos = new Vec3(Position.X, Position.Y + EyeHeight - 0.3, Position.Z),
            Item = stack,
            Thrower = thrownFromHand ? Profile.Id : null,
        };
        drop.SetPickUpDelay(DropPickupDelay);
        drop.Velocity = DropVelocity(randomly);
        level.AddEntity(drop);
        if (thrownFromHand) AwardStat(GameStats.ItemDropped.Get(stack.GetItem()), stack.GetCount());
        return drop;
    }

    //DropVelocity drop velocity, maps to the two branches of vanilla createItemStackToDrop
    //randomly is used for random scatter such as death drops; a hand drop is thrown along the look direction with a little random jitter
    private Vec3 DropVelocity(bool randomly)
    {
        if (randomly)
        {
            var power = Random.Shared.NextSingle() * 0.5f;
            var angle = Random.Shared.NextSingle() * MathF.PI * 2f;
            return new Vec3(-MathF.Sin(angle) * power, 0.2, MathF.Cos(angle) * power);
        }
        const float toRadians = MathF.PI / 180f;
        var sinX = MathF.Sin(Pitch * toRadians);
        var cosX = MathF.Cos(Pitch * toRadians);
        var sinY = MathF.Sin(Yaw * toRadians);
        var cosY = MathF.Cos(Yaw * toRadians);
        var spread = Random.Shared.NextSingle() * MathF.PI * 2f;
        var jitter = 0.02f * Random.Shared.NextSingle();
        return new Vec3(
            -sinY * cosX * 0.3f + MathF.Cos(spread) * jitter,
            -sinX * 0.3f + 0.1f + (Random.Shared.NextSingle() - Random.Shared.NextSingle()) * 0.1f,
            cosY * cosX * 0.3f + MathF.Sin(spread) * jitter);
    }

    //GetNearestLookingDirection the nearest of the six directions to the player's look; needed when placing blocks such as observers that include up/down, maps to the vanilla same-named method
    //The look vector is computed by vanilla getViewVector and includes pitch, so UP and DOWN can come out
    public Direction GetNearestLookingDirection()
    {
        const float toRadians = MathF.PI / 180f;
        var pitch = Pitch * toRadians;
        var yaw = -Yaw * toRadians;
        var cosPitch = MathF.Cos(pitch);
        return Direction.FromViewVector(
            MathF.Sin(yaw) * cosPitch, -MathF.Sin(pitch), MathF.Cos(yaw) * cosPitch);
    }

    //IsReceivingWaypoints whether the receive range attribute is positive, maps to vanilla isReceivingWaypoints
    public bool IsReceivingWaypoints() => GetAttributeValue(EntityAttributes.WaypointReceiveRange) > 0.0;

    //XpProgress view onto the base's XpP, kept because the command and save layers predate the rename
    public float XpProgress { get => XpP; set => XpP = value; }

    //ContainerMenu the menu the player currently has open; PlaceNewPlayer creates the inventory menu and sends the initial content
    public AbstractContainerMenu? ContainerMenu { get; set; }

    //BackpackMenu the player inventory menu; switching back to it after closing a container menu, maps to vanilla inventoryMenu
    public InventoryMenu BackpackMenu { get; private set; } = null!;

    //GetSlot adds the server playable inventory, cursor and crafting grid slots on top of the equipment slots, maps to vanilla Player.getSlot
    public override SlotAccess? GetSlot(int slot)
    {
        if (slot is >= 0 and < PlayerInventory.BackpackSize)
            return SlotAccess.ForContainer(Inventory, slot);
        if (slot == 499)
            return ContainerMenu is { } menu
                ? SlotAccess.Of(() => menu.Carried, menu.SetCarried)
                : null;
        var craftSlot = slot - 500;
        if (craftSlot is >= 0 and < 4 && BackpackMenu is { } backpack)
        {
            var menuSlot = backpack.GetSlot(InventoryMenu.CraftSlotStart + craftSlot);
            return SlotAccess.Of(() => menuSlot.GetItem(), stack =>
            {
                menuSlot.Set(stack);
                backpack.SlotsChanged(Inventory);
            });
        }
        return base.GetSlot(slot);
    }

    //_containerCounter container menu id allocator; vanilla starts at 1, with 0 reserved for the inventory menu
    private int _containerCounter;

    //SetUpInventoryMenu builds the inventory menu and makes it current, called once when the player enters the world
    public void SetUpInventoryMenu()
    {
        BackpackMenu = new InventoryMenu(Inventory) { Synchronizer = new ServerContainerSynchronizer(this), Level = Level as ServerLevel };
        ContainerMenu = BackpackMenu;
    }

    //OpenMenu opens a menu: closes the previous container menu, allocates an id, sends open_screen then syncs the initial content
    //maps to vanilla ServerPlayer.openMenu(MenuProvider)
    public void OpenMenu(MenuProvider provider)
    {
        if (ContainerMenu is { } current && !ReferenceEquals(current, BackpackMenu)) DoCloseContainer();
        var menu = provider.CreateMenu(++_containerCounter, Inventory, this);
        if (menu is null) return;
        menu.Synchronizer = new ServerContainerSynchronizer(this);
        ContainerMenu = menu;
        if (menu.Kind is { } kind)
            Connection.Send(new ClientboundOpenScreenPacket(menu.ContainerId, kind, provider.DisplayName));
        menu.Opened(this);
        menu.SendAllDataToRemote();
    }

    //SendMerchantOffers sends the merchant offer list and trade progress to the client
    //Maps to vanilla ServerPlayer.sendMerchantOffers
    public void SendMerchantOffers(int containerId, MerchantOffers offers, int level, int villagerXp,
        bool showProgress, bool canRestock)
    {
        var data = new List<MerchantOfferData>(offers.Count);
        foreach (var offer in offers)
        {
            ItemCostData ToCost(ItemCost cost)
                => new(BuiltInRegistries.ITEM.GetIdOrThrow(cost.Item.Value), cost.Count, cost.Components);
            data.Add(new MerchantOfferData(
                ToCost(offer.BaseCostA),
                offer.Result.Copy(),
                offer.CostB.IsPresent ? ToCost(offer.CostB.Get()) : null,
                offer.IsOutOfStock,
                offer.Uses,
                offer.MaxUses,
                offer.Xp,
                offer.SpecialPriceDiff,
                offer.PriceMultiplier,
                offer.Demand));
        }
        Connection.Send(new ClientboundMerchantOffersPacket(containerId, data, level, villagerXp, showProgress, canRestock));
    }

    //CloseContainer the server closes the container menu, telling the client first then switching back to the backpack
    //Used when a block is broken or the player walks away, maps to vanilla ServerPlayer.closeContainer
    public void CloseContainer()
    {
        if (ContainerMenu is not { } menu || ReferenceEquals(menu, BackpackMenu)) return;
        Connection.Send(new ClientboundContainerClosePacket(menu.ContainerId));
        DoCloseContainer();
    }

    //DoCloseContainer switches back to the inventory menu and syncs the inventory content, maps to vanilla doCloseContainer
    //A client-initiated menu close only goes here; the server does not send container_close back, consistent with vanilla
    public void DoCloseContainer()
    {
        if (BackpackMenu is null) return;
        if (ContainerMenu is { } menu && !ReferenceEquals(menu, BackpackMenu))
            menu.Removed(this);
        ContainerMenu = BackpackMenu;
        BackpackMenu.SendAllDataToRemote();
    }

    //SendSystemMessage sends system chat through the chat bar by default, maps to vanilla sendSystemMessage(Component)
    public void SendSystemMessage(Component message) => SendSystemMessage(message, false);

    //SendOverlayMessage sends an overlay message rendered in the action bar, maps to vanilla sendOverlayMessage
    //This is the generic action bar entry; the title command's actionbar branch has a dedicated packet and both render the same on the client
    public void SendOverlayMessage(Component message) => SendSystemMessage(message, true);

    //SendSystemMessage with overlay true uses the action bar, maps to vanilla sendSystemMessage(Component,boolean)
    public void SendSystemMessage(Component message, bool overlay)
        => Connection.Send(new ClientboundSystemChatPacket(message, overlay));

    //SendBuildLimitMessage build height out-of-bounds message, maps to vanilla sendBuildLimitMessage
    //Above the upper bound gives build.tooHigh with 319, below the lower bound build.tooLow with -64, both red action bar text
    public void SendBuildLimitMessage(bool isTooHigh, int limit)
        => SendOverlayMessage(Component.Translatable(isTooHigh ? "build.tooHigh" : "build.tooLow", limit)
            .WithStyle(ChatFormatting.Red));

    //Listener the associated play-stage listener, injected by DedicatedServer.TransitionToGame
    //Teleports must go through its wait-for-client-ack flow; directly changing coordinates and sending packets would be pulled back by in-flight old position packets
    public ServerGamePacketListenerImpl? Listener { get; set; }

    //TeleportTo moves the player and notifies the client, maps to vanilla ServerPlayer.teleportTo
    //The listener flow is used when present; a detached player falls back to a direct position packet
    protected override void TeleportTo(double x, double y, double z)
    {
        var target = new Vec3(x, y, z);
        var relX = x - Position.X;
        var relY = y - Position.Y;
        var relZ = z - Position.Z;
        SetPos(target, Yaw, Pitch);
        if (Listener is { } listener)
        {
            listener.Teleport(target, Yaw, Pitch, relX, relY, relZ, Yaw, Pitch, 0);
            return;
        }
        Connection.Send(new ClientboundPlayerPositionPacket(x, y, z, Yaw, Pitch, 0, 0));
    }

    //TeleportTo moves the player with an explicit rotation, used by portal transitions that set facing
    public void TeleportTo(Vec3 position, float yRot, float xRot)
    {
        YRot = yRot;
        XRot = xRot;
        TeleportTo(position.X, position.Y, position.Z);
    }

    private long _keepAliveSentAt;
    private long _keepAliveId;
    private bool _keepAlivePending;
    //_lastChunkX/_lastChunkZ the last view center chunk, for cross-chunk detection, initial invalid value
    private int _lastChunkX = int.MinValue;
    private int _lastChunkZ = int.MinValue;

    //ChangeLevel repoints the player at another dimension, maps to the level move in vanilla ServerPlayer.changeDimension
    //The chunk sender is bound to one dimension's chunk source, so it is rebuilt against the new one
    //The cached chunk position is invalidated as well: crossing dimensions is not a chunk crossing, and if the coordinate
    //happens to be unchanged UpdateChunkTracking would skip UpdateCenter and the client would keep the old level's chunks
    //The respawn packet is not sent here; only the caller knows the server-wide spawn info such as seed and dimension type
    public void ChangeLevel(PersistentServerLevel target)
    {
        Level = target;
        _lastChunkX = int.MinValue;
        _lastChunkZ = int.MinValue;
        ChunkSender = new ChunkSender(Connection, target.GetChunk, target.IsChunkFailed, target.ChunkSource,
            target.BlockEntityBridge);
    }

    //ResetChunkTracking invalidates the chunk center and rebuilds the sender, used when the client world is rebuilt (respawn/dimension)
    public void ResetChunkTracking()
    {
        _lastChunkX = int.MinValue;
        _lastChunkZ = int.MinValue;
        if (Level is PersistentServerLevel persistent)
        {
            ChunkSender = new ChunkSender(Connection, persistent.GetChunk, persistent.IsChunkFailed,
                persistent.ChunkSource, persistent.BlockEntityBridge);
            if (!Connection.IsConnected) return;
            var chunkX = (int)Math.Floor(Position.X / 16);
            var chunkZ = (int)Math.Floor(Position.Z / 16);
            ChunkSender.UpdateCenter(chunkX, chunkZ, ViewDistanceChunks);
            persistent.ChunkSource.UpdatePlayerTickets(this, chunkX, chunkZ, ViewDistanceChunks);
        }
    }

    //--- mob effects, maps to vanilla LivingEntity.activeEffects ---

    //_activeEffects the effects currently active on the player, indexed by effect value
    //Effects live in the entity base; these overrides add only the client sync a server player owes
    //They map to the vanilla ServerPlayer onEffectAdded/onEffectUpdated/onEffectRemoved, which send to this connection alone

    //AddEffect applies an effect and tells this connection about it
    public override bool AddEffect(MobEffectInstance instance)
    {
        if (!base.AddEffect(instance)) return false;
        Connection.Send(ClientboundUpdateMobEffectPacket.Create(EntityId, instance,
            instance.Effect.Value is GameMobEffect gameEffect && gameEffect.NeedsBlend));
        return true;
    }

    //RemoveEffect removes one effect and tells this connection
    public override bool RemoveEffect(Holder<NacreCraft.Registry.MobEffect> effect)
    {
        if (!base.RemoveEffect(effect)) return false;
        Connection.Send(new ClientboundRemoveMobEffectPacket(EntityId, effect));
        return true;
    }

    //RemoveAllEffects clears every effect, telling this connection once per effect
    public override bool RemoveAllEffects()
    {
        var effects = Effects.Map.Keys.ToList();
        if (!base.RemoveAllEffects()) return false;
        foreach (var effect in effects)
            Connection.Send(new ClientboundRemoveMobEffectPacket(EntityId, effect));
        return true;
    }

    //TickEffects ages the effects, reporting the ones that expired to this connection
    public override void TickEffects()
    {
        var before = Effects.Map.Keys.ToList();
        base.TickEffects();
        foreach (var effect in before)
        {
            if (Effects.Map.ContainsKey(effect)) continue;
            Connection.Send(new ClientboundRemoveMobEffectPacket(EntityId, effect));
        }
    }

    public ServerPlayer(GameProfile profile, Connection connection, ServerLevel level)
    {
        SetId(level.GetNextEntityId());
        Profile = profile;
        Connection = connection;
        Level = level;
        Uuid = profile.Id;
        //Default position just above the origin; PlayerList moves the player onto its spawn right after
        Pos = new Vec3(0, 64, 0);
            //The player attribute map takes the default by entity type, from the same source as the client's local one; falls back to an empty map when unregistered
        SetAttributes(new AttributeMap(DefaultAttributes.GetSupplier(EntityTypes.PLAYER) ?? AttributeSupplier.Empty));
            //A new player is at full health, maps to setHealth(getMaxHealth()) in the vanilla LivingEntity constructor
        SetHealth(MaxHealth);
        _keepAliveSentAt = Environment.TickCount64;
            //Player metadata baseline, maps to vanilla Player's defineSynchedData
        SyncedData.Define(NacreCraft.Registry.Entity.SharedFlagsIndex, EntityDataSerializers.Byte, (byte)0);
        SyncedData.Define(NacreCraft.Registry.Entity.PoseIndex, EntityDataSerializers.Pose, PoseStanding);
        //Every inventory mutation feeds the inventory_changed advancement trigger, including menu/crafting writes
        Inventory.Changed += _ => TriggerInventoryChanged();
        //The death event is the shared point where players and mobs converge; the player keeps its entity on death
        Died += OnPlayerDied;
    }

    //OnPlayerDied awards the death statistics and fires the entity_killed_player trigger
    private void OnPlayerDied(NacreCraft.Registry.Entity entity)
    {
        if (!ReferenceEquals(entity, this)) return;
        AwardStat(GameStats.Custom.Get(GameStats.Deaths));
        if (LastHurtByMob is { } killer && killer.Type is { } killerType)
            AwardStat(GameStats.EntityKilledBy.Get(killerType));
        CriteriaTriggers.EntityKilledPlayer.Trigger(this, LastHurtByMob);
    }

    //OnInsideBlock feeds the enter_block trigger for every block the player occupies, maps to vanilla ServerPlayer.onInsideBlock
    public override void OnInsideBlock(BlockState state)
        => CriteriaTriggers.EnterBlock.Trigger(this, state);

        //Tick per-frame scheduling, maps to vanilla ServerPlayer.tick
        //On a chunk crossing it updates the chunk view, drives ChunkSender progressive sending, keeps the heartbeat and syncs the menu's dirty slots to the client
    public override void Tick()
    {
            //Sneaking while riding dismounts on the next tick, matching the rideTick check at the start of vanilla Player.rideTick
        if (IsSneaking && IsPassenger) StopRiding();
            //Only the bookkeeping half of the base tick runs: the physics half would fight the position the client reports
            //Keeping it is what advances the tick counter and the previous position, which tracking and animation read
        TickBase();
            //A spectator follows the camera position every tick, maps to the camera branch near the start of vanilla ServerPlayer.tick
        TickCamera();
        TickAttackStrength();
        TickAutoSpinAttack();
            //Mob effects decrement duration every tick; expired ones are removed automatically and synced to the client
        TickEffects();
        TickUsingItem();
        TickMapItems();
            //Hunger simulation: exhaustion drains saturation and food, high food regenerates health, an empty bar starves
            //Maps to the foodData.tick call in the vanilla ServerPlayer.doTick body
        Food.Tick(this);
            //Peaceful slowly refills health, saturation and hunger, maps to ServerPlayer.tickRegeneration
        TickPeacefulRegeneration();
            //Invulnerability frames decrement every tick, maps to invulnerableTime-- in vanilla LivingEntity.tick
        if (InvulnerableTime > 0) InvulnerableTime--;
            //A position change counts as active; the idle kick timer resets from it
        if (Position != _lastActivePosition)
        {
            _lastActivePosition = Position;
            LastActiveMillis = Environment.TickCount64;
        }
            //Out-of-bounds damage; creative and spectator carry the invulnerable flag and vanilla blocks it via isInvulnerableTo
        if (GameType != GameType.Creative && GameType != GameType.Spectator) TickWorldBorderDamage();
        UpdateChunkTracking();
        ChunkSender?.Tick();
        //Waypoint connections refresh after the chunk view moved; the visibility test reads that same view
        if (IsReceivingWaypoints() && Level is PersistentServerLevel waypointLevel)
            WaypointManagers.Get(waypointLevel).UpdatePlayer(this);
        TickItemPickup();
        ContainerMenu?.BroadcastChanges();
            //A container menu is closed automatically when it becomes invalid, a block broken or the player more than 8 blocks away, maps to the stillValid check in vanilla ServerPlayer.tick
        if (ContainerMenu is { } openMenu && BackpackMenu is not null
            && !ReferenceEquals(openMenu, BackpackMenu) && !openMenu.StillValid(this))
            CloseContainer();
        TickKeepAlive();
            //A player's position is reported by the client, so there is no move of ours to hang the inside-block check on
            //and it runs from the tick instead; now that a player is an entity, the block gets the real entity, not just a box
        Level?.CheckInsideBlocks(this);
        //Tick and location triggers run from the player tick in vanilla; both are cheap no-ops when no listener is registered
        CriteriaTriggers.Tick.Trigger(this);
        CriteriaTriggers.Location.Trigger(this);
    }

    //TickMapItems advances filled maps carried in the inventory and flushes their update packets, maps to vanilla inventory tick map handling
    private void TickMapItems()
    {
        if (Level is not ServerLevel level) return;
        for (var i = 0; i < PlayerInventory.TotalSize; i++)
        {
            var stack = Inventory.GetItem(i);
            if (stack.IsEmpty()) continue;
            if (stack.GetItem() is MapItem map)
            {
                map.InventoryTick(stack, level, this, i == Inventory.SelectedSlot);
                var id = MapItem.GetMapIdValue(stack);
                if (id is null) continue;
                var data = MapItem.GetSavedData(id, level);
                var packet = data?.GetUpdatePacket(id, this);
                if (packet is not null && Connection.IsConnected) Connection.Send(packet);
            }
            else if (stack.GetItem() is CompassItem compass)
            {
                compass.InventoryTick(stack, level, this);
            }
        }
    }

    //TickPeacefulRegeneration refills health, saturation and hunger on peaceful, maps to ServerPlayer.tickRegeneration
    //Every 20 ticks one health point and one saturation point return, every 10 ticks one hunger point returns while below full
    private void TickPeacefulRegeneration()
    {
        if (Server is null) return;
        var difficulty = Difficulty.ByName(Server.LevelData.DifficultyName) ?? Difficulty.Normal;
        if (difficulty != Difficulty.Peaceful) return;
        if (Level.GameRules?.GetBool(GameRules.NaturalHealthRegeneration) == false) return;
        if (TickCount % 20 == 0)
        {
            if (Health < MaxHealth) Heal(1f);
            if (Food.GetSaturationLevel() < FoodConstants.MaxSaturation)
                Food.SetSaturation(Food.GetSaturationLevel() + 1f);
        }
        if (TickCount % 10 == 0 && Food.NeedsFood())
            Food.SetFoodLevel(Food.GetFoodLevel() + 1);
    }

        //TickItemPickup checks drops underfoot and nearby and tries to pick them up
        //Vanilla triggers playerTouch on entity contact during movement; this project has no entity-entity collision and queries actively each tick by the pickup box
    private void TickItemPickup()
    {
        if (Level is not PersistentServerLevel level) return;
        var box = PickupBox();
        foreach (var entity in level.EntitiesInBox(box))
        {
            //The spatial index is the bucketing result; filter once more by bounding box intersection
            if (!box.Intersects(entity.BoundingBox)) continue;
            switch (entity)
            {
                case ItemEntity item:
                    item.PlayerTouch(this);
                    break;
                case ExperienceOrb orb:
                    orb.PlayerTouch(this);
                    break;
            }
        }
    }

        //PickupBox the pickup test box: the player hit box inflated by vanilla 1.0/0.5/1.0 blocks
    private AABB PickupBox() => BoundingBox.Inflate(1.0, 0.5, 1.0);

        //TickWorldBorderDamage continuous damage outside the world border, maps to the border damage section of vanilla LivingEntity.baseTick
        //No damage within the damage buffer; damage is the out-of-bounds blocks times damage per block with a minimum of 1
    private void TickWorldBorderDamage()
    {
        var border = Level.WorldBorder;
        var box = BoundingBox;
        if (border.IsWithinBounds(box)) return;
        var distance = border.GetDistanceToBorder(Position.X, Position.Z) + border.SafeZone;
        if (distance >= 0.0 || border.DamagePerBlock <= 0.0) return;
        Hurt(Math.Max(1f, MathF.Floor((float)(-distance * border.DamagePerBlock))));
    }

        //UpdateChunkTracking updates the view center when a player crosses a chunk, maps to vanilla ChunkMap.move
        //Each tick it compares the current chunk with the last recorded one and notifies ChunkSender only on change
    private void UpdateChunkTracking()
    {
        var chunkX = (int)Math.Floor(Position.X / 16);
        var chunkZ = (int)Math.Floor(Position.Z / 16);
        if (chunkX == _lastChunkX && chunkZ == _lastChunkZ) return;
        _lastChunkX = chunkX;
        _lastChunkZ = chunkZ;
        ChunkSender?.UpdateCenter(chunkX, chunkZ, ViewDistanceChunks);
            //Player tickets follow the view center: load tickets within view distance and a simulation ticket for the player's own chunk, maps to vanilla ChunkMap.move
        if (Level is PersistentServerLevel persistent)
            persistent.ChunkSource.UpdatePlayerTickets(this, chunkX, chunkZ, ViewDistanceChunks);
    }

        //TickKeepAlive sends a heartbeat every 15 seconds
        //If the client receives no packet for 30 seconds it declares a read timeout and disconnects; after chunks are sent the server has no other outbound packets
        //An unanswered last heartbeat means the link is dead and disconnects directly, aligned with vanilla ServerGamePacketListenerImpl.tick
    private void TickKeepAlive()
    {
        if (!Connection.IsConnected) return;
        var now = Environment.TickCount64;
        if (now - _keepAliveSentAt < KeepAliveIntervalMillis) return;
        if (_keepAlivePending)
        {
            Log.Warning($"Disconnecting due to keep-alive timeout {Profile.Name}");
            Disconnect("disconnect.timeout");
            return;
        }
        _keepAliveSentAt = now;
        _keepAliveId = now;
        _keepAlivePending = true;
        try
        {
            Connection.Send(new ClientboundKeepAlivePacket(_keepAliveId));
        }
        catch (Exception e)
        {
            Log.Warning($"Keep-alive send failed {Profile.Name} {e.Message}");
        }
    }

        //PendingKeepAliveId the heartbeat id awaiting a reply; null when nothing is pending
        //For a fake client to emulate a real client's reply behavior; a fake connection has no netty to auto-reply
    public long? PendingKeepAliveId => _keepAlivePending ? _keepAliveId : null;

        //HandleKeepAliveResponse clears the wait marker after the client replies to the heartbeat
    public void HandleKeepAliveResponse(long id)
    {
            //Prints the match result, used when a heartbeat times out to distinguish a missing reply from an id mismatch
        Log.Debug($"HandleKeepAliveResponse id={id} expected={_keepAliveId} pending={_keepAlivePending} match={id == _keepAliveId}");
        if (id == _keepAliveId) _keepAlivePending = false;
    }

        //Disconnect disconnects the player, aligned with vanilla ServerPlayer.disconnect
        //Disconnect actively disconnects the player, maps to vanilla ServerGamePacketListenerImpl.disconnect
        //The disconnect packet must be sent before closing the connection, or the client only sees the connection drop without the kick reason
        //Vanilla stop goes through multiPlayerList.removeAll sending multiplayer.disconnect.server_shutdown to every player
    public void Disconnect(string reason)
    {
        if (Connection.IsConnected)
            Connection.Send(new ClientboundDisconnectPacket(Component.Literal(reason)));
        Connection.Disconnect(reason);
    }

        //Disconnect with a component reason; bans/kicks use a translation key component and the client shows it in its local language
    public void Disconnect(Component reason)
    {
        if (Connection.IsConnected)
            Connection.Send(new ClientboundDisconnectPacket(reason));
        Connection.Disconnect("disconnected");
    }
}

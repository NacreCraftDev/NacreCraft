using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Food;
using NacreCraft.Storage;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.Stats;
using NacreCraft.Game.Server;
using NacreCraft.Game.Advancements.Triggers;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Items;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.EntityAttribute;
using NacreCraft.Util;
//The attribute constants class shares a name with the Attributes instance property on Entity, so referencing the constants needs an alias
using EntityAttributes = NacreCraft.Registry.EntityAttribute.Attributes;
using GameStats = NacreCraft.Game.Stats.Stats;

namespace NacreCraft.Game.World.Entity;

//PreviewInventory client hotbar preview PoC, maps to vanilla net.minecraft.world.entity.player.Inventory
//It identifies items by object identity (e.g. the string "cube") and does not use the real ItemStack/Item registry
//The name is deliberately not Inventory: the server side already has a real PlayerInventory under that name, and the two
//have to coexist until the client hotbar renders real ItemStacks
//Hotbar takes slots 0-8, the main inventory slots 9-35, 36 slots total matching vanilla
public sealed class PreviewInventory
{
    //HotbarSlots fixed hotbar slot count of 9, matching vanilla
    public const int HotbarSlots = 9;
    //TotalSlots total slot count, 36 = 9 hotbar + 27 main inventory, matching vanilla
    public const int TotalSlots = 36;

    //_items slot item identities, null means an empty slot
    private readonly object?[] _items = new object?[TotalSlots];

    //GetItem returns the item identity in the given slot, null means empty
    public object? GetItem(int slot) => (uint)slot < TotalSlots ? _items[slot] : null;

    //SetItem sets the item identity in the given slot, null clears it
    public void SetItem(int slot, object? identity)
    {
        if ((uint)slot < TotalSlots) _items[slot] = identity;
    }

    //GetHotbarItem returns the hotbar slot item identity (0-8), a convenience for GameScreen hotbar rendering
    public object? GetHotbarItem(int hotbarSlot) => GetItem(hotbarSlot);
}

//Player player entity, maps to vanilla net.minecraft.world.entity.player.Player
//Extends Entity and holds the core experience/health/hunger fields
//Subsystems such as Inventory/Abilities come later, only basic fields are here
public class Player : LivingEntity
{
    //Id the player entity type registry name is fixed to minecraft:player
    public override Identifier Id => Identifier.WithDefaultNamespace("player");

    //IsPickable players are pickable except in spectator mode, maps to vanilla Player.isPickable
    public override bool IsPickable => !IsSpectator();

    //Type player entity type, the tracker uses it to recognize players
    public override EntityType<object>? Type => EntityTypes.PLAYER;

    //A player is a living entity and blocks block placement, maps to blocksBuilding being enabled in the vanilla LivingEntity constructor
    public override bool BlocksBuilding => true;

    //A player is a living entity and takes fall damage, maps to vanilla LivingEntity overriding Entity
    public override bool TakesFallDamage => true;

    //A player's eyes sit 1.62 above the feet, maps to the eyeHeight declared by the player entity dimensions
    //The base class derives 0.85 of the height, which would put a player's eyes at 1.53
    public override double EyeHeight => 1.62;

    //A player's gravity/knockback resistance/safe fall distance/fall damage multiplier/step height all go through attributes
    public override double DefaultGravity => GetAttributeValue(EntityAttributes.Gravity);
    public override double KnockbackResistance => GetAttributeValue(EntityAttributes.KnockbackResistance);
    public override double SafeFallDistance => GetAttributeValue(EntityAttributes.SafeFallDistance);
    public override double FallDamageMultiplier => GetAttributeValue(EntityAttributes.FallDamageMultiplier);
    public override double MaxUpStep => GetAttributeValue(EntityAttributes.StepHeight);

    //XpLevel player experience level, default 0
    public int XpLevel { get; set; }

    //XpP current experience progress, 0 to 1
    public float XpP { get; set; }

    //XpTotal total accumulated experience points
    public int XpTotal { get; set; }

    //EnchantmentSeed seed used by the enchanting table offers, maps to vanilla Player.enchantmentSeed
    public int EnchantmentSeed { get; set; }

    //GetEnchantmentSeed current enchanting table seed, maps to vanilla getEnchantmentSeed
    public int GetEnchantmentSeed() => EnchantmentSeed;

    //SetEnchantmentSeed writes the seed, used by player data load and the enchanting table menu
    public void SetEnchantmentSeed(int seed) => EnchantmentSeed = seed;

    //OnEnchantmentPerformed consumes levels and rolls a new seed, maps to vanilla onEnchantmentPerformed
    public void OnEnchantmentPerformed(ItemStack itemStack, int enchantmentCost)
    {
        XpLevel -= enchantmentCost;
        if (XpLevel < 0)
        {
            XpLevel = 0;
            XpP = 0.0f;
            XpTotal = 0;
        }
        EnchantmentSeed = GetRandom().NextInt();
    }

    //GiveExperienceLevels adds or removes levels with vanilla zero-floor handling, maps to vanilla giveExperienceLevels
    public void GiveExperienceLevels(int amount)
    {
        XpLevel = Math.Max(0, XpLevel + amount);
        if (XpLevel == 0 && amount < 0)
        {
            XpP = 0.0f;
            XpTotal = 0;
        }
    }

    //TakeXpDelay ticks before this player may pick up another experience orb, maps to vanilla takeXpDelay
    public int TakeXpDelay { get; set; }

    //GiveExperiencePoints adds experience points to the player's total, maps to vanilla Player.giveExperiencePoints
    public virtual void GiveExperiencePoints(int amount)
    {
        if (amount <= 0) return;
        XpTotal = Math.Clamp(XpTotal + amount, 0, int.MaxValue);
    }

    //Food the hunger, saturation and exhaustion state, maps to vanilla Player.foodData
    //A dedicated object now owns the drain, regeneration and starvation simulation instead of the fields living here
    public FoodData Food { get; } = new();

    //FoodLevel hunger value, forwarded to FoodData; kept as a property for the client HUD and existing call sites
    public int FoodLevel
    {
        get => Food.GetFoodLevel();
        set => Food.SetFoodLevel(value);
    }

    //FoodSaturation saturation points, forwarded to FoodData
    public float FoodSaturation
    {
        get => Food.GetSaturationLevel();
        set => Food.SetSaturation(value);
    }

    //FoodExhaustion accumulated exhaustion, forwarded to FoodData
    public float FoodExhaustion => Food.GetExhaustionLevel();

    //Eat applies food and saturation, maps to vanilla FoodData.eat
    public void Eat(int food, float saturationModifier) => Food.Eat(food, saturationModifier);

    //Eat applies a food component, maps to vanilla Player.eat(FoodProperties)
    public void Eat(FoodProperties foodProperties) => Food.Eat(foodProperties);

    //CauseFoodExhaustion adds exhaustion, maps to vanilla Player.causeFoodExhaustion
    public void CauseFoodExhaustion(float amount) => Food.AddExhaustion(amount);

    //GetItemInHand the stack in the given hand, maps to vanilla getItemInHand
    //The hand maps to the main-hand/offhand equipment slots
    public ItemStack GetItemInHand(InteractionHand hand)
        => hand == InteractionHand.MainHand ? MainHandItem : OffhandItem;

    //SetItemInHand writes the stack in the given hand, maps to vanilla setItemInHand
    public void SetItemInHand(InteractionHand hand, ItemStack stack)
        => SetItemSlot(hand == InteractionHand.MainHand ? EquipmentSlot.MAINHAND : EquipmentSlot.OFFHAND, stack);

    //--- attack strength cooldown, maps to vanilla Player's attackStrengthTicker/itemSwapTicker ---

    private int _attackStrengthTicker;
    private int _itemSwapTicker;
    private Item? _lastMainHandItem;

    //AttackStrengthTicker ticks since the last attack, maps to vanilla attackStrengthTicker
    public int AttackStrengthTicker => _attackStrengthTicker;

    //ItemSwapTicker ticks since the last item swap, maps to vanilla itemSwapTicker
    public int ItemSwapTicker => _itemSwapTicker;

    //GetCurrentItemAttackStrengthDelay attack cooldown in ticks for the current attack speed, maps to vanilla
    public float GetCurrentItemAttackStrengthDelay()
    {
        var attackSpeed = GetAttributeValue(EntityAttributes.AttackSpeed);
        if (attackSpeed <= 0.0 || double.IsNaN(attackSpeed)) return 1f;
        return (float)(1.0 / attackSpeed * 20.0);
    }

    //GetAttackStrengthScale progress of the current attack charge 0..1, maps to vanilla getAttackStrengthScale
    public float GetAttackStrengthScale(float partialTicks)
        => Mth.Clamp((_attackStrengthTicker + partialTicks) / GetCurrentItemAttackStrengthDelay(), 0f, 1f);

    //GetItemSwapScale progress of the item swap charge 0..1, maps to vanilla getItemSwapScale
    public float GetItemSwapScale(float partialTicks)
        => Mth.Clamp((_itemSwapTicker + partialTicks) / GetCurrentItemAttackStrengthDelay(), 0f, 1f);

    //ResetAttackStrengthTicker resets both attack and swap charge, maps to vanilla resetAttackStrengthTicker
    public void ResetAttackStrengthTicker()
    {
        _attackStrengthTicker = 0;
        _itemSwapTicker = 0;
    }

    //ResetOnlyAttackStrengthTicker resets only the attack charge, maps to vanilla resetOnlyAttackStrengthTicker
    public void ResetOnlyAttackStrengthTicker() => _attackStrengthTicker = 0;

    //TickAttackStrength advances the cooldown every tick and resets it when the held item type changes
    public void TickAttackStrength()
    {
        _attackStrengthTicker++;
        _itemSwapTicker++;
        var current = MainHandItem;
        var currentItem = current.IsEmpty() ? null : current.GetItem();
        if (!ReferenceEquals(currentItem, _lastMainHandItem))
        {
            if (_lastMainHandItem is not null && currentItem is not null) ResetAttackStrengthTicker();
            _lastMainHandItem = currentItem;
        }
    }

    //Tick runs the living tick and advances the attack charge, maps to vanilla Player.tick
    public override void Tick()
    {
        base.Tick();
        TickAttackStrength();
        TickAutoSpinAttack();
        if (TakeXpDelay > 0) TakeXpDelay--;
    }

    //OnEquipmentSlotChanged updates equipment attribute modifiers and resets attack charge when the main hand item changes
    protected internal override void OnEquipmentSlotChanged(EquipmentSlot slot, ItemStack oldStack, ItemStack newStack)
    {
        base.OnEquipmentSlotChanged(slot, oldStack, newStack);
        if (slot != EquipmentSlot.MAINHAND) return;
        var oldItem = oldStack.IsEmpty() ? null : oldStack.GetItem();
        var newItem = newStack.IsEmpty() ? null : newStack.GetItem();
        if (!ReferenceEquals(oldItem, newItem)) ResetAttackStrengthTicker();
        _lastMainHandItem = newItem;
    }

    //--- riptide auto spin attack state, maps to vanilla Player/LivingEntity autoSpinAttack ---

    private int _autoSpinAttackTicks;
    private float _autoSpinAttackDamage;
    private ItemStack? _autoSpinAttackItemStack;

    //IsAutoSpinAttack whether a riptide spin attack is active, maps to vanilla isAutoSpinAttack
    public bool IsAutoSpinAttack => _autoSpinAttackTicks > 0;

    //AutoSpinAttackTicks remaining spin attack ticks, maps to vanilla autoSpinAttackTicks
    public int AutoSpinAttackTicks => _autoSpinAttackTicks;

    //StartAutoSpinAttack begins the riptide spin attack, maps to vanilla startAutoSpinAttack
    public void StartAutoSpinAttack(int activationTicks, float damage, ItemStack itemStackUsed)
    {
        _autoSpinAttackTicks = activationTicks;
        _autoSpinAttackDamage = damage;
        _autoSpinAttackItemStack = itemStackUsed;
    }

    //TickAutoSpinAttack advances the spin attack and hits the first living entity touched, maps to checkAutoSpinAttack
    public void TickAutoSpinAttack()
    {
        if (_autoSpinAttackTicks <= 0) return;
        _autoSpinAttackTicks--;
        if (Level is NacreCraft.Storage.ServerLevel level)
        {
            foreach (var entity in level.EntitiesInBox(BoundingBox.Inflate(0.3, 0.3, 0.3)))
            {
                if (entity is not LivingEntity living || ReferenceEquals(living, this) || living.IsSpectator()
                    || !CanAttack(living)) continue;
                Attack(living);
                _autoSpinAttackTicks = 0;
                Velocity = Velocity.Multiply(-0.2);
                break;
            }
        }
        if (_autoSpinAttackTicks <= 0)
        {
            _autoSpinAttackDamage = 0.0f;
            _autoSpinAttackItemStack = null;
        }
    }

    //AttackDamage attack damage from the attack_damage attribute, including weapon modifiers applied by equipment
    public float AttackDamage => (float)GetAttributeValue(EntityAttributes.AttackDamage);

    //Attack performs a melee attack, maps to vanilla Player.attack
    //Damage scales with the attack strength charge; a full charge on a falling player crits and a grounded full swing with a
    //sword sweeps nearby targets; sprinting adds extra knockback and breaks the sprint afterwards
    public virtual bool Attack(NacreCraft.Registry.Entity target)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (ReferenceEquals(target, this) || target.IsRemoved) return false;
        if (target is LivingEntity livingTarget && !CanAttack(livingTarget)) return false;
        var ownerList = (this as ServerPlayer)?.OwnerList;
        var weapon = IsAutoSpinAttack && _autoSpinAttackItemStack is { } spinItem ? spinItem : MainHandItem;
        var scale = GetAttackStrengthScale(0.5f);
        var baseDamage = IsAutoSpinAttack
            ? _autoSpinAttackDamage
            : (float)GetAttributeValue(EntityAttributes.AttackDamage);
        baseDamage *= 0.2f + scale * scale * 0.8f;
        var fullStrength = scale > 0.9f;
        var sprintKnockback = IsSprinting && fullStrength;
        var smashAttack = weapon.GetItem() is MaceItem && MaceItem.CanSmashAttack(this);
        if (smashAttack)
            baseDamage += MaceItem.GetAttackDamageBonus(target, (float)FallDistance, baseDamage);
        var critical = fullStrength && FallDistance > 0.0 && !OnGround && !IsInWater && !IsPassenger
                       && target is LivingEntity && !IsSprinting;
        if (critical) baseDamage *= 1.5f;
        var damageSource = smashAttack ? DamageSources().Mace(this) : DamageSources().PlayerAttack(this);
        if (critical)
            damageSource = new DamageSource(damageSource.TypeHolder, damageSource.DirectEntity,
                damageSource.CausingEntity) { Critical = true };
        var sweep = fullStrength && !critical && !sprintKnockback && OnGround && IsSword(weapon);

        bool damaged;
        if (target is ServerPlayer otherPlayer && ownerList is not null)
        {
            damaged = ownerList.HurtPlayer(otherPlayer, (ServerPlayer)this, baseDamage, damageSource);
        }
        else if (target is LivingEntity living && Level is NacreCraft.Storage.ServerLevel level)
        {
            damaged = living.HurtServer(level, damageSource, baseDamage);
        }
        else
        {
            damaged = target.Hurt(baseDamage, Pos);
        }

        if (!damaged)
        {
            PlayAttackSound(SoundEvents.PlayerAttackWeak, ownerList);
            return false;
        }

        if (target is LivingEntity hurtLiving)
        {
            if (sprintKnockback)
            {
                hurtLiving.ApplyKnockback(0.5, Pos.X - target.Pos.X, Pos.Z - target.Pos.Z);
                if (this is ServerPlayer sprintPlayer) sprintPlayer.SetSprinting(false);
                else IsSprinting = false;
            }
            if (target is not ServerPlayer)
            {
                if (ownerList is not null)
                {
                    ownerList.BroadcastAll(new ClientboundEntityEventPacket(target.EntityId, 2));
                    ServerSounds.PlaySound(ownerList, SoundEvents.GenericHurt, SoundSource.Neutral,
                        target.Pos.X, target.Pos.Y, target.Pos.Z, 1f, 1f);
                }
                else
                {
                    hurtLiving.BroadcastEntityEvent(2);
                    hurtLiving.PlaySound(SoundEvents.GenericHurt, SoundSource.Neutral, 1f, 1f);
                }
            }
            if (sweep) DoSweepAttack(hurtLiving, baseDamage, damageSource, scale);
            if (hurtLiving.IsDeadOrDying && this is ServerPlayer serverPlayer)
            {
                if (target is ServerPlayer)
                {
                    serverPlayer.AwardStat(GameStats.Custom.Get(GameStats.PlayerKills));
                }
                else
                {
                    serverPlayer.AwardStat(GameStats.Custom.Get(GameStats.MobKills));
                    if (hurtLiving.Type is { } killedType)
                        serverPlayer.AwardStat(GameStats.EntityKilled.Get(killedType));
                }
                CriteriaTriggers.PlayerKilledEntity.Trigger(serverPlayer, hurtLiving);
            }
        }

        if (critical) PlayAttackSound(SoundEvents.PlayerAttackCrit, ownerList);
        else if (sweep) PlayAttackSound(SoundEvents.PlayerAttackSweep, ownerList);
        else PlayAttackSound(fullStrength ? SoundEvents.PlayerAttackStrong : SoundEvents.PlayerAttackWeak, ownerList);
        if (target is LivingEntity maceTarget && weapon.GetItem() is MaceItem mace)
        {
            mace.HurtEnemy(weapon, maceTarget, this);
            mace.PostHurtEnemy(weapon, maceTarget, this);
        }
        DamageWeapon(weapon, sweep ? 2 : 1);
        return true;
    }

    //Attack overload for living targets, maps to vanilla attack(Entity) callers holding a LivingEntity
    public bool Attack(LivingEntity target) => Attack((NacreCraft.Registry.Entity)target);

    private static bool IsSword(ItemStack stack)
    {
        if (stack.IsEmpty()) return false;
        if (stack.Is(ItemTags.Swords)) return true;
        return stack.GetItem().Id.Path.EndsWith("_sword", StringComparison.Ordinal);
    }

    private void DoSweepAttack(LivingEntity primary, float baseDamage, DamageSource source, float scale)
    {
        if (Level is not NacreCraft.Storage.ServerLevel level) return;
        var sweepDamage = 1.0f + (float)GetAttributeValue(EntityAttributes.SweepingDamageRatio) * baseDamage;
        var nearby = level.GetEntitiesOfClass<LivingEntity>(
            primary.BoundingBox.Inflate(1.0, 0.25, 1.0),
            candidate => !ReferenceEquals(candidate, this) && !ReferenceEquals(candidate, primary)
                         && !IsAlliedTo(candidate) && candidate.IsAlive() && Pos.DistanceToSqr(candidate.Pos) < 9.0);
        foreach (var entity in nearby)
        {
            if (!entity.HurtServer(level, source, sweepDamage * scale)) continue;
            entity.ApplyKnockback(0.4, Pos.X - entity.Pos.X, Pos.Z - entity.Pos.Z);
        }
    }

    private void DamageWeapon(ItemStack weapon, int amount)
    {
        var creative = GameMode == NacreCraft.Game.World.Level.GameType.Creative.Id
                       || (this is ServerPlayer player && player.GameType == NacreCraft.Game.World.Level.GameType.Creative);
        if (creative || weapon.IsEmpty()) return;
        if (weapon.Get<object>(DataComponents.MAX_DAMAGE) is not int maxDamage || maxDamage <= 0) return;
        var damage = weapon.Get<object>(DataComponents.DAMAGE) is int current ? current : 0;
        damage += amount;
        if (damage >= maxDamage)
        {
            SetItemInHand(InteractionHand.MainHand, ItemStack.Empty);
            return;
        }
        weapon.Set<object>(DataComponents.DAMAGE, damage);
    }

    private void PlayAttackSound(SoundEvent sound, PlayerList? ownerList)
    {
        if (ownerList is not null)
        {
            ServerSounds.PlaySound(ownerList, sound, SoundSource.Players,
                Pos.X, Pos.Y, Pos.Z, 1f, 1f);
            return;
        }
        PlaySound(sound, SoundSource.Players, 1f, 1f);
    }

    //IsSecondaryUseActive whether the secondary use key is held, maps to vanilla isSecondaryUseActive
    //The input state lives on ServerPlayer, the base player reports false
    public virtual bool IsSecondaryUseActive() => false;

    //KnownMovement last movement reported by the client for this tick, maps to vanilla knownMovement
    public Vec3 KnownMovement { get; private set; } = Vec3.Zero;

    //SetKnownMovement records the movement the client reported this tick, maps to vanilla setKnownMovement
    public void SetKnownMovement(Vec3 movement) => KnownMovement = movement;

    //ResetKnownMovement clears the tick's recorded movement, maps to the serverbound_client_tick_end reset
    public void ResetKnownMovement() => KnownMovement = Vec3.Zero;

    //GetEntityInteractionRange current reach for interacting with entities, maps to vanilla getEntityInteractionRange
    public double GetEntityInteractionRange() => GetAttributeValue(EntityAttributes.EntityInteractionRange);

    //CanInteractWithEntity whether this player is close enough to the given entity, maps to vanilla canInteractWithEntity
    //Both entities must live in the same level; the range is the larger of the entity interaction range and the passed distance
    public bool CanInteractWithEntity(NacreCraft.Registry.Entity entity, double distance = 3.0)
    {
        if (entity.IsRemoved || !ReferenceEquals(Level, entity.Level)) return false;
        var range = Math.Max(distance, GetEntityInteractionRange());
        return Pos.DistanceToSqr(entity.Pos) <= range * range;
    }

    //AddAdditionalSaveData writes the hunger state alongside the living fields, maps to Player.addAdditionalSaveData
    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        Food.AddAdditionalSaveData(tag);
    }

    //ReadAdditionalSaveData restores the hunger state, maps to Player.readAdditionalSaveData
    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        Food.ReadAdditionalSaveData(tag);
    }

    //AbsorptionHealth absorption health (golden apple etc.), default 0, used to render absorption hearts
    public float AbsorptionHealth { get; set; }

    //ActiveEffects current active potion effect set, used by forPlayer to detect POISON/WITHER/REGENERATION
    public HashSet<MobEffect> ActiveEffects { get; set; } = new();

    //IsFullyFrozen whether the player is fully frozen (powder snow etc.), used by forPlayer to detect FROZEN
    public bool IsFullyFrozen { get; set; }

    //IsHardcore hardcore mode, used to pick the hardcore heart sprite variant, matching vanilla level.getLevelData().isHardcore()
    public bool IsHardcore { get; set; }

    //GameMode 0=survival 1=creative 2=adventure 3=spectator
    public int GameMode { get; set; }

    //IsSpectator whether the player is in spectator mode, maps to vanilla Player.isSpectator
    //IsSpectator whether the player is in spectator mode, derived from the game mode
    public override bool IsSpectator() => GameMode == NacreCraft.Game.World.Level.GameType.Spectator.Id;

    //IsCreative whether the player is in creative mode, maps to vanilla Player.isCreative
    public virtual bool IsCreative() => GameMode == NacreCraft.Game.World.Level.GameType.Creative.Id;

    //GetSoundSource player sounds play in the players category, maps to vanilla Player.getSoundSource
    public override SoundSource GetSoundSource() => SoundSource.Players;

    //IsTextFilteringEnabled whether the client asked for filtered chat text; the client information flag is not stored on the player yet
    public virtual bool IsTextFilteringEnabled() => false;

    //PreviewInventory hotbar preview data, hotbar 0-8, main inventory 9-35
    //Production fills the real inventory from network packets; this stays a client-side preview until then
    public PreviewInventory PreviewInventory { get; } = new();

    //Inventory the real 36-slot inventory plus the equipment view, maps to vanilla Player.inventory
    public Inventory Inventory { get; }

    //EnderChestInventory the shared 27-slot ender chest inventory, maps to vanilla Player.enderChestInventory
    public PlayerEnderChestContainer EnderChestInventory { get; } = new();

    //GetSlot resolves player inventory and ender chest slots before equipment, maps to vanilla Player.getSlot
    public override SlotAccess? GetSlot(int slot)
    {
        if (slot is >= 0 and < NacreCraft.Game.World.Entity.Inventory.InventorySize)
            return SlotAccess.ForContainer(Inventory, slot);
        if (slot is >= 200 and < 227)
            return SlotAccess.ForContainer(EnderChestInventory, slot - 200);
        return base.GetSlot(slot);
    }

    //Abilities flight/build flags and speeds, maps to vanilla Player.abilities
    public Abilities Abilities { get; } = new();

    //Equipment overrides the living entity equipment so the main hand stays the selected hotbar slot, maps to vanilla createEquipment
    private PlayerEquipment? _equipment;
    public override EntityEquipment Equipment => _equipment ??= new PlayerEquipment(this);

    //HasInfiniteMaterials whether the player has creative flight/build abilities, maps to vanilla hasInfiniteMaterials
    public virtual bool HasInfiniteMaterials() => GameMode == NacreCraft.Game.World.Level.GameType.Creative.Id;

    //GetLuck the player's luck attribute, maps to vanilla Player.getLuck
    public float GetLuck() => (float)GetAttributeValue(EntityAttributes.Luck);

    public Player()
    {
        //The inventory and the equipment view share the same main-hand slot
        Inventory = new Inventory(this, Equipment);
        //The player attribute map is taken by type, maps to vanilla Player.createAttributes
        SetAttributes(new AttributeMap(DefaultAttributes.GetSupplier(EntityTypes.PLAYER) ?? AttributeSupplier.Empty));
        //The player stands slightly above the origin by default
        Pos = new Vec3(0, 0, 0);
        //Pre-fills the 9 hotbar slots with cube items to demo hotbar item icon rendering
        //In production, ClientboundContainerSetContentPacket fills in real ItemStacks
        for (var i = 0; i < PreviewInventory.HotbarSlots; i++)
            PreviewInventory.SetItem(i, "cube");
    }
}

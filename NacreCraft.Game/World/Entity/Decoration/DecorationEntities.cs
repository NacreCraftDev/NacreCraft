using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Items.Equipment;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Decoration;

//LeashFenceKnotEntity a fence knot holding leads, maps to vanilla net.minecraft.world.entity.decoration.LeashFenceKnotEntity
//The leashable scan and knot lookup are left to the leash layer; the knot position and item drop are ported
public sealed class LeashFenceKnotEntity : BlockAttachedEntity
{
    private readonly EntityType<object> _type;

    public LeashFenceKnotEntity(EntityType<object> type, BlockPos pos) : base(pos)
    {
        _type = type;
        RecalculateBoundingBox();
    }

    public override Identifier Id => _type.Id;

    public override EntityType<object>? Type => _type;

    public override bool IsPickable => true;

    protected override void RecalculateBoundingBox()
        => Pos = new Vec3(AttachedPos.X + 0.5, AttachedPos.Y + 0.5, AttachedPos.Z + 0.5);

    public override bool Survives() => true;

    public override void DropItem(ServerLevel level, NacreCraft.Registry.Entity? causedBy)
    {
        var lead = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("lead"));
        if (lead is null) return;
        level.AddEntity(new ItemEntity(EntityTypes.ITEM, Pos.X, Pos.Y, Pos.Z,
            new ItemStack(lead.BuiltInRegistryHolder, 1, DataComponentPatch.Empty)));
    }

    public static LeashFenceKnotEntity? GetKnot(ServerLevel level, BlockPos pos)
        => level.GetEntitiesOfClass<LeashFenceKnotEntity>(
                new AABB(pos.X, pos.Y, pos.Z, pos.X + 1, pos.Y + 1, pos.Z + 1))
            .FirstOrDefault();

    public static LeashFenceKnotEntity CreateKnot(ServerLevel level, BlockPos pos)
    {
        var knot = new LeashFenceKnotEntity(EntityTypes.LEASH_KNOT, pos) { Level = level };
        level.AddEntity(knot);
        return knot;
    }

    //GetPickResult the knot is picked as a lead, maps to vanilla getPickResult
    public ItemStack GetPickResult()
        => new(BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("lead"))!.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);

    //PlayPlacementSound plays the tie sound, maps to vanilla playPlacementSound
    public void PlayPlacementSound()
    {
        if (Level is ServerLevel level)
            level.PlaySound(SoundEvents.LeadTied, SoundSource.Blocks, BlockPosition(), 1f, 1f);
    }

    //Interact ties mobs leashed to the player onto this knot and releases them when empty-handed, maps to vanilla LeashFenceKnotEntity.interact
    public InteractionResult Interact(Player player, InteractionHand hand)
    {
        if (Level is not ServerLevel level) return InteractionResult.Pass;
        var held = player.GetItemInHand(hand);
        if (held.GetItem() is ShearsItem)
        {
            var sheared = DropAllLeashConnections(player);
            if (sheared) return InteractionResult.Success;
        }
        var attached = false;
        foreach (var candidate in level.GetEntitiesOfClass<LivingEntity>(BoundingBox.Inflate(16.0, 16.0, 16.0)))
        {
            if (candidate is not Leashable leashable) continue;
            if (!ReferenceEquals(leashable.GetLeashHolder(), player)) continue;
            if (!leashable.CanHaveALeashAttachedTo(this)) continue;
            leashable.SetLeashedTo(this, true);
            attached = true;
        }
        var anyDropped = false;
        if (!attached && !player.IsSecondaryUseActive())
        {
            foreach (var candidate in level.GetEntitiesOfClass<LivingEntity>(BoundingBox.Inflate(16.0, 16.0, 16.0)))
            {
                if (candidate is not Leashable leashable) continue;
                if (!ReferenceEquals(leashable.GetLeashHolder(), this)) continue;
                if (!leashable.CanHaveALeashAttachedTo(player)) continue;
                leashable.SetLeashedTo(player, true);
                anyDropped = true;
            }
        }
        if (attached || anyDropped)
        {
            level.PlaySound(SoundEvents.LeadTied, SoundSource.Blocks, BlockPosition(), 1f, 1f);
            return InteractionResult.Success;
        }
        return InteractionResult.Pass;
    }

    //DropAllLeashConnections detaches all mobs tied to this knot, maps to vanilla dropAllLeashConnections
    private bool DropAllLeashConnections(Player player)
    {
        if (Level is not ServerLevel level) return false;
        var dropped = false;
        foreach (var candidate in level.GetEntitiesOfClass<LivingEntity>(BoundingBox.Inflate(16.0, 16.0, 16.0)))
        {
            if (candidate is not Leashable leashable) continue;
            if (!ReferenceEquals(leashable.GetLeashHolder(), this)) continue;
            leashable.DropLeash();
            dropped = true;
        }
        if (dropped)
            level.PlaySound(SoundEvents.ShearsSnip, SoundSource.Blocks, BlockPosition(), 1f, 1f);
        return dropped;
    }
}

//ArmorStand an armor stand, maps to the body/pose half of vanilla net.minecraft.world.entity.decoration.ArmorStand
//Equipment interaction and poses are not ported; dimensions and flags are stored
public sealed class ArmorStand : LivingEntity
{
    private readonly EntityType<object> _type;
    private ResolvableProfile? _profile;

    public ArmorStand(EntityType<object> type) => _type = type;

    public ArmorStand(EntityType<object> type, double x, double y, double z) : this(type)
        => Pos = new Vec3(x, y, z);

    public override Identifier Id => _type.Id;

    public override EntityType<object>? Type => _type;

    public bool IsSmall { get; private set; }
    public bool ShowArms { get; private set; }
    public bool IsHidden { get; private set; }
    public bool IsInvisible { get; private set; }
    public bool ShowBasePlate { get; private set; } = true;

    public override double Width => IsSmall ? 0.5 : 0.5;
    public override double Height => IsSmall ? 0.9875 : 1.975;

    public void SetSmall(bool small) => IsSmall = small;
    public void SetShowArms(bool show) => ShowArms = show;
    public void SetHidden(bool hidden) => IsHidden = hidden;
    public void SetInvisible(bool invisible) => IsInvisible = invisible;
    public void SetShowBasePlate(bool show) => ShowBasePlate = show;

    public override bool CanBeHitByProjectile => true;

    public override bool IsPickable => true;

    private static readonly EquipmentSlot[] ArmorStandSlots =
    {
        EquipmentSlot.HEAD, EquipmentSlot.CHEST, EquipmentSlot.LEGS, EquipmentSlot.FEET,
        EquipmentSlot.MAINHAND, EquipmentSlot.OFFHAND,
    };

    //Interact handles equipment placement and swaps, maps to vanilla ArmorStand.interact
    public InteractionResult Interact(Player player, InteractionHand hand, Vec3? hitLocation = null)
    {
        if (IsRemoved) return InteractionResult.Pass;
        var held = player.GetItemInHand(hand);
        if (held.GetItem() is NameTagItem) return InteractionResult.Pass;
        if (player.IsSpectator()) return InteractionResult.Success;
        if (held.IsEmpty())
        {
            var clickedSlot = GetClickedSlot(hitLocation ?? new Vec3(0, Height / 2, 0));
            if (HasItemInSlot(clickedSlot) && SwapItem(player, clickedSlot, held, hand))
                return InteractionResult.SuccessServer;
        }
        else
        {
            var handSlot = GetEquipmentSlotForItem(held);
            if (handSlot == EquipmentSlot.BODY) return InteractionResult.Fail;
            if ((handSlot == EquipmentSlot.MAINHAND || handSlot == EquipmentSlot.OFFHAND) && !ShowArms)
                return InteractionResult.Fail;
            if (SwapItem(player, handSlot, held, hand))
                return InteractionResult.SuccessServer;
        }
        return InteractionResult.Pass;
    }

    //GetClickedSlot resolves the equipment slot under the hit point, maps to vanilla ArmorStand.getClickedSlot
    private EquipmentSlot GetClickedSlot(Vec3 location)
    {
        var small = IsSmall;
        var clickY = location.Y;
        var feetTop = small ? 0.8 : 0.45;
        if (clickY >= 0.1 && clickY < 0.1 + feetTop && HasItemInSlot(EquipmentSlot.FEET))
            return EquipmentSlot.FEET;
        var chestBottom = small ? 0.3 : 0.0;
        var chestHeight = small ? 1.0 : 0.7;
        if (clickY >= 0.9 + chestBottom && clickY < 0.9 + chestBottom + chestHeight
            && HasItemInSlot(EquipmentSlot.CHEST))
            return EquipmentSlot.CHEST;
        var legsHeight = small ? 1.0 : 0.8;
        if (clickY >= 0.4 && clickY < 0.4 + legsHeight && HasItemInSlot(EquipmentSlot.LEGS))
            return EquipmentSlot.LEGS;
        if (clickY >= 1.6 && HasItemInSlot(EquipmentSlot.HEAD))
            return EquipmentSlot.HEAD;
        if (HasItemInSlot(EquipmentSlot.MAINHAND)) return EquipmentSlot.MAINHAND;
        if (HasItemInSlot(EquipmentSlot.OFFHAND)) return EquipmentSlot.OFFHAND;
        return EquipmentSlot.MAINHAND;
    }

    //SwapItem exchanges the slot and the player's hand stack following the vanilla count rules
    private bool SwapItem(Player player, EquipmentSlot slot, ItemStack playerStack, InteractionHand hand)
    {
        var current = GetItemBySlot(slot);
        if (player.HasInfiniteMaterials() && current.IsEmpty() && !playerStack.IsEmpty())
        {
            SetItemSlot(slot, playerStack.CopyWithCount(1));
            PlaySound(SoundEvents.ArmorEquipGeneric, 0.8f, 0.8f);
            return true;
        }
        if (!playerStack.IsEmpty() && playerStack.GetCount() > 1)
        {
            if (!current.IsEmpty()) return false;
            SetItemSlot(slot, playerStack.Split(1));
            PlaySound(SoundEvents.ArmorEquipGeneric, 0.8f, 0.8f);
            return true;
        }
        SetItemSlot(slot, playerStack);
        player.SetItemInHand(hand, current);
        if (!current.IsEmpty() || !playerStack.IsEmpty())
            PlaySound(SoundEvents.ArmorEquipGeneric, 0.8f, 0.8f);
        return true;
    }

    //GetPickResult an armor stand is picked as its item, maps to vanilla getPickResult
    public ItemStack GetPickResult()
        => new(BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("armor_stand"))!.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);

    protected override void AddAdditionalSaveData(NacreCraft.Nbt.CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutBoolean("Small", IsSmall);
        tag.PutBoolean("ShowArms", ShowArms);
        tag.PutBoolean("Invisible", IsInvisible);
        tag.PutBoolean("NoBasePlate", !ShowBasePlate);
        tag.PutBoolean("Marker", IsHidden);
    }

    protected override void ReadAdditionalSaveData(NacreCraft.Nbt.CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        IsSmall = tag.GetBooleanOr("Small", false);
        ShowArms = tag.GetBooleanOr("ShowArms", false);
        IsInvisible = tag.GetBooleanOr("Invisible", false);
        ShowBasePlate = !tag.GetBooleanOr("NoBasePlate", false);
        IsHidden = tag.GetBooleanOr("Marker", false);
    }

    public override void Tick()
    {
        TickBase();
    }
}

//Mannequin a player-like mannequin, maps to vanilla net.minecraft.world.entity.decoration.Mannequin
//Only the profile and basic dimensions are stored; pose/equipment follow the Avatar base in a later pass
public sealed class Mannequin : Avatar
{
    private readonly EntityType<object> _type;
    private readonly ResolvableProfile _profile;

    public Mannequin(EntityType<object> type, ResolvableProfile profile)
    {
        _type = type;
        _profile = profile;
    }

    public override Identifier Id => _type.Id;

    public override EntityType<object>? Type => _type;

    public override ResolvableProfile GetProfile() => _profile;

    public override void Tick()
    {
        TickBase();
    }
}


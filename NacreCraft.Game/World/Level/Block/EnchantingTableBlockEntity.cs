using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Nbt;
using NacreCraft.Network.Chat;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Level.Block;

//EnchantingTableBlockEntity enchanting table block entity, maps to vanilla net.minecraft.world.level.block.entity.EnchantingTableBlockEntity
//Holds the animated book transform and optional custom name, and opens the enchantment menu
public sealed class EnchantingTableBlockEntity : BlockEntity, MenuProvider
{
    private static readonly Component DefaultName = Component.Translatable("container.enchant");
    private static readonly RandomSource AnimationRandom = RandomSource.Create();

    private Component? _customName;

    public EnchantingTableBlockEntity(BlockPos pos) : base(BlockEntityTypes.ENCHANTING_TABLE, pos) { }

    //Animation state the client renderer interpolates, maps to the vanilla public fields
    public int Time { get; private set; }
    public float Flip { get; private set; }
    public float OFlip { get; private set; }
    public float FlipT { get; private set; }
    public float FlipA { get; private set; }
    public float Open { get; private set; }
    public float OOpen { get; private set; }
    public float Rot { get; private set; }
    public float ORot { get; private set; }
    public float TRot { get; private set; }

    public Component DisplayName => GetName();

    public AbstractContainerMenu CreateMenu(int containerId, PlayerInventory inventory, ServerPlayer player)
        => new EnchantmentMenu(containerId, inventory,
            Level is ServerLevel level ? ContainerLevelAccess.Create(level, Pos) : ContainerLevelAccess.Null, player);

    public Component GetName() => _customName ?? DefaultName;

    public Component? GetCustomName() => _customName;

    public void SetCustomName(Component? name) => _customName = name;

    public override void Tick()
    {
        if (Level is ServerLevel level) BookAnimationTick(level, Pos, this);
        else AnimationStep(null);
    }

    //BookAnimationTick advances the book open/rotate/flip animation based on the nearest player, maps to vanilla bookAnimationTick
    public static void BookAnimationTick(ServerLevel level, BlockPos pos, EnchantingTableBlockEntity entity)
    {
        entity.OOpen = entity.Open;
        entity.ORot = entity.Rot;
        Player? nearest = null;
        var nearestDistance = double.MaxValue;
        var box = new AABB(pos.X - 3.0, pos.Y - 3.0, pos.Z - 3.0, pos.X + 4.0, pos.Y + 4.0, pos.Z + 4.0);
        foreach (var player in level.GetEntitiesOfClass<Player>(box))
        {
            if (player.IsSpectator() || player.IsRemoved) continue;
            var distance = player.DistanceToSqr(pos.X + 0.5, pos.Y + 0.5, pos.Z + 0.5);
            if (distance > 9.0 || distance >= nearestDistance) continue;
            nearest = player;
            nearestDistance = distance;
        }
        entity.AnimationStep(nearest, pos);
    }

    private void AnimationStep(Player? player, BlockPos? pos = null)
    {
        if (player is not null && pos is { } tablePos)
        {
            var xd = player.Pos.X - (tablePos.X + 0.5);
            var zd = player.Pos.Z - (tablePos.Z + 0.5);
            TRot = (float)Mth.Atan2(zd, xd);
            Open += 0.1f;
            if (Open < 0.5f || AnimationRandom.NextInt(40) == 0)
            {
                var old = FlipT;
                do
                {
                    FlipT += AnimationRandom.NextInt(4) - AnimationRandom.NextInt(4);
                } while (old == FlipT);
            }
        }
        else
        {
            TRot += 0.02f;
            Open -= 0.1f;
        }
        while (Rot >= MathF.PI) Rot -= MathF.PI * 2;
        while (Rot < -MathF.PI) Rot += MathF.PI * 2;
        while (TRot >= MathF.PI) TRot -= MathF.PI * 2;
        while (TRot < -MathF.PI) TRot += MathF.PI * 2;
        var diff = TRot - Rot;
        while (diff >= MathF.PI) diff -= MathF.PI * 2;
        while (diff < -MathF.PI) diff += MathF.PI * 2;
        Rot += diff * 0.4f;
        Open = Mth.Clamp(Open, 0.0f, 1.0f);
        Time++;
        OFlip = Flip;
        var flipDiff = (FlipT - Flip) * 0.4f;
        flipDiff = Mth.Clamp(flipDiff, -0.2f, 0.2f);
        FlipA += (flipDiff - FlipA) * 0.9f;
        Flip += FlipA;
    }

    public override void SaveAdditional(CompoundTag tag)
    {
        base.SaveAdditional(tag);
        if (_customName is null) return;
        var encoded = ComponentSerialization.Codec.EncodeStart(NbtOps.Instance, _customName);
        if (encoded.Result().IsPresent) tag.Put("CustomName", encoded.GetOrThrow());
    }

    public override void LoadAdditional(CompoundTag tag)
    {
        base.LoadAdditional(tag);
        _customName = null;
        if (tag["CustomName"] is not { } customNameTag) return;
        var parsed = ComponentSerialization.Codec.Parse(NbtOps.Instance, customNameTag).Result();
        if (parsed.IsPresent) _customName = parsed.Get();
    }

    protected override void ApplyImplicitComponents(DataComponentGetter components)
    {
        base.ApplyImplicitComponents(components);
        if (components.Get<object>(DataComponents.CUSTOM_NAME) is Component name) _customName = name;
    }

    protected override void CollectImplicitComponents(DataComponentMapBuilder components)
    {
        base.CollectImplicitComponents(components);
        if (_customName is not null) components.Set(DataComponents.CUSTOM_NAME, (object)_customName);
    }
}

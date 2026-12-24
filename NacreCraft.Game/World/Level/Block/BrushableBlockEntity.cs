using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Loot;
using NacreCraft.Logging;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//BrushableBlockEntity brushing state of suspicious sand and suspicious gravel, maps to vanilla net.minecraft.world.level.block.entity.BrushableBlockEntity
//Stores the hidden item or pending loot table, accumulates brush hits and exposes dusted progress on the block state
public sealed class BrushableBlockEntity : BlockEntity
{
    //BrushCooldownTicks minimum ticks between two counted brush strokes, maps to vanilla BRUSH_COOLDOWN_TICKS
    public const int BrushCooldownTicks = 10;

    //BrushResetTicks ticks after the last stroke before progress starts retracting, maps to vanilla BRUSH_RESET_TICKS
    public const int BrushResetTicks = 40;

    //RequiredBrushesToBreak strokes needed to reveal the block and drop the item, maps to vanilla REQUIRED_BRUSHES_TO_BREAK
    public const int RequiredBrushesToBreak = 10;

    private int _brushCount;
    private long _brushCountResetsAtTick;
    private long _coolDownEndsAtTick;
    private ItemStack _item = ItemStack.Empty;
    private Direction? _hitDirection;
    private Identifier? _lootTable;
    private long _lootTableSeed;

    public BrushableBlockEntity(BlockPos pos) : base(BlockEntityTypes.BRUSHABLE_BLOCK, pos)
    {
    }

    public int BrushCount => _brushCount;

    public Direction? GetHitDirection() => _hitDirection;

    public ItemStack GetItem() => _item;

    //SetLootTable attaches a loot table resolved on the first brush stroke, maps to vanilla setLootTable
    public void SetLootTable(Identifier lootTable, long seed)
    {
        _lootTable = lootTable;
        _lootTableSeed = seed;
    }

    //Brush records one stroke and returns true once the block completed and the brush should take damage
    public bool Brush(long gameTime, ServerLevel level, LivingEntity user, Direction direction, ItemStack brush)
    {
        _hitDirection ??= direction;
        _brushCountResetsAtTick = gameTime + BrushResetTicks;
        if (gameTime < _coolDownEndsAtTick) return false;
        _coolDownEndsAtTick = gameTime + BrushCooldownTicks;
        UnpackLootTable(level, user, brush);
        var previousState = GetCompletionState();
        if (++_brushCount >= RequiredBrushesToBreak)
        {
            BrushingCompleted(level, user, brush);
            return true;
        }
        if (level.GetBlockState(Pos) is { } state) level.ScheduleTick(Pos, state.Owner, BrushableBlock.TickDelay);
        var completionState = GetCompletionState();
        if (previousState != completionState && level.GetBlockState(Pos) is { Owner: BrushableBlock } dustedState)
        {
            level.SetBlock(Pos, dustedState.SetValue(BrushableBlock.DustedProperty, completionState), 3);
        }
        return false;
    }

    //CheckReset retracts progress when no strokes arrive and clears the hit direction once idle, maps to vanilla checkReset
    public void CheckReset(ServerLevel level)
    {
        if (_brushCount != 0 && level.GameTime >= _brushCountResetsAtTick)
        {
            var previousState = GetCompletionState();
            _brushCount = Math.Max(0, _brushCount - 2);
            var completionState = GetCompletionState();
            if (previousState != completionState && level.GetBlockState(Pos) is { Owner: BrushableBlock } state)
                level.SetBlock(Pos, state.SetValue(BrushableBlock.DustedProperty, completionState), 3);
            _brushCountResetsAtTick = level.GameTime + 4;
        }
        if (_brushCount == 0)
        {
            _hitDirection = null;
            _brushCountResetsAtTick = 0;
            _coolDownEndsAtTick = 0;
        }
        else if (level.GetBlockState(Pos) is { } state)
        {
            level.ScheduleTick(Pos, state.Owner, BrushableBlock.TickDelay);
        }
    }

    public int GetCompletionState()
    {
        if (_brushCount == 0) return 0;
        if (_brushCount < 3) return 1;
        if (_brushCount < 6) return 2;
        return 3;
    }

    private void UnpackLootTable(ServerLevel level, LivingEntity user, ItemStack brush)
    {
        if (_lootTable is not { } lootTableId) return;
        var table = LootTables.Active.Get(lootTableId);
        _lootTable = null;
        if (table is null) return;
        var builder = new LootParams.Builder(level)
            .WithParameter(LootContextParams.Origin, new Vec3(Pos.X + 0.5, Pos.Y + 0.5, Pos.Z + 0.5))
            .WithParameter(LootContextParams.ThisEntity, user)
            .WithParameter(LootContextParams.Tool, brush)
            .WithLuck((float)user.GetAttributeValue(NacreCraft.Registry.EntityAttribute.Attributes.Luck));
        var parameters = builder.Create(LootContextParamSets.Archaeology);
        var loot = _lootTableSeed == 0
            ? table.GetRandomItems(parameters)
            : table.GetRandomItems(parameters, _lootTableSeed);
        if (loot.Count > 1) Log.Warning($"Expected max 1 loot from loot table {lootTableId}, but got {loot.Count}");
        _item = loot.Count == 0 ? ItemStack.Empty : loot[0];
        level.BlockEntityChanged(Pos);
    }

    private void BrushingCompleted(ServerLevel level, LivingEntity user, ItemStack brush)
    {
        DropContent(level, user, brush);
        if (level.GetBlockState(Pos) is not { } state) return;
        level.LevelEvent(3008, Pos, state.Id);
        var turnsInto = state.Owner is BrushableBlock brushable ? brushable.GetTurnsInto() : Blocks.AIR;
        level.SetBlock(Pos, turnsInto.DefaultBlockState, 3);
    }

    private void DropContent(ServerLevel level, LivingEntity user, ItemStack brush)
    {
        UnpackLootTable(level, user, brush);
        if (_item.IsEmpty()) return;
        const double itemSize = 0.25;
        var centerRange = 1.0 - itemSize;
        var halfSize = itemSize / 2.0;
        var dropDirection = _hitDirection ?? Direction.Up;
        var dropPos = Pos.Offset(dropDirection);
        var x = dropPos.X + 0.5 * centerRange + halfSize;
        var y = dropPos.Y + 0.5 + EntityTypes.ITEM.Height / 2.0;
        var z = dropPos.Z + 0.5 * centerRange + halfSize;
        var drop = new ItemEntity(EntityTypes.ITEM, x, y, z, _item.Split(level.Random.NextInt(21) + 10));
        drop.SetDeltaMovement(Vec3.Zero);
        level.AddEntity(drop);
        _item = ItemStack.Empty;
    }

    public override void SaveAdditional(CompoundTag tag)
    {
        base.SaveAdditional(tag);
        if (_lootTable is { } lootTable)
        {
            tag.PutString("LootTable", lootTable.ToString());
            if (_lootTableSeed != 0) tag.PutLong("LootTableSeed", _lootTableSeed);
        }
        if (!_item.IsEmpty()) ItemStack.WriteNbt(tag, "item", _item);
        if (_hitDirection is { } direction) tag.PutInt("hit_direction", direction.Id3D);
    }

    public override void LoadAdditional(CompoundTag tag)
    {
        base.LoadAdditional(tag);
        var lootText = tag.GetString("LootTable")?.Value;
        _lootTable = string.IsNullOrEmpty(lootText) ? null : Identifier.TryParse(lootText);
        _lootTableSeed = tag.GetLongOr("LootTableSeed", 0);
        _item = _lootTable is null ? ItemStack.ReadNbt(tag.GetCompound("item")) : ItemStack.Empty;
        _hitDirection = tag.GetInt("hit_direction") is { } direction ? Direction.ById(direction.Value) : null;
    }
}

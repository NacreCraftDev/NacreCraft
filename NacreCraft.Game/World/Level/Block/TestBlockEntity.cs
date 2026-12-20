using NacreCraft.Logging;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry.Enums;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//TestBlockEntity test block state, maps to vanilla net.minecraft.world.level.block.entity.TestBlockEntity
//Holds the mode echoed into the block state, the log message and the powered/triggered flags used by the redstone test path
public sealed class TestBlockEntity : BlockEntity
{
    private string _message = "";
    private bool _powered;
    private bool _triggered;

    public TestBlockEntity(BlockPos pos, BlockState state) : base(BlockEntityTypes.TEST_BLOCK, pos)
    {
        Mode = state.GetValue(TestBlock.MODE);
    }

    public TestBlockMode Mode { get; private set; }

    public bool IsPowered => _powered;

    public bool HasTriggered => _triggered;

    public string Message => _message;

    public void SetMessage(string message) => _message = message;

    public void SetPowered(bool powered) => _powered = powered;

    //SetMode updates the cached mode and mirrors it into the block state, maps to vanilla setMode
    public void SetMode(TestBlockMode mode)
    {
        Mode = mode;
        UpdateBlockState();
    }

    //Reset clears the triggered flag and un-powers a START block, maps to vanilla reset
    public void Reset()
    {
        _triggered = false;
        if (Mode != TestBlockMode.start || Level is null) return;
        SetPowered(false);
        var block = GetBlockType();
        if (block is not null) Level.UpdateNeighborsAt(Pos, block);
    }

    //Trigger runs the mode-specific action, maps to vanilla trigger
    public void Trigger()
    {
        if (Mode == TestBlockMode.start && Level is not null)
        {
            SetPowered(true);
            var block = GetBlockType();
            if (block is not null)
            {
                Level.UpdateNeighborsAt(Pos, block);
                //Vanilla probes willTickThisTick here; scheduling one block tick makes the START auto-reset in TestBlock.Tick reachable
                Level.ScheduleTick(Pos, block, 1);
            }
            Log();
            return;
        }
        if (Mode == TestBlockMode.log) Log();
        _triggered = true;
    }

    //Log writes the configured message with the mode and position, maps to vanilla log
    public void Log()
    {
        if (string.IsNullOrWhiteSpace(_message)) return;
        NacreCraft.Logging.Log.Info($"Test {Mode} (at {Pos}): {_message}");
    }

    //UpdateBlockState mirrors the mode into the block state when the block is still a test block, maps to vanilla updateBlockState
    private void UpdateBlockState()
    {
        if (Level is null) return;
        if (Level.GetBlockState(Pos) is not { } state || !state.Is(Blocks.TEST_BLOCK)) return;
        Level.SetBlock(Pos, state.SetValue(TestBlock.MODE, Mode), 2);
    }

    //GetBlockType returns the current block at Pos, null when the level has no chunk there, maps to vanilla getBlockType
    private NacreCraft.Registry.Block? GetBlockType() => Level?.GetBlockState(Pos)?.Owner ?? Blocks.TEST_BLOCK;

    public override void SaveAdditional(CompoundTag tag)
    {
        tag.PutString("mode", Mode.ToString());
        tag.PutString("message", _message);
        tag.PutBoolean("powered", _powered);
    }

    public override void LoadAdditional(CompoundTag tag)
    {
        Mode = Enum.TryParse<TestBlockMode>(tag.GetString("mode")?.Value, true, out var mode)
            ? mode
            : TestBlockMode.fail;
        _message = tag.GetString("message")?.Value ?? "";
        _powered = tag.GetBooleanOr("powered", false);
    }
}

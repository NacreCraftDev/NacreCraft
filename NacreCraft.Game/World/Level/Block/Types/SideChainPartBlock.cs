using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.Enums;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//SideChainPartBlock behavior contract for blocks that chain together left and right when powered, maps to vanilla net.minecraft.world.level.block.SideChainPartBlock
//Shelves use it to connect up to three blocks into a row; the part property records which side the neighbors are attached to
public interface SideChainPartBlock
{
    //SideChainPartProperty the side_chain property, maps to vanilla BlockStateProperties.SIDE_CHAIN_PART
    //The shared BlockStateProperties does not carry it yet, so the vanilla name and value order are declared here
    public static readonly EnumProperty<SideChainPart> SideChainPartProperty = new("side_chain", new[]
    {
        SideChainPart.unconnected, SideChainPart.right, SideChainPart.center, SideChainPart.left,
    });

    //GetSideChainPart reads the side chain part of a state, maps to vanilla getSideChainPart
    SideChainPart GetSideChainPart(BlockState state);

    //SetSideChainPart writes the side chain part into a state, maps to vanilla setSideChainPart
    BlockState SetSideChainPart(BlockState state, SideChainPart newPart);

    //GetFacing the horizontal facing used to lay out left and right neighbors, maps to vanilla getFacing
    Direction GetFacing(BlockState state);

    //IsConnectable whether a state takes part in chaining, maps to vanilla isConnectable
    bool IsConnectable(BlockState state);

    //GetMaxChainLength maximum number of blocks in one chain including self, maps to vanilla getMaxChainLength
    int GetMaxChainLength();

    //GetAllBlocksConnectedTo returns the whole connected chain containing pos in left-to-right order, maps to vanilla getAllBlocksConnectedTo
    List<BlockPos> GetAllBlocksConnectedTo(ServerLevel level, BlockPos pos)
    {
        var state = level.GetBlockState(pos);
        if (state is not { } current || !IsConnectable(current)) return new List<BlockPos>();
        var neighbors = new Neighbors(this, level, GetFacing(current), pos);
        var results = new LinkedList<BlockPos>();
        results.AddLast(pos);
        AddBlocksConnectingTowards(steps => neighbors.Left(steps), SideChainPart.left, p => results.AddFirst(p));
        AddBlocksConnectingTowards(steps => neighbors.Right(steps), SideChainPart.right, p => results.AddLast(p));
        return results.ToList();
    }

    //AddBlocksConnectingTowards walks one direction collecting connecting neighbors until unconnectable or chain end, maps to vanilla addBlocksConnectingTowards
    private void AddBlocksConnectingTowards(Func<int, Neighbor> getNeighbor, SideChainPart endPart,
        Action<BlockPos> accumulator)
    {
        for (var steps = 1; steps < GetMaxChainLength(); steps++)
        {
            var neighbor = getNeighbor(steps);
            if (neighbor.ConnectsTowards(endPart)) accumulator(neighbor.Pos);
            if (neighbor.IsUnconnectableOrChainEnd) break;
        }
    }

    //UpdateNeighborsAfterPoweringDown disconnects the left and right neighbors when this block loses power, maps to vanilla updateNeighborsAfterPoweringDown
    void UpdateNeighborsAfterPoweringDown(ServerLevel level, BlockPos pos, BlockState state)
    {
        var neighbors = new Neighbors(this, level, GetFacing(state), pos);
        neighbors.Left().DisconnectFromRight();
        neighbors.Right().DisconnectFromLeft();
    }

    //UpdateSelfAndNeighborsOnPoweringUp reconnects this block with chains on both sides when powered, maps to vanilla updateSelfAndNeighborsOnPoweringUp
    void UpdateSelfAndNeighborsOnPoweringUp(ServerLevel level, BlockPos pos, BlockState state, BlockState oldState)
    {
        if (!IsConnectable(state)) return;
        if (IsBeingUpdatedByNeighbor(state, oldState)) return;
        var neighbors = new Neighbors(this, level, GetFacing(state), pos);
        var newPartForSelf = SideChainPart.unconnected;
        var existingChainOnTheLeft = neighbors.Left().IsConnectable
            ? GetAllBlocksConnectedTo(level, neighbors.Left().Pos).Count
            : 0;
        var existingChainOnTheRight = neighbors.Right().IsConnectable
            ? GetAllBlocksConnectedTo(level, neighbors.Right().Pos).Count
            : 0;
        var currentChainLength = 1;
        if (CanConnect(existingChainOnTheLeft, currentChainLength))
        {
            newPartForSelf = newPartForSelf.WhenConnectedToTheLeft();
            neighbors.Left().ConnectToTheRight();
            currentChainLength += existingChainOnTheLeft;
        }
        if (CanConnect(existingChainOnTheRight, currentChainLength))
        {
            newPartForSelf = newPartForSelf.WhenConnectedToTheRight();
            neighbors.Right().ConnectToTheLeft();
        }
        SetPart(level, pos, newPartForSelf);
    }

    //CanConnect whether adding a neighboring chain keeps the total within the maximum length, maps to vanilla canConnect
    private bool CanConnect(int newBlocksToConnectTo, int currentChainLength)
        => newBlocksToConnectTo > 0 && currentChainLength + newBlocksToConnectTo <= GetMaxChainLength();

    //IsBeingUpdatedByNeighbor whether the state is already connected or was connected before, maps to vanilla isBeingUpdatedByNeighbor
    private bool IsBeingUpdatedByNeighbor(BlockState state, BlockState oldState)
    {
        var isGettingConnected = GetSideChainPart(state).IsConnected();
        var hasBeenConnectedBefore = IsConnectable(oldState) && GetSideChainPart(oldState).IsConnected();
        return isGettingConnected || hasBeenConnectedBefore;
    }

    //SetPart writes the new part when it changed, maps to vanilla setPart
    private void SetPart(ServerLevel level, BlockPos pos, SideChainPart newPart)
    {
        if (level.GetBlockState(pos) is not { } state || GetSideChainPart(state) == newPart) return;
        level.SetBlock(pos, SetSideChainPart(state, newPart), 3);
    }

    //Neighbors cached left and right neighbor lookups for one chain, maps to vanilla Neighbors
    sealed class Neighbors
    {
        private readonly SideChainPartBlock _block;
        private readonly ServerLevel _level;
        private readonly Direction _facing;
        private readonly BlockPos _center;
        private readonly Dictionary<long, Neighbor> _cache = new();

        public Neighbors(SideChainPartBlock block, ServerLevel level, Direction facing, BlockPos center)
        {
            _block = block;
            _level = level;
            _facing = facing;
            _center = center;
        }

        public SideChainPartBlock Block => _block;
        public ServerLevel Level => _level;
        public Direction Facing => _facing;
        public BlockPos Center => _center;

        //IsConnectableToThisBlock whether the neighbor is connectable and shares this block's facing, maps to vanilla isConnectableToThisBlock
        private bool IsConnectableToThisBlock(BlockState neighbor)
            => _block.IsConnectable(neighbor) && _block.GetFacing(neighbor) == _facing;

        //CreateNewNeighbor builds a connectable neighbor or an empty placeholder, maps to vanilla createNewNeighbor
        private Neighbor CreateNewNeighbor(BlockPos pos)
        {
            if (_level.GetBlockState(pos) is not { } neighbor || !IsConnectableToThisBlock(neighbor))
                return new EmptyNeighbor(pos);
            return new SideChainNeighbor(_level, _block, pos, _block.GetSideChainPart(neighbor));
        }

        //GetOrCreateNeighbor looks up a neighbor by direction and distance through the cache, maps to vanilla getOrCreateNeighbor
        private Neighbor GetOrCreateNeighbor(Direction dir, int steps)
        {
            var pos = _center.Relative(dir, steps);
            if (_cache.TryGetValue(pos.AsLong(), out var cached)) return cached;
            var neighbor = CreateNewNeighbor(pos);
            _cache[pos.AsLong()] = neighbor;
            return neighbor;
        }

        public Neighbor Left(int steps) => GetOrCreateNeighbor(_facing.ClockWise, steps);

        public Neighbor Right(int steps) => GetOrCreateNeighbor(_facing.CounterClockWise, steps);

        public Neighbor Left() => Left(1);

        public Neighbor Right() => Right(1);
    }

    //Neighbor one cell in a chain direction, maps to vanilla Neighbor
    interface Neighbor
    {
        BlockPos Pos { get; }

        bool IsConnectable { get; }

        bool IsUnconnectableOrChainEnd { get; }

        bool ConnectsTowards(SideChainPart endPart);

        void ConnectToTheRight() { }

        void ConnectToTheLeft() { }

        void DisconnectFromRight() { }

        void DisconnectFromLeft() { }
    }

    //SideChainNeighbor a connectable neighbor that updates its part when connected or disconnected, maps to vanilla SideChainNeighbor
    sealed class SideChainNeighbor : Neighbor
    {
        private readonly ServerLevel _level;
        private readonly SideChainPartBlock _block;
        private readonly BlockPos _pos;
        private readonly SideChainPart _part;

        public SideChainNeighbor(ServerLevel level, SideChainPartBlock block, BlockPos pos, SideChainPart part)
        {
            _level = level;
            _block = block;
            _pos = pos;
            _part = part;
        }

        public BlockPos Pos => _pos;

        public bool IsConnectable => true;

        public bool IsUnconnectableOrChainEnd => _part.IsChainEnd();

        public bool ConnectsTowards(SideChainPart endPart) => _part.IsConnectionTowards(endPart);

        public void ConnectToTheRight() => SetPart(_part.WhenConnectedToTheRight());

        public void ConnectToTheLeft() => SetPart(_part.WhenConnectedToTheLeft());

        public void DisconnectFromRight() => SetPart(_part.WhenDisconnectedFromTheRight());

        public void DisconnectFromLeft() => SetPart(_part.WhenDisconnectedFromTheLeft());

        private void SetPart(SideChainPart newPart)
        {
            if (_level.GetBlockState(_pos) is not { } state || _block.GetSideChainPart(state) == newPart) return;
            _level.SetBlock(_pos, _block.SetSideChainPart(state, newPart), 3);
        }
    }

    //EmptyNeighbor placeholder for an absent or unconnectable neighbor, maps to vanilla EmptyNeighbor
    sealed class EmptyNeighbor : Neighbor
    {
        public EmptyNeighbor(BlockPos pos) => Pos = pos;

        public BlockPos Pos { get; }

        public bool IsConnectable => false;

        public bool IsUnconnectableOrChainEnd => true;

        public bool ConnectsTowards(SideChainPart endPart) => false;
    }
}

//SideChainPartExtensions enum helpers for SideChainPart, maps to the instance methods of vanilla SideChainPart
public static class SideChainPartExtensions
{
    public static string GetSerializedName(this SideChainPart part) => part switch
    {
        SideChainPart.unconnected => "unconnected",
        SideChainPart.right => "right",
        SideChainPart.center => "center",
        _ => "left",
    };

    public static bool IsConnected(this SideChainPart part) => part != SideChainPart.unconnected;

    public static bool IsConnectionTowards(this SideChainPart part, SideChainPart endPart)
        => part == SideChainPart.center || part == endPart;

    public static bool IsChainEnd(this SideChainPart part) => part != SideChainPart.center;

    public static SideChainPart WhenConnectedToTheRight(this SideChainPart part) => part switch
    {
        SideChainPart.unconnected or SideChainPart.left => SideChainPart.left,
        _ => SideChainPart.center,
    };

    public static SideChainPart WhenConnectedToTheLeft(this SideChainPart part) => part switch
    {
        SideChainPart.unconnected or SideChainPart.right => SideChainPart.right,
        _ => SideChainPart.center,
    };

    public static SideChainPart WhenDisconnectedFromTheRight(this SideChainPart part) => part switch
    {
        SideChainPart.unconnected or SideChainPart.left => SideChainPart.unconnected,
        _ => SideChainPart.right,
    };

    public static SideChainPart WhenDisconnectedFromTheLeft(this SideChainPart part) => part switch
    {
        SideChainPart.unconnected or SideChainPart.right => SideChainPart.unconnected,
        _ => SideChainPart.left,
    };
}

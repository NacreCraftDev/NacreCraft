using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.Level.LevelGen.Structure;
using NacreCraft.Logging;
using NacreCraft.Network.Chat;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using Action = System.Action;

namespace NacreCraft.Game.GameTest.Framework;

//Structure template provider used by the test framework; data packs can install a loader
public static class TestStructureTemplates
{
    private static readonly Dictionary<Identifier, StructureTemplate> Templates = new();
    public static Func<Identifier, StructureTemplate?>? Loader { get; set; }

    public static void Register(Identifier id, StructureTemplate template)
    {
        lock (Templates) Templates[id] = template;
    }

    public static StructureTemplate? Get(Identifier id)
    {
        StructureTemplate? template;
        lock (Templates) Templates.TryGetValue(id, out template);
        return template ?? Loader?.Invoke(id);
    }

    public static void Clear()
    {
        lock (Templates) Templates.Clear();
    }
}

//TestInstanceBlockEntity simplified test instance metadata anchor, maps to vanilla net.minecraft.world.level.block.entity.TestInstanceBlockEntity
//The engine has no persistent test-instance block entity yet; runtime instances are held per level and position in a weak table
public sealed class TestInstanceBlockEntity
{
    public enum Status
    {
        Cleared,
        Running,
        Finished,
    }

    private static readonly object Sync = new();
    private static readonly ConditionalWeakTable<ServerLevel, Dictionary<BlockPos, TestInstanceBlockEntity>> Levels = new();

    public ServerLevel Level { get; }
    public BlockPos Pos { get; }
    public Identifier TestId { get; set; } = Identifier.WithDefaultNamespace("empty");
    public Vec3i Size { get; set; } = new(1, 1, 1);
    public Rotation Rotation { get; set; } = Rotation.None;
    public bool IgnoreEntities { get; set; }
    public int Padding { get; set; }
    public bool SkyAccess { get; set; }
    public Status CurrentStatus { get; set; } = Status.Cleared;
    public string? ErrorMessage { get; set; }
    public BlockPos? ErrorMarkedPos { get; set; }
    public bool Success { get; set; }

    private TestInstanceBlockEntity(ServerLevel level, BlockPos pos)
    {
        Level = level;
        Pos = pos;
    }

    public static TestInstanceBlockEntity GetOrCreate(ServerLevel level, BlockPos pos)
    {
        var map = Levels.GetOrCreateValue(level);
        lock (Sync)
        {
            if (!map.TryGetValue(pos, out var entity))
            {
                entity = new TestInstanceBlockEntity(level, pos);
                map[pos] = entity;
            }
            return entity;
        }
    }

    public static TestInstanceBlockEntity? Get(ServerLevel level, BlockPos pos)
    {
        if (!Levels.TryGetValue(level, out var map)) return null;
        lock (Sync) return map.TryGetValue(pos, out var entity) ? entity : null;
    }

    public static IEnumerable<TestInstanceBlockEntity> All(ServerLevel level)
    {
        if (!Levels.TryGetValue(level, out var map)) return Array.Empty<TestInstanceBlockEntity>();
        lock (Sync) return new List<TestInstanceBlockEntity>(map.Values);
    }

    public static void Remove(ServerLevel level, BlockPos pos)
    {
        if (!Levels.TryGetValue(level, out var map)) return;
        lock (Sync) map.Remove(pos);
    }

    public Vec3i GetRotatedSize()
        => Rotation is Rotation.Clockwise90 or Rotation.Counterclockwise90
            ? new Vec3i(Size.Z, Size.Y, Size.X)
            : Size;

    public BlockPos GetStartCorner() => Pos;

    public BlockPos GetStructurePos() => Pos;

    public AABB GetStructureBoundingBox()
    {
        var size = GetRotatedSize();
        return new AABB(Pos.X, Pos.Y, Pos.Z,
            Pos.X + Math.Max(1, size.X), Pos.Y + Math.Max(1, size.Y), Pos.Z + Math.Max(1, size.Z));
    }

    public AABB GetStructureBounds() => GetStructureBoundingBox();

    public AABB GetTestBoundingBox() => GetStructureBoundingBox().Inflate(Padding, Padding, Padding);

    public AABB GetTestBounds() => GetTestBoundingBox();

    public bool PlaceStructure()
    {
        var template = TestStructureTemplates.Get(TestId);
        if (template is null)
        {
            //No template registered: treat as an empty structure so layout/assertion APIs still work
            return true;
        }
        var settings = new StructurePlaceSettings()
            .SetRotation(Rotation)
            .SetMirror(Mirror.None)
            .SetIgnoreEntities(IgnoreEntities)
            .SetKnownShape(true);
        return template.PlaceInWorld(Level, Pos, Pos, settings, Level.Random, 2);
    }

    public void SetSuccess()
    {
        Success = true;
        CurrentStatus = Status.Finished;
    }

    public void SetErrorMessage(string? message) => ErrorMessage = message;

    public void MarkError(BlockPos absolutePos, string? message)
    {
        ErrorMarkedPos = absolutePos;
        ErrorMessage = message;
    }

    public void ResetTest()
    {
        CurrentStatus = Status.Cleared;
        Success = false;
        ErrorMessage = null;
        ErrorMarkedPos = null;
        PlaceStructure();
    }
}

//GameTestHelper helper API exposed to test bodies, maps to vanilla net.minecraft.gametest.framework.GameTestHelper
//Core block/entity/coordinate/assertion/sequence behaviors are implemented; client-side mock player UI paths are simplified
public sealed class GameTestHelper : NacreCraft.Registry.GameTestHelper
{
    public GameTestInfo TestInfo { get; }
    public ServerLevel GetLevel() => TestInfo.GetLevel();
    public long GetTick() => TestInfo.GetTick();
    public Rotation GetTestRotation() => TestInfo.GetRotation();
    public Direction GetTestDirection() => GetTestRotation().Rotate(Direction.South);
    public Direction GetAbsoluteDirection(Direction direction) => GetTestRotation().Rotate(direction);
    public AABB GetBounds() => TestInfo.GetStructureBounds();
    public AABB GetBoundsWithPadding() => GetBounds().Inflate(TestInfo.GetTest().Padding(), TestInfo.GetTest().Padding(), TestInfo.GetTest().Padding());

    public AABB GetRelativeBounds()
    {
        var size = TestInfo.GetTestInstanceBlockEntity().GetRotatedSize();
        return new AABB(0, 0, 0, Math.Max(1, size.X), Math.Max(1, size.Y), Math.Max(1, size.Z));
    }

    public GameTestHelper(GameTestInfo testInfo) => TestInfo = testInfo;

    //Coordinate conversion -------------------------------------------------
    private BlockPos AbsolutePos(BlockPos relativePos)
    {
        var origin = TestInfo.GetTestOrigin();
        var (dx, dz) = Rotate(relativePos.X, relativePos.Z, TestInfo.GetRotation());
        return origin.Offset(dx, relativePos.Y, dz);
    }

    private BlockPos RelativePos(BlockPos absolutePos)
    {
        var origin = TestInfo.GetTestOrigin();
        var (dx, dz) = Rotate(absolutePos.X - origin.X, absolutePos.Z - origin.Z, Invert(TestInfo.GetRotation()));
        return new BlockPos(dx, absolutePos.Y - origin.Y, dz);
    }

    private Vec3 AbsoluteVec(Vec3 relativeVec)
    {
        var origin = TestInfo.GetTestOrigin();
        var (dx, dz) = RotateF(relativeVec.X, relativeVec.Z, TestInfo.GetRotation());
        return new Vec3(origin.X + dx, origin.Y + relativeVec.Y, origin.Z + dz);
    }

    public Vec3 AbsoluteVector(Vec3 relativeVec) => AbsoluteVec(relativeVec);

    private Vec3 RelativeVec(Vec3 absoluteVec)
    {
        var origin = TestInfo.GetTestOrigin();
        var (dx, dz) = RotateF(absoluteVec.X - origin.X, absoluteVec.Z - origin.Z, Invert(TestInfo.GetRotation()));
        return new Vec3(dx, absoluteVec.Y - origin.Y, dz);
    }

    private static Rotation Invert(Rotation rotation) => rotation switch
    {
        Rotation.Clockwise90 => Rotation.Counterclockwise90,
        Rotation.Counterclockwise90 => Rotation.Clockwise90,
        _ => rotation,
    };

    private static (double X, double Z) Rotate(double x, double z, Rotation rotation) => rotation switch
    {
        Rotation.Clockwise90 => (-z, x),
        Rotation.Clockwise180 => (-x, -z),
        Rotation.Counterclockwise90 => (z, -x),
        _ => (x, z),
    };

    private static (int X, int Z) Rotate(int x, int z, Rotation rotation)
    {
        var (rx, rz) = Rotate((double)x, z, rotation);
        return ((int)Math.Round(rx), (int)Math.Round(rz));
    }

    private static (double X, double Z) RotateF(double x, double z, Rotation rotation) => Rotate(x, z, rotation);

    public BlockPos AbsolutePosition(BlockPos relativePos) => AbsolutePos(relativePos);
    public BlockPos RelativePosition(BlockPos absolutePos) => RelativePos(absolutePos);
    public AABB AbsoluteAABB(AABB relativeAABB)
    {
        var min = AbsoluteVec(relativeAABB.Min);
        var max = AbsoluteVec(relativeAABB.Max);
        return new AABB(min, max);
    }
    public AABB RelativeAABB(AABB absoluteAABB)
    {
        var min = RelativeVec(absoluteAABB.Min);
        var max = RelativeVec(absoluteAABB.Max);
        return new AABB(min, max);
    }

    public IEnumerable<BlockPos> RelativeBlocks()
    {
        var size = TestInfo.GetTestInstanceBlockEntity().GetRotatedSize();
        for (var x = 0; x < Math.Max(1, size.X); x++)
        for (var y = 0; y < Math.Max(1, size.Y); y++)
        for (var z = 0; z < Math.Max(1, size.Z); z++)
            yield return new BlockPos(x, y, z);
    }

    //Blocks ----------------------------------------------------------------
    public BlockState GetBlockState(BlockPos relativePos)
        => GetLevel().GetBlockState(AbsolutePos(relativePos)) ?? Blocks.AIR.DefaultBlockState;

    public BlockState GetAbsoluteBlockState(BlockPos absolutePos)
        => GetLevel().GetBlockState(absolutePos) ?? Blocks.AIR.DefaultBlockState;

    public void SetBlock(BlockPos relativePos, BlockState state)
        => GetLevel().SetBlock(AbsolutePos(relativePos), state, 3);

    public void SetBlock(BlockPos relativePos, BlockBehaviour block)
        => SetBlock(relativePos, block.DefaultBlockState);

    public void SetBlock(int x, int y, int z, BlockBehaviour block)
        => SetBlock(new BlockPos(x, y, z), block);

    public void DestroyBlock(BlockPos relativePos)
        => SetBlock(relativePos, Blocks.AIR);

    public NacreCraft.Registry.Block GetBlock(BlockPos relativePos) => GetBlockState(relativePos).Owner;

    public void AssertBlockPresent(BlockBehaviour block, BlockPos pos)
        => AssertTrue(ReferenceEquals(GetBlock(pos), block), Component.Literal($"Expected {block.Id} at {pos}, got {GetBlock(pos).Id}"));

    public void AssertBlockPresent(BlockBehaviour block, int x, int y, int z)
        => AssertBlockPresent(block, new BlockPos(x, y, z));

    public void AssertBlockPresent(BlockBehaviour block)
    {
        foreach (var pos in RelativeBlocks())
            if (ReferenceEquals(GetBlock(pos), block)) return;
        Fail(Component.Literal($"Expected block {block.Id} anywhere in structure"));
    }

    public void AssertBlockNotPresent(BlockBehaviour block, BlockPos pos)
        => AssertTrue(!ReferenceEquals(GetBlock(pos), block), Component.Literal($"Did not expect {block.Id} at {pos}"));

    public void AssertBlockNotPresent(BlockBehaviour block, int x, int y, int z)
        => AssertBlockNotPresent(block, new BlockPos(x, y, z));

    public void AssertBlockState(BlockPos pos, BlockState expected)
        => AssertTrue(GetBlockState(pos) == expected, Component.Literal($"Expected {expected} at {pos}, got {GetBlockState(pos)}"));

    public void AssertBlockState(BlockPos pos, Predicate<BlockState> predicate, Func<BlockState, Component> errorMessage)
    {
        var state = GetBlockState(pos);
        if (!predicate(state)) Fail(errorMessage(state), pos);
    }

    public void AssertBlockProperty<T>(BlockPos pos, Property<T> property, T value) where T : IComparable
    {
        var state = GetBlockState(pos);
        AssertTrue(state.HasProperty(property) && Equals(state.GetValue(property), value),
            Component.Literal($"Expected {property.Name}={value} at {pos}, got {state}"));
    }

    //Entities --------------------------------------------------------------
    public T Spawn<T>(EntityType<object> entityType, BlockPos pos) where T : Entity
    {
        var created = entityType?.Create(GetLevel()) as T
            ?? throw AssertionException(pos, $"test.error.spawn_failure {entityType?.Id}");
        created.SetPos(AbsoluteVec(new Vec3(pos.X + 0.5, pos.Y, pos.Z + 0.5)));
        GetLevel().AddEntity(created);
        return created;
    }

    public Entity Spawn(EntityType<object> entityType, BlockPos pos)
        => Spawn<Entity>(entityType, pos);

    public Entity Spawn(EntityType<object> entityType, Vec3 pos)
    {
        var created = entityType.Create(GetLevel()) ?? throw AssertionException(BlockPos.Zero, "test.error.spawn_failure");
        created.SetPos(AbsoluteVec(pos));
        GetLevel().AddEntity(created);
        return created;
    }

    public Entity? SpawnWithNoFreeWill(EntityType<object> entityType, BlockPos pos)
        => Spawn<Entity>(entityType, pos);

    public IReadOnlyList<Entity> FindEntities(EntityType<object> entityType, BlockPos pos, double distance)
    {
        var center = AbsoluteVec(new Vec3(pos.X + 0.5, pos.Y + 0.5, pos.Z + 0.5));
        var box = new AABB(center.X - distance, center.Y - distance, center.Z - distance,
            center.X + distance, center.Y + distance, center.Z + distance);
        return GetLevel().GetEntitiesOfClass<Entity>(box,
            e => e.Type?.Id == entityType.Id && !e.IsRemoved).ToList();
    }

    public IReadOnlyList<T> FindEntities<T>(EntityType<object> entityType, Vec3 pos, double distance) where T : Entity
    {
        var center = AbsoluteVec(pos);
        var box = new AABB(center.X - distance, center.Y - distance, center.Z - distance,
            center.X + distance, center.Y + distance, center.Z + distance);
        return GetLevel().GetEntitiesOfClass<T>(box, e => e.Type?.Id == entityType.Id && !e.IsRemoved).ToList();
    }

    public Entity? FindOneEntity(EntityType<object> entityType)
    {
        var found = FindEntities(entityType, BlockPos.Zero, 1000);
        return found.Count > 0 ? found[0] : null;
    }

    public void AssertEntityPresent(EntityType<object> entityType, BlockPos pos, double distance = 0.0)
    {
        if (FindEntities(entityType, pos, distance).Count > 0) return;
        Fail(Component.Literal($"Expected entity {entityType.Id} near {pos}"), pos);
    }

    public void AssertEntityPresent(EntityType<object> entityType, int x, int y, int z)
        => AssertEntityPresent(entityType, new BlockPos(x, y, z));

    public void AssertEntityNotPresent(EntityType<object> entityType, BlockPos pos)
    {
        if (FindEntities(entityType, pos, 0.0).Count == 0) return;
        Fail(Component.Literal($"Did not expect entity {entityType.Id} at {pos}"), pos);
    }

    public void AssertEntityNotPresent(EntityType<object> entityType, int x, int y, int z)
        => AssertEntityNotPresent(entityType, new BlockPos(x, y, z));

    public void AssertEntityInstancePresent(Entity entity, BlockPos pos)
    {
        var found = GetLevel().GetEntitiesOfClass<Entity>(GetBoundsWithPadding(), e => ReferenceEquals(e, entity));
        if (found.Count > 0) return;
        Fail(Component.Literal($"Expected entity instance at {pos}"), pos);
    }

    public void Kill(Entity entity) => entity.Discard();

    public void Discard(Entity entity) => entity.Discard();

    public void KillAllEntities()
    {
        foreach (var entity in GetLevel().GetEntitiesOfClass<Entity>(GetBoundsWithPadding(), e => e is not Player && !e.IsRemoved).ToList())
            entity.Discard();
    }

    //Assertions ------------------------------------------------------------
    public GameTestAssertException AssertionException(Component description)
        => new(description, (int)TestInfo.GetTick());

    public GameTestAssertException AssertionException(string descriptionId, params object[] arguments)
        => AssertionException(Component.Translatable(descriptionId, arguments));

    public GameTestAssertPosException AssertionException(BlockPos pos, string descriptionId, params object[] arguments)
        => new(Component.Translatable(descriptionId, arguments), AbsolutePos(pos), pos, (int)TestInfo.GetTick());

    public GameTestAssertException AssertionException(BlockPos pos, Component description)
        => new(description, (int)TestInfo.GetTick());

    public void AssertTrue(bool condition, Component errorMessage)
    {
        if (!condition) throw AssertionException(errorMessage);
    }

    public void AssertTrue(bool condition, string errorMessage)
        => AssertTrue(condition, Component.Literal(errorMessage));

    public void AssertFalse(bool condition, Component errorMessage) => AssertTrue(!condition, errorMessage);
    public void AssertFalse(bool condition, string errorMessage) => AssertTrue(!condition, Component.Literal(errorMessage));

    public void AssertValueEqual<T>(T value, T expected, string valueName)
    {
        if (!Equals(value, expected)) throw AssertionException(Component.Literal($"{valueName}: expected {expected}, got {value}"));
    }

    public void Fail(Component message)
        => throw AssertionException(message);

    public void Fail(Component message, BlockPos pos)
        => throw new GameTestAssertPosException(message, AbsolutePos(pos), pos, (int)TestInfo.GetTick());

    public void Fail(string message) => Fail(Component.Literal(message));

    //Scheduling / success ------------------------------------------------
    public GameTestSequence StartSequence() => TestInfo.CreateSequence();
    public void Succeed() => TestInfo.Succeed();
    public void SucceedIf(Action asserter) => TestInfo.CreateSequence().ThenWaitUntil(asserter).ThenSucceed();
    public void SucceedWhen(Action asserter) => TestInfo.CreateSequence().ThenWaitUntil(asserter).ThenSucceed();
    public void SucceedOnTickWhen(int tick, Action asserter) => TestInfo.CreateSequence().ThenWaitUntil(tick, asserter).ThenSucceed();
    public void RunAtTickTime(long time, Action asserter) => TestInfo.SetRunAtTickTime(time, asserter);
    public void RunBeforeTestEnd(Action asserter) => TestInfo.SetRunAtTickTime(TestInfo.GetTimeoutTicks() - 1, asserter);
    public void RunAfterDelay(long ticks, Action action) => TestInfo.SetRunAtTickTime(GetTick() + ticks, action);

    public void OnEachTick(Action action)
    {
        for (var tick = GetTick(); tick <= TestInfo.GetTimeoutTicks(); tick++)
            TestInfo.SetRunAtTickTime(tick, action);
    }

    public void FailIf(Action asserter) => TestInfo.CreateSequence().ThenWaitUntil(asserter).ThenFail(() => AssertionException(Component.Literal("test.error.fail")));
    public void FailIfEver(Action asserter)
    {
        for (var tick = GetTick(); tick <= TestInfo.GetTimeoutTicks(); tick++)
            TestInfo.SetRunAtTickTime(tick, () =>
            {
                asserter();
                Fail(Component.Literal("test.error.fail"));
            });
    }

    public void SetTime(long ticks) => GetLevel().DayTime = ticks;
    public void SetBiome(Identifier biome)
    {
        Log.Warning($"GameTestHelper.SetBiome({biome}) is degraded: biome fill bridge is not available");
    }

    public void ForEveryBlockInStructure(Action<BlockPos> forBlock)
    {
        foreach (var pos in RelativeBlocks()) forBlock(pos);
    }

    //Entity helper adjustments ------------------------------------------
    public void MoveTo(Mob mob, BlockPos pos) => mob.SetPos(AbsoluteVec(new Vec3(pos.X + 0.5, pos.Y, pos.Z + 0.5)));
    public void MoveTo(Mob mob, float x, float y, float z) => mob.SetPos(AbsoluteVec(new Vec3(x, y, z)));
    public void MakeAboutToDrown(LivingEntity entity)
    {
        if (entity.Health > 0.25f) entity.HurtServer(GetLevel(), entity.DamageSources().Generic(), entity.Health - 0.25f);
    }
    public LivingEntity MakeAboutToDrownLiving(LivingEntity entity) { MakeAboutToDrown(entity); return entity; }
    public LivingEntity WithLowHealth(LivingEntity entity)
    {
        if (entity.Health > 0.25f) entity.HurtServer(GetLevel(), entity.DamageSources().Generic(), entity.Health - 0.25f);
        return entity;
    }
}

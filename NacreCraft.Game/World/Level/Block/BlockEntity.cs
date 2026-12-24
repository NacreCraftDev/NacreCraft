using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//BlockEntity block entity base class, maps to vanilla net.minecraft.world.level.block.entity.BlockEntity
//Carries a block's own mutable state (container contents, furnace progress, etc.) and the data component map, ticked and broadcast in one place by BlockEntityManager
//The type comes from BlockEntityType; the registry key is used for persistence, the network id for synchronization
public abstract class BlockEntity
{
    private DataComponentMap _components = DataComponentMap.Empty;

    protected BlockEntity(BlockEntityType type, BlockPos pos)
    {
        Type = type;
        Pos = pos;
    }

    //Type block entity type; both the registry key and network id come from it
    public BlockEntityType Type { get; }

    //TypeId network id; sync packets identify the type by it, maps to the vanilla BLOCK_ENTITY_TYPE registry id
    public int TypeId => Type.RawId;

    public BlockPos Pos { get; }

    //Level the owning level, injected by BlockEntityManager when added
    public ServerLevel? Level { get; internal set; }

    //Components the data components explicitly stored on this block entity, maps to vanilla BlockEntity.components
    public DataComponentMap Components => _components;

    //SetComponents overwrites the stored component map, maps to vanilla BlockEntity.setComponents
    public void SetComponents(DataComponentMap components) => _components = components;

    //Tick per-tick hook, no-op by default
    public virtual void Tick() { }

    //SaveAdditional writes extra state to NBT, nothing by default
    public virtual void SaveAdditional(CompoundTag tag) { }

    //LoadAdditional reads extra state back from NBT, no-op by default
    public virtual void LoadAdditional(CompoundTag tag) { }

    //ApplyImplicitComponents applies item components that map to block entity fields rather than stored components, maps to vanilla BlockEntity.applyImplicitComponents
    protected virtual void ApplyImplicitComponents(DataComponentGetter components) { }

    //CollectImplicitComponents adds the components derived from block entity fields, maps to vanilla BlockEntity.collectImplicitComponents
    protected virtual void CollectImplicitComponents(DataComponentMapBuilder components) { }

    //ApplyComponentsFromItemStack applies the item's prototype components and patch to this block entity, maps to vanilla applyComponentsFromItemStack
    //Implicit components and the placement-only block entity data and block state components are consumed by the block entity and never kept in its stored map
    public void ApplyComponentsFromItemStack(ItemStack stack)
    {
        if (stack.IsEmpty()) return;
        ApplyComponents(stack.GetComponents().Prototype, stack.GetComponents().AsPatch());
    }

    //ApplyComponents applies explicit map and patch, maps to vanilla applyComponents(DataComponentMap, DataComponentPatch)
    public void ApplyComponents(DataComponentMap prototype, DataComponentPatch patch)
    {
        var implicitComponents = new HashSet<object>
        {
            DataComponents.BLOCK_ENTITY_DATA,
            DataComponents.BLOCK_STATE,
        };
        var fullView = PatchedDataComponentMap.FromPatch(prototype, patch);
        ApplyImplicitComponents(new TrackingComponentGetter(fullView, implicitComponents));
        var newPatch = patch.Forget(type => implicitComponents.Contains(type));
        _components = newPatch.Split().Added;
    }

    //CollectComponents combines stored components with implicit components derived from block entity fields, maps to vanilla collectComponents
    public DataComponentMap CollectComponents()
    {
        var builder = new DataComponentMapBuilder().AddAll(_components);
        CollectImplicitComponents(builder);
        return builder.Build();
    }

    //OnRemoved callback before the block entity is removed from the world, maps to vanilla preRemoveSideEffects, no-op by default
    public virtual void OnRemoved() { }

    //GetUpdatePacket builds the sync packet, re-serializing the current state on each send
    public virtual ClientboundBlockEntityDataPacket GetUpdatePacket()
        => new(Pos, TypeId, GetUpdateTag());

    //GetUpdateTag builds the client update payload; the default writes every persisted field, maps to vanilla getUpdateTag
    public virtual CompoundTag GetUpdateTag()
    {
        var tag = new CompoundTag();
        SaveAdditional(tag);
        SaveComponents(tag);
        return tag;
    }

    //SaveWithFullMetadata writes the full NBT including type and position, maps to vanilla saveWithFullMetadata
    //id is the registry key, used to look up the type when loading and by data get block; order matches vanilla (id before x/y/z)
    public CompoundTag SaveWithFullMetadata()
    {
        var tag = new CompoundTag();
        tag.PutString("id", Type.Id.ToString());
        tag.PutInt("x", Pos.X);
        tag.PutInt("y", Pos.Y);
        tag.PutInt("z", Pos.Z);
        SaveAdditional(tag);
        SaveComponents(tag);
        return tag;
    }

    //LoadCustomOnly reads back only its own state; position and type metadata are maintained by the level and not included, maps to vanilla loadCustomOnly
    public void LoadCustomOnly(CompoundTag tag) => LoadAdditional(tag);

    //LoadWithComponents reads state and the stored component map, maps to vanilla loadWithComponents
    public void LoadWithComponents(CompoundTag tag)
    {
        LoadAdditional(tag);
        _components = DataComponentMap.Empty;
        if (tag.GetCompound("components") is not { } componentsTag) return;
        var parsed = DataComponentMap.CODEC.Parse(NbtOps.Instance, componentsTag);
        if (parsed.Result().IsPresent) _components = parsed.GetOrThrow();
    }

    //SaveComponents writes the stored component map when non-empty, maps to the store of ItemInstance.FIELD_COMPONENTS in vanilla saveWithoutMetadata
    private void SaveComponents(CompoundTag tag)
    {
        if (_components.IsEmpty) return;
        var encoded = DataComponentMap.CODEC.EncodeStart(NbtOps.Instance, _components);
        if (encoded.Result().IsPresent) tag.Put("components", encoded.GetOrThrow());
    }

    //TrackingComponentGetter records every component read while applying implicit components, maps to the anonymous DataComponentGetter in vanilla applyComponents
    private sealed class TrackingComponentGetter : DataComponentGetter
    {
        private readonly DataComponentMap _components;
        private readonly HashSet<object> _implicitComponents;

        public TrackingComponentGetter(DataComponentMap components, HashSet<object> implicitComponents)
        {
            _components = components;
            _implicitComponents = implicitComponents;
        }

        public T? Get<T>(DataComponentType<T> type) where T : class
        {
            _implicitComponents.Add(type);
            return _components.Get(type);
        }
    }
}

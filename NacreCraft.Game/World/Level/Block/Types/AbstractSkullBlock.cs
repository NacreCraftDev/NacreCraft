using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Network.Chat;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//AbstractSkullBlock base of skull and head blocks, maps to vanilla net.minecraft.world.level.block.AbstractSkullBlock
//Tracks the powered state for dragon/piglin head animation, blocks pathfinding and owns the skull block entity
public class AbstractSkullBlock : BaseEntityBlock
{
    //PoweredProperty redstone powered marker used to animate dragon and piglin heads, maps to vanilla BlockStateProperties.POWERED
    public static readonly BooleanProperty PoweredProperty = BlockStateProperties.Powered;

    private readonly SkullBlock.Types _type;

    public AbstractSkullBlock(string name) : this(name, SkullBlock.TypeForName(name)) { }

    public AbstractSkullBlock(string name, SkullBlock.Types type) : base(name) => _type = type;

    //GetType the skull kind, maps to vanilla getType
    public SkullBlock.Types GetType() => _type;

    //Properties states follow powered for the abstract base; concrete skull subclasses override with their full definition
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["powered"] = PoweredProperty,
    };

    //Default state is unpowered, maps to vanilla constructor registerDefaultState
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState().SetValue(PoweredProperty, false);

    //NewBlockEntity skull block entity, maps to vanilla newBlockEntity
    public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => new SkullEntity(pos);

    //IsPathfindable mobs never path through skulls, maps to vanilla isPathfindable
    public override bool IsPathfindable(BlockState state, PathComputationType type) => false;

    //BasePlacementState placement state carrying the current neighbor signal, maps to the super call of vanilla getStateForPlacement
    protected BlockState BasePlacementState(ServerLevel level, BlockPos pos)
        => DefaultBlockState.SetValue(PoweredProperty, level.HasNeighborSignal(pos));

    //GetStateForPlacement records the neighbor signal, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing) => BasePlacementState(level, pos);

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection) => BasePlacementState(level, pos);

    //NeighborChanged updates powered when a neighbor signal changes, maps to vanilla neighborChanged
    public override void NeighborChanged(ServerLevel level, BlockPos pos, BlockState state,
        NacreCraft.Registry.Block changedBlock, bool movedByPiston)
    {
        var signal = level.HasNeighborSignal(pos);
        if (signal == state.GetValue(PoweredProperty)) return;
        level.SetBlock(pos, state.SetValue(PoweredProperty, signal), BlockUpdateFlags.Clients);
    }

    //SkullEntity skull block entity holding the head profile, note block sound, custom name and animation counters, maps to vanilla SkullBlockEntity
    public sealed class SkullEntity : BlockEntity
    {
        private Guid? _ownerId;
        private string? _ownerName;
        private string? _noteBlockSound;
        private Component? _customName;
        private int _animationTickCount;
        private bool _isAnimating;

        public SkullEntity(BlockPos pos) : base(SkullEntityType.Instance, pos) { }

        //OwnerId/OwnerName stored player head profile fields, maps to vanilla SkullBlockEntity.owner
        public Guid? OwnerId => _ownerId;
        public string? OwnerName => _ownerName;

        //SetOwnerProfile sets or clears the stored player profile
        public void SetOwnerProfile(Guid? ownerId, string? ownerName)
        {
            _ownerId = ownerId;
            _ownerName = ownerName;
        }

        public string? GetNoteBlockSound() => _noteBlockSound;

        public void SetNoteBlockSound(string? noteBlockSound) => _noteBlockSound = noteBlockSound;

        public Component? GetCustomName() => _customName;

        public void SetCustomName(Component? customName) => _customName = customName;

        //GetAnimation interpolated animation tick count for dragon/piglin heads, maps to vanilla getAnimation
        public float GetAnimation(float partialTick)
            => _isAnimating ? _animationTickCount + partialTick : _animationTickCount;

        //Tick advances the powered animation counters, maps to vanilla SkullBlockEntity.animation
        public override void Tick()
        {
            if (Level is ServerLevel level
                && level.GetBlockState(Pos) is { } state
                && state.HasProperty(PoweredProperty)
                && state.GetValue(PoweredProperty))
            {
                _isAnimating = true;
                _animationTickCount++;
            }
            else
            {
                _isAnimating = false;
            }
        }

        public override void SaveAdditional(CompoundTag tag)
        {
            base.SaveAdditional(tag);
            if (_ownerId is { } ownerId || _ownerName is not null)
            {
                var profile = new CompoundTag();
                if (_ownerName is not null) profile.PutString("name", _ownerName);
                if (_ownerId is { } id) profile.PutString("id", id.ToString());
                tag.Put("profile", profile);
            }
            if (_noteBlockSound is not null) tag.PutString("note_block_sound", _noteBlockSound);
            if (_customName is not null)
            {
                var encoded = ComponentSerialization.Codec.EncodeStart(NbtOps.Instance, _customName);
                if (encoded.Result().IsPresent) tag.Put("custom_name", encoded.GetOrThrow());
            }
        }

        protected override void ApplyImplicitComponents(DataComponentGetter components)
        {
            base.ApplyImplicitComponents(components);
            if (components.Get<object>(DataComponents.PROFILE) is ResolvableProfile profile)
            {
                _ownerName = string.IsNullOrEmpty(profile.Name) ? null : profile.Name;
                _ownerId = profile.Id == Guid.Empty ? null : profile.Id;
            }
            if (components.Get<object>(DataComponents.NOTE_BLOCK_SOUND) is Identifier noteBlockSound)
                _noteBlockSound = noteBlockSound.ToString();
            if (components.Get<object>(DataComponents.CUSTOM_NAME) is Component customName)
                _customName = customName;
        }

        protected override void CollectImplicitComponents(DataComponentMapBuilder components)
        {
            base.CollectImplicitComponents(components);
            if (_ownerId is not null || _ownerName is not null)
                components.Set(DataComponents.PROFILE,
                    (object)new ResolvableProfile(_ownerName ?? string.Empty, _ownerId ?? Guid.Empty));
            if (_noteBlockSound is not null && Identifier.TryParse(_noteBlockSound) is { } noteBlockSound)
                components.Set(DataComponents.NOTE_BLOCK_SOUND, (object)noteBlockSound);
            if (_customName is not null)
                components.Set(DataComponents.CUSTOM_NAME, (object)_customName);
        }

        public override void LoadAdditional(CompoundTag tag)
        {
            base.LoadAdditional(tag);
            _ownerId = null;
            _ownerName = null;
            if (tag.GetCompound("profile") is { } profile)
            {
                _ownerName = profile.GetString("name")?.Value;
                if (Guid.TryParse(profile.GetString("id")?.Value, out var id)) _ownerId = id;
            }
            else if (tag.GetString("profile") is { } nameOnly)
            {
                _ownerName = nameOnly.Value;
            }
            _noteBlockSound = tag.GetString("note_block_sound")?.Value;
            _customName = null;
            if (tag["custom_name"] is { } customNameTag)
            {
                var parsed = ComponentSerialization.Codec.Parse(NbtOps.Instance, customNameTag).Result();
                if (parsed.IsPresent) _customName = parsed.Get();
            }
        }
    }

    //SkullEntityType block entity type for skulls and heads, maps to vanilla BlockEntityTypes.SKULL
    public sealed class SkullEntityType : BlockEntityType
    {
        public static readonly SkullEntityType Instance = new();

        public override Identifier Id => Identifier.WithDefaultNamespace("skull");

        public override int RawId => 16;

        public override BlockEntity Create(BlockPos pos) => new SkullEntity(pos);
    }
}

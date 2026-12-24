using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Items;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;
using StateDirection = NacreCraft.Registry.Enums.Direction;
using VaultState = NacreCraft.Registry.Enums.VaultState;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;

namespace NacreCraft.Game.World.Level.Block;

//VaultBlock vault, maps to vanilla net.minecraft.world.level.block.VaultBlock
//A key-activated reward block with a facing, ominous flag and vault state driving its light and key insertion
public class VaultBlock : BaseEntityBlock
{
    //FacingProperty horizontal facing, maps to vanilla FACING
    public static readonly EnumProperty<StateDirection> FacingProperty = BlockStateProperties.HorizontalFacing;

    //OminousProperty whether the vault is ominous, maps to vanilla OMINOUS
    public static readonly BooleanProperty OminousProperty = new("ominous");

    //StateProperty current vault state, maps to vanilla STATE
    public static readonly EnumProperty<VaultState> StateProperty = new("vault_state");

    private readonly string _name;

    public VaultBlock(string name) : base(name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //ExplosionResistance vault blast resistance 50, maps to vanilla strength(50.0f)
    public override float ExplosionResistance => 50.0f;

    //Properties states follow facing|ominous|vault_state in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = FacingProperty,
        ["ominous"] = OminousProperty,
        ["vault_state"] = StateProperty,
    };

    //Default state faces north, is not ominous and inactive, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(FacingProperty, StateDirection.north)
            .SetValue(OminousProperty, false)
            .SetValue(StateProperty, VaultState.inactive);

    //DestroySpeed vault hardness 50, maps to vanilla strength(50.0f)
    public override float DestroySpeed => 50.0f;

    //Vault does not occlude light, maps to vanilla noOcclusion
    public override bool CanOcclude => false;

    //GetLightEmission inactive vaults emit 6 and active/unlocking/ejecting vaults emit 12, maps to VaultState.lightLevel
    public override int GetLightEmission(BlockState state)
        => state.GetValue(StateProperty) == VaultState.inactive ? 6 : 12;

    //NewBlockEntity creates the vault block entity holding config, shared/server data and reward state, maps to vanilla newBlockEntity
    public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => new VaultBlockEntity(pos);

    //UseOn item interaction inserts a trial key when the vault is active, maps to vanilla useItemOn
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face,
        InteractionHand hand)
    {
        var held = player.GetItemInHand(hand);
        if (held.IsEmpty() || state.GetValue(StateProperty) != VaultState.active) return false;
        if (level.GetBlockEntity<VaultBlockEntity>(pos) is not { } vault) return false;
        VaultBlockEntity.Server.TryInsertKey(level, pos, state, vault.GetConfig(), vault.GetServerData(),
            vault.GetSharedData(), player, held);
        return true;
    }

    //UseOn bare-hand overload forwards the main hand to the hand-aware interaction, maps to vanilla useWithoutItem path
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face)
        => UseOn(level, player, pos, state, face, InteractionHand.MainHand);

    //GetStateForPlacement faces opposite the player's horizontal facing, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => DefaultBlockState
            .SetValue(FacingProperty, horizontalFacing.Opposite.ToState())
            .SetValue(OminousProperty, false)
            .SetValue(StateProperty, VaultState.inactive);

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
        => GetStateForPlacement(level, pos, face, horizontalFacing);

    //Rotate turns the facing with the structure rotation, maps to vanilla rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(FacingProperty,
            StructureTransforms.Rotate(rotation, state.GetValue(FacingProperty).ToPrimitive()).ToState());

    //Mirror mirrors the facing, maps to vanilla mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
        => Rotate(state, StructureTransforms.GetRotation(mirror, state.GetValue(FacingProperty).ToPrimitive()));
}

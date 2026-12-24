using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using TrialSpawnerState = NacreCraft.Registry.Enums.TrialSpawnerState;

namespace NacreCraft.Game.World.Level.Block;

//TrialSpawnerBlock trial spawner, maps to vanilla net.minecraft.world.level.block.TrialSpawnerBlock
//A spawner trial block whose ominous flag and trial state drive its light emission and spawned rewards
public class TrialSpawnerBlock : BaseEntityBlock
{
    //OminousProperty whether the trial is ominous, maps to vanilla OMINOUS
    public static readonly BooleanProperty OminousProperty = new("ominous");

    //StateProperty current trial spawner state, maps to vanilla STATE
    public static readonly EnumProperty<TrialSpawnerState> StateProperty = new("trial_spawner_state");

    private readonly string _name;

    public TrialSpawnerBlock(string name) : base(name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //ExplosionResistance trial spawner blast resistance 50, maps to vanilla strength(50.0f)
    public override float ExplosionResistance => 50.0f;

    //Properties states follow ominous|trial_spawner_state in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["ominous"] = OminousProperty,
        ["trial_spawner_state"] = StateProperty,
    };

    //Default state is not ominous and inactive, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(OminousProperty, false)
            .SetValue(StateProperty, TrialSpawnerState.inactive);

    //DestroySpeed trial spawner hardness 50, maps to vanilla strength(50.0f)
    public override float DestroySpeed => 50.0f;

    //Trial spawner does not occlude light, maps to vanilla noOcclusion
    public override bool CanOcclude => false;

    //GetLightEmission light level follows the trial state: waiting 4, active/ejecting 8, inactive/cooldown 0, maps to TrialSpawnerState.lightLevel
    public override int GetLightEmission(BlockState state) => state.GetValue(StateProperty) switch
    {
        TrialSpawnerState.waiting_for_players => 4,
        TrialSpawnerState.active or TrialSpawnerState.waiting_for_reward_ejection
            or TrialSpawnerState.ejecting_reward => 8,
        _ => 0,
    };

    //NewBlockEntity creates the trial spawner block entity holding the spawner runtime and state machine, maps to vanilla newBlockEntity
    public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => new TrialSpawnerBlockEntity(pos);
}

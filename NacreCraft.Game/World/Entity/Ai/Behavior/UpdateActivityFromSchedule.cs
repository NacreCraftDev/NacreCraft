using NacreCraft.Game.World.Entity;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//UpdateActivityFromSchedule samples the brain schedule attribute and switches the active activity
//Maps to vanilla net.minecraft.world.entity.ai.behavior.UpdateActivityFromSchedule
public static class UpdateActivityFromSchedule
{
    public static BehaviorControl Create() => new UpdateActivityTrigger();

    private sealed class UpdateActivityTrigger : OneShot
    {
        public override bool Trigger(ServerLevel level, LivingEntity body, long timestamp)
        {
            body.GetBrain().UpdateActivityFromSchedule(level.GetEnvironmentAttributes(), level.GameTime, body.Pos);
            return true;
        }
    }
}

using NacreCraft.Primitives;

namespace NacreCraft.Game.World.Entity.Ai;

//JumpControl queues a jump request for the mob, maps to vanilla net.minecraft.world.entity.ai.control.JumpControl
public class JumpControl : Control
{
    private readonly Mob _mob;
    private bool _jump;

    public JumpControl(Mob mob) => _mob = mob;

    public void Jump() => _jump = true;

    public void Tick()
    {
        if (_jump && _mob.OnGround)
        {
            _mob.SetJumping(true);
            _mob.Velocity = new Vec3(_mob.Velocity.X, 0.42, _mob.Velocity.Z);
        }
        _jump = false;
    }
}

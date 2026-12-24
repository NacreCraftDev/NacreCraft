using NacreCraft.Game.World.Level;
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
        _mob.SetJumping(_jump);
        if (_jump)
        {
            if (_mob.IsInLava && (!_mob.OnGround
                || _mob.GetFluidHeight(FluidTags.Lava) > _mob.GetFluidJumpThreshold()))
                _mob.JumpInLiquid(FluidTags.Lava);
            else if (_mob.IsInWater && (!_mob.OnGround
                     || _mob.GetFluidHeight(FluidTags.Water) > _mob.GetFluidJumpThreshold()))
                _mob.JumpInLiquid(FluidTags.Water);
            else if (_mob.OnGround)
                _mob.JumpFromGround();
        }
        _jump = false;
    }
}

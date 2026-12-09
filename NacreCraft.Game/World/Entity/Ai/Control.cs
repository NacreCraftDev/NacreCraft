using NacreCraft.Util;

namespace NacreCraft.Game.World.Entity.Ai;

//Control shared rotation helper for the AI controls, maps to vanilla net.minecraft.world.entity.ai.control.Control
public interface Control
{
    //RotateTowards turns from one angle toward another by at most maxRot, maps to vanilla rotateTowards
    float RotateTowards(float fromAngle, float toAngle, float maxRot)
    {
        var difference = Mth.DegreesDifference(fromAngle, toAngle);
        var clamped = Math.Clamp(difference, -maxRot, maxRot);
        return fromAngle + clamped;
    }
}

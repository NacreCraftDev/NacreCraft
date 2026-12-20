namespace NacreCraft.Game.World.Entity.Ai.Memory;

//MemoryStatus the required state of one memory module for a behavior to run, maps to vanilla net.minecraft.world.entity.ai.memory.MemoryStatus
public enum MemoryStatus
{
    //VALUE_PRESENT the memory must hold a value
    ValuePresent,
    //VALUE_ABSENT the memory must not hold a value
    ValueAbsent,
    //REGISTERED the memory type only needs to exist on the brain
    Registered,
}

namespace NacreCraft.Game.Advancements;

//Criterion one named requirement of an advancement, maps to vanilla net.minecraft.advancements.triggers.Criterion
//The trigger instance carries the condition; the advancement owns the criterion name
public sealed record Criterion(CriterionTrigger Trigger, CriterionTriggerInstance Instance);

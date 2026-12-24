using NacreCraft.Codec;
using NacreCraft.Game.World.Entity;
using NacreCraft.Primitives;

namespace NacreCraft.Game.Advancements.Predicates.Entity;

//TeamPredicate entity team predicate, maps to vanilla net.minecraft.advancements.predicates.entity.TeamPredicate
//The entity must belong to the named scoreboard team
public sealed record TeamPredicate(string Team) : EntitySubPredicate
{
    public static readonly Codec<TeamPredicate> Codec = Codecs.String.ComapFlatMap(
        name => DataResult<TeamPredicate>.Success(new TeamPredicate(name)),
        predicate => predicate.Team);

    public bool Matches(NacreCraft.Registry.Entity entity, ILevelReader? level, Vec3? position)
        => EntitySelector.GetTeam(entity) is { } team && string.Equals(team.GetName(), Team, StringComparison.Ordinal);
}

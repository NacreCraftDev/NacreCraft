using NacreCraft.Commands;
using NacreCraft.Commands.Arguments;
using NacreCraft.Commands.Builder;
using NacreCraft.Commands.Context;
using NacreCraft.Game.Commands.Arguments;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Crafting;
using NacreCraft.Registry;

namespace NacreCraft.Game.Commands;

//RecipeCommand recipe command, maps to vanilla net.minecraft.server.commands.RecipeCommand
//give/take operate the ServerRecipeBook of each target player through ServerPlayer.AwardRecipes/ResetRecipes
public static class RecipeCommand
{
    public static void Register(CommandDispatcher<CommandSourceStack> dispatcher)
    {
        dispatcher.Register(LiteralArgumentBuilder<CommandSourceStack>.Literal("recipe")
            .Requires(s => s.HasPermission(2))
            .Then(LiteralArgumentBuilder<CommandSourceStack>.Literal("give")
                .Then(RequiredArgumentBuilder<CommandSourceStack, EntitySelector>.Argument("targets", EntityArgument.Players())
                    .Then(RequiredArgumentBuilder<CommandSourceStack, Identifier>.Argument("recipe",
                            new ResourceKeyArgument(Registries.RECIPE.Identifier))
                        .Executes(GiveOne))
                    .Then(LiteralArgumentBuilder<CommandSourceStack>.Literal("*")
                        .Executes(GiveAll))))
            .Then(LiteralArgumentBuilder<CommandSourceStack>.Literal("take")
                .Then(RequiredArgumentBuilder<CommandSourceStack, EntitySelector>.Argument("targets", EntityArgument.Players())
                    .Then(RequiredArgumentBuilder<CommandSourceStack, Identifier>.Argument("recipe",
                            new ResourceKeyArgument(Registries.RECIPE.Identifier))
                        .Executes(TakeOne))
                    .Then(LiteralArgumentBuilder<CommandSourceStack>.Literal("*")
                        .Executes(TakeAll)))));
    }

    private static int GiveOne(CommandContext<CommandSourceStack> context)
    {
        var players = EntityArgument.GetPlayers(context, "targets");
        var id = ResourceKeyArgument.GetResource(context, "recipe");
        return Give(context, players, ResolveSingle(context, id));
    }

    private static int GiveAll(CommandContext<CommandSourceStack> context)
        => Give(context, EntityArgument.GetPlayers(context, "targets"), AllRecipes(context));

    private static int TakeOne(CommandContext<CommandSourceStack> context)
    {
        var players = EntityArgument.GetPlayers(context, "targets");
        var id = ResourceKeyArgument.GetResource(context, "recipe");
        return Take(context, players, ResolveSingle(context, id));
    }

    private static int TakeAll(CommandContext<CommandSourceStack> context)
        => Take(context, EntityArgument.GetPlayers(context, "targets"), AllRecipes(context));

    private static IReadOnlyList<RecipeHolder> ResolveSingle(CommandContext<CommandSourceStack> context, Identifier id)
    {
        if (context.GetSource() is not ServerCommandSource source) return Array.Empty<RecipeHolder>();
        var holder = RecipeManager.Active?.GetRecipe(id);
        if (holder is null)
        {
            source.SendFailure($"Unknown recipe {id}");
            return Array.Empty<RecipeHolder>();
        }
        return new[] { holder };
    }

    private static IReadOnlyList<RecipeHolder> AllRecipes(CommandContext<CommandSourceStack> context)
    {
        if (context.GetSource() is not ServerCommandSource source) return Array.Empty<RecipeHolder>();
        var recipes = RecipeManager.Active?.GetRecipes();
        if (recipes is null || recipes.Count == 0)
        {
            source.SendFailure("No recipes are loaded");
            return Array.Empty<RecipeHolder>();
        }
        return recipes;
    }

    private static int Give(CommandContext<CommandSourceStack> context, IReadOnlyList<ServerPlayer> players,
        IReadOnlyList<RecipeHolder> recipes)
    {
        if (context.GetSource() is not ServerCommandSource source) return 0;
        if (recipes.Count == 0) return 0;
        var success = 0;
        foreach (var player in players)
            success += player.AwardRecipes(recipes);
        if (success == 0)
        {
            source.SendFailure("No recipes could be given; the targets already know them");
            return 0;
        }
        if (players.Count == 1)
            source.SendSuccess($"Gave {recipes.Count} recipe(s) to {players[0].Profile.Name}");
        else
            source.SendSuccess($"Gave {recipes.Count} recipe(s) to {players.Count} players");
        return success;
    }

    private static int Take(CommandContext<CommandSourceStack> context, IReadOnlyList<ServerPlayer> players,
        IReadOnlyList<RecipeHolder> recipes)
    {
        if (context.GetSource() is not ServerCommandSource source) return 0;
        if (recipes.Count == 0) return 0;
        var success = 0;
        foreach (var player in players)
            success += player.ResetRecipes(recipes);
        if (success == 0)
        {
            source.SendFailure("No recipes could be taken; the targets do not know them");
            return 0;
        }
        if (players.Count == 1)
            source.SendSuccess($"Took {recipes.Count} recipe(s) from {players[0].Profile.Name}");
        else
            source.SendSuccess($"Took {recipes.Count} recipe(s) from {players.Count} players");
        return success;
    }
}

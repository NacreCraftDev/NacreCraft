using NacreCraft.Commands;
using NacreCraft.Commands.Arguments;
using NacreCraft.Commands.Builder;
using NacreCraft.Commands.Context;
using NacreCraft.Game.Commands.Arguments;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Monster.Illager;
using NacreCraft.Game.World.Entity.Raid;
using NacreCraft.Game.World.Level;
using NacreCraft.Network.Chat;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.Commands;

//RaidCommand raid command, maps to vanilla net.minecraft.server.commands.RaidCommand
public static class RaidCommand
{
    public static void Register(CommandDispatcher<CommandSourceStack> dispatcher)
    {
        var start = LiteralArgumentBuilder<CommandSourceStack>.Literal("start")
            .Then(Arg<int>("omenlvl", IntegerArgumentType.Integer(0)).Executes(Start));
        var stop = LiteralArgumentBuilder<CommandSourceStack>.Literal("stop").Executes(Stop);
        var check = LiteralArgumentBuilder<CommandSourceStack>.Literal("check").Executes(Check);
        var sound = LiteralArgumentBuilder<CommandSourceStack>.Literal("sound")
            .Then(Arg<Component>("type", ComponentArgument.TextComponent()).Executes(PlaySound));
        var spawnLeader = LiteralArgumentBuilder<CommandSourceStack>.Literal("spawnleader").Executes(SpawnLeader);
        var setOmen = LiteralArgumentBuilder<CommandSourceStack>.Literal("setomen")
            .Then(Arg<int>("level", IntegerArgumentType.Integer(0)).Executes(SetRaidOmenLevel));
        var glow = LiteralArgumentBuilder<CommandSourceStack>.Literal("glow").Executes(Glow);

        dispatcher.Register(LiteralArgumentBuilder<CommandSourceStack>.Literal("raid")
            .Requires(s => s.HasPermission(3))
            .Then(start)
            .Then(stop)
            .Then(check)
            .Then(sound)
            .Then(spawnLeader)
            .Then(setOmen)
            .Then(glow));
    }

    private static RequiredArgumentBuilder<CommandSourceStack, T> Arg<T>(string name, ArgumentType<T> type)
        => RequiredArgumentBuilder<CommandSourceStack, T>.Argument(name, type);

    private static ServerPlayer? RequirePlayer(ServerCommandSource source)
    {
        if (source.Player is { } player) return player;
        source.SendFailure("This command requires a player");
        return null;
    }

    private static int Start(CommandContext<CommandSourceStack> context)
    {
        if (context.GetSource() is not ServerCommandSource source) return 0;
        if (RequirePlayer(source) is not { } player) return 0;
        var level = player.Level;
        var pos = player.BlockPosition();
        if (Raids.GetRaidAt(level, pos) is not null)
        {
            source.SendFailure("Raid already started close by");
            return -1;
        }
        var raids = Raids.Get(level);
        var raid = raids.CreateOrExtendRaid(player, pos);
        if (raid is null)
        {
            source.SendFailure("Failed to create a raid in your local village");
            return 0;
        }
        raid.SetRaidOmenLevel(IntegerArgumentType.GetInteger(context, "omenlvl"));
        raids.SetDirty();
        source.SendSuccess("Created a raid in your local village");
        return 1;
    }

    private static int Stop(CommandContext<CommandSourceStack> context)
    {
        if (context.GetSource() is not ServerCommandSource source) return 0;
        if (RequirePlayer(source) is not { } player) return 0;
        var level = player.Level;
        var raid = Raids.GetRaidAt(level, player.BlockPosition());
        if (raid is null)
        {
            source.SendFailure("No raid here");
            return -1;
        }
        raid.Stop();
        source.SendSuccess("Stopped raid");
        return 1;
    }

    private static int Check(CommandContext<CommandSourceStack> context)
    {
        if (context.GetSource() is not ServerCommandSource source) return 0;
        if (RequirePlayer(source) is not { } player) return 0;
        var level = player.Level;
        var raid = Raids.GetRaidAt(level, player.BlockPosition());
        if (raid is null)
        {
            source.SendFailure("Found no started raids");
            return 0;
        }
        source.SendSuccess("Found a started raid! ");
        source.SendSuccess("Num groups spawned: " + raid.GetGroupsSpawned()
            + " Raid omen level: " + raid.GetRaidOmenLevel()
            + " Num mobs: " + raid.GetTotalRaidersAlive()
            + " Raid health: " + raid.GetHealthOfLivingRaiders() + " / " + raid.GetTotalHealth());
        return 1;
    }

    private static int PlaySound(CommandContext<CommandSourceStack> context)
    {
        if (context.GetSource() is not ServerCommandSource source) return 0;
        if (RequirePlayer(source) is not { } player) return 0;
        var level = player.Level;
        var type = ComponentArgument.GetRawComponent(context, "type");
        if (type.GetString() != "local") return 1;
        var pos = player.BlockPosition().Offset(5, 0, 0);
        level.PlaySound(SoundEvents.RaidHorn, SoundSource.Neutral, pos, 2f, 1f);
        return 1;
    }

    private static int SpawnLeader(CommandContext<CommandSourceStack> context)
    {
        if (context.GetSource() is not ServerCommandSource source) return 0;
        if (RequirePlayer(source) is not { } player) return 0;
        var level = player.Level;
        source.SendSuccess("Spawned a raid captain");
        if (EntityTypes.PILLAGER.Create(level) is not Pillager raider)
        {
            source.SendFailure("Pillager failed to spawn");
            return 0;
        }
        raider.SetPatrolLeader(true);
        raider.SetPos(player.Pos.X, player.Pos.Y, player.Pos.Z);
        raider.FinalizeSpawn(level, EntitySpawnReason.COMMAND, null);
        raider.OnGround = true;
        level.AddEntity(raider);
        return 1;
    }

    private static int SetRaidOmenLevel(CommandContext<CommandSourceStack> context)
    {
        if (context.GetSource() is not ServerCommandSource source) return 0;
        if (RequirePlayer(source) is not { } player) return 0;
        var level = player.Level;
        var raid = Raids.GetRaidAt(level, player.BlockPosition());
        if (raid is null)
        {
            source.SendFailure("No raid found here");
            return 0;
        }
        var omenLevel = IntegerArgumentType.GetInteger(context, "level");
        if (omenLevel > raid.GetMaxRaidOmenLevel())
        {
            source.SendFailure("Sorry, the max raid omen level you can set is " + raid.GetMaxRaidOmenLevel());
            return 0;
        }
        var before = raid.GetRaidOmenLevel();
        raid.SetRaidOmenLevel(omenLevel);
        source.SendSuccess("Changed village's raid omen level from " + before + " to " + omenLevel);
        return 1;
    }

    private static int Glow(CommandContext<CommandSourceStack> context)
    {
        if (context.GetSource() is not ServerCommandSource source) return 0;
        if (RequirePlayer(source) is not { } player) return 0;
        var level = player.Level;
        var raid = Raids.GetRaidAt(level, player.BlockPosition());
        if (raid is null) return 1;
        foreach (var raider in raid.GetAllRaiders())
            raider.AddEffect(new MobEffectInstance(MobEffects.GLOWING, 1000, 1, false, true));
        return 1;
    }
}

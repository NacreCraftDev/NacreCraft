using NacreCraft.Util.Parsing.Packrat.Commands;

namespace NacreCraft.Util.Parsing.Packrat;

//Deferred exception factory, maps to vanilla net.minecraft.util.parsing.packrat.DelayedException
//On parse failure it records the position instead of throwing immediately, letting the caller throw on demand
//T corresponds to an Exception subclass; C# constrains it to Exception
public delegate Exception DelayedException<out T>(string contents, int position) where T : Exception;

//DelayedException static factory mirror, maps to vanilla DelayedException.create
//Vanilla puts the two create overloads on the DelayedException interface; C# delegates cannot carry statics, so a non-generic companion class exposes them
public static class DelayedException
{
    public static DelayedException<CommandSyntaxException> Create(SimpleCommandExceptionType type)
        => DelayedExceptionFactories.Create(type);

    public static DelayedException<CommandSyntaxException> Create(DynamicCommandExceptionType type, object argument)
        => DelayedExceptionFactories.Create(type, argument);
}

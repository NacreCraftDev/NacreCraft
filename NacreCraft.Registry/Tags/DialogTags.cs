namespace NacreCraft.Registry;

//DialogTags built-in tag keys, maps to vanilla net.minecraft.tags.DialogTags
public static class DialogTags
{
    public static readonly TagKey<Dialog> PAUSE_SCREEN_ADDITIONS = TagKey<Dialog>.Create(Registries.DIALOG, Identifier.WithDefaultNamespace("pause_screen_additions"));
    public static readonly TagKey<Dialog> QUICK_ACTIONS = TagKey<Dialog>.Create(Registries.DIALOG, Identifier.WithDefaultNamespace("quick_actions"));
}

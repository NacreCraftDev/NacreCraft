using NacreCraft;
using NacreCraft.Client.Gui;
using NacreCraft.Client.Language;
using NacreCraft.Logging;

namespace NacreCraft.Client.Gui.Screens;

//LanguageScreen language selection, maps to vanilla net.minecraft.client.gui.screens.LanguageSelectScreen
//Lists every language declared by resource packs in a scrollable selection list; selecting only marks the row, and
//Done applies it by rerunning the reload chain, matching vanilla's deferred onDone behavior
public sealed class LanguageScreen : Screen
{
    //LanguageEntry one language row; the current language keeps the vanilla '>' marker
    private sealed class LanguageEntry : IGuiSelectionListEntry
    {
        public string Code { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public bool IsCurrent { get; init; }

        public int Height => 20;

        public void Render(IGuiRenderContext context, int index, GuiRectangle bounds, bool hovered, bool selected)
        {
            var color = IsCurrent ? GuiColor.FromRgb(255, 255, 160) : GuiColor.White;
            var label = IsCurrent ? "> " + Name : Name;
            var y = bounds.Y + (bounds.Height - context.LineHeight) / 2;
            context.DrawText(bounds.X + 4, y, label, color);
        }

        public string? Tooltip => Code;
    }

    private GuiSelectionList<LanguageEntry>? _list;

    public override string Title => I18n.Get("options.language");

    public override void Init()
    {
        var skin = RegisterButtonSprites();
        var cx = GuiWidth / 2;
        var listTop = 44;
        var listWidth = Math.Max(120, GuiWidth - 100);
        var listHeight = Math.Max(60, GuiHeight - listTop - 40);

        AddWidget(new GuiLabel(I18n.Get("options.language")) { X = cx - 100, Y = 16, Width = 200, Height = 20 });

        _list = AddWidget(new GuiSelectionList<LanguageEntry>
        {
            X = 20,
            Y = listTop,
            Width = listWidth,
            Height = listHeight,
            EmptyMessage = "No languages available",
            BackgroundColor = GuiColor.FromRgba(0, 0, 0, 60)
        });
        BuildEntries();
        _list.EntryActivated += (_, _) => ApplySelection();

        var done = AddWidget(new GuiButton(I18n.Get("gui.done"))
        {
            X = cx - 100,
            Y = GuiHeight - 30,
            Width = 200,
            Height = 20
        });
        ApplyButtonSpriteSkin(done, skin);
        done.Click += (_, _) => ApplySelection();
    }

    //BuildEntries fetches the languages declared by resource packs and selects the active one
    private void BuildEntries()
    {
        if (_list is null) return;
        var available = Minecraft.Language?.AvailableLanguages;
        var current = Minecraft.Language?.LanguageCode ?? string.Empty;
        var entries = new List<LanguageEntry>();
        if (available is not null)
        {
            foreach (var pair in available)
            {
                var name = string.IsNullOrEmpty(pair.Value.Name) ? pair.Key : pair.Value.Name;
                entries.Add(new LanguageEntry { Code = pair.Key, Name = name, IsCurrent = pair.Key == current });
            }
        }
        entries.Sort((a, b) => string.CompareOrdinal(a.Code, b.Code));
        _list.AddRange(entries);
        var selected = entries.FindIndex(entry => entry.IsCurrent);
        _list.SelectedIndex = selected;
        if (selected >= 0) _list.ScrollIntoView(selected);
    }

    //ApplySelection writes the selected language and reruns the reload chain so the language table takes effect
    //The reload runs inside the loading overlay, matching vanilla LanguageSelectScreen.onDone
    private void ApplySelection()
    {
        var entry = _list?.SelectedEntry;
        var language = Minecraft.Language;
        if (entry is null || language is null || entry.Code == language.LanguageCode)
        {
            Manager.PopScreen();
            return;
        }
        language.LanguageCode = entry.Code;
        Minecraft.Config.Language = entry.Code;
        Log.Info($"Language switched to {entry.Code}");
        //Pop first: the overlay fades out onto the previous screen rather than onto this list
        Manager.PopScreen();
        Minecraft.ReloadResourcePacks();
    }
}

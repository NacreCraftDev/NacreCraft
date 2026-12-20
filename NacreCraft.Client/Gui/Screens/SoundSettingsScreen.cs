using NacreCraft;
using NacreCraft.Client.Gui;
using NacreCraft.Client.Sounds;
using NacreCraft.Registry;

namespace NacreCraft.Client.Gui.Screens;

//SoundSettingsScreen master and per-category volume, maps to vanilla SoundOptionsScreen
//The category rows live in a scroll panel because the full SoundSource set does not fit on short windows
public sealed class SoundSettingsScreen : Screen
{
    private static readonly (SoundSource Source, string Label)[] CategoryRows =
    {
        (SoundSource.Master, "Master Volume"),
        (SoundSource.Music, "Music"),
        (SoundSource.Records, "Jukebox / Note Blocks"),
        (SoundSource.Weather, "Weather"),
        (SoundSource.Blocks, "Blocks"),
        (SoundSource.Hostile, "Hostile Creatures"),
        (SoundSource.Neutral, "Friendly Creatures"),
        (SoundSource.Players, "Players"),
        (SoundSource.Ambient, "Ambient / Environment"),
        (SoundSource.Voice, "Voice / Speech"),
        (SoundSource.Ui, "UI")
    };

    public override string Title => "Sound Settings";

    public override void Init()
    {
        var cx = GuiWidth / 2;
        var skin = RegisterButtonSprites();
        AddWidget(new GuiLabel(Title)
        {
            X = cx - 150, Y = 16, Width = 300, Height = 20,
            TextAlign = GuiTextAlign.Center
        });

        const int rowHeight = 20;
        const int rowSpacing = 4;
        var panelTop = 40;
        var panelHeight = Math.Max(60, GuiHeight - panelTop - 40);
        var panelWidth = Math.Min(340, Math.Max(180, GuiWidth - 40));
        var panel = AddWidget(new GuiScrollPanel
        {
            X = cx - panelWidth / 2,
            Y = panelTop,
            Width = panelWidth,
            Height = panelHeight
        });
        panel.ContentHeight = CategoryRows.Length * (rowHeight + rowSpacing) + 8;

        for (var i = 0; i < CategoryRows.Length; i++)
        {
            var (source, label) = CategoryRows[i];
            var slider = new GuiSlider(0, 100, GetVolume(source) * 100)
            {
                X = panel.X + 6,
                Y = panel.Y + 4 + i * (rowHeight + rowSpacing),
                Width = panel.Width - 16,
                Height = rowHeight,
                Step = 1,
                Label = label
            };
            slider.ValueChanged += (_, _) => SetVolume(source, (float)(slider.Value / 100.0));
            panel.AddScrollable(slider);
        }

        var done = AddWidget(new GuiButton("Done")
        {
            X = cx - 100,
            Y = GuiHeight - 30,
            Width = 200,
            Height = 20
        });
        ApplyButtonSpriteSkin(done, skin);
        done.Click += (_, _) => Manager.PopScreen();
    }

    private static float GetVolume(SoundSource source)
        => source == SoundSource.Master ? ClientAudioSettings.MasterVolume : ClientAudioSettings.GetCategoryVolume(source);

    private static void SetVolume(SoundSource source, float volume)
    {
        if (source == SoundSource.Master) ClientAudioSettings.MasterVolume = volume;
        else ClientAudioSettings.SetCategoryVolume(source, volume);
    }

    public override void OnClose()
    {
        ClientAudioSettings.Save();
        Manager.PopScreen();
    }
}

using NacreCraft;
using NacreCraft.Client.Gui;
using NacreCraft.Registry;

namespace NacreCraft.Client.Gui.Screens;

//VideoSettingsScreen render distance / FOV / gamma / vsync / fullscreen, maps to vanilla VideoSettingsScreen
public sealed class VideoSettingsScreen : Screen
{
    private GuiSlider? _distance;
    private GuiSlider? _fov;
    private GuiSlider? _gamma;

    public override string Title => "Video Settings";

    public override void Init()
    {
        var cx = GuiWidth / 2;
        var cy = GuiHeight / 2;
        var skin = RegisterButtonSprites();
        AddWidget(new GuiLabel(Title)
        {
            X = cx - 150, Y = cy - 110, Width = 300, Height = 20,
            TextAlign = GuiTextAlign.Center
        });

        _distance = AddWidget(new GuiSlider(2, 32, Minecraft.Config.RenderDistance)
        {
            X = cx - 150, Y = cy - 78, Width = 300, Height = 20,
            Step = 1, Label = $"Render Distance: {Minecraft.Config.RenderDistance}"
        });
        _distance.ValueChanged += (_, _) =>
        {
            Minecraft.Config.RenderDistance = (int)_distance.Value;

        };

        _fov = AddWidget(new GuiSlider(30, 110, Minecraft.Config.Fov)
        {
            X = cx - 150, Y = cy - 52, Width = 300, Height = 20,
            Step = 1, Label = $"FOV: {Minecraft.Config.Fov}"
        });
        _fov.ValueChanged += (_, _) =>
        {
            Minecraft.Config.Fov = (int)_fov.Value;

        };

        _gamma = AddWidget(new GuiSlider(0, 1, Minecraft.Config.Gamma)
        {
            X = cx - 150, Y = cy - 26, Width = 300, Height = 20,
            Step = 0.01, Label = $"Brightness: {Minecraft.Config.Gamma:0.00}"
        });
        _gamma.ValueChanged += (_, _) =>
        {
            Minecraft.Config.Gamma = (float)_gamma.Value;

        };

        var vsync = AddWidget(new GuiCheckbox("VSync", Minecraft.Config.EnableVsync)
        {
            X = cx - 150, Y = cy + 4, Width = 300, Height = 20
        });
        vsync.CheckedChanged += (_, _) => Minecraft.Config.EnableVsync = vsync.Checked;
        var fullscreen = AddWidget(new GuiCheckbox("Fullscreen", Minecraft.Config.Fullscreen)
        {
            X = cx - 150, Y = cy + 28, Width = 300, Height = 20
        });
        fullscreen.CheckedChanged += (_, _) =>
        {
            Minecraft.Config.Fullscreen = fullscreen.Checked;
            //The window applies the fullscreen flag on the next frame through the normal window-change path
            var app = Minecraft.GpuApp;
            if (app is not null && app.IsFullscreen != fullscreen.Checked) app.ToggleFullScreen();
        };

        var done = AddWidget(new GuiButton("Done") { X = cx - 100, Y = cy + 66, Width = 200, Height = 20 });
        ApplyButtonSpriteSkin(done, skin);
        done.Click += (_, _) => Manager.PopScreen();
    }

    public override void OnClose()
    {
        Minecraft.SaveOptions();
        Manager.PopScreen();
    }
}

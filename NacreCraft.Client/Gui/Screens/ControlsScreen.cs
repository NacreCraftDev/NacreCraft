using NacreCraft;
using NacreCraft.Client.Gui;

namespace NacreCraft.Client.Gui.Screens;

//ControlsScreen mouse sensitivity, main hand and chat visibility, maps to vanilla ControlsScreen
public sealed class ControlsScreen : Screen
{
    private GuiCycleButton? _mainHand;
    private GuiCycleButton? _chat;

    public override string Title => "Controls";

    public override void Init()
    {
        var cx = GuiWidth / 2;
        var cy = GuiHeight / 2;
        var skin = RegisterButtonSprites();
        AddWidget(new GuiLabel(Title)
        {
            X = cx - 150, Y = cy - 100, Width = 300, Height = 20,
            TextAlign = GuiTextAlign.Center
        });

        var sensitivity = AddWidget(new GuiSlider(0.1, 2.0, Minecraft.Config.MouseSensitivity)
        {
            X = cx - 150, Y = cy - 68, Width = 300, Height = 20,
            Step = 0.05, Label = "Mouse Sensitivity"
        });
        sensitivity.ValueChanged += (_, _) =>
        {
            Minecraft.Config.MouseSensitivity = (float)sensitivity.Value;

        };

        _mainHand = AddWidget(new GuiCycleButton("Main Hand", "Right", "Left")
        {
            X = cx - 150, Y = cy - 34, Width = 300, Height = 20,
            Index = Minecraft.Config.MainHand == "left" ? 1 : 0
        });
        ApplyButtonSpriteSkin(_mainHand, skin);
        _mainHand.ValueChanged += (_, _) => Minecraft.Config.MainHand = _mainHand.Value.ToLowerInvariant();

        _chat = AddWidget(new GuiCycleButton("Chat", "Shown", "Commands Only", "Hidden")
        {
            X = cx - 150, Y = cy, Width = 300, Height = 20,
            Index = Math.Clamp(Minecraft.Config.ChatVisibility, 0, 2)
        });
        ApplyButtonSpriteSkin(_chat, skin);
        _chat.ValueChanged += (_, _) => Minecraft.Config.ChatVisibility = _chat.Index;

        var keys = AddWidget(new GuiButton("Key Bindings...") { X = cx - 100, Y = cy + 24, Width = 200, Height = 20 });
        ApplyButtonSpriteSkin(keys, skin);
        keys.Click += (_, _) => Manager.PushScreen(new KeyBindingsScreen());

        var done = AddWidget(new GuiButton("Done") { X = cx - 100, Y = cy + 52, Width = 200, Height = 20 });
        ApplyButtonSpriteSkin(done, skin);
        done.Click += (_, _) => Manager.PopScreen();
    }

    public override void OnClose()
    {
        Minecraft.SaveOptions();
        Manager.PopScreen();
    }
}

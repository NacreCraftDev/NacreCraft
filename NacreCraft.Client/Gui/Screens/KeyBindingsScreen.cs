using NacreCraft;
using NacreCraft.Client.Gui;
using NacreCraft.Client.Input;

namespace NacreCraft.Client.Gui.Screens;

//KeyBindingsScreen rebinds the client actions, maps to vanilla KeyBindsScreen
public sealed class KeyBindingsScreen : Screen
{
    private readonly List<GuiButton> _buttons = new();
    private int _capturing = -1;

    public override string Title => "Key Bindings";

    public override void Init()
    {
        _buttons.Clear();
        KeyBindings.Load();
        var cx = GuiWidth / 2;
        var cy = GuiHeight / 2;
        var skin = RegisterButtonSprites();
        AddWidget(new GuiLabel(Title)
        {
            X = cx - 150, Y = cy - 118, Width = 300, Height = 20,
            TextAlign = GuiTextAlign.Center
        });
        AddWidget(new GuiLabel("Click a binding, then press the new key")
        {
            X = cx - 170, Y = cy - 98, Width = 340, Height = 16,
            TextAlign = GuiTextAlign.Center
        });

        var mappingIndex = 0;
        for (var column = 0; column < 2; column++)
        for (var row = 0; row < 5 && mappingIndex < KeyBindings.All.Count; row++)
        {
            var index = mappingIndex++;
            var mapping = KeyBindings.All[index];
            var button = AddWidget(new GuiButton(BindingText(mapping))
            {
                X = cx - 170 + column * 176, Y = cy - 70 + row * 24, Width = 164, Height = 20
            });
            ApplyButtonSpriteSkin(button, skin);
            button.Tooltip = "Click, then press the new key";
            button.Click += (_, _) => BeginCapture(index, button);
            _buttons.Add(button);
        }

        var reset = AddWidget(new GuiButton("Reset Keys") { X = cx - 100, Y = cy + 60, Width = 98, Height = 20 });
        ApplyButtonSpriteSkin(reset, skin);
        reset.Click += (_, _) =>
        {
            KeyBindings.ResetAll();
            RefreshButtons();
        };
        var done = AddWidget(new GuiButton("Done") { X = cx + 2, Y = cy + 60, Width = 98, Height = 20 });
        ApplyButtonSpriteSkin(done, skin);
        done.Click += (_, _) => Manager.PopScreen();
    }

    private void BeginCapture(int index, GuiButton button)
    {
        _capturing = index;
        button.Text = "Press a key...";
    }

    public override void OnKeyPressed(int key)
    {
        if ((uint)_capturing >= (uint)KeyBindings.All.Count) return;
        KeyBindings.All[_capturing].Key = key;
        _capturing = -1;
        RefreshButtons();
    }

    private void RefreshButtons()
    {
        for (var i = 0; i < _buttons.Count; i++)
            _buttons[i].Text = BindingText(KeyBindings.All[i]);
    }

    private static string BindingText(KeyMapping mapping)
        => $"{DisplayName(mapping.Name)}: {KeyBindings.KeyName(mapping.Key)}";

    private static string DisplayName(string name) => name switch
    {
        "key.forward" => "Forward",
        "key.left" => "Left",
        "key.back" => "Back",
        "key.right" => "Right",
        "key.jump" => "Jump",
        "key.sneak" => "Sneak",
        "key.sprint" => "Sprint",
        "key.inventory" => "Inventory",
        "key.drop" => "Drop",
        "key.chat" => "Chat",
        _ => name
    };

    public override void OnClose()
    {
        KeyBindings.Save();
        Manager.PopScreen();
    }
}

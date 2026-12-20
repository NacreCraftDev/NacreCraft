using NacreCraft;
using NacreCraft.Client.Gui;
using NacreCraft.Client.Multiplayer;
using NacreCraft.Registry;

namespace NacreCraft.Client.Gui.Screens;

//AddServerScreen add or edit one server entry, maps to vanilla AddServerScreen
public sealed class AddServerScreen : Screen
{
    private readonly ServerData? _existing;
    private readonly Action<ServerData> _onDone;
    private GuiTextBox? _nameBox;
    private GuiTextBox? _addressBox;
    private GuiCheckbox? _acceptTextures;
    private GuiLabel? _status;
    private GuiImage? _dirtBg;

    public AddServerScreen(Action<ServerData> onDone, ServerData? existing = null)
    {
        _onDone = onDone;
        _existing = existing;
    }

    public override string Title => _existing is null ? "Add Server" : "Edit Server";

    public override void Init()
    {
        var cx = GuiWidth / 2;
        var cy = GuiHeight / 2;
        var dirtId = Minecraft.GpuApp?.RegisterTexture(Identifier.WithDefaultNamespace("textures/gui/menu_background.png")) ?? 0;
        _dirtBg = new GuiImage
        {
            TextureId = dirtId, TextureWidth = 32, TextureHeight = 32,
            Tile = true, Tint = GuiColor.White, X = 0, Y = 0,
            Width = GuiWidth, Height = GuiHeight
        };

        AddWidget(new GuiLabel(Title)
        {
            X = cx - 100, Y = cy - 90, Width = 200, Height = 20,
            TextAlign = GuiTextAlign.Center
        });
        AddWidget(new GuiLabel("Server Name") { X = cx - 100, Y = cy - 60, Width = 200, Height = 14 });
        _nameBox = AddWidget(new GuiTextBox
        {
            Text = _existing?.Name ?? string.Empty,
            X = cx - 100, Y = cy - 44, Width = 200, Height = 20
        });
        AddWidget(new GuiLabel("Server Address") { X = cx - 100, Y = cy - 18, Width = 200, Height = 14 });
        _addressBox = AddWidget(new GuiTextBox
        {
            Text = _existing?.Ip ?? "127.0.0.1:25565",
            X = cx - 100, Y = cy - 2, Width = 200, Height = 20
        });
        _acceptTextures = AddWidget(new GuiCheckbox("Accept server resource packs", _existing?.AcceptTextures ?? true)
        {
            X = cx - 100, Y = cy + 26, Width = 200, Height = 20
        });

        var skin = RegisterButtonSprites();
        var done = AddWidget(new GuiButton("Done") { X = cx - 100, Y = cy + 56, Width = 98, Height = 20 });
        ApplyButtonSpriteSkin(done, skin);
        done.Click += (_, _) => Done();
        var cancel = AddWidget(new GuiButton("Cancel") { X = cx + 2, Y = cy + 56, Width = 98, Height = 20 });
        ApplyButtonSpriteSkin(cancel, skin);
        cancel.Click += (_, _) => Manager.PopScreen();

        _status = AddWidget(new GuiLabel(string.Empty)
        {
            X = cx - 140, Y = cy + 84, Width = 280, Height = 16,
            TextAlign = GuiTextAlign.Center
        });
    }

    private void Done()
    {
        var address = _addressBox!.Text.Trim();
        if (address.Length == 0)
        {
            _status!.Text = "Server address cannot be empty";
            return;
        }
        var name = _nameBox!.Text.Trim();
        if (name.Length == 0) name = address;
        var server = new ServerData
        {
            Name = name,
            Ip = address,
            AcceptTextures = _acceptTextures!.Checked,
            Icon = _existing?.Icon,
            Hidden = _existing?.Hidden ?? false
        };
        _onDone(server);
        Manager.PopScreen();
    }

    public override void RenderBackground(IGuiRenderContext context)
    {
        if (_dirtBg is null) return;
        _dirtBg.Width = GuiWidth;
        _dirtBg.Height = GuiHeight;
        _dirtBg.Render(context);
    }

    public override void OnClose() => Manager.PopScreen();
    public override bool IsPauseScreen() => true;
}

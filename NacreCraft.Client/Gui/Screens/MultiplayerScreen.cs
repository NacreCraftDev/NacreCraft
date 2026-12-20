using NacreCraft;
using NacreCraft.Client.Gui;
using NacreCraft.Client.Multiplayer;
using NacreCraft.Registry;

namespace NacreCraft.Client.Gui.Screens;

//MultiplayerScreen the multiplayer server list, maps to vanilla MultiplayerScreen
//Complete list flow: servers.dat persistence, add/edit/delete, paging, selection, double-click join,
//status ping latency/online counts and a local test-server entry
public sealed class MultiplayerScreen : Screen
{
    private const int RowsPerPage = 5;

    private readonly ServerList _list = new();
    private readonly List<GuiButton> _rows = new();
    private readonly List<GuiImage> _rowIcons = new();
    private readonly Dictionary<string, int> _iconCache = new();
    private GuiButton? _joinButton;
    private GuiButton? _editButton;
    private GuiButton? _deleteButton;
    private GuiButton? _prevButton;
    private GuiButton? _nextButton;
    private GuiLabel? _detailLabel;
    private GuiImage? _dirtBg;
    private int _selected = -1;
    private int _page;
    private int _pingGeneration;

    public override string Title => "Play Multiplayer";

    public override void Init()
    {
        //RebuildCurrent re-runs Init after the loading overlay; stale control references must not survive it
        _rows.Clear();
        _rowIcons.Clear();
        _iconCache.Clear();
        _list.Load();
        _selected = _list.Count > 0 ? 0 : -1;
        _page = 0;
        var cx = GuiWidth / 2;
        var cy = GuiHeight / 2;
        var dirtId = Minecraft.GpuApp?.RegisterTexture(Identifier.WithDefaultNamespace("textures/gui/menu_background.png")) ?? 0;
        _dirtBg = new GuiImage
        {
            TextureId = dirtId, TextureWidth = 32, TextureHeight = 32,
            Tile = true, Tint = GuiColor.White, X = 0, Y = 0,
            Width = GuiWidth, Height = GuiHeight
        };

        AddWidget(new GuiLabel("Play Multiplayer")
        {
            X = cx - 100, Y = cy - 125, Width = 200, Height = 20,
            TextAlign = GuiTextAlign.Center
        });
        AddWidget(new GuiLabel("Select a server or add a new one")
        {
            X = cx - 150, Y = cy - 105, Width = 300, Height = 16,
            TextAlign = GuiTextAlign.Center
        });

        var skin = RegisterButtonSprites();
        var rowTop = cy - 90;
        for (var slot = 0; slot < RowsPerPage; slot++)
        {
            var row = AddWidget(new GuiButton
            {
                X = cx - 110, Y = rowTop + slot * 22, Width = 200, Height = 20
            });
            ApplyButtonSpriteSkin(row, skin);
            var index = slot;
            row.Click += (_, _) => SelectSlot(index);
            row.MouseClick += (_, e) => { if (e.Clicks >= 2) JoinSelected(); };
            _rows.Add(row);
        }
        for (var slot = 0; slot < RowsPerPage; slot++)
        {
            var icon = AddWidget(new GuiImage
            {
                TextureWidth = 64, TextureHeight = 64,
                Width = 16, Height = 16,
                X = cx - 108, Y = rowTop + slot * 22 + 2,
                Visible = false
            });
            _rowIcons.Add(icon);
        }

        //Vanilla page buttons are sprite icons, not text glyphs
        _prevButton = AddWidget(new GuiImageButton(18, 18,
            "minecraft:textures/gui/sprites/widget/page_backward",
            "minecraft:textures/gui/sprites/widget/page_backward_highlighted",
            label: "Previous page")
        { X = cx + 94, Y = rowTop - 2 });
        _nextButton = AddWidget(new GuiImageButton(18, 18,
            "minecraft:textures/gui/sprites/widget/page_forward",
            "minecraft:textures/gui/sprites/widget/page_forward_highlighted",
            label: "Next page")
        { X = cx + 94, Y = rowTop + 4 * 22 + 2 });
        ApplyButtonSpriteSkin(_prevButton, skin);
        ApplyButtonSpriteSkin(_nextButton, skin);
        _prevButton.Click += (_, _) => ChangePage(-1);
        _nextButton.Click += (_, _) => ChangePage(1);

        _detailLabel = AddWidget(new GuiLabel(string.Empty)
        {
            X = cx - 150, Y = cy + 24, Width = 300, Height = 16,
            TextAlign = GuiTextAlign.Center
        });

        _joinButton = AddWidget(new GuiButton("Join Server") { X = cx - 100, Y = cy + 48, Width = 98, Height = 20 });
        ApplyButtonSpriteSkin(_joinButton, skin);
        _joinButton.Click += (_, _) => JoinSelected();
        var add = AddWidget(new GuiButton("Add Server") { X = cx + 2, Y = cy + 48, Width = 98, Height = 20 });
        ApplyButtonSpriteSkin(add, skin);
        add.Click += (_, _) => OpenAdd();

        _editButton = AddWidget(new GuiButton("Edit") { X = cx - 100, Y = cy + 72, Width = 98, Height = 20 });
        ApplyButtonSpriteSkin(_editButton, skin);
        _editButton.Click += (_, _) => OpenEdit();
        _deleteButton = AddWidget(new GuiButton("Delete") { X = cx + 2, Y = cy + 72, Width = 98, Height = 20 });
        ApplyButtonSpriteSkin(_deleteButton, skin);
        _deleteButton.Click += (_, _) => DeleteSelected();

        var refresh = AddWidget(new GuiButton("Refresh") { X = cx - 100, Y = cy + 96, Width = 98, Height = 20 });
        ApplyButtonSpriteSkin(refresh, skin);
        refresh.Click += (_, _) => PingPage();
        var back = AddWidget(new GuiButton("Back") { X = cx + 2, Y = cy + 96, Width = 98, Height = 20 });
        ApplyButtonSpriteSkin(back, skin);
        back.Click += (_, _) => Manager.PopScreen();

        UpdateRows();
        PingPage();
    }

    private void ChangePage(int delta)
    {
        var pages = Math.Max(1, (_list.Count + RowsPerPage - 1) / RowsPerPage);
        _page = Math.Clamp(_page + delta, 0, pages - 1);
        _selected = Math.Clamp(_page * RowsPerPage, -1, _list.Count - 1);
        UpdateRows();
        PingPage();
    }

    private void SelectSlot(int slot)
    {
        var index = _page * RowsPerPage + slot;
        if ((uint)index >= (uint)_list.Count) return;
        _selected = index;
        UpdateRows();
    }

    private void UpdateRows()
    {
        for (var slot = 0; slot < _rows.Count; slot++)
        {
            var index = _page * RowsPerPage + slot;
            var row = _rows[slot];
            if ((uint)index < (uint)_list.Count)
            {
                row.Visible = true;
                row.Enabled = true;
                row.Selected = index == _selected;
                row.Text = EntryText(_list[index]);
                row.Tooltip = $"{_list[index].Ip}\nClick to select, double-click to join";
                UpdateRowIcon(slot, _list[index]);
            }
            else
            {
                row.Visible = false;
                _rowIcons[slot].Visible = false;
            }
        }

        _prevButton!.Enabled = _page > 0;
        _nextButton!.Enabled = (_page + 1) * RowsPerPage < _list.Count;
        if (_joinButton is not null) _joinButton.Enabled = _selected >= 0;
        if (_editButton is not null) _editButton.Enabled = _selected >= 0;
        if (_deleteButton is not null) _deleteButton.Enabled = _selected >= 0;
        UpdateDetail();
    }

    private void UpdateRowIcon(int slot, ServerData server)
    {
        var icon = _rowIcons[slot];
        if (server.Icon is not { Length: > 0 } bytes || Minecraft.GpuApp is null)
        {
            icon.Visible = false;
            return;
        }
        //Hash the PNG bytes so a repainted server icon gets a fresh texture id
        var key = $"server-icon:{Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes))}";
        if (!_iconCache.TryGetValue(key, out var textureId))
        {
            textureId = Minecraft.GpuApp.RegisterTextureBytes(bytes, key);
            _iconCache[key] = textureId;
        }
        icon.TextureId = textureId;
        icon.Visible = textureId != 0;
        icon.X = _rows[slot].X + 2;
        icon.Y = _rows[slot].Y + 2;
        icon.Refresh();
    }

    private void UpdateDetail()
    {
        if (_detailLabel is null) return;
        if ((uint)_selected >= (uint)_list.Count)
        {
            _detailLabel.Text = _list.Count == 0 ? "No servers yet. Use Add Server." : string.Empty;
            return;
        }
        var server = _list[_selected];
        _detailLabel.Text = string.IsNullOrEmpty(server.Motd) ? server.Ip : $"{server.Ip} — {server.Motd}";
    }

    private static string EntryText(ServerData server)
    {
        var ping = server.Ping < 0 ? "Pinging..." : $"{server.Ping} ms";
        var players = server.OnlinePlayers >= 0 ? $"  {server.OnlinePlayers}/{server.MaxPlayers}" : string.Empty;
        return $"{server.Name}  [{ping}]{players}";
    }

    private void PingPage()
    {
        var generation = ++_pingGeneration;
        var start = _page * RowsPerPage;
        var end = Math.Min(start + RowsPerPage, _list.Count);
        for (var index = start; index < end; index++)
        {
            var server = _list[index];
            server.Ping = -1;
            server.OnlinePlayers = -1;
            server.MaxPlayers = -1;
            server.Motd = string.Empty;
            if (!TryParseAddress(server.Ip, out var host, out var port)) continue;
            _ = Task.Run(async () =>
            {
                var result = await ServerPinger.PingAsync(host, port);
                Minecraft.SubmitGui(() =>
                {
                    if (!ReferenceEquals(Manager.Current, this) || generation != _pingGeneration) return;
                    server.Ping = result.Latency;
                    if (result.Status is { } status)
                    {
                        server.Motd = status.Description;
                        if (status.Favicon is { } favicon) server.Icon = favicon.IconBytes;
                        if (status.Players is { } players)
                        {
                            server.OnlinePlayers = players.Online;
                            server.MaxPlayers = players.Max;
                        }
                    }
                    UpdateRows();
                });
            });
        }
        UpdateRows();
    }

    private void JoinSelected()
    {
        if ((uint)_selected >= (uint)_list.Count) return;
        if (!TryParseAddress(_list[_selected].Ip, out var host, out var port))
        {
            _detailLabel!.Text = "Invalid server address";
            return;
        }
        _joinButton!.Enabled = false;
        _detailLabel!.Text = $"Connecting to {host}:{port}...";
        Minecraft.ConnectServer(host, port);
    }

    private void OpenAdd()
        => Manager.PushScreen(new AddServerScreen(server =>
        {
            _list.Add(server);
            _page = (_list.Count - 1) / RowsPerPage;
            _selected = _list.Count - 1;
            UpdateRows();
            PingPage();
        }));

    private void OpenEdit()
    {
        if ((uint)_selected >= (uint)_list.Count) return;
        var index = _selected;
        Manager.PushScreen(new AddServerScreen(server =>
        {
            _list.Replace(index, server);
            UpdateRows();
            PingPage();
        }, _list[index].Clone()));
    }

    private void DeleteSelected()
    {
        if ((uint)_selected >= (uint)_list.Count) return;
        _list.RemoveAt(_selected);
        _selected = _list.Count == 0 ? -1 : Math.Min(_selected, _list.Count - 1);
        _page = Math.Min(_page, Math.Max(0, (_list.Count - 1) / RowsPerPage));
        UpdateRows();
        PingPage();
    }

    private static bool TryParseAddress(string address, out string host, out int port)
    {
        host = address.Trim();
        port = 25565;
        if (host.Length == 0) return false;
        var colon = host.LastIndexOf(':');
        if (colon > 0 && int.TryParse(host[(colon + 1)..], out var parsed) && parsed is > 0 and <= 65535)
        {
            port = parsed;
            host = host[..colon];
        }
        return host.Length > 0;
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

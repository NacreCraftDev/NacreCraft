using NacreCraft;
using NacreCraft.Client.Gui;
using NacreCraft.Resources;

namespace NacreCraft.Client.Gui.Screens;

//ResourcePacksScreen selects and applies resource packs, maps to vanilla ResourcePacksScreen
public sealed class ResourcePacksScreen : Screen
{
    private const int RowsPerPage = 8;

    private readonly List<Pack> _packs = new();
    private readonly HashSet<string> _selected = new(StringComparer.Ordinal);
    private readonly List<GuiButton> _rows = new();
    private GuiButton? _prev;
    private GuiButton? _next;
    private GuiLabel? _status;
    private int _page;

    public override string Title => "Resource Packs";

    public override void Init()
    {
        //RebuildCurrent re-runs Init after a pack reload; drop the old button references before rebuilding
        _rows.Clear();
        _packs.Clear();
        _selected.Clear();
        var repository = Minecraft.Packs;
        if (repository is not null)
        {
            _packs.AddRange(repository.Available);
            foreach (var id in repository.GetSelectedIds()) _selected.Add(id);
        }

        var cx = GuiWidth / 2;
        var cy = GuiHeight / 2;
        var skin = RegisterButtonSprites();
        AddWidget(new GuiLabel(Title)
        {
            X = cx - 150, Y = cy - 118, Width = 300, Height = 20,
            TextAlign = GuiTextAlign.Center
        });

        for (var i = 0; i < RowsPerPage; i++)
        {
            var row = AddWidget(new GuiButton { X = cx - 170, Y = cy - 88 + i * 22, Width = 340, Height = 20 });
            ApplyButtonSpriteSkin(row, skin);
            var slot = i;
            row.Click += (_, _) => Toggle(slot);
            _rows.Add(row);
        }
        _prev = AddWidget(new GuiImageButton(18, 18,
            "minecraft:textures/gui/sprites/widget/page_backward",
            "minecraft:textures/gui/sprites/widget/page_backward_highlighted",
            label: "Previous page")
        { X = cx + 174, Y = cy - 90 });
        _next = AddWidget(new GuiImageButton(18, 18,
            "minecraft:textures/gui/sprites/widget/page_forward",
            "minecraft:textures/gui/sprites/widget/page_forward_highlighted",
            label: "Next page")
        { X = cx + 174, Y = cy - 88 + (RowsPerPage - 1) * 22 + 2 });
        ApplyButtonSpriteSkin(_prev, skin);
        ApplyButtonSpriteSkin(_next, skin);
        _prev.Click += (_, _) => ChangePage(-1);
        _next.Click += (_, _) => ChangePage(1);

        _status = AddWidget(new GuiLabel(string.Empty)
        {
            X = cx - 170, Y = cy + 24, Width = 340, Height = 16,
            TextAlign = GuiTextAlign.Center
        });

        var apply = AddWidget(new GuiButton("Apply") { X = cx - 100, Y = cy + 48, Width = 98, Height = 20 });
        ApplyButtonSpriteSkin(apply, skin);
        apply.Click += (_, _) => Apply();
        var done = AddWidget(new GuiButton("Done") { X = cx + 2, Y = cy + 48, Width = 98, Height = 20 });
        ApplyButtonSpriteSkin(done, skin);
        done.Click += (_, _) => Manager.PopScreen();

        UpdateRows();
    }

    private void ChangePage(int delta)
    {
        var pages = Math.Max(1, (_packs.Count + RowsPerPage - 1) / RowsPerPage);
        _page = Math.Clamp(_page + delta, 0, pages - 1);
        UpdateRows();
    }

    private void Toggle(int slot)
    {
        var index = _page * RowsPerPage + slot;
        if ((uint)index >= (uint)_packs.Count) return;
        var pack = _packs[index];
        if (pack.IsRequired || pack.IsFixedPosition) return;
        if (!_selected.Remove(pack.Id)) _selected.Add(pack.Id);
        UpdateRows();
    }

    private void UpdateRows()
    {
        for (var slot = 0; slot < _rows.Count; slot++)
        {
            var index = _page * RowsPerPage + slot;
            var row = _rows[slot];
            if ((uint)index >= (uint)_packs.Count)
            {
                row.Visible = false;
                continue;
            }
            var pack = _packs[index];
            row.Visible = true;
            row.Enabled = !pack.IsRequired && !pack.IsFixedPosition;
            row.Selected = _selected.Contains(pack.Id);
            row.Text = $"{(_selected.Contains(pack.Id) ? "[On] " : "[Off] ")}{pack.Title}";
            row.Tooltip = string.IsNullOrEmpty(pack.Description) ? pack.Title : pack.Description;
        }
        _prev!.Enabled = _page > 0;
        _next!.Enabled = (_page + 1) * RowsPerPage < _packs.Count;
        _status!.Text = $"{_selected.Count} selected of {_packs.Count} available";
    }

    private void Apply()
    {
        Minecraft.Config.ResourcePacks = _packs
            .Where(p => _selected.Contains(p.Id) && !p.IsFixedPosition && !p.IsRequired)
            .Select(p => p.Id)
            .ToList();
        Minecraft.ReloadResourcePacks();
    }

    public override void OnClose() => Manager.PopScreen();
}

using NacreCraft.Client.Blaze3d.Platform.Cursor;

namespace NacreCraft.Client.Gui;

//IGuiSelectionListEntry one row rendered by GuiSelectionList
//The list owns scrolling, hover, selection and keyboard navigation; the entry only paints its own row content
public interface IGuiSelectionListEntry
{
    //Height row height in GUI units, variable heights are supported
    int Height { get; }

    //Render paints the row; the list already drew the hover/selection background behind it
    void Render(IGuiRenderContext context, int index, GuiRectangle bounds, bool hovered, bool selected);

    //MouseClicked handles a click inside the row; returning true means the entry consumed it (a button or link)
    bool MouseClicked(GuiRectangle bounds, MouseEventArgs e) => false;

    //Tooltip help text shown while this row is hovered
    string? Tooltip => null;

    //Update advances row animations
    void Update(double delta) { }
}

//GuiSelectionList generic scrollable selection list, maps to vanilla AbstractSelectionList/ObjectSelectionList
//Rows are plain entries instead of child controls: a list row normally is just text plus an icon, so keeping them out
//of the widget tree avoids thousands of retained render caches while still supporting variable row heights
//Supports mouse wheel, scrollbar dragging, click selection, double-click/Enter activation and keyboard navigation
public class GuiSelectionList<T> : GuiControl where T : class, IGuiSelectionListEntry
{
    private readonly List<T> _entries = new();
    private double _scrollOffset;
    private int _contentHeight;
    private int _selectedIndex = -1;
    private int _hoveredIndex = -1;
    private bool _draggingScrollbar;
    private int _scrollbarGrabOffset;

    //Rows are inset by this margin on both sides, matching the vanilla list row width
    public int HorizontalPadding { get; set; } = 2;
    //HeaderHeight reserved blank space above the first row that scrolls with the content
    public int HeaderHeight { get; set; }
    //FooterHeight reserved blank space below the last row
    public int FooterHeight { get; set; }
    //ShowScrollbar reserves a scrollbar column; it is only painted while the content overflows
    public bool ShowScrollbar { get; set; } = true;
    public int ScrollbarWidth { get; set; } = 6;
    //WheelStep pixels scrolled per wheel notch
    public int WheelStep { get; set; } = 24;
    public int SelectionColor { get; set; } = unchecked((int)0x60FFFFFF);
    public int HoverColor { get; set; } = unchecked((int)0x28FFFFFF);
    public GuiColor BackgroundColor { get; set; } = GuiColor.Transparent;
    public GuiColor BorderColor { get; set; } = GuiColor.Transparent;
    //EmptyMessage centered when the list has no rows
    public string EmptyMessage { get; set; } = string.Empty;
    public GuiColor ForegroundColor { get; set; } = GuiColor.White;
    public GuiColor DisabledForegroundColor { get; set; } = GuiColor.FromRgb(160, 160, 160);

    public event EventHandler<EventArgs>? SelectionChanged;
    //EntryActivated fires on double-click or Enter for the selected row
    public event EventHandler<EventArgs>? EntryActivated;

    public IReadOnlyList<T> Entries => _entries;

    public int SelectedIndex
    {
        get => _selectedIndex;
        set => Select(value);
    }

    //SelectedEntry null when nothing is selected
    public T? SelectedEntry => (uint)_selectedIndex < (uint)_entries.Count ? _entries[_selectedIndex] : null;

    public int HoveredIndex => _hoveredIndex;

    public double ScrollOffset => _scrollOffset;
    public int MaxScroll => Math.Max(0, _contentHeight - Height);
    public bool IsScrollable => MaxScroll > 0;

    //RequestedCursor a selection list is clickable; while dragging the scrollbar it shows the vertical resize cursor
    public override CursorType RequestedCursor
        => !Enabled ? CursorTypes.NotAllowed
        : _draggingScrollbar ? CursorTypes.ResizeNs
        : CursorTypes.PointingHand;

    public void Add(T entry)
    {
        _entries.Add(entry);
        Recalculate();
    }

    public void AddRange(IEnumerable<T> entries)
    {
        _entries.AddRange(entries);
        Recalculate();
    }

    public bool Remove(T entry)
    {
        var index = _entries.IndexOf(entry);
        if (index < 0) return false;
        _entries.RemoveAt(index);
        if (_selectedIndex == index) _selectedIndex = -1;
        else if (_selectedIndex > index) _selectedIndex--;
        if (_hoveredIndex == index) _hoveredIndex = -1;
        else if (_hoveredIndex > index) _hoveredIndex--;
        Recalculate();
        return true;
    }

    public void Clear()
    {
        _entries.Clear();
        _selectedIndex = -1;
        _hoveredIndex = -1;
        _scrollOffset = 0;
        Recalculate();
    }

    //Refresh re-reads entry heights after their content changed
    public void Refresh()
    {
        Recalculate();
        MarkDirty();
    }

    //Select changes the selection and scrolls the row into view, maps to AbstractSelectionList.setSelected
    public void Select(int index)
    {
        if (index < -1 || index >= _entries.Count) index = Math.Clamp(index, -1, _entries.Count - 1);
        if (_selectedIndex == index) return;
        _selectedIndex = index;
        if (index >= 0) ScrollIntoView(index);
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        MarkDirty();
    }

    //ClearSelection leaves the list without a selected row
    public void ClearSelection() => Select(-1);

    //ActivateSelected fires EntryActivated for the selected row, used by Enter
    public void ActivateSelected()
    {
        if (SelectedEntry is null) return;
        EntryActivated?.Invoke(this, EventArgs.Empty);
    }

    //ScrollIntoView adjusts the scroll offset so the whole row is visible
    public void ScrollIntoView(int index)
    {
        if ((uint)index >= (uint)_entries.Count) return;
        var top = HeaderHeight;
        for (var i = 0; i < index; i++) top += _entries[i].Height;
        var bottom = top + _entries[index].Height;
        if (top < _scrollOffset) _scrollOffset = top;
        else if (bottom > _scrollOffset + Height) _scrollOffset = bottom - Height;
        _scrollOffset = Math.Clamp(_scrollOffset, 0, MaxScroll);
        MarkDirty();
    }

    //Recalculate rebuilds the content height and clamps the scroll offset
    private void Recalculate()
    {
        var total = HeaderHeight + FooterHeight;
        foreach (var entry in _entries) total += Math.Max(0, entry.Height);
        _contentHeight = total;
        _scrollOffset = Math.Clamp(_scrollOffset, 0, MaxScroll);
        MarkDirty();
    }

    //RowTop returns the content-space top of a row, excluding the scroll offset
    private int RowTop(int index)
    {
        var top = HeaderHeight;
        for (var i = 0; i < index; i++) top += Math.Max(0, _entries[i].Height);
        return top;
    }

    //EntryAt maps a viewport Y to a row index, or -1 when the point falls in header/footer/empty space
    private int EntryAt(int y)
    {
        var contentY = y - Y + (int)_scrollOffset;
        var top = HeaderHeight;
        for (var i = 0; i < _entries.Count; i++)
        {
            var height = Math.Max(0, _entries[i].Height);
            if (contentY >= top && contentY < top + height) return i;
            top += height;
        }
        return -1;
    }

    //ContentWidth width available to rows, excluding the scrollbar column
    private int ContentWidth => Math.Max(0, Width - (ShowScrollbar ? ScrollbarWidth : 0));

    public override void Update(double delta)
    {
        if (!Visible) return;
        foreach (var entry in _entries) entry.Update(delta);
    }

    public override void Render(IGuiRenderContext context)
    {
        if (!Visible) return;
        if (BackgroundColor.A > 0f) context.DrawQuad(X, Y, Width, Height, BackgroundColor);
        if (BorderColor.A > 0f)
        {
            context.DrawQuad(X, Y, Width, 1, BorderColor);
            context.DrawQuad(X, Y + Height - 1, Width, 1, BorderColor);
            context.DrawQuad(X, Y, 1, Height, BorderColor);
            context.DrawQuad(X + Width - 1, Y, 1, Height, BorderColor);
        }

        context.PushScissor(X, Y, ContentWidth, Height);
        var rowX = X + HorizontalPadding;
        var rowWidth = Math.Max(0, ContentWidth - HorizontalPadding * 2);
        var drawnAny = false;
        for (var i = 0; i < _entries.Count; i++)
        {
            var entry = _entries[i];
            var top = RowTop(i) - (int)_scrollOffset + Y;
            var height = Math.Max(0, entry.Height);
            if (top + height <= Y) continue;
            if (top >= Y + Height) break;
            drawnAny = true;
            var selected = i == _selectedIndex;
            if (selected) context.DrawQuad(rowX, top, rowWidth, height, GuiColorFromArgb(SelectionColor));
            else if (i == _hoveredIndex) context.DrawQuad(rowX, top, rowWidth, height, GuiColorFromArgb(HoverColor));
            entry.Render(context, i, new GuiRectangle(rowX, top, rowWidth, height), i == _hoveredIndex, selected);
        }
        if (!drawnAny && EmptyMessage.Length > 0)
        {
            var width = (int)context.MeasureText(EmptyMessage);
            context.DrawText(X + (ContentWidth - width) / 2, Y + (Height - context.LineHeight) / 2,
                EmptyMessage, DisabledForegroundColor);
        }
        context.PopScissor();

        if (ShowScrollbar) RenderScrollbar(context);
    }

    //RenderScrollbar draws the vanilla scroller sprites, only while the content overflows
    private void RenderScrollbar(IGuiRenderContext context)
    {
        if (!IsScrollable) return;
        var barX = X + Width - ScrollbarWidth;
        var barWidth = ScrollbarWidth;
        context.DrawSprite("minecraft:textures/gui/sprites/widget/scroller_background", barX, Y, barWidth, Height, GuiColor.White);
        var thumbHeight = Math.Max(32, Height * Height / Math.Max(1, _contentHeight));
        thumbHeight = Math.Min(thumbHeight, Height);
        var travel = Height - thumbHeight;
        var thumbY = Y + (MaxScroll == 0 ? 0 : travel * (int)Math.Round(_scrollOffset) / MaxScroll);
        context.DrawSprite("minecraft:textures/gui/sprites/widget/scroller", barX, thumbY, barWidth, thumbHeight, GuiColor.White);
    }

    //GuiColorFromArgb converts a packed ARGB constant into GuiColor; kept local so list colors stay one-liners
    private static GuiColor GuiColorFromArgb(int argb)
        => GuiColor.FromRgba((argb >> 16) & 0xFF, (argb >> 8) & 0xFF, argb & 0xFF, (argb >> 24) & 0xFF);

    //ScrollbarThumb returns the drag geometry shared by rendering and hit testing
    private (int Top, int Height) ScrollbarThumb()
    {
        var thumbHeight = Math.Min(Height, Math.Max(32, Height * Height / Math.Max(1, _contentHeight)));
        var travel = Height - thumbHeight;
        var thumbY = Y + (MaxScroll == 0 ? 0 : travel * (int)Math.Round(_scrollOffset) / MaxScroll);
        return (thumbY, thumbHeight);
    }

    protected internal override void OnMouseDown(MouseEventArgs e)
    {
        if (!Enabled) return;
        if (IsScrollable && ShowScrollbar && e.X >= X + Width - ScrollbarWidth)
        {
            var (thumbTop, thumbHeight) = ScrollbarThumb();
            _draggingScrollbar = true;
            if (e.Y >= thumbTop && e.Y < thumbTop + thumbHeight)
            {
                _scrollbarGrabOffset = e.Y - thumbTop;
            }
            else
            {
                //Clicking the track jumps the thumb under the cursor and keeps dragging from there
                _scrollbarGrabOffset = thumbHeight / 2;
                ScrollToPixel(e.Y - Y - _scrollbarGrabOffset);
            }
            MarkDirty();
            base.OnMouseDown(e);
            return;
        }

        var index = EntryAt(e.Y);
        if (index >= 0)
        {
            Select(index);
            if (_entries[index].MouseClicked(RowBounds(index), e)) MarkDirty();
            if (e.Clicks >= 2) EntryActivated?.Invoke(this, EventArgs.Empty);
        }
        base.OnMouseDown(e);
    }

    protected internal override void OnMouseUp(MouseEventArgs e)
    {
        if (_draggingScrollbar)
        {
            _draggingScrollbar = false;
            MarkDirty();
        }
        base.OnMouseUp(e);
    }

    protected internal override void OnMouseMove(MouseEventArgs e)
    {
        if (_draggingScrollbar)
        {
            ScrollToPixel(e.Y - Y - _scrollbarGrabOffset);
            base.OnMouseMove(e);
            return;
        }
        var index = ContainsPoint(e.X, e.Y) ? EntryAt(e.Y) : -1;
        if (index != _hoveredIndex)
        {
            _hoveredIndex = index;
            Tooltip = index >= 0 ? _entries[index].Tooltip : null;
            MarkDirty();
        }
        base.OnMouseMove(e);
    }

    //ScrollToPixel moves the thumb top to a pixel offset inside the list
    private void ScrollToPixel(int thumbTop)
    {
        var (_, thumbHeight) = ScrollbarThumb();
        var travel = Height - thumbHeight;
        if (travel <= 0 || MaxScroll == 0) return;
        var target = Math.Clamp(thumbTop, 0, travel);
        _scrollOffset = (double)target * MaxScroll / travel;
        MarkDirty();
    }

    protected internal override void OnMouseWheel(int delta)
    {
        if (IsScrollable)
        {
            _scrollOffset = Math.Clamp(_scrollOffset - delta * WheelStep, 0, MaxScroll);
            MarkDirty();
            return;
        }
        base.OnMouseWheel(delta);
    }

    protected internal override void OnMouseLeave(MouseEventArgs e)
    {
        if (_hoveredIndex != -1)
        {
            _hoveredIndex = -1;
            Tooltip = null;
            MarkDirty();
        }
        _draggingScrollbar = false;
        base.OnMouseLeave(e);
    }

    //ConsumesArrowKey the list owns Up/Down for row navigation
    protected internal override bool ConsumesArrowKey(int key) => key is GuiKeys.Up or GuiKeys.Down;

    protected internal override void OnKeyDown(KeyEventArgs e)
    {
        if (!Enabled)
        {
            base.OnKeyDown(e);
            return;
        }
        switch (e.Key)
        {
            case GuiKeys.Up:
                MoveSelection(-1);
                return;
            case GuiKeys.Down:
                MoveSelection(1);
                return;
            case GuiKeys.PageUp:
                MoveSelection(-Math.Max(1, VisibleRowCount()));
                return;
            case GuiKeys.PageDown:
                MoveSelection(Math.Max(1, VisibleRowCount()));
                return;
            case GuiKeys.Home:
                Select(0);
                return;
            case GuiKeys.End:
                Select(_entries.Count - 1);
                return;
            case GuiKeys.Enter:
            case GuiKeys.KeypadEnter:
                ActivateSelected();
                return;
        }
        base.OnKeyDown(e);
    }

    //MoveSelection walks the selection by delta, clamping at the ends like vanilla
    private void MoveSelection(int delta)
    {
        if (_entries.Count == 0) return;
        var next = _selectedIndex < 0 ? (delta > 0 ? 0 : _entries.Count - 1) : _selectedIndex + delta;
        Select(Math.Clamp(next, 0, _entries.Count - 1));
    }

    //VisibleRowCount estimates how many rows fit in one page for PageUp/PageDown
    private int VisibleRowCount()
    {
        if (_entries.Count == 0) return 1;
        var average = Math.Max(1, _contentHeight == 0 ? Height : _contentHeight / _entries.Count);
        return Math.Max(1, Height / average);
    }

    //RowBounds viewport-space rectangle of a row, used for entry hit testing
    private GuiRectangle RowBounds(int index)
    {
        var top = RowTop(index) - (int)_scrollOffset + Y;
        return new GuiRectangle(X + HorizontalPadding, top,
            Math.Max(0, ContentWidth - HorizontalPadding * 2), Math.Max(0, _entries[index].Height));
    }
}

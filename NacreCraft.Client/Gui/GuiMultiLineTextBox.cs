using System.Text;
using NacreCraft.Client.Blaze3d.Platform.Cursor;

namespace NacreCraft.Client.Gui;

//GuiMultiLineTextBox a wrapping multi-line text editor, maps to vanilla MultiLineEditBox/AbstractTextAreaWidget
//Text is stored as one string with '\n' as the hard line break; visual lines are produced by word wrapping and are
//rebuilt whenever the text or width changes. Selection, clipboard, mouse caret placement, vertical navigation and
//scrolling all operate on that visual line model, so wrapped and hard lines behave identically to the user
public sealed class GuiMultiLineTextBox : GuiControl
{
    private sealed class TextLine
    {
        //Start index into the full text, Length excludes the trailing '\n'
        public int Start;
        public int Length;
        //X[k] caret X offset (relative to the text origin) before the k-th character; length is Length + 1
        public float[] X = Array.Empty<float>();
    }

    private readonly StringBuilder _text = new();
    private readonly List<TextLine> _lines = new();
    private IGuiRenderContext? _context;
    private int _layoutWidth = -1;
    private bool _layoutDirty = true;

    private int _caret;
    //Selection anchor; -1 or equal to the caret means no selection
    private int _selectionAnchor = -1;
    //Preferred X for vertical navigation, so moving through short lines keeps the column
    private float _preferredX = -1;
    private int _scrollOffset;
    private bool _dragging;
    private bool _isFocused;
    private bool _cursorVisible = true;
    private double _blinkAccumulator;

    public int TextPaddingX { get; set; } = 4;
    public int TextPaddingY { get; set; } = 4;
    public int LineSpacing { get; set; }
    public GuiColor BackgroundColor { get; set; } = GuiColor.FromRgb(20, 20, 20);
    public GuiColor ForegroundColor { get; set; } = GuiColor.White;
    public GuiColor BorderColor { get; set; } = GuiColor.FromRgb(80, 80, 80);
    public GuiColor FocusedBorderColor { get; set; } = GuiColor.FromRgb(160, 180, 220);
    public GuiColor SelectionColor { get; set; } = GuiColor.FromRgba(0, 100, 200, 160);
    public GuiColor CursorColor { get; set; } = GuiColor.White;
    public GuiColor ScrollbarColor { get; set; } = GuiColor.FromRgba(180, 180, 180, 180);
    //MaxLength maximum character count, 0 means unlimited
    public int MaxLength { get; set; }
    //ReadOnly keeps selection and scrolling but rejects edits
    public bool ReadOnly { get; set; }
    public bool ShowScrollbar { get; set; } = true;
    //Placeholder shown when the text is empty
    public string Placeholder { get; set; } = string.Empty;
    public GuiColor PlaceholderColor { get; set; } = GuiColor.FromRgb(120, 120, 120);

    public event EventHandler<EventArgs>? TextChanged;

    public GuiMultiLineTextBox(string text = "")
    {
        _text.Append(Normalize(text));
        _caret = _text.Length;
    }

    public string Text
    {
        get => _text.ToString();
        set
        {
            _text.Clear();
            _text.Append(Normalize(value));
            _caret = _text.Length;
            _selectionAnchor = -1;
            _preferredX = -1;
            _scrollOffset = 0;
            OnTextEdited();
        }
    }

    public int CaretIndex => _caret;
    public int SelectionStart => HasSelection ? Math.Min(_selectionAnchor, _caret) : _caret;
    public int SelectionEnd => HasSelection ? Math.Max(_selectionAnchor, _caret) : _caret;
    public bool HasSelection => _selectionAnchor >= 0 && _selectionAnchor != _caret;
    public bool IsEditing => !ReadOnly;

    public override CursorType RequestedCursor => ReadOnly ? CursorTypes.Arrow : CursorTypes.IBeam;

    private static string Normalize(string? value)
        => (value ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n');

    private int LineHeight(IGuiRenderContext context) => context.LineHeight + LineSpacing;

    //ViewHeight height available to text, excluding padding
    private int ViewHeight(IGuiRenderContext context) => Math.Max(1, Height - TextPaddingY * 2);

    private int ContentHeight(IGuiRenderContext context) => _lines.Count * LineHeight(context);

    private int MaxScroll(IGuiRenderContext context)
        => Math.Max(0, ContentHeight(context) - ViewHeight(context));

    //OnTextEdited rebuilds the layout immediately when a render context is available, then invalidates the cache
    private void OnTextEdited()
    {
        _layoutDirty = true;
        EnsureLayout();
        ResetBlink();
        MarkDirty();
        TextChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ResetBlink()
    {
        _cursorVisible = true;
        _blinkAccumulator = 0;
    }

    protected internal override void OnGotFocus()
    {
        _isFocused = true;
        ResetBlink();
        MarkDirty();
    }

    protected internal override void OnLostFocus()
    {
        _isFocused = false;
        _dragging = false;
        _selectionAnchor = -1;
        MarkDirty();
    }

    //EnsureLayout rebuilds visual lines when the text or width changed; requires a context for font metrics
    private void EnsureLayout()
    {
        if (!_layoutDirty && _layoutWidth == Width && _lines.Count > 0) return;
        if (_context is null) return;
        RebuildLines(_context);
        _layoutDirty = false;
        _layoutWidth = Width;
    }

    //RebuildLines wraps every hard line into visual lines and caches each caret X offset
    private void RebuildLines(IGuiRenderContext context)
    {
        _lines.Clear();
        var content = _text.ToString();
        var maxWidth = Math.Max(1, Width - TextPaddingX * 2);
        var lineStart = 0;
        var lastSpace = -1;
        var i = 0;
        while (i < content.Length)
        {
            var c = content[i];
            if (c == '\n')
            {
                AddLine(content, lineStart, i - lineStart, context);
                i++;
                lineStart = i;
                lastSpace = -1;
                continue;
            }
            if (c == ' ') lastSpace = i;
            if (context.MeasureText(content.Substring(lineStart, i - lineStart + 1)) > maxWidth)
            {
                int breakAt;
                if (lastSpace > lineStart) breakAt = lastSpace;
                else if (i > lineStart) breakAt = i;
                else breakAt = i + 1;
                AddLine(content, lineStart, breakAt - lineStart, context);
                lineStart = breakAt;
                //The space used as the break point is not shown at the start of the next visual line
                if (lineStart < content.Length && content[lineStart] == ' ') lineStart++;
                lastSpace = -1;
                i = lineStart;
                continue;
            }
            i++;
        }
        //Always keep one line, including after a trailing newline, so the caret has a place to sit
        AddLine(content, lineStart, content.Length - lineStart, context);
        _caret = Math.Clamp(_caret, 0, content.Length);
        if (_selectionAnchor > content.Length) _selectionAnchor = content.Length;
        EnsureCaretVisible(context);
    }

    //AddLine records one visual line and measures every caret stop inside it
    private void AddLine(string content, int start, int length, IGuiRenderContext context)
    {
        var line = new TextLine { Start = start, Length = Math.Max(0, length) };
        line.X = new float[line.Length + 1];
        var accumulated = 0f;
        for (var k = 0; k < line.Length; k++)
        {
            line.X[k] = accumulated;
            accumulated += context.MeasureText(content[start + k].ToString());
        }
        line.X[line.Length] = accumulated;
        _lines.Add(line);
    }

    //LineOfIndex finds the visual line owning a caret index; an index on a wrap boundary belongs to the upper line
    private int LineOfIndex(int index)
    {
        if (_lines.Count == 0) return 0;
        for (var i = 0; i < _lines.Count; i++)
        {
            var line = _lines[i];
            if (index <= line.Start + line.Length) return i;
        }
        return _lines.Count - 1;
    }

    //CaretX X offset of the caret inside its visual line
    private float CaretX(int index)
    {
        var line = _lines[LineOfIndex(index)];
        return line.X[Math.Clamp(index - line.Start, 0, line.Length)];
    }

    private int LineTop(int lineIndex, IGuiRenderContext context)
        => Y + TextPaddingY + lineIndex * LineHeight(context) - _scrollOffset;

    //EnsureCaretVisible scrolls the caret's line into the viewport
    private void EnsureCaretVisible(IGuiRenderContext context)
    {
        if (_lines.Count == 0) return;
        var lineIndex = LineOfIndex(_caret);
        var top = lineIndex * LineHeight(context);
        var view = ViewHeight(context);
        if (top < _scrollOffset) _scrollOffset = top;
        else if (top + LineHeight(context) > _scrollOffset + view) _scrollOffset = top + LineHeight(context) - view;
        _scrollOffset = Math.Clamp(_scrollOffset, 0, MaxScroll(context));
        MarkDirty();
    }

    //MoveCaret moves the caret and optionally extends the selection
    private void MoveCaret(int index, bool shift)
    {
        index = Math.Clamp(index, 0, _text.Length);
        if (shift)
        {
            if (!HasSelection) _selectionAnchor = _caret;
        }
        else
        {
            _selectionAnchor = -1;
        }
        _caret = index;
        _preferredX = -1;
        ResetBlink();
        if (_context is not null) EnsureCaretVisible(_context);
        MarkDirty();
    }

    //MoveVertical keeps the pixel column while walking visual lines, matching vanilla text area behavior
    private void MoveVertical(int delta, bool shift)
    {
        if (_lines.Count == 0) return;
        if (_context is null) return;
        var currentLine = LineOfIndex(_caret);
        var x = _preferredX >= 0 ? _preferredX : CaretX(_caret);
        var target = Math.Clamp(currentLine + delta, 0, _lines.Count - 1);
        if (target == currentLine) return;
        var line = _lines[target];
        var column = 0;
        for (var k = 0; k <= line.Length; k++)
        {
            if (line.X[k] > x) break;
            column = k;
        }
        //Pick the closer of the two stops around the preferred X
        if (column < line.Length
            && Math.Abs(line.X[column + 1] - x) < Math.Abs(line.X[column] - x))
        {
            column++;
        }
        if (shift)
        {
            if (!HasSelection) _selectionAnchor = _caret;
        }
        else
        {
            _selectionAnchor = -1;
        }
        _caret = line.Start + column;
        _preferredX = x;
        ResetBlink();
        EnsureCaretVisible(_context);
        MarkDirty();
    }

    //ClickToIndex maps a viewport point to the nearest caret index
    private int ClickToIndex(int x, int y)
    {
        if (_context is null || _lines.Count == 0) return _caret;
        var lineHeight = LineHeight(_context);
        var lineIndex = (y - Y - TextPaddingY + _scrollOffset) / Math.Max(1, lineHeight);
        lineIndex = Math.Clamp(lineIndex, 0, _lines.Count - 1);
        var line = _lines[lineIndex];
        var localX = x - (X + TextPaddingX);
        if (localX <= 0f) return line.Start;
        var column = line.Length;
        for (var k = 0; k <= line.Length; k++)
        {
            if (line.X[k] >= localX) { column = k; break; }
        }
        //Snap to the nearest stop rather than always the following character
        if (column > 0 && column <= line.Length
            && Math.Abs(line.X[column] - localX) > Math.Abs(line.X[column - 1] - localX))
        {
            column--;
        }
        return line.Start + column;
    }

    //SelectWordAt selects the word under the caret, used by double click
    private void SelectWordAt(int index)
    {
        var text = _text.ToString();
        if (text.Length == 0) return;
        index = Math.Clamp(index, 0, text.Length);
        var start = index;
        var end = index;
        while (start > 0 && IsWordChar(text[start - 1])) start--;
        while (end < text.Length && IsWordChar(text[end])) end++;
        _selectionAnchor = start;
        _caret = end;
        _preferredX = -1;
        ResetBlink();
        if (_context is not null) EnsureCaretVisible(_context);
        MarkDirty();
    }

    private static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '_';

    protected internal override void OnMouseDown(MouseEventArgs e)
    {
        if (!ReadOnly)
        {
            var index = ClickToIndex(e.X, e.Y);
            if (e.Clicks >= 2)
            {
                SelectWordAt(index);
            }
            else
            {
                var shift = (e.Modifiers & KeyModifiers.Shift) != 0;
                if (shift && _isFocused)
                {
                    if (!HasSelection) _selectionAnchor = _caret;
                }
                else
                {
                    _selectionAnchor = -1;
                }
                _caret = index;
                _preferredX = -1;
                ResetBlink();
                MarkDirty();
            }
        }
        _dragging = true;
        base.OnMouseDown(e);
    }

    protected internal override void OnMouseMove(MouseEventArgs e)
    {
        if (!_dragging || ReadOnly) return;
        var index = ClickToIndex(e.X, e.Y);
        if (!HasSelection) _selectionAnchor = _caret;
        _caret = index;
        _preferredX = -1;
        ResetBlink();
        if (_context is not null) EnsureCaretVisible(_context);
        MarkDirty();
        base.OnMouseMove(e);
    }

    protected internal override void OnMouseUp(MouseEventArgs e)
    {
        _dragging = false;
        base.OnMouseUp(e);
    }

    protected internal override void OnMouseWheel(int delta)
    {
        if (_context is null) return;
        var max = MaxScroll(_context);
        if (max <= 0)
        {
            base.OnMouseWheel(delta);
            return;
        }
        _scrollOffset = Math.Clamp(_scrollOffset - delta * LineHeight(_context) * 3, 0, max);
        MarkDirty();
    }

    protected internal override bool ConsumesArrowKey(int key)
        => key is GuiKeys.Left or GuiKeys.Right or GuiKeys.Up or GuiKeys.Down or GuiKeys.Home or GuiKeys.End;

    protected internal override void OnKeyPress(KeyEventArgs e)
    {
        if (ReadOnly) return;
        if ((e.Modifiers & KeyModifiers.Control) != 0) return;
        if (e.Char == '\b' || e.Char == '\r' || e.Char == '\n') return;
        if (e.Char >= ' ')
        {
            InsertText(e.Char.ToString());
        }
        base.OnKeyPress(e);
    }

    protected internal override void OnKeyDown(KeyEventArgs e)
    {
        if (ReadOnly)
        {
            HandleNavigationOnly(e);
            return;
        }
        EnsureLayout();
        var ctrl = (e.Modifiers & KeyModifiers.Control) != 0;
        var shift = (e.Modifiers & KeyModifiers.Shift) != 0;
        switch (e.Key)
        {
            case GuiKeys.Enter:
            case GuiKeys.KeypadEnter:
                InsertText("\n");
                break;
            case GuiKeys.Left:
                MoveCaret(_caret - 1, shift);
                break;
            case GuiKeys.Right:
                MoveCaret(_caret + 1, shift);
                break;
            case GuiKeys.Up:
                MoveVertical(-1, shift);
                break;
            case GuiKeys.Down:
                MoveVertical(1, shift);
                break;
            case GuiKeys.PageUp:
                MoveVertical(-PageRows(), shift);
                break;
            case GuiKeys.PageDown:
                MoveVertical(PageRows(), shift);
                break;
            case GuiKeys.Home:
                if (ctrl) MoveCaret(0, shift);
                else if (_lines.Count > 0) MoveCaret(_lines[LineOfIndex(_caret)].Start, shift);
                break;
            case GuiKeys.End:
                if (ctrl) MoveCaret(_text.Length, shift);
                else if (_lines.Count > 0)
                {
                    var line = _lines[LineOfIndex(_caret)];
                    MoveCaret(line.Start + line.Length, shift);
                }
                break;
            case GuiKeys.BackSpace:
                Backspace();
                break;
            case GuiKeys.Delete:
                Delete();
                break;
            case GuiKeys.A:
                if (ctrl) { _selectionAnchor = 0; _caret = _text.Length; MarkDirty(); }
                break;
            case GuiKeys.C:
                if (ctrl) CopySelection();
                break;
            case GuiKeys.X:
                if (ctrl) { CopySelection(); DeleteSelection(); }
                break;
            case GuiKeys.V:
                if (ctrl) InsertText(GuiTextBox.ClipboardText);
                break;
        }
        ResetBlink();
        MarkDirty();
        base.OnKeyDown(e);
    }

    //HandleNavigationOnly scrolls a read-only area with arrows without moving a caret into it
    private void HandleNavigationOnly(KeyEventArgs e)
    {
        if (_context is null) return;
        var step = LineHeight(_context) * PageRows();
        if (e.Key is GuiKeys.Up or GuiKeys.PageUp)
            _scrollOffset = Math.Clamp(_scrollOffset - step, 0, MaxScroll(_context));
        else if (e.Key is GuiKeys.Down or GuiKeys.PageDown)
            _scrollOffset = Math.Clamp(_scrollOffset + step, 0, MaxScroll(_context));
        MarkDirty();
        base.OnKeyDown(e);
    }

    private int PageRows()
    {
        if (_context is null) return 1;
        return Math.Max(1, ViewHeight(_context) / Math.Max(1, LineHeight(_context)));
    }

    private void Backspace()
    {
        if (HasSelection)
        {
            DeleteSelection();
            return;
        }
        if (_caret <= 0) return;
        _text.Remove(_caret - 1, 1);
        _caret--;
        _selectionAnchor = -1;
        _preferredX = -1;
        OnTextEdited();
    }

    private void Delete()
    {
        if (HasSelection)
        {
            DeleteSelection();
            return;
        }
        if (_caret >= _text.Length) return;
        _text.Remove(_caret, 1);
        _selectionAnchor = -1;
        _preferredX = -1;
        OnTextEdited();
    }

    private void DeleteSelection()
    {
        if (!HasSelection) return;
        var start = SelectionStart;
        var end = SelectionEnd;
        _text.Remove(start, end - start);
        _caret = start;
        _selectionAnchor = -1;
        _preferredX = -1;
        OnTextEdited();
    }

    private void CopySelection()
    {
        if (HasSelection) GuiTextBox.ClipboardText = _text.ToString(SelectionStart, SelectionEnd - SelectionStart);
    }

    //InsertText replaces the selection, respects MaxLength and normalizes pasted line endings
    private void InsertText(string value)
    {
        if (ReadOnly || value.Length == 0) return;
        value = Normalize(value);
        DeleteSelectionInternal();
        if (MaxLength > 0)
        {
            var room = MaxLength - _text.Length;
            if (room <= 0) return;
            if (value.Length > room) value = value[..room];
        }
        _text.Insert(_caret, value);
        _caret += value.Length;
        _selectionAnchor = -1;
        _preferredX = -1;
        OnTextEdited();
    }

    //DeleteSelectionInternal removes the selection without firing TextChanged, so InsertText can follow with one edit
    private void DeleteSelectionInternal()
    {
        if (!HasSelection) return;
        var start = SelectionStart;
        _text.Remove(start, SelectionEnd - start);
        _caret = start;
        _selectionAnchor = -1;
    }

    public override void Update(double delta)
    {
        if (!_isFocused) return;
        _blinkAccumulator += delta;
        if (_blinkAccumulator >= 0.5)
        {
            _blinkAccumulator -= 0.5;
            _cursorVisible = !_cursorVisible;
            MarkDirty();
        }
    }

    public override void Render(IGuiRenderContext context)
    {
        _context = context;
        EnsureLayout();
        context.DrawQuad(X, Y, Width, Height, BackgroundColor);
        var border = _isFocused ? FocusedBorderColor : BorderColor;
        context.DrawQuad(X, Y, Width, 1, border);
        context.DrawQuad(X, Y + Height - 1, Width, 1, border);
        context.DrawQuad(X, Y, 1, Height, border);
        context.DrawQuad(X + Width - 1, Y, 1, Height, border);

        var lineHeight = LineHeight(context);
        var textX = X + TextPaddingX;
        var viewTop = Y + TextPaddingY;
        var viewBottom = viewTop + ViewHeight(context);
        context.PushScissor(X + 1, viewTop, Math.Max(0, Width - 2), ViewHeight(context));

        if (_text.Length == 0 && Placeholder.Length > 0)
        {
            context.DrawText(textX, viewTop, Placeholder, PlaceholderColor);
        }

        for (var i = 0; i < _lines.Count; i++)
        {
            var line = _lines[i];
            var top = LineTop(i, context);
            if (top + lineHeight <= viewTop) continue;
            if (top >= viewBottom) break;
            var lineText = _text.ToString(line.Start, line.Length);
            if (HasSelection)
            {
                DrawLineSelection(context, line, top, lineHeight, textX);
            }
            if (lineText.Length > 0)
                context.DrawText(textX, top, lineText, ForegroundColor);
        }

        if (_isFocused && _cursorVisible && _lines.Count > 0)
        {
            var lineIndex = LineOfIndex(_caret);
            var line = _lines[lineIndex];
            var top = LineTop(lineIndex, context);
            var caretX = textX + (int)line.X[Math.Clamp(_caret - line.Start, 0, line.Length)];
            context.DrawQuad(caretX, top, 1, Math.Max(1, lineHeight - 1), CursorColor);
        }
        context.PopScissor();

        if (ShowScrollbar)
        {
            var max = MaxScroll(context);
            if (max > 0)
            {
                var barX = X + Width - 4;
                var trackHeight = ViewHeight(context);
                var thumbHeight = Math.Max(12, trackHeight * trackHeight / Math.Max(1, ContentHeight(context)));
                var travel = trackHeight - thumbHeight;
                var thumbY = viewTop + (max == 0 ? 0 : travel * _scrollOffset / max);
                context.DrawQuad(barX, thumbY, 4, thumbHeight, ScrollbarColor);
            }
        }
    }

    //DrawLineSelection paints the selected span of one visual line behind the text
    private void DrawLineSelection(IGuiRenderContext context, TextLine line, int top,
        int lineHeight, int textX)
    {
        var start = Math.Max(SelectionStart, line.Start);
        var end = Math.Min(SelectionEnd, line.Start + line.Length);
        //A selection that continues through a line break still highlights the empty tail of the line
        var extendsPastLine = SelectionEnd > line.Start + line.Length;
        if (start > line.Start + line.Length) return;
        if (end < line.Start) return;
        if (start == end && !extendsPastLine) return;
        var x0 = textX + (int)line.X[Math.Clamp(start - line.Start, 0, line.Length)];
        var x1 = textX + (int)line.X[Math.Clamp(end - line.Start, 0, line.Length)];
        if (extendsPastLine) x1 += 3;
        if (x1 > x0) context.DrawQuad(x0, top, x1 - x0, lineHeight, SelectionColor);
    }
}

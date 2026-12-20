namespace NacreCraft.Client.Gui;

//GuiScrollPanel a clipped vertical list region with a scrollbar, maps to vanilla scrollable layouts
//Children are added after their final X/Y are set; scrolling shifts their Y around the captured base position
public sealed class GuiScrollPanel : GuiContainer
{
    private readonly List<GuiControl> _scrollChildren = new();
    private readonly Dictionary<GuiControl, int> _baseY = new();

    public int ContentHeight { get; set; }
    public int ScrollOffset { get; private set; }
    public int ScrollStep { get; set; } = 24;
    public GuiColor TrackColor { get; set; } = GuiColor.FromRgba(0, 0, 0, 120);
    public GuiColor ThumbColor { get; set; } = GuiColor.FromRgba(180, 180, 180, 220);

    public int MaxScroll => Math.Max(0, ContentHeight - Height);

    public void AddScrollable(GuiControl child)
    {
        Add(child);
        _scrollChildren.Add(child);
        _baseY[child] = child.Y;
        ClampScroll();
    }

    protected internal override void OnMouseWheel(int delta)
    {
        if (MaxScroll <= 0) return;
        ScrollOffset = Math.Clamp(ScrollOffset - delta * ScrollStep, 0, MaxScroll);
        ApplyScroll();
        base.OnMouseWheel(delta);
    }

    private void ClampScroll()
    {
        ScrollOffset = Math.Clamp(ScrollOffset, 0, MaxScroll);
        ApplyScroll();
    }

    private void ApplyScroll()
    {
        foreach (var child in _scrollChildren)
            child.Y = _baseY[child] - ScrollOffset;
    }

    public override void Render(IGuiRenderContext context)
    {
        context.PushScissor(X, Y, Width, Height);
        base.Render(context);
        DrawScrollbar(context);
        context.PopScissor();
    }

    //HitTest clips hit testing to the viewport, so scrolled-out rows cannot receive clicks outside the panel
    public override GuiControl? HitTest(int x, int y)
        => ContainsPoint(x, y) ? base.HitTest(x, y) : null;

    private void DrawScrollbar(IGuiRenderContext context)
    {
        if (MaxScroll <= 0 || Width < 8) return;
        const int barWidth = 4;
        var barX = X + Width - barWidth;
        var trackTop = Y + 1;
        var trackHeight = Height - 2;
        context.DrawQuad(barX, trackTop, barWidth, trackHeight, TrackColor);
        var thumbHeight = Math.Max(12, trackHeight * Height / ContentHeight);
        var travel = trackHeight - thumbHeight;
        var thumbY = trackTop + (MaxScroll == 0 ? 0 : travel * ScrollOffset / MaxScroll);
        context.DrawQuad(barX, thumbY, barWidth, thumbHeight, ThumbColor);
    }
}

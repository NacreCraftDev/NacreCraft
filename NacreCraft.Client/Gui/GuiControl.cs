using NacreCraft.Client.Blaze3d.Systems;
using NacreCraft.Client.Blaze3d.Buffers;
using NacreCraft.Client.Blaze3d.Textures;
using NacreCraft.Client.Blaze3d.Shaders;
using NacreCraft.Client.Blaze3d.Pipeline;
using NacreCraft.Client.Blaze3d.Vertex;
using NacreCraft.Client.Blaze3d.Vulkan;
using NacreCraft.Client.Blaze3d.Platform;
using NacreCraft.Client.Blaze3d.Font;
using NacreCraft.Client.Blaze3d.Resource;
using NacreCraft.Client.Blaze3d.Audio;
using NacreCraft.Client.Blaze3d.Framegraph;
using NacreCraft.Client.Blaze3d.Preprocessor;
using NacreCraft.Client.Blaze3d.Util;
using NacreCraft.Client.Render;
using NacreCraft.Client.Render.Model;
using NacreCraft.Client.Render.Texture;
using NacreCraft.Client.Render.Texture.Atlas;
using NacreCraft.Client.Render.Item;
using NacreCraft.Client.Render.Entity;
using NacreCraft.Client.Render.Entity.State;
using NacreCraft.Client.Render.State.Gui;
using NacreCraft.Client.Gui;
using NacreCraft.Client.Gui.Render;
using NacreCraft.Client.Gui.Render.State;
using NacreCraft.Client.Gui.Render.Pip;
using NacreCraft.Client.Gui.Navigation;
using NacreCraft.Client.Gui.Layouts;
using NacreCraft.Client.Gui.Font;
using NacreCraft.Client.Gui.Font.Providers;
using NacreCraft.Client.Gui.Font.Glyphs;
using NacreCraft.Client.Model;
using NacreCraft.Client.Model.Geom;
using NacreCraft.Client.Resources.Metadata.Gui;
using NacreCraft.Client.Blaze3d.Platform.Cursor;
namespace NacreCraft.Client.Gui;

//GuiControl GUI widget base class
//Provides bounds/visible/enabled/parent + mouse and keyboard events + the Render abstraction
//Implements ILayoutElement to fit the vanilla Layout system; X/Y/Width/Height satisfy the interface directly
public abstract class GuiControl : IDisposable, ILayoutElement
{
    private GuiRectangle _bounds;
    private bool _visible = true;
    private bool _enabled = true;
    private bool _disposed;
    //_isDirty defaults to true; the first Render must record cache, then ClearDirtyTree clears it to false
    //Property setters call MarkDirty and propagate up the parent chain; any dirty ancestor re-Renders the whole subtree
    internal bool _isDirty = true;
    //_renderCache widget-level RenderState cache; when not dirty, ReplayRange replays and skips Render
    //When a GuiContainer property changes, MarkDirty propagates down, invalidating child caches and forcing a re-Render
    protected List<GuiElementRenderState>? _renderCache;

    //IsDirty the widget itself or its subtree needs a re-Render to record a new cache
    public bool IsDirty => _isDirty;

    public int X { get => _bounds.X; set { _bounds = new GuiRectangle(value, _bounds.Y, _bounds.Width, _bounds.Height); MarkDirty(); } }
    public int Y { get => _bounds.Y; set { _bounds = new GuiRectangle(_bounds.X, value, _bounds.Width, _bounds.Height); MarkDirty(); } }
    public int Width { get => _bounds.Width; set { _bounds = new GuiRectangle(_bounds.X, _bounds.Y, value, _bounds.Height); MarkDirty(); } }
    public int Height { get => _bounds.Height; set { _bounds = new GuiRectangle(_bounds.X, _bounds.Y, _bounds.Width, value); MarkDirty(); } }

    public GuiRectangle Bounds
    {
        get => _bounds;
        set { _bounds = value; MarkDirty(); }
    }

    public bool Visible
    {
        get => _visible;
        set { _visible = value; MarkDirty(); }
    }

    public bool Enabled
    {
        get => _enabled;
        set { _enabled = value; MarkDirty(); }
    }

    //Refresh invalidates a cached render after a plain auto-property change, used by dynamic list icons
    public void Refresh() => MarkDirty();

    //MarkDirty marks itself dirty and propagates up the parent chain, stopping at an already-dirty ancestor
    //A dirty ancestor means the whole tree will re-Render, so the subtree needs no further marking
    //GuiContainer override additionally propagates down to invalidate child caches
    protected virtual void MarkDirty()
    {
        var c = this;
        while (c is not null && !c._isDirty)
        {
            c._isDirty = true;
            c = c.Parent;
        }
    }

    //MarkDirtyDown propagates dirty down to children; GuiContainer override recurses the subtree
    //The default leaf implementation only marks itself dirty, skipping already-dirty ones to avoid redundant marking
    internal virtual void MarkDirtyDown()
    {
        if (_isDirty) return;
        _isDirty = true;
    }

    //ClearDirtyTree clears its own dirty after a Render recording; GuiContainer override recurses into children
    internal virtual void ClearDirtyTree() => _isDirty = false;

    //TabStop whether the widget participates in focus navigation, default true as vanilla lets every active widget take focus
    //GuiContainer overrides the default to false so a panel itself is skipped and only its children are candidates
    public bool TabStop { get; set; } = true;

    //TabIndex Tab navigation order, default 0; smaller values focus first, ties follow widget tree order
    public int TabIndex { get; set; }

    private bool _focused;

    //IsFocused whether the window currently routes keyboard input here, maintained by GuiWindow.SetFocused
    public bool IsFocused
    {
        get => _focused;
        internal set
        {
            if (_focused == value) return;
            _focused = value;
            MarkDirty();
        }
    }

    public GuiContainer? Parent { get; internal set; }

    //Window the hosting window, found by walking up the parent chain; a window itself already is one
    public GuiWindow? Window => this as GuiWindow ?? Parent?.Window;

    public bool ContainsPoint(int x, int y) => _bounds.Contains(x, y);

    public event EventHandler<MouseEventArgs>? MouseDown;
    public event EventHandler<MouseEventArgs>? MouseUp;
    public event EventHandler<MouseEventArgs>? MouseClick;
    public event EventHandler<MouseEventArgs>? MouseMove;
    //MouseWheel vertical wheel delta; scrollable containers override OnMouseWheel directly
    public event EventHandler<int>? MouseWheel;
    //Tooltip short help text shown after hovering for the window's tooltip delay
    public string? Tooltip { get; set; }
    public event EventHandler<MouseEventArgs>? MouseEnter;
    public event EventHandler<MouseEventArgs>? MouseLeave;
    public event EventHandler<KeyEventArgs>? KeyDown;
    public event EventHandler<KeyEventArgs>? KeyUp;
    public event EventHandler<KeyEventArgs>? KeyPress;

    //Render implemented by subclasses to draw themselves
    public abstract void Render(IGuiRenderContext context);

    //RenderWithCache retained-mode entry; when not dirty it ReplayRanges and skips Render
    //When dirty it BeginRecords the RenderStates submitted during Render into _renderCache
    //The recording stack supports nested parent and child caches active at once; Submit writes to all stack levels
    //Blur frames are forced by GuiWindow to skip the cache so BlurBeforeThisStratum is called every frame
    public void RenderWithCache(IGuiRenderContext context)
    {
        if (!_isDirty && _renderCache is not null)
        {
            context.ReplayRange(_renderCache);
            return;
        }
        _renderCache ??= new();
        _renderCache.Clear();
        context.BeginRecording(_renderCache);
        Render(context);
        context.EndRecording();
        ClearDirtyTree();
    }

    //Update called every frame to advance animation state; subclasses may override custom behavior
    //delta single-frame duration in seconds, corresponds to vanilla partialTick
    public virtual void Update(double delta) { }

    //OnMouseDown dispatches the mouse-down event; subclasses may override custom behavior
    protected internal virtual void OnMouseDown(MouseEventArgs e) => MouseDown?.Invoke(this, e);
    protected internal virtual void OnMouseUp(MouseEventArgs e) => MouseUp?.Invoke(this, e);
    protected internal virtual void OnMouseClick(MouseEventArgs e) => MouseClick?.Invoke(this, e);
    protected internal virtual void OnMouseMove(MouseEventArgs e) => MouseMove?.Invoke(this, e);
    protected internal virtual void OnMouseWheel(int delta)
    {
        MouseWheel?.Invoke(this, delta);
        //Scroll events bubble so a list container can consume a wheel over any of its rows
        Parent?.OnMouseWheel(delta);
    }
    protected internal virtual void OnMouseEnter(MouseEventArgs e) => MouseEnter?.Invoke(this, e);
    protected internal virtual void OnMouseLeave(MouseEventArgs e) => MouseLeave?.Invoke(this, e);
    protected internal virtual void OnKeyDown(KeyEventArgs e) => KeyDown?.Invoke(this, e);
    protected internal virtual void OnKeyUp(KeyEventArgs e) => KeyUp?.Invoke(this, e);
    protected internal virtual void OnKeyPress(KeyEventArgs e) => KeyPress?.Invoke(this, e);

    //OnGotFocus/OnLostFocus focus-change notifications, called by GuiWindow when setting _focusedControl
    //TextBox override starts/stops caret blinking
    protected internal virtual void OnGotFocus() { }
    protected internal virtual void OnLostFocus() { }

    //ConsumesArrowKey whether the widget edits with this arrow key instead of letting the window navigate focus
    protected internal virtual bool ConsumesArrowKey(int key) => false;

    //RequestedCursor the cursor shape shown while this widget is hovered, maps to vanilla requestCursor
    public virtual CursorType RequestedCursor => CursorTypes.Arrow;

    public virtual void Dispose() => _disposed = true;
}

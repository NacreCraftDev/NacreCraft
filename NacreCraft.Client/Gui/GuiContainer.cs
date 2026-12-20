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
namespace NacreCraft.Client.Gui;

//GuiContainer a container that can hold child widgets
//Render by default walks visible children and calls their Render
//Event dispatch recurses into the child containing the point first, otherwise handles it itself
public abstract class GuiContainer : GuiControl
{
    private readonly List<GuiControl> _children = new();

    protected GuiContainer()
    {
        //A container is a layout node, focus belongs to its children
        TabStop = false;
    }

    public IReadOnlyList<GuiControl> Children => _children;

    //Layout layout engine; null means no automatic layout and children use their own X/Y
    public IGuiLayout? Layout { get; set; }

    public void Add(GuiControl child)
    {
        if (child.Parent is not null)
            throw new InvalidOperationException("The widget already has a parent container");
        child.Parent = this;
        _children.Add(child);
        MarkDirty();
    }

    public bool Remove(GuiControl child)
    {
        if (!_children.Remove(child)) return false;
        //Focus cannot outlive its widget, maps to vanilla Screen.removeWidget
        if (Window?.FocusedControl is { } focused && IsInSubtree(focused, child))
            Window.SetFocused(null);
        //A removed subtree must not keep receiving an in-flight drag
        if (Window?.CapturedControl is { } captured && IsInSubtree(captured, child))
            Window.ClearMouseCapture();
        child.Parent = null;
        MarkDirty();
        return true;
    }

    public void Clear()
    {
        Window?.SetFocused(null);
        Window?.ClearMouseCapture();
        foreach (var child in _children) child.Parent = null;
        _children.Clear();
        MarkDirty();
    }

    //IsInSubtree whether candidate sits inside root's subtree, walking the parent chain
    private static bool IsInSubtree(GuiControl candidate, GuiControl root)
    {
        for (var current = candidate; current is not null; current = current.Parent)
            if (ReferenceEquals(current, root)) return true;
        return false;
    }

    //ClearDirtyTree after a re-Render recording clears its own dirty flag and recurses into children
    //The whole subtree was re-rendered, so child dirty flags are cleared too to avoid a false positive next frame
    internal override void ClearDirtyTree()
    {
        _isDirty = false;
        foreach (var child in _children)
            child.ClearDirtyTree();
    }

    //MarkDirty override propagates up the parent chain then down to all children, invalidating caches
    //When parent container properties change (X/Y/Width/Height/Visible etc.) child pose/scissor snapshots go stale and need a re-Render
    protected override void MarkDirty()
    {
        base.MarkDirty();
        foreach (var child in _children)
            child.MarkDirtyDown();
    }

    //MarkDirtyDown propagates dirty down to children, recursing through sub-containers to the leaves
    //Already-dirty subtrees are skipped to avoid redundant marking
    internal override void MarkDirtyDown()
    {
        if (_isDirty) return;
        _isDirty = true;
        foreach (var c in _children)
            c.MarkDirtyDown();
    }

    public override void Render(IGuiRenderContext context)
    {
        if (!Visible) return;
        //Pushes the scissor to the container bounds to clip overflowing children; the GuiPanel background is drawn by the caller and is not clipped
        context.PushScissor(X, Y, Width, Height);
        foreach (var child in _children)
        {
            if (child.Visible) child.RenderWithCache(context);
        }
        context.PopScissor();
    }

    //Update calls Layout.Measure to arrange children, then walks visible children to Update animations
    public override void Update(double delta)
    {
        if (!Visible) return;
        Layout?.Measure(this);
        foreach (var child in _children)
        {
            if (child.Visible) child.Update(delta);
        }
    }

    //HitTest returns the topmost child containing the point, deepest level first
    public virtual GuiControl? HitTest(int x, int y)
    {
        for (int i = _children.Count - 1; i >= 0; i--)
        {
            var child = _children[i];
            if (!child.Visible) continue;
            if (child is GuiContainer container)
            {
                var hit = container.HitTest(x, y);
                if (hit is not null) return hit;
            }
            else if (child.ContainsPoint(x, y))
            {
                return child;
            }
        }
        if (ContainsPoint(x, y)) return this;
        return null;
    }

    protected internal override void OnMouseDown(MouseEventArgs e)
    {
        var hit = HitTest(e.X, e.Y);
        if (hit is not null && hit != this)
        {
            hit.OnMouseDown(e);
        }
        else
        {
            base.OnMouseDown(e);
        }
    }

    protected internal override void OnMouseUp(MouseEventArgs e)
    {
        var hit = HitTest(e.X, e.Y);
        if (hit is not null && hit != this)
        {
            hit.OnMouseUp(e);
        }
        else
        {
            base.OnMouseUp(e);
        }
    }

    protected internal override void OnMouseMove(MouseEventArgs e)
    {
        var hit = HitTest(e.X, e.Y);
        if (hit is not null && hit != this)
        {
            hit.OnMouseMove(e);
        }
        else
        {
            base.OnMouseMove(e);
        }
    }

    public override void Dispose()
    {
        foreach (var child in _children) child.Dispose();
        _children.Clear();
        base.Dispose();
    }
}

namespace NacreCraft.Client.Gui;

//GuiImageButton a button whose visible content is a sprite icon, maps to vanilla ImageButton/SpriteIconButton
//The button background still comes from GuiButton's three-state sprites; the message is only used for the tooltip
//and narration, never painted on top of the icon
public sealed class GuiImageButton : GuiButton
{
    public string IconSprite { get; set; } = string.Empty;
    public string HoverIconSprite { get; set; } = string.Empty;
    public string DisabledIconSprite { get; set; } = string.Empty;
    public int IconWidth { get; set; } = 16;
    public int IconHeight { get; set; } = 16;
    //IconOffset shifts the icon from its centered position, matching vanilla SpriteIconButton.spriteOffset
    public int IconOffsetX { get; set; }
    public int IconOffsetY { get; set; }
    public GuiColor IconTint { get; set; } = GuiColor.White;
    //Label narration text for the icon button; kept separate because Text would be painted by GuiButton
    public string Label { get; set; }

    public GuiImageButton(int width, int height, string iconSprite, string hoverIconSprite = "",
        string disabledIconSprite = "", string label = "")
    {
        Width = width;
        Height = height;
        IconSprite = iconSprite;
        HoverIconSprite = hoverIconSprite;
        DisabledIconSprite = disabledIconSprite;
        Label = label;
        Tooltip = label.Length > 0 ? label : null;
    }

    public override void Render(IGuiRenderContext context)
    {
        //Base paints the button background; Text stays empty so no label lands under the icon
        base.Render(context);
        var sprite = IconSprite;
        if (!Enabled && DisabledIconSprite.Length > 0) sprite = DisabledIconSprite;
        else if ((IsHovered || IsFocused) && HoverIconSprite.Length > 0) sprite = HoverIconSprite;
        if (sprite.Length == 0) return;
        var iconX = X + (Width - IconWidth) / 2 + IconOffsetX;
        var iconY = Y + (Height - IconHeight) / 2 + IconOffsetY;
        context.DrawSprite(sprite, iconX, iconY, IconWidth, IconHeight,
            Enabled ? IconTint : GuiColor.FromRgb(160, 160, 160));
    }
}

//GuiPlainTextButton a button that renders as plain text only, maps to vanilla PlainTextButton
//Used for hyperlink-style actions inside text, so it skips the button background and underlines while hovered
public sealed class GuiPlainTextButton : GuiButton
{
    public GuiColor HoverForegroundColor { get; set; } = GuiColor.FromRgb(255, 255, 160);
    public GuiColor UnderlineColor { get; set; } = GuiColor.FromRgb(160, 160, 160);

    public GuiPlainTextButton(string text) : base(text) { }

    public override void Render(IGuiRenderContext context)
    {
        var color = !Enabled ? GuiColor.FromRgb(160, 160, 160)
            : IsHovered || IsFocused ? HoverForegroundColor
            : ForegroundColor;
        if (Text.Length > 0)
        {
            var textWidth = (int)context.MeasureText(Text);
            var textX = X + (Width - textWidth) / 2;
            var textY = Y + (Height - context.LineHeight) / 2;
            context.DrawText(textX, textY, Text, color);
            if (Enabled && (IsHovered || IsFocused))
                context.DrawQuad(textX, textY + context.LineHeight, textWidth, 1, UnderlineColor);
        }
        if (IsFocused)
            context.DrawQuad(X, Y, Width, 1, UnderlineColor);
    }
}

//GuiTextWidget a text display widget that optionally wraps within its width, maps to vanilla StringWidget/MultiLineTextWidget
//Wrap uses word boundaries and falls back to character splitting for words wider than the widget; explicit \n always breaks
public sealed class GuiTextWidget : GuiControl
{
    private string _text = string.Empty;
    public string Text
    {
        get => _text;
        set { _text = value ?? string.Empty; MarkDirty(); }
    }

    public bool Wrap { get; set; }
    public GuiTextAlign TextAlign { get; set; } = GuiTextAlign.Left;
    public GuiColor ForegroundColor { get; set; } = GuiColor.White;
    public bool Shadow { get; set; } = true;
    public int LineSpacing { get; set; }
    //MaxLines 0 means unlimited
    public int MaxLines { get; set; }

    public GuiTextWidget(string text = "")
    {
        _text = text ?? string.Empty;
    }

    public override void Render(IGuiRenderContext context)
    {
        if (!Visible) return;
        var lines = WrapLines(context, Text, Width, Wrap);
        var lineHeight = context.LineHeight + LineSpacing;
        var count = MaxLines > 0 ? Math.Min(MaxLines, lines.Count) : lines.Count;
        var maxY = Y + Height;
        for (var i = 0; i < count; i++)
        {
            var line = lines[i];
            if (line.Length == 0) continue;
            var lineWidth = (int)context.MeasureText(line);
            var x = TextAlign switch
            {
                GuiTextAlign.Center => X + (Width - lineWidth) / 2,
                GuiTextAlign.Right => X + Width - lineWidth,
                _ => X
            };
            var y = Y + i * lineHeight;
            //A bounded widget clips overflowing lines instead of bleeding into the widget below it
            if (Height > 0 && y >= maxY) break;
            context.DrawText(x, y, line, ForegroundColor, Shadow);
        }
    }

    //MeasureHeight preferred height for the current text and width, used by AutoHeight style layouts
    public int MeasureHeight(IGuiRenderContext context, int width)
    {
        var lines = WrapLines(context, Text, width, Wrap);
        var count = MaxLines > 0 ? Math.Min(MaxLines, lines.Count) : lines.Count;
        if (count == 0) return 0;
        return count * (context.LineHeight + LineSpacing) - LineSpacing;
    }

    //WrapLines splits text into display lines, public so other widgets can reuse the same measurement
    public static IReadOnlyList<string> WrapLines(IGuiRenderContext context, string text, int width, bool wrap)
    {
        var result = new List<string>();
        if (text.Length == 0) return result;
        foreach (var paragraph in text.Split('\n'))
        {
            if (!wrap || width <= 0)
            {
                result.Add(paragraph.TrimEnd('\r'));
                continue;
            }
            WrapParagraph(context, paragraph.TrimEnd('\r'), width, result);
        }
        return result;
    }

    /// <summary>
    /// WrapParagraph breaks one paragraph at the last space that fits, or mid-word when a single word is wider
    /// than the widget. Trailing spaces at a break are dropped, matching how vanilla wraps components.
    /// </summary>
    private static void WrapParagraph(IGuiRenderContext context, string paragraph, int width, List<string> lines)
    {
        if (paragraph.Length == 0)
        {
            lines.Add(string.Empty);
            return;
        }
        var start = 0;
        var lastSpace = -1;
        for (var i = 0; i < paragraph.Length; i++)
        {
            if (paragraph[i] == ' ') lastSpace = i;
            var candidate = paragraph.Substring(start, i - start + 1);
            if (context.MeasureText(candidate) <= width) continue;
            var breakAt = lastSpace > start ? lastSpace : i;
            //A single glyph wider than the widget still has to make progress, otherwise the loop never advances
            if (breakAt <= start) breakAt = i + 1;
            lines.Add(paragraph.Substring(start, breakAt - start).TrimEnd());
            start = lastSpace > start ? lastSpace + 1 : breakAt;
            lastSpace = -1;
            i = start - 1;
        }
        if (start < paragraph.Length)
            lines.Add(paragraph.Substring(start).TrimEnd());
    }
}

using System.Diagnostics;

namespace NacreCraft.Client.Gui;

//FadeOverlay fades a freshly switched screen in from black, maps to vanilla Screen's fade-in transition
public sealed class FadeOverlay : IGuiOverlay
{
    private readonly GuiWindow _window;
    private readonly long _startTicks;
    private readonly double _durationSeconds;

    public FadeOverlay(GuiWindow window, double durationSeconds = 0.18)
    {
        _window = window;
        _durationSeconds = durationSeconds;
        _startTicks = Stopwatch.GetTimestamp();
    }

    public bool IsFinished
        => Stopwatch.GetElapsedTime(_startTicks).TotalSeconds >= _durationSeconds;

    public void Tick()
    {
    }

    public void Render(IGuiRenderContext context)
    {
        var elapsed = Stopwatch.GetElapsedTime(_startTicks).TotalSeconds;
        var t = Math.Clamp(elapsed / _durationSeconds, 0.0, 1.0);
        //Start partially dark rather than fully black so the previous screen is still readable during the swap
        var alpha = (int)(170 * (1.0 - t));
        if (alpha <= 0) return;
        context.DrawQuad(0, 0, _window.ScaledWidth, _window.ScaledHeight,
            GuiColor.FromRgba(0, 0, 0, alpha));
    }
}

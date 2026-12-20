namespace NacreCraft.Client.Gui;

//GuiCycleButton a button that cycles through a fixed value list, maps to vanilla CycleButton
public sealed class GuiCycleButton : GuiButton
{
    private readonly string[] _values;
    private readonly string _label;

    public GuiCycleButton(string label, params string[] values)
    {
        if (values.Length == 0) throw new ArgumentException("At least one value is required", nameof(values));
        _label = label;
        _values = values;
        RefreshText();
    }

    private int _index;
    public int Index
    {
        get => _index;
        set
        {
            _index = ((value % _values.Length) + _values.Length) % _values.Length;
            RefreshText();
        }
    }

    public string Value => _values[Index];

    public event EventHandler<EventArgs>? ValueChanged;

    protected internal override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        Index = (Index + 1) % _values.Length;
        RefreshText();
        ValueChanged?.Invoke(this, EventArgs.Empty);
    }

    private void RefreshText() => Text = $"{_label}: {_values[Index]}";
}

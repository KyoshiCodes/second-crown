using Godot;

namespace SecondCrownShell;

/// <summary>A sidebar category that is not built yet: a short line and rows marked Soon.</summary>
public partial class PlaceholderPanel : ShellPanel
{
    private readonly string _title, _subtitle;
    private readonly (string name, string note)[] _rows;

    public PlaceholderPanel() : this("Coming soon", "", System.Array.Empty<(string, string)>()) { }

    public PlaceholderPanel(string title, string subtitle, (string name, string note)[] rows)
    {
        _title = title;
        _subtitle = subtitle;
        _rows = rows;
    }

    public override string Title => _title;
    public override string Subtitle => _subtitle;

    /// <summary>The line under the planned rows.</summary>
    protected virtual string Note => "Placeholder only: nothing here talks to the server yet.";

    protected override void Build()
    {
        var (card, body) = Card("Planned");
        card.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        AddChild(card);
        foreach (var (name, note) in _rows)
        {
            var row = new PanelContainer { ThemeTypeVariation = "Row" };
            var line = ShellTheme.RowBox(10);
            var n = ShellTheme.Text(name, "Subheading");
            n.CustomMinimumSize = new Vector2(150f, 0f);
            line.AddChild(n);
            var d = ShellTheme.Text(note, "Dim");
            d.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            line.AddChild(d);
            line.AddChild(ShellTheme.Text("Soon", "Caption"));
            row.AddChild(line);
            body.AddChild(row);
        }
        if (!string.IsNullOrEmpty(Note)) body.AddChild(ShellTheme.Text(Note, "Dim"));
    }
}

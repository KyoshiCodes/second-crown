using Godot;

namespace SecondCrownShell;

/// <summary>
/// One page of the content area. <see cref="AppShell"/> shows one at a time and calls the hooks; a panel may fill
/// the right detail panel (<see cref="AppShell.SetDetail"/>) and the bottom bar's primary action
/// (<see cref="AppShell.SetPrimary"/>). Panels never call the server themselves except through the shell, which
/// keeps one request in flight and one confirmed <see cref="ServerView"/>.
/// </summary>
public partial class ShellPanel : VBoxContainer
{
    public AppShell Shell { get; set; }

    public virtual string Title => "";
    public virtual string Subtitle => "";

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 12);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        SizeFlagsVertical = SizeFlags.ExpandFill;
        var head = ShellTheme.Column(2);
        head.AddChild(ShellTheme.Text(Title, "Heading"));
        if (Subtitle.Length > 0) head.AddChild(ShellTheme.Text(Subtitle, "Dim", wrap: true));
        AddChild(head);
        AddChild(new HSeparator());
        Build();
    }

    /// <summary>Adds the panel's own controls under the heading.</summary>
    protected virtual void Build() { }

    /// <summary>The panel became the visible one.</summary>
    public virtual void OnShown() => Shell.SetPrimary(null, null);

    /// <summary>A server reply changed the confirmed view.</summary>
    public virtual void OnViewChanged() { }

    /// <summary>A card: a titled box for a group of rows.</summary>
    protected static (PanelContainer card, VBoxContainer body) Card(string title, string variation = "Card")
    {
        var card = new PanelContainer { ThemeTypeVariation = variation };
        var body = ShellTheme.Column(8);
        if (!string.IsNullOrEmpty(title)) body.AddChild(ShellTheme.Text(title, "Subheading"));
        card.AddChild(body);
        return (card, body);
    }
}

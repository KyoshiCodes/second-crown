using Godot;

namespace SecondCrownShell;

/// <summary>
/// The "New client" banner on the sign-in card and at the top of Home: says this is the new Second Crown client and
/// that the old web client is still available for now, with an <b>Open old client</b> button (its address is not shown). The
/// text is fixed. It never reads a server reply, never sends a request and never changes game data; the button only
/// asks the operating system to open <see cref="OldClientUrl"/> in a web browser. Drawn as a dark <c>Chip</c> inset so
/// it reads in both Day and Snowy night.
/// </summary>
public partial class NewClientBanner : PanelContainer
{
    /// <summary>The old web client: the React page the live Node server serves at its root.</summary>
    public static string OldClientUrl => ShellServer.LiveUrl + "/";
    public const string Headline = "Welcome to the new Second Crown client";
    public const string Body = "You're trying the new desktop client as it grows to replace the web game. Your account and progress stay shared.";
    public const string OldClientNote = "The web game is still open for full play on Live (Oracle) whenever you need it: press Open old client.";

    /// <summary>Narrower layout for the sign-in card (button under the text instead of beside it).</summary>
    public bool Compact { get; init; }

    public override void _Ready()
    {
        Name = "NewClientBanner";
        ThemeTypeVariation = "Chip";
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        TooltipText = $"{Headline}.\n{Body}\n{OldClientNote}\nSame account, login token and saves on both clients.";

        var row = ShellTheme.RowBox(10);
        row.MouseFilter = MouseFilterEnum.Ignore;
        AddChild(row);
        var dot = ShellTheme.Swatch(ShellTheme.BrightGold, 8f);
        dot.Name = "NewClientDot";
        dot.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(dot);

        var col = ShellTheme.Column(2);
        col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        col.MouseFilter = MouseFilterEnum.Ignore;
        row.AddChild(col);
        var head = ShellTheme.Text(Headline, "FieldLabel", wrap: true);
        head.Name = "NewClientHeadline";
        col.AddChild(head);
        var body = ShellTheme.Text(Body, null, wrap: true);
        body.Name = "NewClientBody";
        col.AddChild(body);
        var note = ShellTheme.Text(OldClientNote, "Dim", wrap: true);
        note.Name = "NewClientOldNote";
        col.AddChild(note);
        foreach (var l in new Control[] { head, body, note }) l.MouseFilter = MouseFilterEnum.Ignore;

        var open = ShellTheme.Btn("Open old client", () => OS.ShellOpen(OldClientUrl), tooltip:
            "Opens the old web client on Live (Oracle) in your browser. Your sign-in token is not sent from this app.");
        open.Name = "NewClientOpenOld";
        open.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        if (Compact)
        {
            open.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            col.AddChild(open);
        }
        else row.AddChild(open);
    }
}

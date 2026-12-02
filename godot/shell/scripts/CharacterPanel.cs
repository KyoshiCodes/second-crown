using Godot;

namespace SecondCrownShell;

/// <summary>
/// Character: a living <see cref="HeroPortrait"/>, a short status line and the hero's basic stats. The identity card
/// (name, account type, motto, crest, last confirmed check) comes only from <see cref="CharacterView"/>, which a
/// confirmed read-only <c>GET /me</c> with the login token fills. "Refresh character" here and in the bottom bar
/// runs <see cref="AppShell.RefreshCharacter"/>; the panel keeps its last confirmed summary while the request runs
/// and if it fails. Level, Might, Guard and Renown are placeholders until the server has a hero route.
/// </summary>
public partial class CharacterPanel : ShellPanel
{
    /// <summary>Planned hero stats, shown as placeholders.</summary>
    public static readonly (string Name, string Note)[] PlannedStats =
    {
        ("Level", "Grows with training and expeditions"),
        ("Might", "Strength in raids and combat"),
        ("Guard", "Defence of the hold"),
        ("Renown", "Standing in the realm and guild"),
    };

    private HeroPortrait _portrait;
    private Label _heroName, _statusLine, _readStatus;
    private Label _name, _kind, _motto, _crest, _confirmed;
    private Button _refresh;

    public override string Title => "Character";
    public override string Subtitle => "Your hero, as the server last confirmed it.";

    protected override void Build()
    {
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        AddChild(scroll);
        var page = ShellTheme.Column(12);
        page.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(page);

        // ---- hero card: portrait on the left, name, status and identity on the right
        var (heroCard, hero) = Card(null);
        heroCard.Name = "CharacterHero";
        heroCard.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        page.AddChild(heroCard);
        var row = ShellTheme.RowBox(16);
        hero.AddChild(row);
        _portrait = new HeroPortrait
        {
            Name = "CharacterPortrait",
            Mode = () => Shell.App.Mode,
            Crest = () => Shell.Character.HasView ? Shell.Character.Crest : "",
        };
        row.AddChild(_portrait);

        var side = ShellTheme.Column(6);
        side.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(side);
        _heroName = ShellTheme.Text("", "Heading");
        _heroName.Name = "CharacterHeroName";
        _heroName.ClipText = true;
        _heroName.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        side.AddChild(_heroName);
        _statusLine = ShellTheme.Text("", "Dim", wrap: true);
        _statusLine.Name = "CharacterStatusLine";
        side.AddChild(_statusLine);

        var grid = new GridContainer { Name = "CharacterStats", Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 18);
        grid.AddThemeConstantOverride("v_separation", 6);
        Label Field(string caption, string name)
        {
            var c = ShellTheme.Text(caption, "Dim");
            c.CustomMinimumSize = new Vector2(150f, 0f);
            grid.AddChild(c);
            var v = ShellTheme.Text("—");
            v.Name = name;
            v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            v.ClipText = true;
            v.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            v.MouseFilter = MouseFilterEnum.Pass;
            grid.AddChild(v);
            return v;
        }
        _name = Field("Name", "CharacterAccountName");
        _kind = Field("Account type", "CharacterKind");
        _motto = Field("Motto", "CharacterMotto");
        _crest = Field("Crest", "CharacterCrest");
        _confirmed = Field("Last confirmed sign-in", "CharacterConfirmed");
        side.AddChild(grid);

        var foot = ShellTheme.RowBox(10);
        var note = ShellTheme.Text("Name, motto and crest are set in the web game.", "Dim", wrap: true);
        note.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        note.VerticalAlignment = VerticalAlignment.Center;
        foot.AddChild(note);
        _refresh = ShellTheme.Btn("Refresh character", () => _ = Shell.RefreshCharacter(), "Primary",
            "Ask the server for your confirmed hero summary");
        _refresh.Name = "CharacterRefresh";
        _refresh.CustomMinimumSize = new Vector2(170f, 36f);
        _refresh.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        foot.AddChild(_refresh);
        side.AddChild(foot);
        _readStatus = ShellTheme.Text("", "Bad", wrap: true);
        _readStatus.Name = "CharacterReadStatus";
        side.AddChild(_readStatus);

        // ---- planned stats
        var (statsCard, stats) = Card("Hero stats");
        statsCard.Name = "CharacterPlanned";
        statsCard.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        page.AddChild(statsCard);
        foreach (var (name, note2) in PlannedStats)
        {
            var line = new PanelContainer { Name = "CharacterStat_" + name, ThemeTypeVariation = "Row" };
            var r = ShellTheme.RowBox(10);
            var n = ShellTheme.Text(name, "Subheading");
            n.CustomMinimumSize = new Vector2(120f, 0f);
            r.AddChild(n);
            var d = ShellTheme.Text(note2, "Dim");
            d.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            r.AddChild(d);
            r.AddChild(ShellTheme.Text("—", "Subheading"));
            r.AddChild(ShellTheme.Text("Soon", "Caption"));
            line.AddChild(r);
            stats.AddChild(line);
        }
    }

    public override void OnShown()
    {
        base.OnShown();
        OnViewChanged();
    }

    public override void OnViewChanged()
    {
        var v = Shell.Character;
        _refresh.Disabled = Shell.Busy;
        _refresh.Text = Shell.CharacterRefreshing ? "Refreshing…" : "Refresh character";

        _heroName.Text = v.HasView ? v.AccountName : "Unconfirmed hero";
        _statusLine.Text = v.HasView
            ? $"{Capitalize(v.Kind)} hero · confirmed by the server at {ShellTheme.Clock(v.ConfirmedAtMs)}"
            : "Refresh to confirm your hero with the server.";
        _name.Text = v.HasView ? v.AccountName : "—";
        _kind.Text = v.HasView ? Capitalize(v.Kind) : "—";
        _motto.Text = !v.HasView ? "—" : v.Motto.Length > 0 ? $"“{v.Motto}”" : "No motto set";
        _crest.Text = !v.HasView ? "—" : v.Crest.Length > 0 ? Capitalize(v.Crest) : "None";
        _confirmed.Text = v.HasView ? ShellTheme.Clock(v.ConfirmedAtMs) : "—";
        foreach (var l in new[] { _heroName, _name, _kind, _motto, _crest, _confirmed }) l.TooltipText = l.Text;

        var last = Shell.LastCharacterRead;
        _readStatus.ThemeTypeVariation = Shell.CharacterRefreshing ? "Dim" : "Bad";
        _readStatus.Text = Shell.CharacterRefreshing ? "Asking the server for your hero…"
            : last is { IsOk: false } ? last.Message + (v.HasView ? " Showing the last confirmed hero." : "")
            : "";
        _readStatus.Visible = _readStatus.Text.Length > 0;
    }

    private static string Capitalize(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];
}
